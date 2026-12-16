#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

public class TransformData
{
	public double[]? translation { get; }
	public double[]? rotation    { get; }
	public double[]? scale       { get; }

	public TransformData ( double[]? translation = null, double[]? rotation = null, double[]? scale = null )
	{
		this.translation = translation;
		this.rotation    = rotation;
		this.scale       = scale;
	}
}

/// <summary>
/// Translation, rotation, scale. Base of every placed module.
/// </summary>
public class TransformModule : ModuleCore
{
	public new static string ModuleType => "TransformModule";
	public override string Type => ModuleType;

	public new class Commands : ModuleCore.Commands
	{
		protected Commands ( ) { }
		public const string updateTransform = "UPDATE_TRANSFORM";
	}

	private readonly double[] _translation = { 0, 0, 0 };
	private readonly double[] _rotation    = { 0, 0, 0, 1 };
	private readonly double[] _scale       = { 1, 1, 1 };

	public TransformData Transform => new TransformData(
		_translation.ToArray( ),
		_rotation.ToArray( ),
		_scale.ToArray( )
	);

	public TransformModule ( ) : this( Guid.NewGuid( ), null ) { }

	public TransformModule ( Guid UUID, string? label = null ) : base( UUID, label )
	{
		SetOnCommand( Commands.updateTransform, OnUpdateTransform );
	}

	private void OnUpdateTransform ( IPayload data )
	{
		if ( !data.HasProperty( "transform" ) || data.IsNull( "transform" ) )
			return;

		var transform = data.GetPayload( "transform" );

		double[]? translation = transform.HasProperty( "translation" ) && !transform.IsNull( "translation" )
			? transform.GetDoubleArray( "translation" )
			: null;

		double[]? rotation = transform.HasProperty( "rotation" ) && !transform.IsNull( "rotation" )
			? transform.GetDoubleArray( "rotation" )
			: null;

		double[]? scale = transform.HasProperty( "scale" ) && !transform.IsNull( "scale" )
			? transform.GetDoubleArray( "scale" )
			: null;

		UpdateTransform( new TransformData( translation, rotation, scale ) );
	}

	public void UpdateTransform ( TransformData transform, bool sync = false )
	{
		if ( transform.translation != null )
		{
			for ( int i = 0; i < 3; i++ )
				_translation[ i ] = i < transform.translation.Length ? transform.translation[ i ] : 0;
		}
		if ( transform.rotation != null )
		{
			for ( int i = 0; i < 4; i++ )
				_rotation[ i ] = i < transform.rotation.Length ? transform.rotation[ i ] : 0;
		}
		if ( transform.scale != null )
		{
			for ( int i = 0; i < 3; i++ )
				_scale[ i ] = i < transform.scale.Length ? transform.scale[ i ] : 1;
		}

		OnChange( Commands.updateTransform, new { transform = Transform } );

		if ( sync )
			Output( Commands.updateTransform, new { transform = Transform } );
	}

	public override Dictionary<string, object?> GetState ( )
	{
		var state = base.GetState( );
		state[ "transform" ] = Transform;
		return state;
	}

	public override void SetState ( IPayload state )
	{
		base.SetState( state );
		if ( state.HasProperty( "transform" ) && !state.IsNull( "transform" ) )
			OnUpdateTransform( state );
	}
}
