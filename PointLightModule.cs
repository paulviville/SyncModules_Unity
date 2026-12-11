#nullable enable
using System;
using System.Collections.Generic;

/// <summary>
/// Omnidirectional light at the module position.
/// </summary>
public class PointLightModule : LightModule
{
	public new static string ModuleType => "PointLightModule";
	public override string Type => ModuleType;

	public new class Commands : LightModule.Commands
	{
		protected Commands ( ) { }
		public const string setDistance = "SET_DISTANCE";
		public const string setDecay    = "SET_DECAY";
	}

	private double _distance = 0;
	private double _decay    = 2;

	public double Distance => _distance;
	public double Decay    => _decay;

	public PointLightModule ( ) : this( Guid.NewGuid( ), null ) { }

	public PointLightModule ( Guid UUID, string? label = null ) : base( UUID, label )
	{
		SetOnCommand( Commands.setDistance, OnSetDistance );
		SetOnCommand( Commands.setDecay, OnSetDecay );
	}

	private void OnSetDistance ( IPayload data )
	{
		if ( data.HasProperty( "distance" ) && !data.IsNull( "distance" ) )
			SetDistance( data.GetDouble( "distance" ) );
	}

	private void OnSetDecay ( IPayload data )
	{
		if ( data.HasProperty( "decay" ) && !data.IsNull( "decay" ) )
			SetDecay( data.GetDouble( "decay" ) );
	}

	public void SetDistance ( double distance, bool sync = false )
	{
		_distance = distance;

		OnChange( Commands.setDistance, new { distance = Distance } );

		if ( sync )
			Output( Commands.setDistance, new { distance = Distance } );
	}

	public void SetDecay ( double decay, bool sync = false )
	{
		_decay = decay;

		OnChange( Commands.setDecay, new { decay = Decay } );

		if ( sync )
			Output( Commands.setDecay, new { decay = Decay } );
	}

	public override Dictionary<string, object?> GetState ( )
	{
		var state = base.GetState( );
		state[ "distance" ] = Distance;
		state[ "decay" ]    = Decay;
		return state;
	}

	public override void SetState ( IPayload state )
	{
		base.SetState( state );
		if ( state.HasProperty( "distance" ) && !state.IsNull( "distance" ) )
			OnSetDistance( state );
		if ( state.HasProperty( "decay" ) && !state.IsNull( "decay" ) )
			OnSetDecay( state );
	}
}
