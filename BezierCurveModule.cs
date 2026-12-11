#nullable enable
using System;

/// <summary>
/// Control points of a Bezier curve, see PointsModule.
/// Legacy, kept for compatibility.
/// </summary>
public class BezierCurveModule : PointsModule
{
	public new static string ModuleType => "BezierCurveModule";
	public override string Type => ModuleType;

	public BezierCurveModule ( ) : this( Guid.NewGuid( ), null ) { }

	public BezierCurveModule ( Guid UUID, string? label = null ) : base( UUID, label ) { }
}
