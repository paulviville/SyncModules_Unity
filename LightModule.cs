#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Abstract light: color and intensity. Not registered, use a concrete light type.
/// </summary>
public abstract class LightModule : ObjectModule
{
	public new static string ModuleType => "LightModule";
	public override string Type => ModuleType;

	public new class Commands : ObjectModule.Commands
	{
		protected Commands ( ) { }
		public const string setColor     = "SET_COLOR";
		public const string setIntensity = "SET_INTENSITY";
	}

	private readonly double[] _color = { 1, 1, 1 };
	private double _intensity = 1.0;

	public double[] Color => _color.ToArray( );
	public double Intensity => _intensity;

	protected LightModule ( ) : this( Guid.NewGuid( ), null ) { }

	protected LightModule ( Guid UUID, string? label = null ) : base( UUID, label )
	{
		SetOnCommand( Commands.setColor, OnSetColor );
		SetOnCommand( Commands.setIntensity, OnSetIntensity );
	}

	private void OnSetColor ( IPayload data )
	{
		if ( !data.HasProperty( "color" ) || data.IsNull( "color" ) )
			return;

		double[]? color = data.GetDoubleArray( "color" );
		if ( color != null )
			SetColor( color );
	}

	private void OnSetIntensity ( IPayload data )
	{
		if ( data.HasProperty( "intensity" ) && !data.IsNull( "intensity" ) )
			SetIntensity( data.GetDouble( "intensity" ) );
	}

	public void SetColor ( double[] color, bool sync = false )
	{
		for ( int i = 0; i < 3; i++ )
			_color[ i ] = i < color.Length ? color[ i ] : 0;

		OnChange( Commands.setColor, new { color = Color } );

		if ( sync )
			Output( Commands.setColor, new { color = Color } );
	}

	public void SetIntensity ( double intensity, bool sync = false )
	{
		_intensity = intensity;

		OnChange( Commands.setIntensity, new { intensity = Intensity } );

		if ( sync )
			Output( Commands.setIntensity, new { intensity = Intensity } );
	}

	public override Dictionary<string, object?> GetState ( )
	{
		var state = base.GetState( );
		state[ "color" ]     = Color;
		state[ "intensity" ] = Intensity;
		return state;
	}

	public override void SetState ( IPayload state )
	{
		base.SetState( state );
		if ( state.HasProperty( "color" ) && !state.IsNull( "color" ) )
			OnSetColor( state );
		if ( state.HasProperty( "intensity" ) && !state.IsNull( "intensity" ) )
			OnSetIntensity( state );
	}
}
