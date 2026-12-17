#nullable enable
using System;

/// <summary>
/// Menu toggle ( checkbox, switch ).
/// Same as BooleanModule, typed so views and GUIs can tell it apart.
/// </summary>
public class ToggleModule : BooleanModule
{
	public new static string ModuleType => "ToggleModule";
	public override string Type => ModuleType;

	public ToggleModule ( ) : this( Guid.NewGuid( ), null ) { }

	public ToggleModule ( Guid UUID, string? label = null ) : base( UUID, label ) { }
}
