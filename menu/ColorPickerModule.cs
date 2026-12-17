#nullable enable
using System;

/// <summary>
/// Menu color picker.
/// Same as ColorModule, typed so views and GUIs can tell it apart.
/// </summary>
public class ColorPickerModule : ColorModule
{
	public new static string ModuleType => "ColorPickerModule";
	public override string Type => ModuleType;

	public ColorPickerModule ( ) : this( Guid.NewGuid( ), null ) { }

	public ColorPickerModule ( Guid UUID, string? label = null ) : base( UUID, label ) { }
}
