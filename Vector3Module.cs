#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Three numbers, missing components are 0.
/// </summary>
public class Vector3Module : ModuleCore
{
	public new static string ModuleType => "Vector3Module";
	public override string Type => ModuleType;

	public new class Commands : ModuleCore.Commands
	{
		protected Commands ( ) { }
		public const string updateVector = "UPDATE_VECTOR";
	}

	private readonly double[] _vector = { 0, 0, 0 };
	public double[] Vector => _vector.ToArray( );

	public Vector3Module ( ) : this( Guid.NewGuid( ), null ) { }

	public Vector3Module ( Guid UUID, string? label = null ) : base( UUID, label )
	{
		SetOnCommand( Commands.updateVector, OnUpdateVector );
	}

	private void OnUpdateVector ( IPayload data )
	{
		if ( !data.HasProperty( "vector" ) || data.IsNull( "vector" ) )
			return;

		double[]? vector = data.GetDoubleArray( "vector" );
		if ( vector != null )
			UpdateVector( vector );
	}

	public void UpdateVector ( double[] vector, bool sync = false )
	{
		for ( int i = 0; i < 3; i++ )
			_vector[ i ] = i < vector.Length ? vector[ i ] : 0;

		OnChange( Commands.updateVector, new { vector = Vector } );

		if ( sync )
			Output( Commands.updateVector, new { vector = Vector } );
	}

	public override Dictionary<string, object?> GetState ( )
	{
		var state = base.GetState( );
		state[ "vector" ] = Vector;
		return state;
	}

	public override void SetState ( IPayload state )
	{
		base.SetState( state );
		if ( state.HasProperty( "vector" ) && !state.IsNull( "vector" ) )
			OnUpdateVector( state );
	}
}
