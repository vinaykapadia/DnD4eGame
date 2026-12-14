using System;

namespace DnD4e.Core.Exploration
{
    /// <summary>
    /// Game time, in seconds since midnight before day 1. The game starts on day 1 at 8:00 in the morning; out of combat
    /// the screen runs it at one game minute per real second, and a combat round adds 6 seconds (Brief 11 §6 E1, the
    /// user's house rule; a round is about 6 seconds, 02 §1 "The Combat Sequence (RC pp. 188–193)").
    /// </summary>
    public sealed class GameClock
    {
        public const long Minute = 60;
        public const long Hour = 60 * Minute;
        public const long Day = 24 * Hour;

        public long Seconds { get; private set; }

        public GameClock(long seconds = 8 * Hour)
        {
            Seconds = seconds;
        }

        public void Advance(long seconds)
        {
            if (seconds < 0) throw new ArgumentOutOfRangeException(nameof(seconds));
            Seconds += seconds;
        }

        public int DayNumber => (int)(Seconds / Day) + 1;

        /// <summary>"Day 1, 8:14 AM".</summary>
        public override string ToString() => Format(Seconds);

        public static string Format(long seconds)
        {
            long inDay = seconds % Day;
            int h = (int)(inDay / Hour), m = (int)(inDay % Hour / Minute);
            int h12 = h % 12 == 0 ? 12 : h % 12;
            return $"Day {seconds / Day + 1}, {h12}:{m:00} {(h < 12 ? "AM" : "PM")}";
        }
    }
}
