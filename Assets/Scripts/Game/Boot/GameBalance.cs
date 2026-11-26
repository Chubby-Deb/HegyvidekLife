using System;
using HL.Contracts;
using UnityEngine;

namespace HL.Game.Boot
{
    /// <summary>
    /// Tunable game numbers kept as data (Resources/HL/balance.json), so a balance change needs no code change.
    /// Missing or broken file = the <see cref="GameConstants"/> fallbacks.
    /// </summary>
    [Serializable]
    public sealed class GameBalance
    {
        /// <summary>Resources path of the data file (without extension).</summary>
        public const string ResourcePath = "HL/balance";

        /// <summary>Household money at the start of a new game, in Ft.</summary>
        public int startMoney = GameConstants.StartMoney;
        /// <summary>Where the numbers come from (owner request or card id).</summary>
        public string source = "";

        private static GameBalance current;

        /// <summary>The loaded balance (loaded once).</summary>
        public static GameBalance Current { get { if (current == null) current = Load(); return current; } }

        /// <summary>Reads the data file again.</summary>
        public static GameBalance Load()
        {
            var b = new GameBalance();
            TextAsset text = Resources.Load<TextAsset>(ResourcePath);
            if (text == null) { HLLog.Warn("balance: " + ResourcePath + ".json missing; using GameConstants"); return b; }
            try { JsonUtility.FromJsonOverwrite(text.text, b); }
            catch (Exception e) { HLLog.Exception("balance: " + ResourcePath + ".json is broken; using GameConstants", e); return new GameBalance(); }
            if (b.startMoney < 0) { HLLog.Warn("balance: negative startMoney " + b.startMoney + "; using GameConstants"); b.startMoney = GameConstants.StartMoney; }
            return b;
        }
    }
}
