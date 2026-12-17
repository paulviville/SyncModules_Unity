#nullable enable
using System;
using System.Collections.Generic;

/// <summary>
/// Boolean value.
/// Deprecated: use BooleanModule ( or ToggleModule in menus ). Kept for deployed clients.
/// </summary>
public class SwitchModule : ModuleCore
{
	public new static string ModuleType => "SwitchModule";
	public override string Type => ModuleType;

	public new class Commands : ModuleCore.Commands
	{
		protected Commands ( ) { }
		public const string toggle = "TOGGLE";
	}

	private bool _value = false;
	public bool Value => _value;

	public SwitchModule ( ) : this( Guid.NewGuid( ), null ) { }

	public SwitchModule ( Guid UUID, string? label = null ) : base( UUID, label )
	{
		SetOnCommand( Commands.toggle, OnToggle );
	}

	private void OnToggle ( IPayload data )
	{
		if ( data.HasProperty( "value" ) && !data.IsNull( "value" ) )
			Toggle( data.GetBool( "value" ) );
	}

	public void Toggle ( bool value, bool sync = false )
	{
		_value = value;

		OnChange( Commands.toggle, new { value = Value } );

		if ( sync )
			Output( Commands.toggle, new { value = Value } );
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
			Toggle( state.GetBool( "value" ) );
	}
}
