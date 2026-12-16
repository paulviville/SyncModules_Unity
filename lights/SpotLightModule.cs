#nullable enable
using System;
using System.Collections.Generic;

/// <summary>
/// Cone light from the module position, along the module's local -Y axis.
/// </summary>
public class SpotLightModule : PointLightModule
{
	public new static string ModuleType => "SpotLightModule";
	public override string Type => ModuleType;

	public new class Commands : PointLightModule.Commands
	{
		protected Commands ( ) { }
		public const string setPenumbra = "SET_PENUMBRA";
		public const string setAngle    = "SET_ANGLE";
	}

	private double _penumbra = 0;
	private double _angle    = Math.PI / 3.0;

	public double Penumbra => _penumbra;
	public double Angle    => _angle;

	public SpotLightModule ( ) : this( Guid.NewGuid( ), null ) { }

	public SpotLightModule ( Guid UUID, string? label = null ) : base( UUID, label )
	{
		SetOnCommand( Commands.setPenumbra, OnSetPenumbra );
		SetOnCommand( Commands.setAngle, OnSetAngle );
	}

	private void OnSetPenumbra ( IPayload data )
	{
		if ( data.HasProperty( "penumbra" ) && !data.IsNull( "penumbra" ) )
			SetPenumbra( data.GetDouble( "penumbra" ) );
	}

	private void OnSetAngle ( IPayload data )
	{
		if ( data.HasProperty( "angle" ) && !data.IsNull( "angle" ) )
			SetAngle( data.GetDouble( "angle" ) );
	}

	public void SetPenumbra ( double penumbra, bool sync = false )
	{
		_penumbra = penumbra;

		OnChange( Commands.setPenumbra, new { penumbra = Penumbra } );

		if ( sync )
			Output( Commands.setPenumbra, new { penumbra = Penumbra } );
	}

	public void SetAngle ( double angle, bool sync = false )
	{
		_angle = angle;

		OnChange( Commands.setAngle, new { angle = Angle } );

		if ( sync )
			Output( Commands.setAngle, new { angle = Angle } );
	}

	public override Dictionary<string, object?> GetState ( )
	{
		var state = base.GetState( );
		state[ "angle" ]    = Angle;
		state[ "penumbra" ] = Penumbra;
		return state;
	}

	public override void SetState ( IPayload state )
	{
		base.SetState( state );
		if ( state.HasProperty( "penumbra" ) && !state.IsNull( "penumbra" ) )
			OnSetPenumbra( state );
		if ( state.HasProperty( "angle" ) && !state.IsNull( "angle" ) )
			OnSetAngle( state );
	}
}
