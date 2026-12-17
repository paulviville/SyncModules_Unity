#nullable enable
using System;

/// <summary>
/// Menu button.
/// Same as TriggerModule, typed so views and GUIs can tell it apart.
/// </summary>
public class ButtonModule : TriggerModule
{
	public new static string ModuleType => "ButtonModule";
	public override string Type => ModuleType;

	public ButtonModule ( ) : this( Guid.NewGuid( ), null ) { }

	public ButtonModule ( Guid UUID, string? label = null ) : base( UUID, label ) { }
}
