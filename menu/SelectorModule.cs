#nullable enable
using System;
using System.Collections.Generic;

/// <summary>
/// Menu selector: the TextLog entries are the options, plus the selected option.
/// </summary>
public class SelectorModule : TextLogModule
{
	public new static string ModuleType => "SelectorModule";
	public override string Type => ModuleType;

	public new class Commands : TextLogModule.Commands
	{
		protected Commands ( ) { }
		public const string select = "SELECT";
	}

	private string? _selected = null; /// selected option UUID, or null

	/// <summary>selected option UUID</summary>
	public string? Selected => _selected;

	public SelectorModule ( ) : this( Guid.NewGuid( ), null ) { }

	public SelectorModule ( Guid UUID, string? label = null ) : base( UUID, label )
	{
		SetOnCommand( Commands.select, data => Select( data.HasProperty( "UUID" ) && !data.IsNull( "UUID" ) ? data.GetString( "UUID" ) : null ) );
	}

	/// <summary>The UUID is not checked against the options ( options may arrive later ).</summary>
	/// <param name="UUID">option UUID, null for no selection</param>
	public void Select ( string? UUID, bool sync = false )
	{
		_selected = UUID;

		OnChange( Commands.select, new { UUID = _selected } );

		if ( sync )
			Output( Commands.select, new { UUID = _selected } );
	}

	public override Dictionary<string, object?> GetState ( )
	{
		var state = base.GetState( );
		state[ "selected" ] = _selected;
		return state;
	}

	public override void SetState ( IPayload state )
	{
		base.SetState( state );
		if ( state.HasProperty( "selected" ) )
			Select( state.IsNull( "selected" ) ? null : state.GetString( "selected" ) );
	}
}
