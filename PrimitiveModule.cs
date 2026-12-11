#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Basic shape with a color and a transform. OPrimitiveModule is the scene graph version.
/// Legacy, kept for compatibility.
/// </summary>
public class PrimitiveModule : TransformModule
{
	public new static string ModuleType => "PrimitiveModule";
	public override string Type => ModuleType;

	public new class Commands : TransformModule.Commands
	{
		protected Commands ( ) { }
		public const string updatePrimitive = "UPDATE_PRIMITIVE";
		public const string updateColor     = "UPDATE_COLOR";
	}

	public static class PrimitiveTypes
	{
		public const string Sphere   = "Sphere";
		public const string Cube     = "Cube";
		public const string Cone     = "Cone";
		public const string Cylinder = "Cylinder";
		public const string Capsule  = "Capsule";
		public const string Quad     = "Quad";
	}

	private string _primitive = PrimitiveTypes.Sphere;
	private readonly double[] _color = { 1, 1, 1, 1 };

	public string Primitive => _primitive;
	public double[] Color => _color.ToArray( );

	public PrimitiveModule ( ) : this( Guid.NewGuid( ), null ) { }

	public PrimitiveModule ( Guid UUID, string? label = null ) : base( UUID, label )
	{
		SetOnCommand( Commands.updatePrimitive, OnUpdatePrimitive );
		SetOnCommand( Commands.updateColor, OnUpdateColor );
	}

	private void OnUpdatePrimitive ( IPayload data )
	{
		if ( data.HasProperty( "primitive" ) && !data.IsNull( "primitive" ) )
			UpdatePrimitive( data.GetString( "primitive" )! );
	}

	private void OnUpdateColor ( IPayload data )
	{
		if ( !data.HasProperty( "color" ) || data.IsNull( "color" ) )
			return;

		double[]? color = data.GetDoubleArray( "color" );
		if ( color != null )
			UpdateColor( color );
	}

	public void UpdatePrimitive ( string primitive, bool sync = false )
	{
		_primitive = primitive;

		OnChange( Commands.updatePrimitive, new { primitive = Primitive } );

		if ( sync )
			Output( Commands.updatePrimitive, new { primitive = Primitive } );
	}

	public void UpdateColor ( double[] color, bool sync = false )
	{
		for ( int i = 0; i < 4; i++ )
			_color[ i ] = i < color.Length ? color[ i ] : 0;

		OnChange( Commands.updateColor, new { color = Color } );

		if ( sync )
			Output( Commands.updateColor, new { color = Color } );
	}

	public override Dictionary<string, object?> GetState ( )
	{
		var state = base.GetState( );
		state[ "primitive" ] = Primitive;
		state[ "color" ]     = Color;
		return state;
	}

	public override void SetState ( IPayload state )
	{
		base.SetState( state );
		if ( state.HasProperty( "primitive" ) && !state.IsNull( "primitive" ) )
			OnUpdatePrimitive( state );
		if ( state.HasProperty( "color" ) && !state.IsNull( "color" ) )
			OnUpdateColor( state );
	}
}
