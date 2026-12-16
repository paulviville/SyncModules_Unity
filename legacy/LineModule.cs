#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

public class LineData
{
	public double[]? origin { get; }
	public double[]? end    { get; }

	public LineData ( double[]? origin = null, double[]? end = null )
	{
		this.origin = origin;
		this.end    = end;
	}
}

/// <summary>
/// Segment from origin to end.
/// Legacy, kept for compatibility.
/// </summary>
public class LineModule : ModuleCore
{
	public new static string ModuleType => "LineModule";
	public override string Type => ModuleType;

	public new class Commands : ModuleCore.Commands
	{
		protected Commands ( ) { }
		public const string updateLine = "UPDATE_LINE";
	}

	private readonly double[] _origin = { 0, 0, 0 };
	private readonly double[] _end    = { 0, 0, 0 };

	public LineData Line => new LineData(
		_origin.ToArray( ),
		_end.ToArray( )
	);

	public LineModule ( ) : this( Guid.NewGuid( ), null ) { }

	public LineModule ( Guid UUID, string? label = null ) : base( UUID, label )
	{
		SetOnCommand( Commands.updateLine, OnUpdateLine );
	}

	private void OnUpdateLine ( IPayload data )
	{
		if ( !data.HasProperty( "line" ) || data.IsNull( "line" ) )
			return;

		var line = data.GetPayload( "line" );
		double[]? origin = line.HasProperty( "origin" ) && !line.IsNull( "origin" )
			? line.GetDoubleArray( "origin" )
			: null;
		double[]? end = line.HasProperty( "end" ) && !line.IsNull( "end" )
			? line.GetDoubleArray( "end" )
			: null;

		UpdateLine( new LineData( origin, end ) );
	}

	public void UpdateLine ( LineData line, bool sync = false )
	{
		if ( line.origin != null )
		{
			for ( int i = 0; i < 3; i++ )
				_origin[ i ] = i < line.origin.Length ? line.origin[ i ] : 0;
		}
		if ( line.end != null )
		{
			for ( int i = 0; i < 3; i++ )
				_end[ i ] = i < line.end.Length ? line.end[ i ] : 0;
		}

		OnChange( Commands.updateLine, new { line = Line } );

		if ( sync )
			Output( Commands.updateLine, new { line = Line } );
	}

	public override Dictionary<string, object?> GetState ( )
	{
		var state = base.GetState( );
		state[ "line" ] = Line;
		return state;
	}

	public override void SetState ( IPayload state )
	{
		base.SetState( state );
		if ( state.HasProperty( "line" ) && !state.IsNull( "line" ) )
			OnUpdateLine( state );
	}
}
