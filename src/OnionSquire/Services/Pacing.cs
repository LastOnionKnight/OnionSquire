using System;

namespace OnionSquire.Services;

/// <summary>
/// Provides humanized pacing and micro-delays for menu interactions and item transfers.
/// Avoids rigid tick cadence to prevent telemetry detection and client packet bursts.
/// Modeled after the Grindless humanization architecture.
/// </summary>
public static class Pacing
{
    private const double ReactionSkewExponent = 1.8;
    private const double PauseChance = 0.03;
    private const int BaseMinDelayMs = 130;
    private const int BaseMaxDelayMs = 280;
    private const int MicroPauseMinMs = 400;
    private const int MicroPauseMaxMs = 850;

    private static readonly Random Random = new();
    private static DateTime nextMoveUtc = DateTime.MinValue;

    public static bool Enabled { get; set; } = true;

    /// <summary>
    /// Checks whether the next queued inventory transfer is permitted by the pacing gate.
    /// </summary>
    public static bool CanExecuteTransfer()
    {
        if (!Enabled) return true;

        var now = DateTime.UtcNow;
        if (now < nextMoveUtc) return false;

        // Calculate next randomized delay with human-like skew
        int delayMs = BaseMinDelayMs + (int)((BaseMaxDelayMs - BaseMinDelayMs) * Math.Pow(Random.NextDouble(), ReactionSkewExponent));

        // Occasional micro-pause simulating human hesitation
        if (Random.NextDouble() < PauseChance)
        {
            delayMs += Random.Next(MicroPauseMinMs, MicroPauseMaxMs);
        }

        nextMoveUtc = now.AddMilliseconds(delayMs);
        return true;
    }

    /// <summary>
    /// Resets the pacing gate timer.
    /// </summary>
    public static void Reset()
    {
        nextMoveUtc = DateTime.MinValue;
    }
}
