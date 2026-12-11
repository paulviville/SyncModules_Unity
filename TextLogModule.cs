#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

public class TextLogEntry
{
	public string UUID { get; }
	public string text { get; }
	public string id   { get; }

	public TextLogEntry ( string UUID, string text, string id )
	{
		this.UUID = UUID;
		this.text = text;
		this.id   = id;
	}
}

/// <summary>
/// Ordered list of text entries (chat, log).
/// </summary>
public class TextLogModule : ModuleCore
{
	public new static string ModuleType => "TextLogModule";
	public override string Type => ModuleType;

	public new class Commands : ModuleCore.Commands
	{
		protected Commands ( ) { }
		public const string addText    = "ADD_TEXT";
		public const string removeText = "REMOVE_TEXT";
		public const string updateText = "UPDATE_TEXT";
		public const string clear      = "CLEAR";
	}

	private readonly string _id = Guid.NewGuid( ).ToString( );
	private readonly Dictionary<string, TextLogEntry> _textLogs = new ( );
	private readonly List<string> _textList = new ( );

	public TextLogEntry[] TextLogs => _textList.Select( u => GetTextLog( u )! ).ToArray( );

	public TextLogModule ( ) : this( Guid.NewGuid( ), null ) { }

	public TextLogModule ( Guid UUID, string? label = null ) : base( UUID, label )
	{
		SetOnCommand( Commands.addText, OnAddText );
		SetOnCommand( Commands.removeText, OnRemoveText );
		SetOnCommand( Commands.updateText, OnUpdateText );
		SetOnCommand( Commands.clear, _ => Clear( ) );
	}

	public TextLogEntry? GetTextLog ( string textUUID )
	{
		if ( !_textLogs.TryGetValue( textUUID, out var entry ) )
			return null;

		return new TextLogEntry( entry.UUID, entry.text, entry.id );
	}

	private static TextLogEntry? ParseEntry ( IPayload payload )
	{
		if ( !payload.HasProperty( "UUID" ) || payload.IsNull( "UUID" ) )
			return null;

		string uuid = payload.GetString( "UUID" )!;
		string text = payload.HasProperty( "text" ) && !payload.IsNull( "text" )
			? payload.GetString( "text" )!
			: "";
		string id = payload.HasProperty( "id" ) && !payload.IsNull( "id" )
			? payload.GetString( "id" )!
			: "";

		return new TextLogEntry( uuid, text, id );
	}

	private void OnAddText ( IPayload data )
	{
		if ( !data.HasProperty( "textLog" ) || data.IsNull( "textLog" ) )
			return;

		var entry = ParseEntry( data.GetPayload( "textLog" ) );
		if ( entry != null )
			AddTextEntry( entry, false );
	}

	private void OnRemoveText ( IPayload data )
	{
		if ( !data.HasProperty( "textLog" ) || data.IsNull( "textLog" ) )
			return;

		var logPayload = data.GetPayload( "textLog" );
		if ( logPayload.HasProperty( "UUID" ) && !logPayload.IsNull( "UUID" ) )
			RemoveText( logPayload.GetString( "UUID" )! );
	}

	private void OnUpdateText ( IPayload data )
	{
		if ( !data.HasProperty( "textLog" ) || data.IsNull( "textLog" ) )
			return;

		var logPayload = data.GetPayload( "textLog" );
		if ( logPayload.HasProperty( "UUID" ) && !logPayload.IsNull( "UUID" ) &&
		     logPayload.HasProperty( "text" ) && !logPayload.IsNull( "text" ) )
		{
			UpdateText( logPayload.GetString( "UUID" )!, logPayload.GetString( "text" )! );
		}
	}

	public void AddText ( string text, bool sync = false )
	{
		var entry = new TextLogEntry( Guid.NewGuid( ).ToString( ), text, _id );
		AddTextEntry( entry, sync );
	}

	private void AddTextEntry ( TextLogEntry textLog, bool sync = false )
	{
		if ( !_textLogs.ContainsKey( textLog.UUID ) )
			_textList.Add( textLog.UUID );

		_textLogs[ textLog.UUID ] = new TextLogEntry( textLog.UUID, textLog.text, textLog.id );

		var copy = GetTextLog( textLog.UUID )!;
		OnChange( Commands.addText, new { textLog = copy } );

		if ( sync )
			Output( Commands.addText, new { textLog = copy } );
	}

	public void RemoveText ( TextLogEntry textLog, bool sync = false )
	{
		RemoveText( textLog.UUID, sync );
	}

	public void RemoveText ( string UUID, bool sync = false )
	{
		if ( !_textLogs.ContainsKey( UUID ) )
			return;

		_textList.RemoveAll( logUUID => logUUID == UUID );
		_textLogs.Remove( UUID );

		OnChange( Commands.removeText, new { textLog = new { UUID } } );

		if ( sync )
			Output( Commands.removeText, new { textLog = new { UUID } } );
	}

	public void UpdateText ( TextLogEntry textLog, bool sync = false )
	{
		UpdateText( textLog.UUID, textLog.text, sync );
	}

	public void UpdateText ( string UUID, string text, bool sync = false )
	{
		if ( !_textLogs.TryGetValue( UUID, out var previous ) )
			return;

		_textLogs[ UUID ] = new TextLogEntry( previous.UUID, text, previous.id );

		var copy = GetTextLog( UUID )!;
		OnChange( Commands.updateText, new { textLog = copy } );

		if ( sync )
			Output( Commands.updateText, new { textLog = copy } );
	}

	public void Clear ( bool sync = false )
	{
		_textLogs.Clear( );
		_textList.Clear( );

		OnChange( Commands.clear, new { } );

		if ( sync )
			Output( Commands.clear, new { } );
	}

	public override Dictionary<string, object?> GetState ( )
	{
		var state = base.GetState( );
		state[ "textLogs" ] = TextLogs;
		return state;
	}

	public override void SetState ( IPayload state )
	{
		base.SetState( state );

		if ( state.HasProperty( "textLogs" ) && !state.IsNull( "textLogs" ) )
		{
			Clear( );
			foreach ( var item in state.GetArray( "textLogs" ) )
			{
				if ( item == null )
					continue;

				var entry = ParseEntry( item );
				if ( entry != null )
					AddTextEntry( entry, false );
			}
		}
	}
}
