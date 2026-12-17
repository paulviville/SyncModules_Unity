#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Color value, rgba from 0 to 1 ( same format and command as OPrimitiveModule ).
/// </summary>
public class ColorModule : ModuleCore
{
	public new static string ModuleType => "ColorModule";
	public override string Type => ModuleType;

	public new class Commands : ModuleCore.Commands
	{
		protected Commands ( ) { }
		public const string setColor = "SET_COLOR";
	}

	private readonly double[] _color = { 1, 1, 1, 1 };

	/// <summary>rgba copy</summary>
	public double[] Color => _color.ToArray( );

	public ColorModule ( ) : this( Guid.NewGuid( ), null ) { }

	public ColorModule ( Guid UUID, string? label = null ) : base( UUID, label )
	{
		SetOnCommand( Commands.setColor, OnSetColor );
	}

	private void OnSetColor ( IPayload data )
	{
		if ( !data.HasProperty( "color" ) || data.IsNull( "color" ) )
			return;

		double[]? color = data.GetDoubleArray( "color" );
		if ( color != null )
			SetColor( color );
	}

	/// <summary>Missing components are set to 0.</summary>
	public void SetColor ( double[] color, bool sync = false )
	{
		for ( int i = 0; i < _color.Length; ++i )
			_color[ i ] = i < color.Length && !double.IsNaN( color[ i ] ) ? color[ i ] : 0;

		OnChange( Commands.setColor, new { color = Color } );

		if ( sync )
			Output( Commands.setColor, new { color = Color } );
	}

	public override Dictionary<string, object?> GetState ( )
	{
		var state = base.GetState( );
		state[ "color" ] = Color;
		return state;
	}

	public override void SetState ( IPayload state )
	{
		base.SetState( state );
		OnSetColor( state );
	}
}
