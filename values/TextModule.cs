#nullable enable
using System;
using System.Collections.Generic;

/// <summary>
/// Single string.
/// </summary>
public class TextModule : ModuleCore
{
	public new static string ModuleType => "TextModule";
	public override string Type => ModuleType;

	public new class Commands : ModuleCore.Commands
	{
		protected Commands ( ) { }
		public const string updateText = "UPDATE_TEXT";
	}

	private string _text = "";
	public string Text => _text;

	public TextModule ( ) : this( Guid.NewGuid( ), null ) { }

	public TextModule ( Guid UUID, string? label = null ) : base( UUID, label )
	{
		SetOnCommand( Commands.updateText, OnUpdateText );
	}

	private void OnUpdateText ( IPayload data )
	{
		if ( data.HasProperty( "text" ) && !data.IsNull( "text" ) )
			UpdateText( data.GetString( "text" )! );
	}

	public void UpdateText ( string text, bool sync = false )
	{
		_text = text;

		OnChange( Commands.updateText, new { text = Text } );

		if ( sync )
			Output( Commands.updateText, new { text = Text } );
	}

	public override Dictionary<string, object?> GetState ( )
	{
		var state = base.GetState( );
		state[ "text" ] = Text;
		return state;
	}

	public override void SetState ( IPayload state )
	{
		base.SetState( state );
		if ( state.HasProperty( "text" ) && !state.IsNull( "text" ) )
			UpdateText( state.GetString( "text" )! );
	}
}
