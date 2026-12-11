#nullable enable
using System;
using System.Collections.Generic;

public class AudioData
{
	public string  name     { get; }
	public string  type     { get; }
	public string  data     { get; }
	public double? duration { get; }

	public AudioData ( string name, string type, string data, double? duration = null )
	{
		this.name     = name;
		this.type     = type;
		this.data     = data;
		this.duration = duration;
	}
}

public class PlaybackData
{
	public bool    playing   { get; }
	public double  offset    { get; }
	public double? startTime { get; }

	public PlaybackData ( bool playing, double offset = 0, double? startTime = null )
	{
		this.playing   = playing;
		this.offset    = offset;
		this.startTime = startTime;
	}
}

/// <summary>
/// Audio file played by every peer, placed in the scene graph.
/// </summary>
public class AudioModule : ObjectModule
{
	public new static string ModuleType => "AudioModule";
	public override string Type => ModuleType;

	public new class Commands : ObjectModule.Commands
	{
		protected Commands ( ) { }
		public const string setData   = "SET_DATA";
		public const string setLoop   = "SET_LOOP";
		public const string setVolume = "SET_VOLUME";
		public const string play      = "PLAY";
	}

	private AudioData? _data;
	private bool _loop = false;
	private double _volume = 1.0;
	private PlaybackData _playback = new PlaybackData( false, 0, null );

	public AudioData? Data => _data;
	public bool Loop => _loop;
	public double Volume => _volume;
	public PlaybackData Playback => new PlaybackData( _playback.playing, _playback.offset, _playback.startTime );
	public bool Playing => _playback.playing;
	public double Duration => _data?.duration ?? double.PositiveInfinity;
	public bool Ended => Playing && !Loop && Elapsed( ) >= Duration;

	public double CurrentTime
	{
		get
		{
			double elapsed = Elapsed( );
			if ( double.IsInfinity( Duration ) || double.IsNaN( Duration ) || Duration <= 0 )
				return elapsed;

			return Loop ? elapsed % Duration : Math.Min( elapsed, Duration );
		}
	}

	public AudioModule ( ) : this( Guid.NewGuid( ), null ) { }

	public AudioModule ( Guid UUID, string? label = null ) : base( UUID, label )
	{
		SetOnCommand( Commands.setData, OnSetData );
		SetOnCommand( Commands.setLoop, OnSetLoop );
		SetOnCommand( Commands.setVolume, OnSetVolume );
		SetOnCommand( Commands.play, OnPlay );
	}

	private static AudioData ParseAudioData ( IPayload payload )
	{
		string name = payload.HasProperty( "name" ) && !payload.IsNull( "name" ) ? payload.GetString( "name" )! : "";
		string type = payload.HasProperty( "type" ) && !payload.IsNull( "type" ) ? payload.GetString( "type" )! : "";
		string data = payload.HasProperty( "data" ) && !payload.IsNull( "data" ) ? payload.GetString( "data" )! : "";
		double? duration = payload.HasProperty( "duration" ) && !payload.IsNull( "duration" )
			? payload.GetDouble( "duration" )
			: (double?)null;

		return new AudioData( name, type, data, duration );
	}

	private static PlaybackData ParsePlayback ( IPayload payload )
	{
		bool playing = payload.HasProperty( "playing" ) && !payload.IsNull( "playing" ) && payload.GetBool( "playing" );
		double offset = payload.HasProperty( "offset" ) && !payload.IsNull( "offset" ) ? payload.GetDouble( "offset" ) : 0;
		double? startTime = payload.HasProperty( "startTime" ) && !payload.IsNull( "startTime" )
			? payload.GetDouble( "startTime" )
			: (double?)null;

		return new PlaybackData( playing, offset, startTime );
	}

	private static Dictionary<string, object?>? SerializeAudioData ( AudioData? data )
	{
		if ( data == null )
			return null;

		var dict = new Dictionary<string, object?>
		{
			{ "name", data.name },
			{ "type", data.type },
			{ "data", data.data }
		};
		if ( data.duration.HasValue )
			dict[ "duration" ] = data.duration.Value;
		return dict;
	}

	private void OnSetData ( IPayload data )
	{
		if ( data.HasProperty( "data" ) && !data.IsNull( "data" ) )
			SetData( ParseAudioData( data.GetPayload( "data" ) ) );
	}

	private void OnSetLoop ( IPayload data )
	{
		if ( data.HasProperty( "loop" ) && !data.IsNull( "loop" ) )
			SetLoop( data.GetBool( "loop" ) );
	}

	private void OnSetVolume ( IPayload data )
	{
		if ( data.HasProperty( "volume" ) && !data.IsNull( "volume" ) )
			SetVolume( data.GetDouble( "volume" ) );
	}

	private void OnPlay ( IPayload data )
	{
		SetPlayback( ParsePlayback( data ) );
	}

	public void SetData ( AudioData? data, bool sync = false )
	{
		if ( sync && ( Playing || _playback.offset != 0 ) )
			Stop( true );

		_data = data;

		var serialized = SerializeAudioData( _data );
		OnChange( Commands.setData, new { data = serialized } );

		if ( sync )
			Output( Commands.setData, new { data = serialized } );
	}

	public void SetLoop ( bool loop, bool sync = false )
	{
		if ( sync && Playing )
			Rebase( );

		_loop = loop;

		OnChange( Commands.setLoop, new { loop = Loop } );

		if ( sync )
			Output( Commands.setLoop, new { loop = Loop } );
	}

	public void SetVolume ( double volume, bool sync = false )
	{
		_volume = volume;

		OnChange( Commands.setVolume, new { volume = Volume } );

		if ( sync )
			Output( Commands.setVolume, new { volume = Volume } );
	}

	public void SetPlayback ( PlaybackData playback, bool sync = false )
	{
		double? startTime = playback.playing
			? ( playback.startTime ?? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds( ) )
			: (double?)null;

		_playback = new PlaybackData( playback.playing, playback.offset, startTime );

		var copy = Playback;
		OnChange( Commands.play, copy );

		if ( sync )
			Output( Commands.play, copy );
	}

	public void Play ( bool playing = true, bool sync = false )
	{
		if ( playing )
		{
			if ( Playing && !Ended )
				return;

			double offset = Ended || CurrentTime >= Duration ? 0 : CurrentTime;
			SetPlayback( new PlaybackData( true, offset, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds( ) ), sync );
		}
		else
		{
			SetPlayback( new PlaybackData( false, CurrentTime, null ), sync );
		}
	}

	public void Stop ( bool sync = false )
	{
		SetPlayback( new PlaybackData( false, 0, null ), sync );
	}

	public override Dictionary<string, object?> GetState ( )
	{
		var state = base.GetState( );
		if ( _data != null )
			state[ "data" ] = SerializeAudioData( _data );
		state[ "loop" ]     = Loop;
		state[ "volume" ]   = Volume;
		state[ "playback" ] = Playback;
		return state;
	}

	public override void SetState ( IPayload state )
	{
		base.SetState( state );
		if ( state.HasProperty( "data" ) && !state.IsNull( "data" ) )
			SetData( ParseAudioData( state.GetPayload( "data" ) ) );
		if ( state.HasProperty( "loop" ) && !state.IsNull( "loop" ) )
			SetLoop( state.GetBool( "loop" ) );
		if ( state.HasProperty( "volume" ) && !state.IsNull( "volume" ) )
			SetVolume( state.GetDouble( "volume" ) );
		if ( state.HasProperty( "playback" ) && !state.IsNull( "playback" ) )
			SetPlayback( ParsePlayback( state.GetPayload( "playback" ) ) );
	}

	private void Rebase ( )
	{
		SetPlayback( new PlaybackData( true, CurrentTime, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds( ) ), true );
	}

	private double Elapsed ( )
	{
		if ( !_playback.playing )
			return _playback.offset;

		double startTime = _playback.startTime ?? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds( );
		double dt = Math.Max( 0, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds( ) - startTime );
		return _playback.offset + dt / 1000.0;
	}
}
