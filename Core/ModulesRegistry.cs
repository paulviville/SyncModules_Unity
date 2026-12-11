#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Module holding every module of an instance, itself synchronized under a fixed UUID.
/// </summary>
[SkipModuleRegistration]
public class ModulesRegistry : ModuleCore
{
	public new static string ModuleType => "ModulesRegistry";
	public override string Type => ModuleType;

	public static readonly Guid RegistryUUID = Guid.Empty;

	public new class Commands : ModuleCore.Commands
	{
		protected Commands ( ) { }
		public const string addModule    = "ADD_MODULE";
		public const string removeModule = "REMOVE_MODULE";
	}

	private readonly Dictionary<Guid, ModuleCore> _modules = new ( );
	private Action<object>? _registryOutputFn;

	public IReadOnlyDictionary<Guid, ModuleCore> Modules => _modules;
	public Guid[] ModulesList => _modules.Keys.ToArray( );

	public ModulesRegistry ( Action<object>? outputFn = null ) : base( RegistryUUID )
	{
		_modules[ UUID ] = this;

		SetOutputFn( outputFn );

		SetOnCommand( Commands.addModule, OnAddModule );
		SetOnCommand( Commands.removeModule, OnRemoveModule );
	}

	public override void SetOutputFn ( Action<object>? outputFn )
	{
		base.SetOutputFn( outputFn );
		_registryOutputFn = outputFn;
	}

	private void OnAddModule ( IPayload data )
	{
		string type = data.GetString( "type" )!;
		Guid UUID = data.GetGuid( "UUID" );
		string? label = data.HasProperty( "label" ) && !data.IsNull( "label" )
			? data.GetString( "label" )
			: null;

		AddModule( type, UUID, false, label );
	}

	private void OnRemoveModule ( IPayload data )
	{
		Guid UUID = data.GetGuid( "UUID" );
		RemoveModule( UUID );
	}

	public ModuleCore? AddModule ( string type, Guid UUID, bool sync = false, string? label = null )
	{
		if ( _modules.TryGetValue( UUID, out var existing ) )
			return existing;

		var module = ModuleTypes.Create( type, UUID, label );
		if ( module == null )
		{
			Console.Error.WriteLine( $"ModulesRegistry.AddModule - unknown type {type}" );
			return null;
		}

		// Closure so a later SetOutputFn reaches existing modules
		module.SetOutputFn( payload => _registryOutputFn?.Invoke( payload ) );
		module.SetRegistry( this );

		_modules[ module.UUID ] = module;

		var moduleData = new Dictionary<string, object?>
		{
			{ "type", type },
			{ "UUID", module.UUID }
		};
		if ( label != null )
			moduleData[ "label" ] = label;

		if ( sync )
			Output( Commands.addModule, moduleData );

		OnChange( Commands.addModule, moduleData );

		return module;
	}

	public void RemoveModule ( Guid UUID, bool sync = false )
	{
		if ( !_modules.TryGetValue( UUID, out var module ) || module == this )
			return;

		OnChange( Commands.removeModule, new { UUID = module.UUID } );

		module.Delete( sync );
		_modules.Remove( UUID );

		if ( sync )
			Output( Commands.removeModule, new { UUID } );
	}

	public ModuleCore? GetModule ( Guid UUID )
	{
		_modules.TryGetValue( UUID, out var module );
		return module;
	}

	public override Dictionary<string, object?> GetState ( )
	{
		var modulesData = new List<object>( );
		foreach ( var kvp in _modules )
		{
			if ( kvp.Value == this )
				continue;

			modulesData.Add( new { UUID = kvp.Key, type = kvp.Value.Type } );
		}

		return new Dictionary<string, object?>
		{
			{ "modulesData", modulesData }
		};
	}

	public override void SetState ( IPayload state )
	{
		if ( !state.HasProperty( "modulesData" ) || state.IsNull( "modulesData" ) )
			return;

		foreach ( var entry in state.GetArray( "modulesData" ) )
		{
			if ( entry == null )
				continue;

			string? type = entry.GetString( "type" );
			if ( type != null )
				AddModule( type, entry.GetGuid( "UUID" ) );
		}
	}
}
