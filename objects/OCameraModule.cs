#nullable enable
using System;
using System.Collections.Generic;

/// <summary>
/// Perspective camera placed in the scene graph ( eg: attached to a DisplaysModule ).
/// Explicit matrices, when set, override the transform and the fov based projection
/// ( off axis frustums ).
///
/// Camera: <c>{ fov ( degrees ), aspect, near, far }</c>.
/// Matrices: <c>{ view?, projection? }</c>, 16 numbers each, column major, view from the parent space.
/// </summary>
public class OCameraModule : ObjectModule
{
	public new static string ModuleType => "OCameraModule";
	public override string Type => ModuleType;

	public new class Commands : ObjectModule.Commands
	{
		protected Commands ( ) { }
		public const string updateCamera = "UPDATE_CAMERA";
		public const string updateMatrix = "UPDATE_MATRIX";
	}

	private double _fov    = 50;
	private double _aspect = 4.0 / 3.0;
	private double _near   = 0.1;
	private double _far    = 1; /// TODO: confirm, three.js default is 2000

	private double[]? _view;       /// 16 numbers, null until set
	private double[]? _projection; /// 16 numbers, null until set

	public double Fov    => _fov;
	public double Aspect => _aspect;
	public double Near   => _near;
	public double Far    => _far;
	/// <summary>copy, null until set</summary>
	public double[]? View       => ( double[]? ) _view?.Clone( );
	/// <summary>copy, null until set</summary>
	public double[]? Projection => ( double[]? ) _projection?.Clone( );

	public OCameraModule ( ) : this( Guid.NewGuid( ), null ) { }

	public OCameraModule ( Guid UUID, string? label = null ) : base( UUID, label )
	{
		SetOnCommand( Commands.updateCamera, data => UpdateCamera( data.GetPayload( "camera" ) ) );
		SetOnCommand( Commands.updateMatrix, data => UpdateMatrix( data.GetPayload( "matrices" ) ) );
	}

	/// <returns><c>{ fov, aspect, near, far }</c></returns>
	public Dictionary<string, object?> Camera => new ( )
	{
		{ "fov", _fov },
		{ "aspect", _aspect },
		{ "near", _near },
		{ "far", _far }
	};

	/// <returns><c>{ view?, projection? }</c>, copies, only the matrices set</returns>
	public Dictionary<string, object?> Matrices
	{
		get
		{
			var matrices = new Dictionary<string, object?>( );
			if ( _view != null )
				matrices[ "view" ] = View;
			if ( _projection != null )
				matrices[ "projection" ] = Projection;
			return matrices;
		}
	}

	/// <param name="camera"><c>{ fov?, aspect?, near?, far? }</c>, missing fields are unchanged</param>
	/// <param name="sync">send the command to the other peers</param>
	public void UpdateCamera ( IPayload camera, bool sync = false )
	{
		UpdateCamera(
			ReadDouble( camera, "fov" ),
			ReadDouble( camera, "aspect" ),
			ReadDouble( camera, "near" ),
			ReadDouble( camera, "far" ),
			sync );
	}

	/// <summary>Null fields are unchanged.</summary>
	/// <param name="sync">send the command to the other peers</param>
	public void UpdateCamera ( double? fov, double? aspect, double? near, double? far, bool sync = false )
	{
		if ( fov.HasValue )    _fov    = fov.Value;
		if ( aspect.HasValue ) _aspect = aspect.Value;
		if ( near.HasValue )   _near   = near.Value;
		if ( far.HasValue )    _far    = far.Value;

		OnChange( Commands.updateCamera, new { camera = Camera } );

		if ( sync )
			Output( Commands.updateCamera, new { camera = Camera } );
	}

	/// <param name="matrices"><c>{ view?, projection? }</c>, missing matrices are unchanged</param>
	/// <param name="sync">send the command to the other peers</param>
	public void UpdateMatrix ( IPayload matrices, bool sync = false )
	{
		UpdateMatrix( ReadMatrix( matrices, "view" ), ReadMatrix( matrices, "projection" ), sync );
	}

	/// <param name="view">16 numbers, column major; null or empty is unchanged</param>
	/// <param name="projection">16 numbers, column major; null or empty is unchanged</param>
	/// <param name="sync">send the command to the other peers</param>
	public void UpdateMatrix ( double[]? view, double[]? projection, bool sync = false )
	{
		if ( view != null && view.Length > 0 )
			_view = ( double[] ) view.Clone( );
		if ( projection != null && projection.Length > 0 )
			_projection = ( double[] ) projection.Clone( );

		OnChange( Commands.updateMatrix, new { matrices = Matrices } );

		if ( sync )
			Output( Commands.updateMatrix, new { matrices = Matrices } );
	}

	public override Dictionary<string, object?> GetState ( )
	{
		var state = base.GetState( );
		state[ "camera" ] = Camera;
		state[ "matrices" ] = Matrices;
		return state;
	}

	public override void SetState ( IPayload state )
	{
		base.SetState( state );
		if ( state.HasProperty( "camera" ) && !state.IsNull( "camera" ) )
			UpdateCamera( state.GetPayload( "camera" ) );
		if ( state.HasProperty( "matrices" ) && !state.IsNull( "matrices" ) )
			UpdateMatrix( state.GetPayload( "matrices" ) );
	}

	private static double? ReadDouble ( IPayload payload, string property )
	{
		return payload.HasProperty( property ) && !payload.IsNull( property ) ? payload.GetDouble( property ) : null;
	}

	private static double[]? ReadMatrix ( IPayload payload, string property )
	{
		return payload.HasProperty( property ) && !payload.IsNull( property ) ? payload.GetDoubleArray( property ) : null;
	}
}
