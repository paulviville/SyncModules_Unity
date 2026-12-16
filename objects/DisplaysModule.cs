#nullable enable
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

/// <summary>
/// Screen of a DisplaysModule: <c>{ label, corners: 4 vec3 }</c> in the module space.
/// A null label is replaced by <c>display i</c> in SetGeometries.
/// </summary>
public class DisplayGeometry
{
	public string?    label   { get; }
	public double[][] corners { get; }

	public DisplayGeometry ( string? label, double[][] corners )
	{
		this.label   = label;
		this.corners = corners.Select( corner => ( double[] ) corner.Clone( ) ).ToArray( );
	}

	/// <returns>deep copy</returns>
	public DisplayGeometry Copy ( )
	{
		return new DisplayGeometry( label, corners );
	}
}

/// <summary>
/// Set of physical screens ( walls, patches of a large display ) seen from one eye.
/// Display clients attach an OCameraModule per screen, by index in the geometries.
/// The client with AutoCompute dictates the off axis frustums of every attached camera:
/// matrices are in the module space, the cameras being its children.
///
/// Corners order:
/// <code>
/// 2 ------- 3
/// | Corners |
/// 0 ------- 1
/// </code>
/// </summary>
public class DisplaysModule : ObjectModule
{
	public new static string ModuleType => "DisplaysModule";
	public override string Type => ModuleType;

	public new class Commands : ObjectModule.Commands
	{
		protected Commands ( ) { }
		public const string setId         = "SET_ID";
		public const string setGeometries = "SET_GEOMETRIES";
		public const string setEye        = "SET_EYE";
		public const string attachCamera  = "ATTACH_CAMERA";
		public const string detachCamera  = "DETACH_CAMERA";
	}

	private string _id = "";
	private List<DisplayGeometry> _geometries = new ( );
	private double[] _eye = { 0, 0, 1 }; /// vec3, module space
	private readonly SortedDictionary<int, Guid> _cameras = new ( ); /// geometry index -> OCameraModule UUID

	/// <summary>Local only: true on the client that computes and sends the matrices.</summary>
	public bool AutoCompute { get; set; } = false;

	/// <summary>id given to the display clients</summary>
	public string Id => _id;
	/// <summary>deep copy</summary>
	public DisplayGeometry[] Geometries => _geometries.Select( g => g.Copy( ) ).ToArray( );
	/// <summary>vec3 copy, module space</summary>
	public double[] Eye => ( double[] ) _eye.Clone( );
	/// <summary>geometry index -> camera UUID, copy. Keys are strings in index order, as the JSON object keys of JS.</summary>
	public Dictionary<string, Guid> Cameras => _cameras.ToDictionary( c => c.Key.ToString( CultureInfo.InvariantCulture ), c => c.Value );

	public DisplaysModule ( ) : this( Guid.NewGuid( ), null ) { }

	public DisplaysModule ( Guid UUID, string? label = null ) : base( UUID, label )
	{
		SetOnCommand( Commands.setId, data => SetId( data.HasProperty( "id" ) ? data.GetValue( "id" ) : null ) );
		SetOnCommand( Commands.setGeometries, data => SetGeometries( ReadGeometries( data ) ) );
		SetOnCommand( Commands.setEye, data => SetEye( data.GetValue( "eye" ) ) );
		SetOnCommand( Commands.attachCamera, data =>
		{
			if ( data.HasProperty( "index" ) && TryReadGuid( data, "UUID", out Guid camera ) )
				AttachCamera( data.GetValue( "index" ), camera );
		} );
		SetOnCommand( Commands.detachCamera, data =>
		{
			if ( data.HasProperty( "index" ) )
				DetachCamera( data.GetValue( "index" ) );
		} );
	}

	/// <param name="id">converted to a string, as a JS template string</param>
	/// <param name="sync">send the command to the other peers</param>
	public void SetId ( object? id, bool sync = false )
	{
		_id = ToJsString( id );

		OnChange( Commands.setId, new { id = Id } );

		if ( sync )
			Output( Commands.setId, new { id = Id } );
	}

	/// <summary>Replaces every geometry. A null label defaults to <c>display i</c>.</summary>
	/// <param name="geometries">geometries, null labels become <c>display i</c></param>
	/// <param name="sync">send the command to the other peers</param>
	public void SetGeometries ( IEnumerable<DisplayGeometry> geometries, bool sync = false )
	{
		_geometries = geometries
			.Select( ( g, i ) => new DisplayGeometry( g.label ?? $"display {i}", g.corners ) )
			.ToList( );

		OnChange( Commands.setGeometries, new { geometries = Geometries } );

		if ( sync )
			Output( Commands.setGeometries, new { geometries = Geometries } );

		RunAutoCompute( );
	}

	/// <param name="eye">vec3 ( any enumerable of numbers ), module space; missing or null components become 0</param>
	/// <param name="sync">send the command to the other peers</param>
	public void SetEye ( object? eye, bool sync = false )
	{
		var values = eye is IEnumerable list && eye is not string
			? list.Cast<object?>( ).ToList( )
			: new List<object?>( );
		_eye = Enumerable.Range( 0, 3 )
			.Select( i => i < values.Count ? ToNumber( values[ i ] ) ?? 0 : 0 )
			.ToArray( );

		OnChange( Commands.setEye, new { eye = Eye } );

		if ( sync )
			Output( Commands.setEye, new { eye = Eye } );

		RunAutoCompute( );
	}

	/// <summary>
	/// Attaches a camera to the geometry index, as a child. A camera already on that index
	/// is replaced ( and detached ).
	/// </summary>
	/// <param name="index">geometry index; a numeric string ( JSON key ) is converted, anything else is ignored</param>
	/// <param name="cameraUUID">OCameraModule UUID</param>
	/// <param name="sync">send the command to the other peers</param>
	public void AttachCamera ( object? index, Guid cameraUUID, bool sync = false )
	{
		int? i = ToIndex( index );
		if ( i == null )
			return;

		if ( _cameras.TryGetValue( i.Value, out Guid previous ) && previous != cameraUUID )
			RemoveChildren( new[] { previous } );

		_cameras[ i.Value ] = cameraUUID;
		AddChildren( new[] { cameraUUID } );

		OnChange( Commands.attachCamera, new { index = i.Value, UUID = cameraUUID } );

		if ( sync )
			Output( Commands.attachCamera, new { index = i.Value, UUID = cameraUUID } );

		RunAutoCompute( );
	}

	/// <param name="index">geometry index, converted as in AttachCamera</param>
	/// <param name="sync">send the command to the other peers</param>
	public void DetachCamera ( object? index, bool sync = false )
	{
		int? i = ToIndex( index );
		if ( i == null || !_cameras.TryGetValue( i.Value, out Guid cameraUUID ) )
			return;

		_cameras.Remove( i.Value );
		RemoveChildren( new[] { cameraUUID } );

		OnChange( Commands.detachCamera, new { index = i.Value } );

		if ( sync )
			Output( Commands.detachCamera, new { index = i.Value } );
	}

	/// <summary>
	/// Computes the off axis frustum of every attached camera from its geometry and the eye,
	/// and sets the camera matrices. Cameras without geometry, or screens facing away from
	/// the eye ( eye behind or on the screen plane ), are skipped.
	/// </summary>
	/// <param name="sync">send the matrices to the other peers</param>
	public void ComputeMatrices ( bool sync = false )
	{
		foreach ( var ( index, cameraUUID ) in _cameras.ToArray( ) )
		{
			if ( index >= _geometries.Count )
				continue;
			if ( Registry?.GetModule( cameraUUID ) is not OCameraModule camera )
				continue;

			var matrices = OffAxisMatrices( _geometries[ index ].corners, _eye, camera.Near, camera.Far );
			if ( matrices != null )
				camera.UpdateMatrix( matrices.Value.view, matrices.Value.projection, sync );
		}
	}

	/// <summary>Generalized perspective projection ( Kooima ).</summary>
	/// <param name="corners">4 vec3: bottom left, bottom right, top left, top right</param>
	/// <param name="eye">vec3, same space as the corners</param>
	/// <param name="near">near plane</param>
	/// <param name="far">far plane</param>
	/// <returns>column major matrices, null if the eye is behind or on the screen plane, or if the result is not finite</returns>
	public static (double[] view, double[] projection)? OffAxisMatrices ( double[][] corners, double[] eye, double near, double far )
	{
		double[] pa = corners[ 0 ], pb = corners[ 1 ], pc = corners[ 2 ];

		double[] vr = Normalize( Sub( pb, pa ) );
		double[] vu = Normalize( Sub( pc, pa ) );
		double[] vn = Normalize( Cross( vr, vu ) );

		double[] va = Sub( pa, eye );
		double[] vb = Sub( pb, eye );
		double[] vc = Sub( pc, eye );

		double distance = -Dot( va, vn );
		if ( !( distance > 0 ) )
			return null;

		double scale = near / distance;
		double l = Dot( vr, va ) * scale;
		double r = Dot( vr, vb ) * scale;
		double b = Dot( vu, va ) * scale;
		double t = Dot( vu, vc ) * scale;

		double[] projection =
		{
			2 * near / ( r - l ), 0, 0, 0,
			0, 2 * near / ( t - b ), 0, 0,
			( r + l ) / ( r - l ), ( t + b ) / ( t - b ), -( far + near ) / ( far - near ), -1,
			0, 0, -2 * far * near / ( far - near ), 0
		};

		/// rows vr, vu, vn, then translation to the eye
		double[] view =
		{
			vr[ 0 ], vu[ 0 ], vn[ 0 ], 0,
			vr[ 1 ], vu[ 1 ], vn[ 1 ], 0,
			vr[ 2 ], vu[ 2 ], vn[ 2 ], 0,
			-Dot( vr, eye ), -Dot( vu, eye ), -Dot( vn, eye ), 1
		};

		if ( !view.Concat( projection ).All( double.IsFinite ) )
			return null;

		return ( view, projection );
	}

	public override Dictionary<string, object?> GetState ( )
	{
		var state = base.GetState( );
		state[ "id" ] = Id;
		state[ "geometries" ] = Geometries;
		state[ "eye" ] = Eye;
		state[ "cameras" ] = Cameras;
		return state;
	}

	public override void SetState ( IPayload state )
	{
		base.SetState( state );
		if ( state.HasProperty( "id" ) )
			SetId( state.GetValue( "id" ) );
		if ( state.HasProperty( "geometries" ) )
			SetGeometries( ReadGeometries( state ) );
		if ( state.HasProperty( "eye" ) )
			SetEye( state.GetValue( "eye" ) );
		if ( state.HasProperty( "cameras" ) && !state.IsNull( "cameras" ) )
		{
			IPayload cameras = state.GetPayload( "cameras" );
			string[] keys = cameras.GetKeys( );

			/// cameras missing from the state are detached, as for a late joiner
			foreach ( int index in _cameras.Keys.ToArray( ) )
				if ( !keys.Contains( index.ToString( CultureInfo.InvariantCulture ) ) )
					DetachCamera( index );

			foreach ( string key in keys )
				if ( TryReadGuid( cameras, key, out Guid camera ) )
					AttachCamera( key, camera );
		}
	}

	/// <summary>Sends the matrices when this client dictates them.</summary>
	private void RunAutoCompute ( )
	{
		if ( AutoCompute )
			ComputeMatrices( true );
	}

	private static List<DisplayGeometry> ReadGeometries ( IPayload data )
	{
		var geometries = new List<DisplayGeometry>( );
		if ( !data.HasProperty( "geometries" ) || data.IsNull( "geometries" ) )
			return geometries;

		foreach ( IPayload? geometry in data.GetArray( "geometries" ) )
		{
			if ( geometry == null )
				continue;
			string? label = geometry.HasProperty( "label" ) && !geometry.IsNull( "label" ) ? geometry.GetString( "label" ) : null;
			double[][] corners = geometry.GetDoubleArrayArray( "corners" ) ?? Array.Empty<double[]>( );
			geometries.Add( new DisplayGeometry( label, corners ) );
		}
		return geometries;
	}

	private static bool TryReadGuid ( IPayload data, string property, out Guid guid )
	{
		guid = Guid.Empty;
		return data.HasProperty( property ) && !data.IsNull( property )
			&& Guid.TryParse( data.GetString( property ), out guid );
	}

	/// <summary>JS <c>Number( index )</c>, kept when a non negative integer.</summary>
	/// <returns>geometry index, null if not a non negative integer</returns>
	private static int? ToIndex ( object? index )
	{
		double number;
		if ( index == null )
			number = 0;
		else if ( index is string text )
		{
			text = text.Trim( );
			if ( text.Length == 0 )
				number = 0;
			else if ( !double.TryParse( text, NumberStyles.Float, CultureInfo.InvariantCulture, out number ) )
				return null;
		}
		else if ( ToNumber( index ) is double value )
			number = value;
		else
			return null;

		if ( number < 0 || number != Math.Floor( number ) || number > int.MaxValue )
			return null;
		return ( int ) number;
	}

	/// <returns>the value as a double if it is a number or a bool, null otherwise</returns>
	private static double? ToNumber ( object? value )
	{
		return value switch
		{
			bool b   => b ? 1 : 0,
			double d => d,
			float f  => f,
			int i    => i,
			long l   => l,
			decimal m => ( double ) m,
			_        => null
		};
	}

	/// <returns>JS template string of a plain value</returns>
	private static string ToJsString ( object? value )
	{
		return value switch
		{
			null     => "null",
			bool b   => b ? "true" : "false",
			double d => d.ToString( "R", CultureInfo.InvariantCulture ),
			IFormattable f => f.ToString( null, CultureInfo.InvariantCulture ),
			_        => value.ToString( ) ?? ""
		};
	}

	/// vec3 helpers, kept local: SyncModules has no math dependency
	private static double[] Sub ( double[] a, double[] b ) => new[] { a[ 0 ] - b[ 0 ], a[ 1 ] - b[ 1 ], a[ 2 ] - b[ 2 ] };

	private static double Dot ( double[] a, double[] b ) => a[ 0 ] * b[ 0 ] + a[ 1 ] * b[ 1 ] + a[ 2 ] * b[ 2 ];

	private static double[] Cross ( double[] a, double[] b ) => new[]
	{
		a[ 1 ] * b[ 2 ] - a[ 2 ] * b[ 1 ],
		a[ 2 ] * b[ 0 ] - a[ 0 ] * b[ 2 ],
		a[ 0 ] * b[ 1 ] - a[ 1 ] * b[ 0 ]
	};

	private static double[] Normalize ( double[] a )
	{
		double length = Math.Sqrt( Dot( a, a ) );
		if ( length == 0 )
			length = 1;
		return new[] { a[ 0 ] / length, a[ 1 ] / length, a[ 2 ] / length };
	}
}
