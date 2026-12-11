#nullable enable
using System;
using System.Collections.Generic;

public class PingData
{
	public double? pingTime { get; }
	public string? pinger   { get; }

	public PingData ( double? pingTime, string? pinger )
	{
		this.pingTime = pingTime;
		this.pinger   = pinger;
	}
}

public class PongData
{
	public double? pingTime { get; }
	public string? pinger   { get; }
	public double  pongTime { get; }
	public string  ponger   { get; }

	public PongData ( double? pingTime, string? pinger, double pongTime, string ponger )
	{
		this.pingTime = pingTime;
		this.pinger   = pinger;
		this.pongTime = pongTime;
		this.ponger   = ponger;
	}
}

/// <summary>
/// Round trip measure between the peers sharing the module.
/// </summary>
public class PingModule : ModuleCore
{
	public new static string ModuleType => "PingModule";
	public override string Type => ModuleType;

	public new class Commands : ModuleCore.Commands
	{
		protected Commands ( ) { }
		public const string ping = "PING";
		public const string pong = "PONG";
	}

	/// <summary>
	/// Local changes, not commands: notified with SetOnChange, never sent.
	/// </summary>
	public class Changes
	{
		protected Changes ( ) { }
		public const string pongReceived = "PONG_RECEIVED";
	}

	private readonly string _localUUID = Guid.NewGuid( ).ToString( );
	private readonly Dictionary<string, double> _pongs = new ( );

	public string LocalUUID => _localUUID;
	public Dictionary<string, double> Pongs => new Dictionary<string, double>( _pongs );

	public PingModule ( ) : this( Guid.NewGuid( ), null ) { }

	public PingModule ( Guid UUID, string? label = null ) : base( UUID, label )
	{
		SetOnCommand( Commands.ping, OnPing );
		SetOnCommand( Commands.pong, OnPong );
	}

	private void OnPing ( IPayload data )
	{
		double? pingTime = data.HasProperty( "pingTime" ) && !data.IsNull( "pingTime" )
			? data.GetDouble( "pingTime" )
			: (double?)null;
		string? pinger = data.HasProperty( "pinger" ) && !data.IsNull( "pinger" )
			? data.GetString( "pinger" )
			: null;

		Pong( new PingData( pingTime, pinger ), true );
	}

	private void OnPong ( IPayload data )
	{
		double? pingTime = data.HasProperty( "pingTime" ) && !data.IsNull( "pingTime" )
			? data.GetDouble( "pingTime" )
			: (double?)null;
		string? pinger = data.HasProperty( "pinger" ) && !data.IsNull( "pinger" )
			? data.GetString( "pinger" )
			: null;
		string? ponger = data.HasProperty( "ponger" ) && !data.IsNull( "ponger" )
			? data.GetString( "ponger" )
			: null;

		ReceivePong( pingTime, pinger, ponger );
	}

	public void Ping ( bool sync = false )
	{
		var pingData = new PingData( DateTimeOffset.UtcNow.ToUnixTimeMilliseconds( ), _localUUID );

		OnChange( Commands.ping, pingData );

		if ( sync )
			Output( Commands.ping, pingData );
	}

	public void Pong ( PingData? pingData, bool sync = false )
	{
		var pongData = new PongData(
			pingData?.pingTime,
			pingData?.pinger,
			DateTimeOffset.UtcNow.ToUnixTimeMilliseconds( ),
			_localUUID
		);

		OnChange( Commands.pong, pongData );

		if ( sync )
			Output( Commands.pong, pongData );
	}

	private void ReceivePong ( double? pingTime, string? pinger, string? ponger )
	{
		if ( pinger != _localUUID || ponger == null || !pingTime.HasValue )
			return;

		double roundTrip = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds( ) - pingTime.Value;
		_pongs[ ponger ] = roundTrip;

		OnChange( Changes.pongReceived, new { ponger, roundTrip } );
	}

	public void ClearPongs ( )
	{
		_pongs.Clear( );
	}
}
