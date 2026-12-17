#nullable enable
using System;

/// <summary>
/// Menu text field.
/// Same as TextModule, typed so views and GUIs can tell it apart.
/// </summary>
public class TextInputModule : TextModule
{
	public new static string ModuleType => "TextInputModule";
	public override string Type => ModuleType;

	public TextInputModule ( ) : this( Guid.NewGuid( ), null ) { }

	public TextInputModule ( Guid UUID, string? label = null ) : base( UUID, label ) { }
}
