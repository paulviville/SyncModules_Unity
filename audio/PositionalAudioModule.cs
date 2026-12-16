#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

public class DirectionalCone
{
	public double? innerAngle { get; }
	public double? outerAngle { get; }
	public double? outerGain  { get; }

	public DirectionalCone ( double? innerAngle = null, double? outerAngle = null, double? outerGain = null )
	{
		this.innerAngle = innerAngle;
		this.outerAngle = outerAngle;
		this.outerGain  = outerGain;
	}
}

/// <summary>
/// Audio spatialized at the module position: distance attenuation and directional cone.
/// </summary>
public class PositionalAudioModule : AudioModule
{
	public new static string ModuleType => "PositionalAudioModule";
	public override string Type => ModuleType;

	public static class DistanceModels
	{
		public const string Linear      = "linear";
		public const string Inverse     = "inverse";
		public const string Exponential = "exponential";

		public static readonly string[] All = { Linear, Inverse, Exponential };
	}

	public new class Commands : AudioModule.Commands
	{
		protected Commands ( ) { }
		public const string setRefDistance     = "SET_REF_DISTANCE";
		public const string setMaxDistance     = "SET_MAX_DISTANCE";
		public const string setRolloffFactor   = "SET_ROLLOFF_FACTOR";
		public const string setDistanceModel   = "SET_DISTANCE_MODEL";
		public const string setDirectionalCone = "SET_DIRECTIONAL_CONE";
	}

	public new class Changes : ObjectModule.Changes
	{
		protected Changes ( ) { }
		public const string showHelper = "SHOW_HELPER";
	}

	private double _refDistance = 1;
	private double _maxDistance = 10000;
	private double _rolloffFactor = 1;
	private string _distanceModel = DistanceModels.Inverse;
	private double _innerAngle = 360;
	private double _outerAngle = 360;
	private double _outerGain = 0;
	private bool _helperVisible = true;

	public double RefDistance => _refDistance;
	public double MaxDistance => _maxDistance;
	public double RolloffFactor => _rolloffFactor;
	public string DistanceModel => _distanceModel;
	public DirectionalCone Cone => new DirectionalCone( _innerAngle, _outerAngle, _outerGain );
	public bool HelperVisible => _helperVisible;

	public PositionalAudioModule ( ) : this( Guid.NewGuid( ), null ) { }

	public PositionalAudioModule ( Guid UUID, string? label = null ) : base( UUID, label )
	{
		SetOnCommand( Commands.setRefDistance, OnSetRefDistance );
		SetOnCommand( Commands.setMaxDistance, OnSetMaxDistance );
		SetOnCommand( Commands.setRolloffFactor, OnSetRolloffFactor );
		SetOnCommand( Commands.setDistanceModel, OnSetDistanceModel );
		SetOnCommand( Commands.setDirectionalCone, OnSetDirectionalCone );
	}

	private void OnSetRefDistance ( IPayload data )
	{
		if ( data.HasProperty( "refDistance" ) && !data.IsNull( "refDistance" ) )
			SetRefDistance( data.GetDouble( "refDistance" ) );
	}

	private void OnSetMaxDistance ( IPayload data )
	{
		if ( data.HasProperty( "maxDistance" ) && !data.IsNull( "maxDistance" ) )
			SetMaxDistance( data.GetDouble( "maxDistance" ) );
	}

	private void OnSetRolloffFactor ( IPayload data )
	{
		if ( data.HasProperty( "rolloffFactor" ) && !data.IsNull( "rolloffFactor" ) )
			SetRolloffFactor( data.GetDouble( "rolloffFactor" ) );
	}

	private void OnSetDistanceModel ( IPayload data )
	{
		if ( data.HasProperty( "distanceModel" ) && !data.IsNull( "distanceModel" ) )
			SetDistanceModel( data.GetString( "distanceModel" )! );
	}

	private void OnSetDirectionalCone ( IPayload data )
	{
		if ( !data.HasProperty( "cone" ) || data.IsNull( "cone" ) )
			return;

		var cone = data.GetPayload( "cone" );
		double? inner = cone.HasProperty( "innerAngle" ) && !cone.IsNull( "innerAngle" ) ? cone.GetDouble( "innerAngle" ) : (double?)null;
		double? outer = cone.HasProperty( "outerAngle" ) && !cone.IsNull( "outerAngle" ) ? cone.GetDouble( "outerAngle" ) : (double?)null;
		double? gain  = cone.HasProperty( "outerGain" ) && !cone.IsNull( "outerGain" ) ? cone.GetDouble( "outerGain" ) : (double?)null;

		SetDirectionalCone( new DirectionalCone( inner, outer, gain ) );
	}

	public void SetRefDistance ( double refDistance, bool sync = false )
	{
		_refDistance = refDistance;

		OnChange( Commands.setRefDistance, new { refDistance = RefDistance } );

		if ( sync )
			Output( Commands.setRefDistance, new { refDistance = RefDistance } );
	}

	public void SetMaxDistance ( double maxDistance, bool sync = false )
	{
		_maxDistance = maxDistance;

		OnChange( Commands.setMaxDistance, new { maxDistance = MaxDistance } );

		if ( sync )
			Output( Commands.setMaxDistance, new { maxDistance = MaxDistance } );
	}

	public void SetRolloffFactor ( double rolloffFactor, bool sync = false )
	{
		_rolloffFactor = rolloffFactor;

		OnChange( Commands.setRolloffFactor, new { rolloffFactor = RolloffFactor } );

		if ( sync )
			Output( Commands.setRolloffFactor, new { rolloffFactor = RolloffFactor } );
	}

	public void SetDistanceModel ( string distanceModel, bool sync = false )
	{
		if ( !DistanceModels.All.Contains( distanceModel ) )
		{
			Console.Error.WriteLine( $"PositionalAudioModule - {UUID} - unknown distance model {distanceModel}" );
			return;
		}

		_distanceModel = distanceModel;

		OnChange( Commands.setDistanceModel, new { distanceModel = DistanceModel } );

		if ( sync )
			Output( Commands.setDistanceModel, new { distanceModel = DistanceModel } );
	}

	public void SetDirectionalCone ( DirectionalCone cone, bool sync = false )
	{
		if ( cone.innerAngle is { } inner )
			_innerAngle = inner;
		if ( cone.outerAngle is { } outer )
			_outerAngle = outer;
		if ( cone.outerGain is { } gain )
			_outerGain = gain;

		OnChange( Commands.setDirectionalCone, new { cone = Cone } );

		if ( sync )
			Output( Commands.setDirectionalCone, new { cone = Cone } );
	}

	public void ShowHelper ( bool visible )
	{
		_helperVisible = visible;
		OnChange( Changes.showHelper, new { visible } );
	}

	public override Dictionary<string, object?> GetState ( )
	{
		var state = base.GetState( );
		state[ "refDistance" ]   = RefDistance;
		state[ "maxDistance" ]   = MaxDistance;
		state[ "rolloffFactor" ] = RolloffFactor;
		state[ "distanceModel" ] = DistanceModel;
		state[ "cone" ]          = Cone;
		return state;
	}

	public override void SetState ( IPayload state )
	{
		base.SetState( state );
		if ( state.HasProperty( "refDistance" ) && !state.IsNull( "refDistance" ) )
			OnSetRefDistance( state );
		if ( state.HasProperty( "maxDistance" ) && !state.IsNull( "maxDistance" ) )
			OnSetMaxDistance( state );
		if ( state.HasProperty( "rolloffFactor" ) && !state.IsNull( "rolloffFactor" ) )
			OnSetRolloffFactor( state );
		if ( state.HasProperty( "distanceModel" ) && !state.IsNull( "distanceModel" ) )
			OnSetDistanceModel( state );
		if ( state.HasProperty( "cone" ) && !state.IsNull( "cone" ) )
			OnSetDirectionalCone( state );
	}
}
