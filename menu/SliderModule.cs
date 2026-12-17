#nullable enable
using System;
using System.Collections.Generic;

/// <summary>
/// Menu slider: a ScalarModule with a range.
/// The value is not clamped here ( views clamp ), so out of range values from other peers are kept.
/// </summary>
public class SliderModule : ScalarModule
{
	public new static string ModuleType => "SliderModule";
	public override string Type => ModuleType;

	public new class Commands : ScalarModule.Commands
	{
		protected Commands ( ) { }
		public const string setRange = "SET_RANGE";
	}

	private double _min = 0;
	private double _max = 1;
	private double _step = 0; /// 0: continuous

	public double Min => _min;
	public double Max => _max;
	/// <summary>0 for continuous</summary>
	public double Step => _step;

	public SliderModule ( ) : this( Guid.NewGuid( ), null ) { }

	public SliderModule ( Guid UUID, string? label = null ) : base( UUID, label )
	{
		SetOnCommand( Commands.setRange, data => SetRange( data ) );
	}

	private static double? Field ( IPayload data, string property )
	{
		return data.HasProperty( property ) && !data.IsNull( property ) ? data.GetDouble( property ) : null;
	}

	/// <summary>Missing fields keep their current value.</summary>
	public void SetRange ( IPayload range, bool sync = false )
	{
		SetRange( Field( range, "min" ), Field( range, "max" ), Field( range, "step" ), sync );
	}

	/// <summary>Null fields keep their current value.</summary>
	public void SetRange ( double? min, double? max, double? step, bool sync = false )
	{
		_min = min ?? _min;
		_max = max ?? _max;
		_step = step ?? _step;

		OnChange( Commands.setRange, new { min = _min, max = _max, step = _step } );

		if ( sync )
			Output( Commands.setRange, new { min = _min, max = _max, step = _step } );
	}

	public override Dictionary<string, object?> GetState ( )
	{
		var state = base.GetState( );
		state[ "min" ] = _min;
		state[ "max" ] = _max;
		state[ "step" ] = _step;
		return state;
	}

	public override void SetState ( IPayload state )
	{
		double? min = Field( state, "min" ), max = Field( state, "max" ), step = Field( state, "step" );
		if ( min != null || max != null || step != null )
			SetRange( min, max, step );
		base.SetState( state );
	}
}
