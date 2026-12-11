#nullable enable
using System;
using System.Collections.Generic;

/// <summary>
/// Image (data URL or URL) placed in the scene graph.
/// </summary>
public class ImageModule : ObjectModule
{
	public new static string ModuleType => "ImageModule";
	public override string Type => ModuleType;

	public new class Commands : ObjectModule.Commands
	{
		protected Commands ( ) { }
		public const string setImage = "SET_IMAGE";
	}

	private string? _image;
	public string? Image => _image;

	public ImageModule ( ) : this( Guid.NewGuid( ), null ) { }

	public ImageModule ( Guid UUID, string? label = null ) : base( UUID, label )
	{
		SetOnCommand( Commands.setImage, OnSetImage );
	}

	private void OnSetImage ( IPayload data )
	{
		if ( data.HasProperty( "image" ) && !data.IsNull( "image" ) )
			SetImage( data.GetString( "image" ) );
	}

	public void SetImage ( string? image, bool sync = false )
	{
		_image = image;

		OnChange( Commands.setImage, new { image = Image } );

		if ( sync )
			Output( Commands.setImage, new { image = Image } );
	}

	public override Dictionary<string, object?> GetState ( )
	{
		var state = base.GetState( );
		if ( _image != null )
			state[ "image" ] = _image;
		return state;
	}

	public override void SetState ( IPayload state )
	{
		base.SetState( state );
		if ( state.HasProperty( "image" ) && !state.IsNull( "image" ) )
			SetImage( state.GetString( "image" ) );
	}
}
