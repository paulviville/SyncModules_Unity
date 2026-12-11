#nullable enable
using System;

/// <summary>
/// 360 degree image (equirectangular), same data as ImageModule, its own type for views.
/// </summary>
public class Image360Module : ImageModule
{
	public new static string ModuleType => "Image360Module";
	public override string Type => ModuleType;

	public Image360Module ( ) : this( Guid.NewGuid( ), null ) { }

	public Image360Module ( Guid UUID, string? label = null ) : base( UUID, label ) { }
}
