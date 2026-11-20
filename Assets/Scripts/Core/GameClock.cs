using System.Collections.Generic;
using HL.Contracts;
using UnityEngine;

namespace HL.Core
{
    /// <summary>
    /// Game clock (spec 5.1): day count, minute of day, player speed and named holds. Advanced only by
    /// <see cref="Simulation.Tick"/> with explicit game minutes; publishes <see cref="SpeedChanged"/>, <see cref="HourChanged"/>
    /// and <see cref="DayChanged"/>.
    /// </summary>
    public sealed class GameClock : IClock
    {
        private readonly IEventHub hub;
        private readonly List<string> holds = new List<string>(4);
        private double totalMinutes;
        private GameSpeed speed = GameSpeed.Normal;
        private GameSpeed lastRunningSpeed = GameSpeed.Normal;

        /// <summary>Raised for every full hour that begins during <see cref="Advance"/> (after <see cref="HourChanged"/> is published). Used by the simulation for income.</summary>
        internal System.Action<int, int> HourBegan;

        /// <summary>Creates a clock at day 1, <see cref="GameConstants.StartHour"/>:00, speed Normal.</summary>
        public GameClock(IEventHub hub)
        {
            this.hub = hub;
            Reset();
        }

        /// <inheritdoc/>
        public int Day { get { return (int)(totalMinutes / 1440.0) + 1; } }
        /// <inheritdoc/>
        public float MinuteOfDay { get { return (float)(totalMinutes - (Day - 1) * 1440.0); } }
        /// <inheritdoc/>
        public float HourOfDay { get { return MinuteOfDay / 60f; } }
        /// <inheritdoc/>
        public double TotalMinutes { get { return totalMinutes; } }
        /// <inheritdoc/>
        public GameSpeed Speed { get { return speed; } }
        /// <inheritdoc/>
        public bool IsPaused { get { return speed == GameSpeed.Paused || holds.Count > 0; } }
        /// <inheritdoc/>
        public float TimeScale { get { return IsPaused ? 0f : (float)(int)speed; } }

        /// <summary>True when the named hold is active.</summary>
        public bool HasHold(string reason) { return reason != null && holds.Contains(reason); }

        /// <inheritdoc/>
        public void SetSpeed(GameSpeed newSpeed)
        {
            if (newSpeed != GameSpeed.Paused && newSpeed != GameSpeed.Normal && newSpeed != GameSpeed.Fast && newSpeed != GameSpeed.Ultra)
            {
                HLLog.Warn("Clock.SetSpeed: unknown speed " + (int)newSpeed + ", using Normal");
                newSpeed = GameSpeed.Normal;
            }
            speed = newSpeed;
            if (newSpeed != GameSpeed.Paused) lastRunningSpeed = newSpeed;
            Publish();
        }

        /// <inheritdoc/>
        public void TogglePause()
        {
            SetSpeed(speed == GameSpeed.Paused ? lastRunningSpeed : GameSpeed.Paused);
        }

        /// <inheritdoc/>
        public void SetHold(string reason, bool on)
        {
            if (string.IsNullOrEmpty(reason)) { HLLog.Warn("Clock.SetHold called without a reason"); return; }
            bool has = holds.Contains(reason);
            if (on && !has) holds.Add(reason);
            else if (!on && has) holds.Remove(reason);
            else return;
            Publish();
        }

        private void Publish()
        {
            if (hub != null) hub.Publish(new SpeedChanged(speed, IsPaused));
        }

        /// <summary>Back to day 1 08:00 (holds and speed are kept; the game flow sets them).</summary>
        internal void Reset()
        {
            totalMinutes = GameConstants.StartHour * 60.0;
        }

        /// <summary>Sets day and minute (from a save). Speed is applied without an event storm: one SpeedChanged.</summary>
        internal void Restore(ClockSave save)
        {
            int day = Mathf.Max(1, save.Day);
            float minute = Mathf.Clamp(save.MinuteOfDay, 0f, 1439.999f);
            if (float.IsNaN(minute)) minute = GameConstants.StartHour * 60f;
            totalMinutes = (day - 1) * 1440.0 + minute;
            SetSpeed(save.Speed);
        }

        /// <summary>Snapshot for the save file.</summary>
        internal ClockSave Capture()
        {
            return new ClockSave { Day = Day, MinuteOfDay = MinuteOfDay, Speed = speed };
        }

        /// <summary>
        /// Moves time forward and publishes an <see cref="HourChanged"/> for every hour boundary crossed (and a
        /// <see cref="DayChanged"/> after the one for hour 0). Called by the simulation with steps of at most one minute.
        /// </summary>
        internal void Advance(float minutes)
        {
            if (!(minutes > 0f)) return;
            long hourBefore = (long)System.Math.Floor(totalMinutes / 60.0);
            totalMinutes += minutes;
            long hourAfter = (long)System.Math.Floor(totalMinutes / 60.0);
            for (long h = hourBefore + 1; h <= hourAfter; h++)
            {
                int day = (int)(h / 24) + 1;
                int hour = (int)(h % 24);
                if (hub != null) hub.Publish(new HourChanged(day, hour));
                if (hour == 0 && hub != null) hub.Publish(new DayChanged(day));
                if (HourBegan != null) HourBegan(day, hour);
            }
        }
    }
}
