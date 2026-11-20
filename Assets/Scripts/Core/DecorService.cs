using System.Collections.Generic;
using HL.Contracts;
using UnityEngine;

namespace HL.Core
{
    /// <summary>
    /// Room décor scores −10…+10 (spec 5.5) from item décor values, finishes, light and clutter. The score feeds the
    /// "Lovely room" (≥ +2) and "Filthy surroundings" (≤ −3) moodlets. Publishes <see cref="RoomDecorChanged"/>.
    /// </summary>
    public sealed class DecorService : IDecorService
    {
        private readonly IEventHub hub;
        private readonly Dictionary<int, float> scores = new Dictionary<int, float>(8);

        /// <summary>Creates an empty service.</summary>
        public DecorService(IEventHub hub) { this.hub = hub; }

        /// <summary>
        /// Score of a room: (Σ item décor + finish décor) per 10 m² × 0.5 (area at least 6 m²), +1 for one light, +1.5 for two
        /// or more, −1 without light, −1.5 per clutter object; clamped to −10…+10 and rounded to 0.1.
        /// </summary>
        public static float Compute(RoomDecorInput input)
        {
            if (input == null) return 0f;
            int points = input.FinishDecor;
            for (int i = 0; i < input.ItemDecor.Count; i++) points += input.ItemDecor[i];
            float area = Mathf.Max(Balance.DecorMinArea, float.IsNaN(input.AreaM2) ? 0f : input.AreaM2);
            float density = points / area * 10f;
            float score = density * Balance.DecorDensityFactor;
            if (input.LightCount <= 0) score -= Balance.DecorNoLightPenalty;
            else if (input.LightCount == 1) score += Balance.DecorOneLightBonus;
            else score += Balance.DecorTwoLightBonus;
            score -= Mathf.Max(0, input.ClutterCount) * Balance.DecorClutterPenalty;
            score = Mathf.Clamp(score, Balance.DecorMin, Balance.DecorMax);
            return Mathf.Round(score * 10f) / 10f;
        }

        /// <inheritdoc/>
        public void SetRoom(int roomId, RoomDecorInput input)
        {
            if (input == null) { HLLog.Warn("Decor.SetRoom(" + roomId + ") without input; room forgotten"); scores.Remove(roomId); Publish(roomId, 0f); return; }
            float score = Compute(input);
            scores[roomId] = score;
            Publish(roomId, score);
        }

        /// <inheritdoc/>
        public float GetScore(int roomId)
        {
            float s;
            return scores.TryGetValue(roomId, out s) ? s : 0f;
        }

        /// <summary>True when the room was reported.</summary>
        public bool HasRoom(int roomId) { return scores.ContainsKey(roomId); }

        /// <inheritdoc/>
        public void Clear() { scores.Clear(); }

        /// <summary>Value of the "Lovely room" moodlet for a score (0 = none): +2…+10.</summary>
        public static int LovelyValue(float score)
        {
            if (score < Balance.LovelyRoomMinScore) return 0;
            return Mathf.Clamp(Mathf.FloorToInt(score), 2, 10);
        }

        /// <summary>Value of the "Filthy surroundings" moodlet for a score (0 = none): −3…−10.</summary>
        public static int FilthyValue(float score)
        {
            if (score > Balance.FilthyRoomMaxScore) return 0;
            return Mathf.Clamp(Mathf.CeilToInt(score), -10, -3);
        }

        private void Publish(int roomId, float score)
        {
            if (hub != null) hub.Publish(new RoomDecorChanged(roomId, score));
        }
    }
}
