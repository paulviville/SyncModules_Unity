#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Basic shape with a color, placed in the scene graph.
/// </summary>
public class OPrimitiveModule : ObjectModule
{
	public new static string ModuleType => "OPrimitiveModule";
	public override string Type => ModuleType;

	public new class Commands : ObjectModule.Commands
	{
		protected Commands ( ) { }
		public const string setPrimitive = "SET_PRIMITIVE";
		public const string setColor     = "SET_COLOR";
	}

	public static class PrimitiveTypes
	{
		public const string Sphere   = "Sphere";
		public const string Cube     = "Cube";
		public const string Cone     = "Cone";
		public const string Cylinder = "Cylinder";
		public const string Capsule  = "Capsule";
		public const string Quad     = "Quad";

		public static readonly string[] All = { Sphere, Cube, Cone, Cylinder, Capsule, Quad };
	}

	private string _primitive = PrimitiveTypes.Sphere;
	private readonly double[] _color = { 1, 1, 1, 1 };

	public string Primitive => _primitive;
	public double[] Color => _color.ToArray( );

	public OPrimitiveModule ( ) : this( Guid.NewGuid( ), null ) { }

	public OPrimitiveModule ( Guid UUID, string? label = null ) : base( UUID, label )
	{
		SetOnCommand( Commands.setPrimitive, OnSetPrimitive );
		SetOnCommand( Commands.setColor, OnSetColor );
	}

	private void OnSetPrimitive ( IPayload data )
	{
		if ( data.HasProperty( "primitive" ) && !data.IsNull( "primitive" ) )
			SetPrimitive( data.GetString( "primitive" )! );
	}

	private void OnSetColor ( IPayload data )
	{
		if ( !data.HasProperty( "color" ) || data.IsNull( "color" ) )
			return;

		double[]? color = data.GetDoubleArray( "color" );
		if ( color != null )
			SetColor( color );
	}

	public void SetPrimitive ( string primitive, bool sync = false )
	{
		if ( !PrimitiveTypes.All.Contains( primitive ) )
		{
			Console.Error.WriteLine( $"OPrimitiveModule.SetPrimitive - unknown primitive {primitive}" );
			return;
		}

		_primitive = primitive;

		OnChange( Commands.setPrimitive, new { primitive = Primitive } );

		if ( sync )
			Output( Commands.setPrimitive, new { primitive = Primitive } );
	}

	public void SetColor ( double[] color, bool sync = false )
	{
		for ( int i = 0; i < 4; i++ )
			_color[ i ] = i < color.Length ? color[ i ] : 0;

		OnChange( Commands.setColor, new { color = Color } );

		if ( sync )
			Output( Commands.setColor, new { color = Color } );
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
			OnSetPrimitive( state );
		if ( state.HasProperty( "color" ) && !state.IsNull( "color" ) )
			OnSetColor( state );
	}
}
