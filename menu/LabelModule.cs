#nullable enable
using System;

/// <summary>
/// Menu read-only text.
/// Same as TextModule, typed so views and GUIs can tell it apart.
/// </summary>
public class LabelModule : TextModule
{
	public new static string ModuleType => "LabelModule";
	public override string Type => ModuleType;

	public LabelModule ( ) : this( Guid.NewGuid( ), null ) { }

	public LabelModule ( Guid UUID, string? label = null ) : base( UUID, label ) { }
}
