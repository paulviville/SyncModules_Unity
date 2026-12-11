#nullable enable
using System;

/// <summary>
/// Stateless event: every peer is notified when it is triggered.
/// </summary>
public class TriggerModule : ModuleCore
{
	public new static string ModuleType => "TriggerModule";
	public override string Type => ModuleType;

	public new class Commands : ModuleCore.Commands
	{
		protected Commands ( ) { }
		public const string trigger = "TRIGGER";
	}

	public TriggerModule ( ) : this( Guid.NewGuid( ), null ) { }

	public TriggerModule ( Guid UUID, string? label = null ) : base( UUID, label )
	{
		SetOnCommand( Commands.trigger, _ => Trigger( ) );
	}

	public void Trigger ( bool sync = false )
	{
		OnChange( Commands.trigger, new { } );

		if ( sync )
			Output( Commands.trigger, new { } );
	}
}
