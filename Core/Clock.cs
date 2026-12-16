#nullable enable
using System;

/// <summary>
/// Time source of the modules, same as <c>Date.now( )</c> in JS.
/// Tests and harnesses pin it with <see cref="Set"/>.
/// </summary>
public static class Clock
{
	/// function( ) -> ms, replaces the real clock when set
	private static Func<long>? _clock;

	/// <returns>current time in ms since the Unix epoch</returns>
	public static long Now ( )
	{
		return _clock != null ? _clock( ) : DateTimeOffset.UtcNow.ToUnixTimeMilliseconds( );
	}

	/// <summary>Replaces the clock used by <see cref="Now"/>.</summary>
	/// <param name="clock">function( ) -> ms, null for the real clock</param>
	public static void Set ( Func<long>? clock )
	{
		_clock = clock;
	}
}
