#nullable enable
using System;

/// <summary>
/// Control points of a Bezier patch, created as a flat 4x4 grid.
/// Legacy, kept for compatibility.
/// </summary>
public class BezierPatchModule : PointsModule
{
	public new static string ModuleType => "BezierPatchModule";
	public override string Type => ModuleType;

	public BezierPatchModule ( ) : this( Guid.NewGuid( ), null ) { }

	public BezierPatchModule ( Guid UUID, string? label = null ) : base( UUID, label )
	{
		AddPoints( new[]
		{
			new PointData(  0, new double[] { -1.5, -1.5, 0 } ),
			new PointData(  1, new double[] { -0.5, -1.5, 0 } ),
			new PointData(  2, new double[] {  0.5, -1.5, 0 } ),
			new PointData(  3, new double[] {  1.5, -1.5, 0 } ),

			new PointData(  4, new double[] { -1.5, -0.5, 0 } ),
			new PointData(  5, new double[] { -0.5, -0.5, 0 } ),
			new PointData(  6, new double[] {  0.5, -0.5, 0 } ),
			new PointData(  7, new double[] {  1.5, -0.5, 0 } ),

			new PointData(  8, new double[] { -1.5,  0.5, 0 } ),
			new PointData(  9, new double[] { -0.5,  0.5, 0 } ),
			new PointData( 10, new double[] {  0.5,  0.5, 0 } ),
			new PointData( 11, new double[] {  1.5,  0.5, 0 } ),

			new PointData( 12, new double[] { -1.5,  1.5, 0 } ),
			new PointData( 13, new double[] { -0.5,  1.5, 0 } ),
			new PointData( 14, new double[] {  0.5,  1.5, 0 } ),
			new PointData( 15, new double[] {  1.5,  1.5, 0 } ),
		} );
	}
}
