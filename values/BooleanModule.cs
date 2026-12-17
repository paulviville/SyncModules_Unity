#nullable enable
using System;
using System.Collections.Generic;

/// <summary>
/// Boolean value, replaces SwitchModule.
/// </summary>
public class BooleanModule : ModuleCore
{
	public new static string ModuleType => "BooleanModule";
	public override string Type => ModuleType;

	public new class Commands : ModuleCore.Commands
	{
		protected Commands ( ) { }
		public const string setValue = "SET_VALUE";
	}

	private bool _value = false;
	public bool Value => _value;

	public BooleanModule ( ) : this( Guid.NewGuid( ), null ) { }

	public BooleanModule ( Guid UUID, string? label = null ) : base( UUID, label )
	{
		SetOnCommand( Commands.setValue, data => SetValue( Truthy( data, "value" ) ) );
	}

	/// <summary>JS truthiness of a payload property ( missing and null are false ).</summary>
	private static bool Truthy ( IPayload data, string property )
	{
		if ( !data.HasProperty( property ) || data.IsNull( property ) )
			return false;
		return data.GetValue( property ) switch
		{
			bool b   => b,
			double d => d != 0 && !double.IsNaN( d ),
			string s => s.Length > 0,
			_        => true,
		};
	}

	public void SetValue ( bool value, bool sync = false )
	{
		_value = value;

		OnChange( Commands.setValue, new { value = Value } );

		if ( sync )
			Output( Commands.setValue, new { value = Value } );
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
		if ( state.HasProperty( "value" ) )
			SetValue( Truthy( state, "value" ) );
	}
}
