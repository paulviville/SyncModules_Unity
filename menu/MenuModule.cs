#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Ordered list of attached module UUIDs ( menu items: primitives from menu/ or other MenuModules as submenus ).
/// The module does not check the attached types: views skip types they do not support.
/// Dangling UUIDs are not handled ( see the JS TODO ): views must skip unknown UUIDs.
/// </summary>
public class MenuModule : ModuleCore
{
	public new static string ModuleType => "MenuModule";
	public override string Type => ModuleType;

	public new class Commands : ModuleCore.Commands
	{
		protected Commands ( ) { }
		public const string attachModules = "ATTACH_MODULES";
		public const string detachModules = "DETACH_MODULES";
	}

	private readonly List<Guid> _modules = new ( ); /// ordered attached UUIDs

	/// <summary>attached UUIDs copy, in order</summary>
	public Guid[] Modules => _modules.ToArray( );

	public MenuModule ( ) : this( Guid.NewGuid( ), null ) { }

	public MenuModule ( Guid UUID, string? label = null ) : base( UUID, label )
	{
		SetOnCommand( Commands.attachModules, data => AttachModules( ParseUUIDs( data, "UUIDs" ) ) );
		SetOnCommand( Commands.detachModules, data => DetachModules( ParseUUIDs( data, "UUIDs" ) ) );
	}

	/// <summary>Unparsable UUIDs are skipped.</summary>
	private static Guid[] ParseUUIDs ( IPayload data, string property )
	{
		if ( !data.HasProperty( property ) || data.IsNull( property ) )
			return Array.Empty<Guid>( );

		var parsed = new List<Guid>( );
		foreach ( var s in data.GetStringArray( property ) ?? Array.Empty<string>( ) )
		{
			if ( Guid.TryParse( s, out var guid ) )
				parsed.Add( guid );
		}
		return parsed.ToArray( );
	}

	/// <summary>Appends UUIDs; already attached UUIDs and this menu's own UUID are ignored ( not moved ).</summary>
	public void AttachModules ( IEnumerable<Guid> UUIDs, bool sync = false )
	{
		var added = new List<Guid>( );
		foreach ( var UUID in UUIDs )
		{
			if ( UUID != this.UUID && !_modules.Contains( UUID ) && !added.Contains( UUID ) )
				added.Add( UUID );
		}
		if ( added.Count == 0 )
			return;

		_modules.AddRange( added );
		OnChange( Commands.attachModules, new { UUIDs = added.ToArray( ) } );

		if ( sync )
			Output( Commands.attachModules, new { UUIDs = added.ToArray( ) } );
	}

	public void DetachModules ( IEnumerable<Guid> UUIDs, bool sync = false )
	{
		var removed = UUIDs.Where( _modules.Contains ).Distinct( ).ToArray( );
		if ( removed.Length == 0 )
			return;

		_modules.RemoveAll( removed.Contains );
		OnChange( Commands.detachModules, new { UUIDs = removed } );

		if ( sync )
			Output( Commands.detachModules, new { UUIDs = removed } );
	}

	public override Dictionary<string, object?> GetState ( )
	{
		var state = base.GetState( );
		state[ "modules" ] = Modules;
		return state;
	}

	/// <summary>Replaces the attached list.</summary>
	public override void SetState ( IPayload state )
	{
		base.SetState( state );
		if ( state.HasProperty( "modules" ) )
		{
			DetachModules( Modules );
			AttachModules( ParseUUIDs( state, "modules" ) );
		}
	}
}
