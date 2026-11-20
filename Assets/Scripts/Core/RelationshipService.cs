using System.Collections.Generic;
using HL.Contracts;
using UnityEngine;

namespace HL.Core
{
    /// <summary>
    /// Symmetric relationship values −100…100 per pair (spec 5.3) with the levels of <see cref="GameConstants.LevelFor"/>.
    /// Publishes <see cref="RelationshipChanged"/>; the simulation reacts to level changes (New friend, notifications).
    /// </summary>
    public sealed class RelationshipService : IRelationshipService
    {
        private readonly IEventHub hub;
        private readonly Dictionary<long, float> values = new Dictionary<long, float>(128);
        private static readonly System.Comparison<RelationshipEntry> highestFirst = CompareEntries;

        /// <summary>Called after a change that moved the pair into another level: (a, b, old, new).</summary>
        internal System.Action<int, int, RelationshipLevel, RelationshipLevel> LevelChanged;

        /// <summary>Creates an empty table.</summary>
        public RelationshipService(IEventHub hub) { this.hub = hub; }

        private static long Key(int a, int b)
        {
            int lo = a < b ? a : b;
            int hi = a < b ? b : a;
            return ((long)lo << 32) | (uint)hi;
        }

        /// <inheritdoc/>
        public float Get(int residentA, int residentB)
        {
            if (residentA == residentB) return 0f;
            float v;
            return values.TryGetValue(Key(residentA, residentB), out v) ? v : 0f;
        }

        /// <inheritdoc/>
        public RelationshipLevel LevelOf(int residentA, int residentB) { return GameConstants.LevelFor(Get(residentA, residentB)); }

        /// <inheritdoc/>
        public float Add(int residentA, int residentB, float delta)
        {
            if (residentA == residentB || residentA <= 0 || residentB <= 0) return 0f;
            if (float.IsNaN(delta) || float.IsInfinity(delta)) { HLLog.Warn("Relationships.Add: invalid delta ignored"); return Get(residentA, residentB); }
            float before = Get(residentA, residentB);
            float after = Mathf.Clamp(before + delta, -100f, 100f);
            if (after == before) return after;
            Set(residentA, residentB, after);
            RelationshipLevel oldLevel = GameConstants.LevelFor(before);
            RelationshipLevel newLevel = GameConstants.LevelFor(after);
            int lo = Mathf.Min(residentA, residentB), hi = Mathf.Max(residentA, residentB);
            if (hub != null) hub.Publish(new RelationshipChanged(lo, hi, after, after - before, oldLevel, newLevel));
            if (oldLevel != newLevel && LevelChanged != null) LevelChanged(lo, hi, oldLevel, newLevel);
            return after;
        }

        /// <summary>
        /// Clears <paramref name="into"/> and fills it with every non-zero relationship of the resident, highest value first
        /// (ties by the other id). Clearing first keeps repeated calls from piling up duplicates.
        /// </summary>
        public void GetAll(int residentId, List<RelationshipEntry> into)
        {
            if (into == null) return;
            into.Clear();
            foreach (KeyValuePair<long, float> pair in values)
            {
                int lo = (int)(pair.Key >> 32);
                int hi = (int)(pair.Key & 0xffffffffL);
                if (lo != residentId && hi != residentId) continue;
                if (pair.Value == 0f) continue;
                into.Add(new RelationshipEntry { OtherId = lo == residentId ? hi : lo, Value = pair.Value, Level = GameConstants.LevelFor(pair.Value) });
            }
            into.Sort(highestFirst);
        }

        private static int CompareEntries(RelationshipEntry x, RelationshipEntry y)
        {
            int c = y.Value.CompareTo(x.Value);
            return c != 0 ? c : x.OtherId.CompareTo(y.OtherId);
        }

        /// <summary>Sets a value without events (new game seeding, load).</summary>
        internal void Set(int a, int b, float value)
        {
            if (a == b) return;
            value = Mathf.Clamp(value, -100f, 100f);
            if (value == 0f) values.Remove(Key(a, b));
            else values[Key(a, b)] = value;
        }

        /// <summary>Forgets every relationship (no events).</summary>
        internal void Clear() { values.Clear(); }

        /// <summary>Every non-zero pair, ordered by (A, B) so saves are stable.</summary>
        internal RelationshipSave[] Capture()
        {
            var keys = new List<long>(values.Keys);
            keys.Sort();
            var result = new RelationshipSave[keys.Count];
            for (int i = 0; i < keys.Count; i++)
            {
                result[i] = new RelationshipSave { A = (int)(keys[i] >> 32), B = (int)(keys[i] & 0xffffffffL), Value = values[keys[i]] };
            }
            return result;
        }

        /// <summary>Number of stored pairs.</summary>
        internal int Count { get { return values.Count; } }
    }
}
