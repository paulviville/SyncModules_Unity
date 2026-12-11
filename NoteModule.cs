#nullable enable
using System;
using System.Collections.Generic;

/// <summary>
/// Text placed in the scene graph (same text property and command as TextModule).
/// </summary>
public class NoteModule : ObjectModule
{
	public new static string ModuleType => "NoteModule";
	public override string Type => ModuleType;

	public new class Commands : ObjectModule.Commands
	{
		protected Commands ( ) { }
		public const string updateText = "UPDATE_TEXT";
	}

	private string _text = "";
	public string Text => _text;

	public NoteModule ( ) : this( Guid.NewGuid( ), null ) { }

	public NoteModule ( Guid UUID, string? label = null ) : base( UUID, label )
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
