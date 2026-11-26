using System;
using HL.Contracts;
using UnityEngine;

namespace HL.Game.Street
{
    /// <summary>
    /// EDU-3 street interactions data (format: docs/edu/requests/EDU-3-street-interactions.md §5). Source of truth is
    /// team/mechanics-street/street_interactions.json (HL · Mechanics); StreetDataImporter copies it to Resources/HL/street_interactions.json.
    /// </summary>
    [Serializable]
    public sealed class StreetData
    {
        /// <summary>Resources path of the imported copy (without extension).</summary>
        public const string ResourcePath = "HL/street_interactions";

        [Serializable] public sealed class Action { public string id, label_hu, requiresRole; public float hours, priceFt, priceFtPer10m2; }
        [Serializable] public sealed class Number { public string name, unit, cardId; public float value; public float[] range; public int level; }
        [Serializable] public sealed class StateTargets { public string mow_all, mow_mosaic, mow_none; }
        [Serializable] public sealed class State { public string[] names, values, visitorsSeasons; public StateTargets target; public int stepPerDay = 1; }
        [Serializable]
        public sealed class Balance
        {
            public string source, stormTime, stormDay;
            public float stormMm, visitChanceBase, visitChancePerAttractant, fenceFactor;
            public int neighbourPlotsCounted;
        }
        [Serializable] public sealed class Interaction { public string id, targetKind; public Action[] actions; public State state; public Number[] numbers; public Balance balance; public string[] cards, attractants; }
        [Serializable] public sealed class Switches { public string O1, O3; }
        [Serializable] public sealed class Kertemben { public string cardId; public float minPlotM2; public string[] criteria; }
        [Serializable] public sealed class FenceGrant { public string cardId; public int maxPerPropertyFt, envelopeFt; }
        [Serializable] public sealed class Rewards { public Kertemben kertemben; public FenceGrant fence_grant; }

        public int version;
        public Switches switches;
        public Interaction[] interactions = new Interaction[0];
        public Rewards rewards;

        /// <summary>The interaction with this id, or null.</summary>
        public Interaction Find(string id)
        {
            if (interactions == null) return null;
            foreach (Interaction i in interactions) if (i != null && i.id == id) return i;
            return null;
        }

        /// <summary>The number with this name in any interaction, or null.</summary>
        public Number FindNumber(string name)
        {
            if (interactions == null) return null;
            foreach (Interaction i in interactions)
                if (i != null && i.numbers != null)
                    foreach (Number n in i.numbers) if (n != null && n.name == name) return n;
            return null;
        }

        /// <summary>Parses the JSON text; null on error (logged).</summary>
        public static StreetData Parse(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            try { return JsonUtility.FromJson<StreetData>(json); }
            catch (Exception e) { HLLog.Exception("street_interactions.json cannot be parsed", e); return null; }
        }

        /// <summary>Loads the imported copy from Resources; null when missing.</summary>
        public static StreetData Load()
        {
            TextAsset text = Resources.Load<TextAsset>(ResourcePath);
            if (text == null) { HLLog.Warn("EDU-3: " + ResourcePath + ".json missing (run BuildAll)"); return null; }
            return Parse(text.text);
        }
    }
}
