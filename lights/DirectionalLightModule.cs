#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Parallel light from the module position toward target, given in the module space.
/// </summary>
public class DirectionalLightModule : LightModule
{
	public new static string ModuleType => "DirectionalLightModule";
	public override string Type => ModuleType;

	public new class Commands : LightModule.Commands
	{
		protected Commands ( ) { }
		public const string setTarget = "SET_TARGET";
	}

	private readonly double[] _target = { 0, 0, 0 };
	public double[] Target => _target.ToArray( );

	public DirectionalLightModule ( ) : this( Guid.NewGuid( ), null ) { }

	public DirectionalLightModule ( Guid UUID, string? label = null ) : base( UUID, label )
	{
		SetOnCommand( Commands.setTarget, OnSetTarget );
	}

	private void OnSetTarget ( IPayload data )
	{
		if ( !data.HasProperty( "target" ) || data.IsNull( "target" ) )
			return;

		double[]? target = data.GetDoubleArray( "target" );
		if ( target != null )
			SetTarget( target );
	}

	public void SetTarget ( double[] target, bool sync = false )
	{
		for ( int i = 0; i < 3; i++ )
			_target[ i ] = i < target.Length ? target[ i ] : 0;

		OnChange( Commands.setTarget, new { target = Target } );

		if ( sync )
			Output( Commands.setTarget, new { target = Target } );
	}

	public override Dictionary<string, object?> GetState ( )
	{
		var state = base.GetState( );
		state[ "target" ] = Target;
		return state;
	}

	public override void SetState ( IPayload state )
	{
		base.SetState( state );
		if ( state.HasProperty( "target" ) && !state.IsNull( "target" ) )
			OnSetTarget( state );
	}
}
