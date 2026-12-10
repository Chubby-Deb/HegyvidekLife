using System;
using System.Globalization;
using System.Text.RegularExpressions;
using HL.Contracts;
using UnityEngine;

namespace HL.Game.Neighbours
{
    /// <summary>
    /// team/mechanics-npc/neighbour_situations.json (EDU-2 §5), imported to Resources. JsonUtility cannot read the balance
    /// dictionaries (moodlets by name, trait bonuses), so those are read from the raw text by <see cref="ReadBalance"/>.
    /// </summary>
    [Serializable]
    public sealed class NeighbourData
    {
        /// <summary>Resources path of the imported copy.</summary>
        public const string ResourcePath = "HL/neighbour_situations";

        [Serializable] public sealed class Lines { public string[] ask, help_done, invite_yes, invite_no, remember, wish_met, wish_broken; }
        [Serializable] public sealed class Wish { public string interactionId, targetPlot, condition; }
        [Serializable] public sealed class Readout { public string quantity, rule, cardId, label_hu; }
        [Serializable] public sealed class Keeps { public string after; public int relationshipMin; }
        [Serializable]
        public sealed class Situation
        {
            public string id, requiresTrait, scheme;
            public Wish wish;
            public string[] conflictsWith, cards;
            public Lines lines_hu;
            public Readout hoverReadout;
            public Keeps keepsCollecting;
            public string[] owns;

            /// <summary>Whether the neighbour keeps their plot's fruit collected themselves after a Help (no scheme).</summary>
            public bool KeepsCollecting { get { return keepsCollecting != null && !string.IsNullOrEmpty(keepsCollecting.after); } }
        }
        [Serializable] public sealed class Switches { public string O1, O3; }

        public int version;
        public Switches switches;
        public Situation[] situations = new Situation[0];

        /// <summary>Balance read from the raw text (game balance, never shown).</summary>
        [NonSerialized] public float AskRelationship = 3f, HelpRelationship = 10f, WishMetRelationship = 5f;
        [NonSerialized] public int HelpedValue = 8, FinallyValue = 10, BotheredValue = -6;
        [NonSerialized] public float HelpedHours = 6f;
        [NonSerialized] public float AcceptBase = 0.35f, AcceptRelWeight = 0.5f, AcceptMin = 0.05f, AcceptMax = 0.95f;
        [NonSerialized] public float GreenThumbBonus = 0.2f, NeatKertembenBonus = -0.2f;

        /// <summary>A situation by id, or null.</summary>
        public Situation Find(string id)
        {
            if (situations == null) return null;
            foreach (Situation s in situations) if (s != null && s.id == id) return s;
            return null;
        }

        /// <summary>Whether only the Green Office partner may invite (switch O1 = A).</summary>
        public bool InviteNeedsGreenOffice { get { return switches == null || switches.O1 != "B"; } }

        /// <summary>Parses the JSON text; null on error (logged).</summary>
        public static NeighbourData Parse(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            try
            {
                NeighbourData d = JsonUtility.FromJson<NeighbourData>(json);
                if (d != null) d.ReadBalance(json);
                return d;
            }
            catch (Exception e) { HLLog.Exception("neighbour_situations.json cannot be parsed", e); return null; }
        }

        /// <summary>Loads the imported copy; null when missing (one warning; neighbours behave as before).</summary>
        public static NeighbourData Load()
        {
            TextAsset text = Resources.Load<TextAsset>(ResourcePath);
            if (text == null) { HLLog.Warn("EDU-2: " + ResourcePath + ".json missing (run BuildAll); neighbours have no situations"); return null; }
            return Parse(text.text);
        }

        private void ReadBalance(string json)
        {
            AskRelationship = Num(json, "\"askRelationship\"", AskRelationship);
            HelpRelationship = Num(json, "\"helpRelationship\"", HelpRelationship);
            WishMetRelationship = Num(json, "\"wishMetRelationship\"", WishMetRelationship);
            HelpedValue = Mathf.RoundToInt(Num(json, "\"Segítettünk egymásnak\"\\s*:\\s*\\{\\s*\"value\"", HelpedValue));
            HelpedHours = Num(json, "\"Segítettünk egymásnak\"\\s*:\\s*\\{[^}]*\"hours\"", HelpedHours);
            FinallyValue = Mathf.RoundToInt(Num(json, "\"Végre!\"\\s*:\\s*\\{\\s*\"value\"", FinallyValue));
            BotheredValue = Mathf.RoundToInt(Num(json, "\"Bosszant\"\\s*:\\s*\\{\\s*\"value\"", BotheredValue));
            AcceptBase = Num(json, "\"base\"", AcceptBase);
            AcceptRelWeight = Num(json, "\"relWeight\"", AcceptRelWeight);
            AcceptMin = Num(json, "\"accept\"[^}]*?\"min\"", AcceptMin);
            AcceptMax = Num(json, "\"accept\"[^}]*?\"max\"", AcceptMax);
            GreenThumbBonus = Num(json, "\"GreenThumb\"", GreenThumbBonus);
            NeatKertembenBonus = Num(json, "\"Neat:kertemben\"", NeatKertembenBonus);
        }

        private static float Num(string json, string keyPattern, float fallback)
        {
            Match m = Regex.Match(json, keyPattern + "\\s*:\\s*(-?[0-9]+(?:\\.[0-9]+)?)", RegexOptions.Singleline);
            if (!m.Success) return fallback;
            float v;
            return float.TryParse(m.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : fallback;
        }
    }
}
