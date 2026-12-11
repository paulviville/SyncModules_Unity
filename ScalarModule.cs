#nullable enable
using System;
using System.Collections.Generic;

/// <summary>
/// Single number value.
/// </summary>
public class ScalarModule : ModuleCore
{
	public new static string ModuleType => "ScalarModule";
	public override string Type => ModuleType;

	public new class Commands : ModuleCore.Commands
	{
		protected Commands ( ) { }
		public const string updateValue = "UPDATE_VALUE";
	}

	private double _value = 0;
	public double Value => _value;

	public ScalarModule ( ) : this( Guid.NewGuid( ), null ) { }

	public ScalarModule ( Guid UUID, string? label = null ) : base( UUID, label )
	{
		SetOnCommand( Commands.updateValue, OnUpdateValue );
	}

	private void OnUpdateValue ( IPayload data )
	{
		if ( data.HasProperty( "value" ) && !data.IsNull( "value" ) )
			UpdateValue( data.GetDouble( "value" ) );
	}

	public void UpdateValue ( double value, bool sync = false )
	{
		_value = value;

		OnChange( Commands.updateValue, new { value = Value } );

		if ( sync )
			Output( Commands.updateValue, new { value = Value } );
	}

	public override Dictionary<string, object?> GetState ( )
	{
		var state = base.GetState( );
		state[ "value" ] = _value;
		return state;
	}

	public override void SetState ( IPayload state )
	{
		base.SetState( state );
		if ( state.HasProperty( "value" ) && !state.IsNull( "value" ) )
			UpdateValue( state.GetDouble( "value" ) );
	}
}
