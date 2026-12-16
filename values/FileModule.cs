#nullable enable
using System;
using System.Collections.Generic;

public class FileData
{
	public string? name { get; }
	public string? type { get; }
	public object? data { get; }

	public FileData ( string? name = null, string? type = null, object? data = null )
	{
		this.name = name;
		this.type = type;
		this.data = data;
	}
}

/// <summary>
/// File { name, type, data }, sent as a whole.
/// Legacy, kept for compatibility.
/// </summary>
public class FileModule : ModuleCore
{
	public new static string ModuleType => "FileModule";
	public override string Type => ModuleType;

	public new class Commands : ModuleCore.Commands
	{
		protected Commands ( ) { }
		public const string updateFile = "UPDATE_FILE";
	}

	private FileData? _file;

	public FileData? File => _file == null ? null : new FileData( _file.name, _file.type, _file.data );

	public FileModule ( ) : this( Guid.NewGuid( ), null ) { }

	public FileModule ( Guid UUID, string? label = null ) : base( UUID, label )
	{
		SetOnCommand( Commands.updateFile, OnUpdateFile );
	}

	private static FileData ParseFile ( IPayload payload )
	{
		string? name = payload.HasProperty( "name" ) && !payload.IsNull( "name" ) ? payload.GetString( "name" ) : null;
		string? type = payload.HasProperty( "type" ) && !payload.IsNull( "type" ) ? payload.GetString( "type" ) : null;
		object? data = payload.HasProperty( "data" ) && !payload.IsNull( "data" ) ? payload.GetValue( "data" ) : null;
		return new FileData( name, type, data );
	}

	/// <returns>the set fields, <c>{}</c> when no file is set ( as JS )</returns>
	private static Dictionary<string, object?> SerializeFile ( FileData? file )
	{
		var dict = new Dictionary<string, object?>( );
		if ( file == null )
			return dict;
		if ( file.name != null ) dict[ "name" ] = file.name;
		if ( file.type != null ) dict[ "type" ] = file.type;
		if ( file.data != null ) dict[ "data" ] = file.data;
		return dict;
	}

	private void OnUpdateFile ( IPayload data )
	{
		if ( !data.HasProperty( "file" ) || data.IsNull( "file" ) )
			return;

		UpdateFile( ParseFile( data.GetPayload( "file" ) ) );
	}

	public void UpdateFile ( FileData? file, bool sync = false )
	{
		_file = file;

		var serialized = SerializeFile( _file );
		OnChange( Commands.updateFile, new { file = serialized } );

		if ( sync )
			Output( Commands.updateFile, new { file = serialized } );
	}

	public override Dictionary<string, object?> GetState ( )
	{
		var state = base.GetState( );
		/// always present: {} until a file is set
		state[ "file" ] = SerializeFile( _file );
		return state;
	}

	public override void SetState ( IPayload state )
	{
		base.SetState( state );
		if ( state.HasProperty( "file" ) && !state.IsNull( "file" ) )
		{
			var filePayload = state.GetPayload( "file" );
			if ( filePayload.GetKeys( ).Length > 0 )
				UpdateFile( ParseFile( filePayload ) );
		}
	}
}
