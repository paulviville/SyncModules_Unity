#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Marks a ModuleCore subclass so ModuleTypes automatic discovery skips it.
/// </summary>
[AttributeUsage( AttributeTargets.Class, Inherited = false )]
public sealed class SkipModuleRegistrationAttribute : Attribute { }

/// <summary>
/// Base class of every synchronized module.
/// </summary>
public class ModuleCore
{
	public static string ModuleType => "ModuleCore";
	public virtual string Type => ModuleType;

	public class Commands
	{
		protected Commands ( ) { }
		public const string any      = "ANY";
		public const string setState = "SET_STATE";
		public const string setLabel = "SET_LABEL";
		public const string setLock  = "SET_LOCK";
	}

	private readonly struct ChangeSubscription
	{
		public Delegate Original { get; }
		public Action<object, string> Invoker { get; }

		public ChangeSubscription ( Delegate original, Action<object, string> invoker )
		{
			Original = original;
			Invoker  = invoker;
		}
	}

	private readonly Guid _UUID;
	private string _label;
	private bool _lock;

	protected Action<object>? _outputFn;
	private ModulesRegistry? _registry;

	private readonly Dictionary<string, List<Action<IPayload>>> _commandCallbacks = new ( );
	private readonly Dictionary<string, List<ChangeSubscription>> _changeCallbacks = new ( );

	public Guid UUID => _UUID;
	public string Label => _label;
	public bool Lock => _lock;
	public ModulesRegistry? Registry => _registry;

	public ModuleCore ( ) : this( Guid.NewGuid( ), null ) { }

	public ModuleCore ( Guid UUID, string? label = null )
	{
		_UUID  = UUID;
		_label = label ?? Type;

		SetOnCommand( Commands.setState, SetState );
		SetOnCommand( Commands.setLabel, data =>
		{
			if ( data.HasProperty( "label" ) && !data.IsNull( "label" ) )
				SetLabel( data.GetString( "label" )! );
		} );
		SetOnCommand( Commands.setLock, data =>
		{
			if ( data.HasProperty( "lock" ) && !data.IsNull( "lock" ) )
				SetLock( data.GetBool( "lock" ) );
		} );
	}

	public virtual void SetOutputFn ( Action<object>? outputFn )
	{
		_outputFn = outputFn;
	}

	public void SetRegistry ( ModulesRegistry? registry )
	{
		_registry = registry;
	}

	public void Input ( IPayload payload )
	{
		IPayload decoded = Decode( payload );
		string command = decoded.GetString( "command" )!;
		IPayload data = decoded.GetPayload( "data" );

		try
		{
			OnCommand( command, data );
		}
		catch ( Exception ex )
		{
			Console.Error.WriteLine( $"{Type} - {_UUID} - {command} failed: {ex}" );
		}
	}

	public void Output ( string command, object data )
	{
		object payload = Encode( command, data );
		_outputFn?.Invoke( payload );
	}

	public virtual IPayload Decode ( IPayload payload )
	{
		return payload;
	}

	public virtual object Encode ( string command, object data )
	{
		return new
		{
			moduleUUID = _UUID,
			timestamp  = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds( ),
			command,
			data
		};
	}

	public Action SetOnCommand ( string command, Action<IPayload> callback )
	{
		if ( !_commandCallbacks.TryGetValue( command, out var list ) )
		{
			list = new List<Action<IPayload>>( );
			_commandCallbacks[ command ] = list;
		}
		list.Add( callback );

		bool subscribed = true;
		return ( ) =>
		{
			if ( subscribed )
			{
				subscribed = false;
				RemoveOnCommand( command, callback );
			}
		};
	}

	public bool RemoveOnCommand ( string command, Action<IPayload> callback )
	{
		if ( !_commandCallbacks.TryGetValue( command, out var list ) )
			return false;

		int index = list.IndexOf( callback );
		if ( index < 0 )
			return false;

		list.RemoveAt( index );
		if ( list.Count == 0 )
			_commandCallbacks.Remove( command );

		return true;
	}

	protected void OnCommand ( string command, IPayload data )
	{
		if ( _commandCallbacks.TryGetValue( command, out var list ) )
		{
			foreach ( var callback in list.ToArray( ) )
			{
				callback( data );
			}
		}
		else
		{
			Console.Error.WriteLine( $"{Type} - {_UUID} - has no handler for {command}" );
		}
	}

	public Action SetOnChange ( string change, Action<object, string> callback )
	{
		return SubscribeChange( change, new ChangeSubscription( callback, callback ) );
	}

	public Action SetOnChange ( string change, Action<object> callback )
	{
		return SubscribeChange( change, new ChangeSubscription( callback, ( data, _ ) => callback( data ) ) );
	}

	public bool RemoveOnChange ( string change, Action<object, string> callback )
	{
		return UnsubscribeChange( change, callback );
	}

	public bool RemoveOnChange ( string change, Action<object> callback )
	{
		return UnsubscribeChange( change, callback );
	}

	protected void OnChange ( string change, object data )
	{
		if ( _changeCallbacks.TryGetValue( change, out var list ) )
		{
			foreach ( var sub in list.ToArray( ) )
			{
				sub.Invoker( data, change );
			}
		}

		if ( change != Commands.any && _changeCallbacks.TryGetValue( Commands.any, out var anyList ) )
		{
			foreach ( var sub in anyList.ToArray( ) )
			{
				sub.Invoker( data, change );
			}
		}
	}

	public void SetLabel ( string label, bool sync = false )
	{
		_label = label;

		OnChange( Commands.setLabel, new { label = Label } );

		if ( sync )
			Output( Commands.setLabel, new { label = Label } );
	}

	public virtual void SetLock ( bool @lock, bool sync = false )
	{
		_lock = @lock;

		OnChange( Commands.setLock, new { @lock = Lock } );

		if ( sync )
			Output( Commands.setLock, new { @lock = Lock } );
	}

	public virtual Dictionary<string, object?> GetState ( )
	{
		return new Dictionary<string, object?>
		{
			{ "label", _label },
			{ "lock", _lock }
		};
	}

	public virtual void SetState ( IPayload state )
	{
		if ( state.HasProperty( "label" ) && !state.IsNull( "label" ) )
			SetLabel( state.GetString( "label" )! );

		if ( state.HasProperty( "lock" ) && !state.IsNull( "lock" ) )
			SetLock( state.GetBool( "lock" ) );
	}

	public object OutputState ( )
	{
		return Encode( Commands.setState, GetState( ) );
	}

	public virtual void Delete ( bool sync = false )
	{
		_changeCallbacks.Clear( );
	}

	private Action SubscribeChange ( string change, ChangeSubscription subscription )
	{
		if ( !_changeCallbacks.TryGetValue( change, out var list ) )
		{
			list = new List<ChangeSubscription>( );
			_changeCallbacks[ change ] = list;
		}
		list.Add( subscription );

		bool subscribed = true;
		return ( ) =>
		{
			if ( subscribed )
			{
				subscribed = false;
				UnsubscribeChange( change, subscription.Original );
			}
		};
	}

	private bool UnsubscribeChange ( string change, Delegate callback )
	{
		if ( !_changeCallbacks.TryGetValue( change, out var list ) )
			return false;

		int index = list.FindIndex( s => s.Original.Equals( callback ) );
		if ( index < 0 )
			return false;

		list.RemoveAt( index );
		if ( list.Count == 0 )
			_changeCallbacks.Remove( change );

		return true;
	}
}
