#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

public class PointData
{
	public object    UUID     { get; }
	public double[]? position { get; }

	public PointData ( Guid UUID, double[]? position = null )
		: this( (object)UUID.ToString( ), position ) { }

	public PointData ( string UUID, double[]? position = null )
		: this( (object)UUID, position ) { }

	public PointData ( int UUID, double[]? position = null )
		: this( (object)UUID, position ) { }

	public PointData ( object UUID, double[]? position = null )
	{
		this.UUID     = NormalizeUUID( UUID );
		this.position = position;
	}

	internal static object NormalizeUUID ( object raw )
	{
		if ( raw is Guid g )
			return g.ToString( );
		if ( raw is int i )
			return i;
		if ( raw is long l && l >= int.MinValue && l <= int.MaxValue )
			return (int)l;
		if ( raw is double d && Math.Floor( d ) == d && d >= int.MinValue && d <= int.MaxValue )
			return (int)d;
		return raw.ToString( ) ?? "";
	}
}

/// <summary>
/// Points by UUID with their positions.
/// Legacy, kept for compatibility.
/// </summary>
public class PointsModule : ModuleCore
{
	public new static string ModuleType => "PointsModule";
	public override string Type => ModuleType;

	public new class Commands : ModuleCore.Commands
	{
		protected Commands ( ) { }
		public const string addPoints    = "ADD_POINTS";
		public const string removePoints = "REMOVE_POINTS";
		public const string updatePoints = "UPDATE_POINTS";
		public const string clear        = "CLEAR";
	}

	private readonly Dictionary<object, double[]> _points = new ( );
	private readonly List<object> _pointOrder = new ( );

	public object[] PointsUUIDs => _pointOrder.ToArray( );

	public PointData[] Points => _pointOrder
		.Select( uuid => new PointData( uuid, _points[ uuid ].ToArray( ) ) )
		.ToArray( );

	public PointsModule ( ) : this( Guid.NewGuid( ), null ) { }

	public PointsModule ( Guid UUID, string? label = null ) : base( UUID, label )
	{
		SetOnCommand( Commands.addPoints, OnAddPoints );
		SetOnCommand( Commands.removePoints, OnRemovePoints );
		SetOnCommand( Commands.updatePoints, OnUpdatePoints );
		SetOnCommand( Commands.clear, _ => Clear( ) );
	}

	public double[]? GetPoint ( Guid pointUUID ) => GetPoint( (object)pointUUID.ToString( ) );
	public double[]? GetPoint ( string pointUUID ) => GetPoint( (object)pointUUID );
	public double[]? GetPoint ( int pointUUID ) => GetPoint( (object)pointUUID );

	public double[]? GetPoint ( object pointUUID )
	{
		var key = PointData.NormalizeUUID( pointUUID );
		return _points.TryGetValue( key, out var pos ) ? pos.ToArray( ) : null;
	}

	private static PointData[] ParsePoints ( IPayload data )
	{
		var list = new List<PointData>( );
		foreach ( var p in data.GetArray( "points" ) )
		{
			if ( p == null || !p.HasProperty( "UUID" ) || p.IsNull( "UUID" ) )
				continue;

			object? rawUuid = p.GetValue( "UUID" );
			if ( rawUuid == null )
				continue;

			double[]? position = p.HasProperty( "position" ) && !p.IsNull( "position" )
				? p.GetDoubleArray( "position" )
				: null;

			list.Add( new PointData( rawUuid, position ) );
		}
		return list.ToArray( );
	}

	private static object[] SerializePoints ( PointData[] points )
	{
		return points.Select( p =>
		{
			var dict = new Dictionary<string, object?> { { "UUID", p.UUID } };
			if ( p.position != null )
				dict[ "position" ] = p.position.ToArray( );
			return (object)dict;
		} ).ToArray( );
	}

	private void OnAddPoints ( IPayload data )
	{
		if ( data.HasProperty( "points" ) && !data.IsNull( "points" ) )
			AddPoints( ParsePoints( data ) );
	}

	private void OnRemovePoints ( IPayload data )
	{
		if ( data.HasProperty( "points" ) && !data.IsNull( "points" ) )
			RemovePoints( ParsePoints( data ) );
	}

	private void OnUpdatePoints ( IPayload data )
	{
		if ( data.HasProperty( "points" ) && !data.IsNull( "points" ) )
			UpdatePoints( ParsePoints( data ) );
	}

	public void AddPoints ( PointData[] points, bool sync = false )
	{
		foreach ( var point in points )
		{
			var posCopy = new double[] { 0, 0, 0 };
			if ( point.position != null )
			{
				for ( int i = 0; i < 3; i++ )
					posCopy[ i ] = i < point.position.Length ? point.position[ i ] : 0;
			}

			if ( !_points.ContainsKey( point.UUID ) )
				_pointOrder.Add( point.UUID );
			_points[ point.UUID ] = posCopy;
		}

		OnChange( Commands.addPoints, new { points = Points } );

		if ( sync )
			Output( Commands.addPoints, new { points = SerializePoints( points ) } );
	}

	public void RemovePoints ( PointData[] points, bool sync = false )
	{
		foreach ( var point in points )
		{
			if ( _points.Remove( point.UUID ) )
				_pointOrder.Remove( point.UUID );
		}

		OnChange( Commands.removePoints, new { points = Points } );

		if ( sync )
			Output( Commands.removePoints, new { points = SerializePoints( points ) } );
	}

	public void UpdatePoints ( PointData[] points, bool sync = false )
	{
		foreach ( var point in points )
		{
			if ( _points.ContainsKey( point.UUID ) )
			{
				var posCopy = new double[] { 0, 0, 0 };
				if ( point.position != null )
				{
					for ( int i = 0; i < 3; i++ )
						posCopy[ i ] = i < point.position.Length ? point.position[ i ] : 0;
				}
				_points[ point.UUID ] = posCopy;
			}
		}

		OnChange( Commands.updatePoints, new { points = Points } );

		if ( sync )
			Output( Commands.updatePoints, new { points = SerializePoints( points ) } );
	}

	public void Clear ( bool sync = false )
	{
		_points.Clear( );
		_pointOrder.Clear( );

		OnChange( Commands.clear, new { points = Points } );

		if ( sync )
			Output( Commands.clear, new { } );
	}

	public override Dictionary<string, object?> GetState ( )
	{
		var state = base.GetState( );
		state[ "points" ] = Points;
		return state;
	}

	public override void SetState ( IPayload state )
	{
		base.SetState( state );
		if ( state.HasProperty( "points" ) && !state.IsNull( "points" ) )
			OnAddPoints( state );
	}
}
