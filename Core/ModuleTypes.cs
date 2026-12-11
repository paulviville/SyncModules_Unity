#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

/// <summary>
/// Registry of module classes by type name, used by ModulesRegistry to create modules.
/// Automatically discovers and hotloads ModuleCore subclasses across all loaded assemblies
/// (including assemblies loaded dynamically at runtime), and supports explicit registration.
/// </summary>
public static class ModuleTypes
{
	private sealed class Entry
	{
		public Type? ModuleClass { get; }
		public Func<Guid, string?, ModuleCore> Factory { get; }

		public Entry ( Type? moduleClass, Func<Guid, string?, ModuleCore> factory )
		{
			ModuleClass = moduleClass;
			Factory     = factory;
		}
	}

	private static readonly object _syncRoot = new ( );
	private static readonly Dictionary<string, Entry> _types = new ( );
	private static readonly HashSet<Assembly> _scannedAssemblies = new ( );

	static ModuleTypes ( )
	{
		AppDomain.CurrentDomain.AssemblyLoad += OnAssemblyLoad;
		ScanLoadedAssemblies( );
	}

	private static void OnAssemblyLoad ( object? sender, AssemblyLoadEventArgs args )
	{
		if ( args.LoadedAssembly != null )
			RegisterAssembly( args.LoadedAssembly );
	}

	/// <summary>
	/// Scans all currently loaded assemblies for concrete ModuleCore subclasses and registers them.
	/// </summary>
	public static void ScanLoadedAssemblies ( )
	{
		foreach ( var assembly in AppDomain.CurrentDomain.GetAssemblies( ) )
		{
			RegisterAssembly( assembly );
		}
	}

	/// <summary>
	/// Scans a specific assembly and registers all concrete ModuleCore subclasses found in it.
	/// </summary>
	public static void RegisterAssembly ( Assembly assembly )
	{
		if ( assembly == null )
			return;

		lock ( _syncRoot )
		{
			if ( !_scannedAssemblies.Add( assembly ) )
				return;
		}

		Type?[] types;
		try
		{
			types = assembly.GetTypes( );
		}
		catch ( ReflectionTypeLoadException ex )
		{
			types = ex.Types;
		}
		catch
		{
			return;
		}

		foreach ( var type in types )
		{
			if ( type == null || !IsDiscoverableModule( type ) )
				continue;

			TryRegisterDiscoveredType( type );
		}
	}

	private static bool IsDiscoverableModule ( Type type )
	{
		if ( !type.IsClass || type.IsAbstract || type.IsGenericTypeDefinition )
			return false;

		if ( type != typeof( ModuleCore ) && !typeof( ModuleCore ).IsAssignableFrom( type ) )
			return false;

		if ( type.GetCustomAttribute<SkipModuleRegistrationAttribute>( inherit: false ) != null )
			return false;

		return true;
	}

	private static void TryRegisterDiscoveredType ( Type moduleClass )
	{
		var factory = CreateFactory( moduleClass );
		if ( factory == null )
			return;

		string typeName = ResolveModuleTypeName( moduleClass );

		lock ( _syncRoot )
		{
			if ( _types.TryGetValue( typeName, out var existing ) )
			{
				if ( existing.ModuleClass == moduleClass )
					return;
				return;
			}

			_types[ typeName ] = new Entry( moduleClass, factory );
		}
	}

	/// <summary>
	/// Registers a module class under its static ModuleType property (or class name).
	/// Registering the same class again is a no-op.
	/// Throws if another class is already registered under the same type name.
	/// </summary>
	public static Type Register<T> ( ) where T : ModuleCore
	{
		return Register( typeof( T ) );
	}

	/// <summary>
	/// Registers a module class under its static ModuleType property (or class name).
	/// Registering the same class again is a no-op.
	/// Throws if another class is already registered under the same type name.
	/// </summary>
	public static Type Register ( Type moduleClass )
	{
		if ( moduleClass == null )
			throw new ArgumentNullException( nameof( moduleClass ) );

		if ( !typeof( ModuleCore ).IsAssignableFrom( moduleClass ) )
			throw new ArgumentException( $"ModuleTypes.Register: {moduleClass.FullName} does not inherit from ModuleCore" );

		if ( moduleClass.IsAbstract )
			throw new ArgumentException( $"ModuleTypes.Register: {moduleClass.FullName} is abstract" );

		var factory = CreateFactory( moduleClass )
			?? throw new InvalidOperationException(
				$"ModuleTypes.Register: {moduleClass.FullName} must declare a public constructor (Guid, string?) or (Guid)" );

		string typeName = ResolveModuleTypeName( moduleClass );

		lock ( _syncRoot )
		{
			if ( _types.TryGetValue( typeName, out var existing ) )
			{
				if ( existing.ModuleClass == moduleClass )
					return moduleClass;

				throw new InvalidOperationException(
					$"ModuleTypes.Register: {typeName} is already registered by another class" );
			}

			_types[ typeName ] = new Entry( moduleClass, factory );
		}

		return moduleClass;
	}

	/// <summary>
	/// Registers a custom factory delegate under a type name.
	/// </summary>
	public static void Register ( string type, Func<Guid, string?, ModuleCore> factory )
	{
		if ( string.IsNullOrEmpty( type ) )
			throw new ArgumentException( "ModuleTypes.Register: type name cannot be null or empty", nameof( type ) );
		if ( factory == null )
			throw new ArgumentNullException( nameof( factory ) );

		lock ( _syncRoot )
		{
			if ( _types.TryGetValue( type, out var existing ) )
			{
				if ( existing.Factory == factory )
					return;

				throw new InvalidOperationException(
					$"ModuleTypes.Register: {type} is already registered" );
			}

			_types[ type ] = new Entry( null, factory );
		}
	}

	/// <summary>
	/// Registers a custom factory delegate (UUID only) under a type name.
	/// </summary>
	public static void Register ( string type, Func<Guid, ModuleCore> factory )
	{
		if ( factory == null )
			throw new ArgumentNullException( nameof( factory ) );

		Register( type, ( UUID, label ) =>
		{
			var module = factory( UUID );
			if ( label != null )
				module.SetLabel( label );
			return module;
		} );
	}

	/// <summary>
	/// Removes a type registration. Useful for hot-reloading or tests.
	/// </summary>
	public static bool Unregister ( string type )
	{
		lock ( _syncRoot )
		{
			return _types.Remove( type );
		}
	}

	/// <summary>
	/// Returns the registered module Type, or null if not registered (or registered via factory only).
	/// </summary>
	public static Type? Get ( string type )
	{
		lock ( _syncRoot )
		{
			return _types.TryGetValue( type, out var entry ) ? entry.ModuleClass : null;
		}
	}

	/// <summary>
	/// Returns true if a module type is registered.
	/// </summary>
	public static bool Has ( string type )
	{
		lock ( _syncRoot )
		{
			return _types.ContainsKey( type );
		}
	}

	/// <summary>
	/// Registered type names.
	/// </summary>
	public static string[] List
	{
		get
		{
			lock ( _syncRoot )
			{
				return _types.Keys.ToArray( );
			}
		}
	}

	/// <summary>
	/// Creates an instance of a registered module type, or returns null if unknown.
	/// </summary>
	public static ModuleCore? Create ( string type, Guid UUID, string? label = null )
	{
		Entry? entry;
		lock ( _syncRoot )
		{
			_types.TryGetValue( type, out entry );
		}

		return entry?.Factory( UUID, label );
	}

	private static string ResolveModuleTypeName ( Type moduleClass )
	{
		var prop = moduleClass.GetProperty(
			"ModuleType",
			BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly );

		if ( prop != null && prop.PropertyType == typeof( string ) )
		{
			if ( prop.GetValue( null ) is string propValue && !string.IsNullOrEmpty( propValue ) )
				return propValue;
		}

		var field = moduleClass.GetField(
			"ModuleType",
			BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly );

		if ( field != null && field.FieldType == typeof( string ) )
		{
			if ( field.GetValue( null ) is string fieldValue && !string.IsNullOrEmpty( fieldValue ) )
				return fieldValue;
		}

		return moduleClass.Name;
	}

	private static Func<Guid, string?, ModuleCore>? CreateFactory ( Type moduleClass )
	{
		var ctorWithLabel = moduleClass.GetConstructor( new[] { typeof( Guid ), typeof( string ) } );
		if ( ctorWithLabel != null )
		{
			return ( UUID, label ) => (ModuleCore)ctorWithLabel.Invoke( new object?[] { UUID, label } );
		}

		var ctorUuidOnly = moduleClass.GetConstructor( new[] { typeof( Guid ) } );
		if ( ctorUuidOnly != null )
		{
			return ( UUID, label ) =>
			{
				var module = (ModuleCore)ctorUuidOnly.Invoke( new object[] { UUID } );
				if ( label != null )
					module.SetLabel( label );
				return module;
			};
		}

		return null;
	}
}
