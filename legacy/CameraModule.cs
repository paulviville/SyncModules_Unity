#nullable enable
using System;
using System.Collections.Generic;

public class CameraData
{
	public double? fov    { get; }
	public double? aspect { get; }
	public double? near   { get; }
	public double? far    { get; }

	public CameraData ( double? fov = null, double? aspect = null, double? near = null, double? far = null )
	{
		this.fov    = fov;
		this.aspect = aspect;
		this.near   = near;
		this.far    = far;
	}
}

/// <summary>
/// Perspective camera with a transform.
/// Legacy, kept for compatibility.
/// </summary>
public class CameraModule : TransformModule
{
	public new static string ModuleType => "CameraModule";
	public override string Type => ModuleType;

	public new class Commands : TransformModule.Commands
	{
		protected Commands ( ) { }
		public const string updateCamera = "UPDATE_CAMERA";
	}

	private double _fov    = 50.0;
	private double _aspect = 4.0 / 3.0;
	private double _near   = 0.1;
	private double _far    = 1.0;

	public CameraData Camera => new CameraData( _fov, _aspect, _near, _far );

	public CameraModule ( ) : this( Guid.NewGuid( ), null ) { }

	public CameraModule ( Guid UUID, string? label = null ) : base( UUID, label )
	{
		SetOnCommand( Commands.updateCamera, OnUpdateCamera );
	}

	private void OnUpdateCamera ( IPayload data )
	{
		if ( !data.HasProperty( "camera" ) || data.IsNull( "camera" ) )
			return;

		var camera = data.GetPayload( "camera" );
		double? fov    = camera.HasProperty( "fov" ) && !camera.IsNull( "fov" ) ? camera.GetDouble( "fov" ) : (double?)null;
		double? aspect = camera.HasProperty( "aspect" ) && !camera.IsNull( "aspect" ) ? camera.GetDouble( "aspect" ) : (double?)null;
		double? near   = camera.HasProperty( "near" ) && !camera.IsNull( "near" ) ? camera.GetDouble( "near" ) : (double?)null;
		double? far    = camera.HasProperty( "far" ) && !camera.IsNull( "far" ) ? camera.GetDouble( "far" ) : (double?)null;

		UpdateCamera( new CameraData( fov, aspect, near, far ) );
	}

	public void UpdateCamera ( CameraData camera, bool sync = false )
	{
		if ( camera.fov is { } fov )
			_fov = fov;
		if ( camera.aspect is { } aspect )
			_aspect = aspect;
		if ( camera.near is { } near )
			_near = near;
		if ( camera.far is { } far )
			_far = far;

		OnChange( Commands.updateCamera, new { camera = Camera } );

		if ( sync )
			Output( Commands.updateCamera, new { camera = Camera } );
	}

	public override Dictionary<string, object?> GetState ( )
	{
		var state = base.GetState( );
		state[ "camera" ] = Camera;
		return state;
	}

	public override void SetState ( IPayload state )
	{
		base.SetState( state );
		if ( state.HasProperty( "camera" ) && !state.IsNull( "camera" ) )
			OnUpdateCamera( state );
	}
}
