#nullable enable
using System;

/// <summary>
/// Uniform light, the transform is unused.
/// </summary>
public class AmbientLightModule : LightModule
{
	public new static string ModuleType => "AmbientLightModule";
	public override string Type => ModuleType;

	public AmbientLightModule ( ) : this( Guid.NewGuid( ), null ) { }

	public AmbientLightModule ( Guid UUID, string? label = null ) : base( UUID, label ) { }
}
