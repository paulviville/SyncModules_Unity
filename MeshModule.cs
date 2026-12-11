#nullable enable
using System;
using System.Collections.Generic;

/// <summary>
/// Mesh data (WIP format) placed in the scene graph.
/// </summary>
public class MeshModule : ObjectModule
{
	public new static string ModuleType => "MeshModule";
	public override string Type => ModuleType;

	public new class Commands : ObjectModule.Commands
	{
		protected Commands ( ) { }
		public const string setData = "SET_DATA";
	}

	private object? _data;
	public object? Data => _data;

	public MeshModule ( ) : this( Guid.NewGuid( ), null ) { }

	public MeshModule ( Guid UUID, string? label = null ) : base( UUID, label )
	{
		SetOnCommand( Commands.setData, OnSetData );
	}

	private void OnSetData ( IPayload data )
	{
		if ( data.HasProperty( "data" ) )
			SetData( data.GetValue( "data" ) );
	}

	public void SetData ( object? data, bool sync = false )
	{
		_data = data;

		OnChange( Commands.setData, new { data = Data } );

		if ( sync )
			Output( Commands.setData, new { data = Data } );
	}

	/// <summary>Compatibility alias for SetData.</summary>
	public void UpdateFile ( object? data, bool sync = false ) => SetData( data, sync );

	public override Dictionary<string, object?> GetState ( )
	{
		var state = base.GetState( );
		if ( _data != null )
			state[ "data" ] = _data;
		return state;
	}

	public override void SetState ( IPayload state )
	{
		base.SetState( state );
		if ( state.HasProperty( "data" ) && !state.IsNull( "data" ) )
			SetData( state.GetValue( "data" ) );
	}
}
