#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

public class DisplayMatrices
{
	public double[]? view       { get; set; }
	public double[]? projection { get; set; }

	public DisplayMatrices ( double[]? view = null, double[]? projection = null )
	{
		this.view       = view;
		this.projection = projection;
	}
}

public class DisplayMatricesInput
{
	public string    UUID       { get; }
	public double[]? view       { get; }
	public double[]? projection { get; }

	public DisplayMatricesInput ( string UUID, double[]? view = null, double[]? projection = null )
	{
		this.UUID       = UUID;
		this.view       = view;
		this.projection = projection;
	}

	public DisplayMatricesInput ( Guid UUID, double[]? view = null, double[]? projection = null )
		: this( UUID.ToString( ), view, projection ) { }
}

public class DisplayData
{
	public string           label    { get; }
	public string           UUID     { get; }
	public double[][]       corners  { get; }
	public DisplayMatrices? matrices { get; set; }

	public DisplayData ( string UUID, double[][] corners, string? label = null, DisplayMatrices? matrices = null )
	{
		this.UUID     = UUID;
		this.label    = string.IsNullOrEmpty( label ) ? UUID : label!;
		this.corners  = corners;
		this.matrices = matrices;
	}

	public DisplayData ( Guid UUID, double[][] corners, string? label = null, DisplayMatrices? matrices = null )
		: this( UUID.ToString( ), corners, label, matrices ) { }
}

/// <summary>
/// Set of physical displays (screens, walls) and their view / projection matrices.
/// </summary>
public class DisplaysModule : TransformModule
{
	public new static string ModuleType => "DisplaysModule";
	public override string Type => ModuleType;

	public new class Commands : TransformModule.Commands
	{
		protected Commands ( ) { }
		public const string addDisplay  = "ADD_DISPLAY";
		public const string setMatrices = "SET_MATRICES";
	}

	private readonly Dictionary<string, DisplayData> _displays = new ( );
	private readonly List<string> _displayOrder = new ( );

	public DisplayData[] Displays => _displayOrder.Select( u => CopyDisplay( _displays[ u ] ) ).ToArray( );

	public DisplaysModule ( ) : this( Guid.NewGuid( ), null ) { }

	public DisplaysModule ( Guid UUID, string? label = null ) : base( UUID, label )
	{
		SetOnCommand( Commands.addDisplay, OnAddDisplay );
		SetOnCommand( Commands.setMatrices, OnSetMatrices );
	}

	private void OnAddDisplay ( IPayload data )
	{
		if ( !data.HasProperty( "display" ) || data.IsNull( "display" ) )
			return;

		var display = ParseDisplay( data.GetPayload( "display" ) );
		if ( display != null )
			AddDisplay( display );
	}

	private void OnSetMatrices ( IPayload data )
	{
		if ( !data.HasProperty( "matrices" ) || data.IsNull( "matrices" ) )
			return;

		var m = data.GetPayload( "matrices" );
		if ( !m.HasProperty( "UUID" ) || m.IsNull( "UUID" ) )
			return;

		string uuid = m.GetString( "UUID" )!;
		double[]? view = m.HasProperty( "view" ) && !m.IsNull( "view" ) ? m.GetDoubleArray( "view" ) : null;
		double[]? projection = m.HasProperty( "projection" ) && !m.IsNull( "projection" ) ? m.GetDoubleArray( "projection" ) : null;

		SetMatrices( new DisplayMatricesInput( uuid, view, projection ) );
	}

	private static DisplayData? ParseDisplay ( IPayload payload )
	{
		if ( !payload.HasProperty( "UUID" ) || payload.IsNull( "UUID" ) )
			return null;

		string uuid = payload.GetString( "UUID" )!;
		string? label = payload.HasProperty( "label" ) && !payload.IsNull( "label" )
			? payload.GetString( "label" )
			: null;
		double[][] corners = payload.HasProperty( "corners" ) && !payload.IsNull( "corners" )
			? ( payload.GetDoubleArrayArray( "corners" ) ?? Array.Empty<double[]>( ) )
			: Array.Empty<double[]>( );

		return new DisplayData( uuid, corners, label );
	}

	public void AddDisplay ( DisplayData displayData, bool sync = false )
	{
		var cornersCopy = displayData.corners.Select( c => c.ToArray( ) ).ToArray( );
		var display = new DisplayData( displayData.UUID, cornersCopy, displayData.label );

		if ( !_displays.ContainsKey( display.UUID ) )
			_displayOrder.Add( display.UUID );

		_displays[ display.UUID ] = display;

		var serialized = SerializeDisplay( display );
		OnChange( Commands.addDisplay, new { display = serialized } );

		if ( sync )
			Output( Commands.addDisplay, new { display = serialized } );
	}

	public void SetMatrices ( DisplayMatricesInput matrices, bool sync = false )
	{
		if ( !_displays.TryGetValue( matrices.UUID, out var display ) )
			return;

		display.matrices ??= new DisplayMatrices( );

		if ( matrices.view != null )
			display.matrices.view = matrices.view.ToArray( );
		if ( matrices.projection != null )
			display.matrices.projection = matrices.projection.ToArray( );

		var serialized = SerializeMatricesInput( matrices );
		OnChange( Commands.setMatrices, new { matrices = serialized } );

		if ( sync )
			Output( Commands.setMatrices, new { matrices = serialized } );
	}

	public override Dictionary<string, object?> GetState ( )
	{
		var state = base.GetState( );
		state[ "displays" ] = _displayOrder.Select( u => SerializeDisplay( _displays[ u ] ) ).ToArray( );
		return state;
	}

	public override void SetState ( IPayload state )
	{
		base.SetState( state );

		if ( !state.HasProperty( "displays" ) || state.IsNull( "displays" ) )
			return;

		foreach ( var entry in state.GetArray( "displays" ) )
		{
			if ( entry == null )
				continue;

			var display = ParseDisplay( entry );
			if ( display == null )
				continue;

			AddDisplay( display );

			if ( entry.HasProperty( "matrices" ) && !entry.IsNull( "matrices" ) )
			{
				var m = entry.GetPayload( "matrices" );
				double[]? view = m.HasProperty( "view" ) && !m.IsNull( "view" ) ? m.GetDoubleArray( "view" ) : null;
				double[]? projection = m.HasProperty( "projection" ) && !m.IsNull( "projection" ) ? m.GetDoubleArray( "projection" ) : null;
				SetMatrices( new DisplayMatricesInput( display.UUID, view, projection ) );
			}
		}
	}

	private static DisplayData CopyDisplay ( DisplayData display )
	{
		DisplayMatrices? matricesCopy = null;
		if ( display.matrices != null )
		{
			matricesCopy = new DisplayMatrices(
				display.matrices.view?.ToArray( ),
				display.matrices.projection?.ToArray( )
			);
		}

		return new DisplayData(
			display.UUID,
			display.corners.Select( c => c.ToArray( ) ).ToArray( ),
			display.label,
			matricesCopy
		);
	}

	private static Dictionary<string, object?> SerializeDisplay ( DisplayData display )
	{
		var dict = new Dictionary<string, object?>
		{
			{ "label", display.label },
			{ "UUID", display.UUID },
			{ "corners", display.corners.Select( c => c.ToArray( ) ).ToArray( ) }
		};

		if ( display.matrices != null )
		{
			var m = new Dictionary<string, object?>( );
			if ( display.matrices.view != null )
				m[ "view" ] = display.matrices.view.ToArray( );
			if ( display.matrices.projection != null )
				m[ "projection" ] = display.matrices.projection.ToArray( );
			dict[ "matrices" ] = m;
		}

		return dict;
	}

	private static Dictionary<string, object?> SerializeMatricesInput ( DisplayMatricesInput matrices )
	{
		var dict = new Dictionary<string, object?>
		{
			{ "UUID", matrices.UUID }
		};
		if ( matrices.view != null )
			dict[ "view" ] = matrices.view.ToArray( );
		if ( matrices.projection != null )
			dict[ "projection" ] = matrices.projection.ToArray( );
		return dict;
	}
}
