using System.Collections.Generic;
using HL.Contracts;
using UnityEngine;

namespace HL.Core
{
    /// <summary>
    /// Utility AI (spec 5.2). Scores every advertisement — each available interaction of each smart object, and a chat
    /// with each reachable resident — as Σ needDeficit × advertised gain × trait weight − distance cost, then picks
    /// probabilistically among the top 3 (score², candidates below half the best dropped). Environmental heat counts as a
    /// gain: moving from sun to a shaded seat or indoors avoids the sun loss and adds the shade/indoor recovery. Critical
    /// needs (&lt; 15) are handled by a deterministic best pick restricted to that need. Allocation-free after warm-up.
    /// </summary>
    internal sealed class Autonomy
    {
        internal struct Candidate
        {
            public float Score;
            public ActionKind Kind;
            public int SmartObjectId;
            public string InteractionId;
            public int TargetResidentId;
        }

        private readonly Simulation sim;
        private readonly Candidate[] top = new Candidate[3];
        private int topCount;
        private readonly Dictionary<int, int> claims = new Dictionary<int, int>(64);

        internal Autonomy(Simulation sim) { this.sim = sim; }

        /// <summary>
        /// Chooses an action for the resident. <paramref name="onlyNeed"/> ≥ 0 restricts to advertisements that restore that
        /// need and picks the best deterministically. Returns false when nothing is worth doing.
        /// </summary>
        internal bool Choose(Resident r, int onlyNeed, out ActionRequest request)
        {
            request = default(ActionRequest);
            topCount = 0;
            BuildClaims(r);
            double now = sim.ClockImpl.TotalMinutes;

            IReadOnlyList<SmartObject> objects = sim.SmartObjectsImpl.All;
            for (int i = 0; i < objects.Count; i++)
            {
                SmartObject so = objects[i];
                if (!Usable(r, so)) continue;
                if (r.RecentlyFailed(so.Id, 0, now)) continue; // just failed to reach it: try something else for a while
                if (r.HasPosition && (so.Position - r.Position).sqrMagnitude > Balance.ObjectSearchRadius * Balance.ObjectSearchRadius) continue;
                if (!r.IsHousehold && so.RoomId < 0 && r.HomePosition.sqrMagnitude > 1e-6f
                    && (so.Position - r.HomePosition).sqrMagnitude > Balance.NeighbourHomeRadius * Balance.NeighbourHomeRadius) continue;
                string[] ids = so.Interactions;
                if (ids == null) continue;
                for (int k = 0; k < ids.Length; k++)
                {
                    InteractionDef def = sim.Library.Get(ids[k]);
                    if (def == null || !def.AllowAutonomy || !so.IsAvailable(def.Id)) continue;
                    if (!r.IsHousehold && so.RoomId >= 0 && !sim.Library.GuestAllowed(def.Id)) continue; // guests: no bed, bath or shower
                    if (r.IsHousehold && def.Cost > 0 && !sim.EconomyImpl.CanAfford(def.Cost)) continue;
                    float s = ScoreInteraction(r, so, def, onlyNeed);
                    if (s > 0f) Offer(new Candidate { Score = s, Kind = ActionKind.UseObject, SmartObjectId = so.Id, InteractionId = def.Id });
                }
            }

            if (onlyNeed < 0 || onlyNeed == (int)NeedType.Social)
            {
                List<Resident> all = sim.ResidentsImpl.AllList;
                for (int i = 0; i < all.Count; i++)
                {
                    float s = ScoreChat(r, all[i]);
                    if (s > 0f) Offer(new Candidate { Score = s, Kind = ActionKind.Social, TargetResidentId = all[i].Id });
                }
            }

            if (topCount == 0) return false;
            float best = top[0].Score;
            if (onlyNeed < 0 && best < Balance.MinUsefulScore) return false;

            int chosen = 0;
            if (onlyNeed < 0)
            {
                float sum = 0f;
                int n = 0;
                for (int i = 0; i < topCount; i++)
                {
                    if (top[i].Score < best * Balance.TopPickRelativeCutoff) break;
                    sum += top[i].Score * top[i].Score;
                    n++;
                }
                float pick = sim.Rng.Range(0f, sum);
                for (int i = 0; i < n; i++)
                {
                    pick -= top[i].Score * top[i].Score;
                    if (pick < 0f) { chosen = i; break; }
                    chosen = i;
                }
            }

            // the scene's NavMesh gate (ObjectGates): never send a resident to an object it cannot walk to
            if (!Reachable(r, top[chosen], now))
            {
                chosen = -1;
                for (int i = 0; i < topCount; i++)
                {
                    if (onlyNeed < 0 && top[i].Score < best * Balance.TopPickRelativeCutoff) break;
                    if (Reachable(r, top[i], now)) { chosen = i; break; }
                }
                if (chosen < 0) return false;
            }

            Candidate c = top[chosen];
            if (c.Kind == ActionKind.UseObject) request = ActionRequest.Use(c.SmartObjectId, c.InteractionId, ActionSource.Autonomy);
            else request = ActionRequest.Talk(c.TargetResidentId, ChatKind(r, c.TargetResidentId), ActionSource.Autonomy);
            return true;
        }

        private bool Reachable(Resident r, Candidate c, double now)
        {
            if (c.Kind != ActionKind.UseObject) return true;
            SmartObject so = sim.SmartObjectsImpl.Get(c.SmartObjectId);
            if (so == null || ObjectGates.Reachable(r.Id, so)) return true;
            r.RememberUnreachable(so.Id, now);
            return false;
        }

        /// <summary>Top candidate count of the last <see cref="Choose"/> (tests).</summary>
        internal int LastCandidateCount { get { return topCount; } }
        /// <summary>Top candidates of the last <see cref="Choose"/>, best first (tests).</summary>
        internal Candidate LastCandidate(int i) { return top[i]; }

        private void Offer(Candidate c)
        {
            int pos = topCount;
            while (pos > 0 && top[pos - 1].Score < c.Score) pos--;
            if (pos >= top.Length) return;
            int last = topCount < top.Length ? topCount : top.Length - 1;
            for (int i = last; i > pos; i--) top[i] = top[i - 1];
            top[pos] = c;
            if (topCount < top.Length) topCount++;
        }

        private void BuildClaims(Resident self)
        {
            claims.Clear();
            List<Resident> all = sim.ResidentsImpl.AllList;
            for (int i = 0; i < all.Count; i++)
            {
                Resident o = all[i];
                if (o == self) continue;
                IReadOnlyList<ActionItem> q = o.Queue;
                for (int k = 0; k < q.Count; k++)
                {
                    ActionItem item = q[k];
                    if (item.Request.Kind != ActionKind.UseObject) continue;
                    if (item.State != ActionState.Queued && item.State != ActionState.Moving) continue; // performing ones hold a slot already
                    if (item.State == ActionState.Moving)
                    {
                        SmartObject target = sim.SmartObjectsImpl.Get(item.Request.SmartObjectId);
                        if (target != null && target.SlotOf(o.Id) >= 0) continue; // walking there with a reserved slot: FreeSlotCount already excludes it
                    }
                    int n;
                    claims.TryGetValue(item.Request.SmartObjectId, out n);
                    claims[item.Request.SmartObjectId] = n + 1;
                }
            }
        }

        private bool Usable(Resident r, SmartObject so)
        {
            if (so.Slots == null || so.Slots.Length == 0) return false;
            if (!r.IsHousehold && so.RoomId >= 0 && r.RoomId < 0) return false; // neighbours use the flat only as guests
            if (so.SlotOf(r.Id) >= 0) return true;
            int claimed;
            claims.TryGetValue(so.Id, out claimed);
            return so.FreeSlotCount - claimed > 0;
        }

        /// <summary>Utility of one interaction of one object for the resident (≤ 0 = not worth it / not for that need).</summary>
        internal float ScoreInteraction(Resident r, SmartObject so, InteractionDef def, int onlyNeed)
        {
            float[] needs = r.Needs;
            float utility = 0f;
            bool addresses = false;
            if (def.Gains != null)
            {
                for (int g = 0; g < def.Gains.Length; g++)
                {
                    NeedDelta d = def.Gains[g];
                    if (d.Amount <= 0f) continue;
                    float deficit = 100f - needs[(int)d.Need];
                    if (deficit <= 0.5f) continue;
                    utility += deficit / 100f * Mathf.Min(d.Amount, deficit) * TraitTable.NeedWeight(r.Traits, d.Need);
                    if ((int)d.Need == onlyNeed) addresses = true;
                }
            }

            float heatGain = HeatImprovement(r, so.Exposure, def.DurationMinutes);
            if (heatGain > 0f)
            {
                float deficit = 100f - needs[(int)NeedType.Heat];
                if (deficit > 0.5f)
                {
                    utility += deficit / 100f * Mathf.Min(heatGain, deficit) * TraitTable.NeedWeight(r.Traits, NeedType.Heat);
                    if (onlyNeed == (int)NeedType.Heat) addresses = true;
                }
            }

            if (onlyNeed >= 0 && !addresses) return 0f;
            if (utility <= 0f) return 0f;
            utility *= TraitTable.InteractionWeight(r.Traits, def.Id);
            if (def.IsSleep && r.IsNightOwl)
            {
                float h = sim.ClockImpl.HourOfDay;
                if (h >= 19f) utility *= 0.5f;
            }
            if (r.HasPosition) utility -= (so.Position - r.Position).magnitude * Balance.DistanceCostPerMetre;
            return utility;
        }

        /// <summary>Heat comfort gained over the assumed stay by being at a place with that exposure instead of where the resident is.</summary>
        internal float HeatImprovement(Resident r, SunExposure placeExposure, float durationMinutes)
        {
            float minutes = Mathf.Min(durationMinutes > 0f ? durationMinutes : Balance.ShadeAdvertMinutes, Balance.ShadeAdvertMinutes);
            IWeatherService w = sim.WeatherImpl;
            float here = HeatMath.HeatRatePerMinute(r.Exposure, w.TemperatureC, w.IsSunUp, r.IsHeatSensitive);
            float there = HeatMath.HeatRatePerMinute(placeExposure, w.TemperatureC, w.IsSunUp, r.IsHeatSensitive);
            return Mathf.Max(0f, (there - here) * minutes);
        }

        /// <summary>Utility of walking over for a chat (0 when the other cannot be approached).</summary>
        internal float ScoreChat(Resident r, Resident other)
        {
            if (other == r || other.IsAway || other.IsAsleep || !other.HasPosition || !r.HasPosition) return 0f;
            if (!r.IsHousehold && other.IsHousehold && other.RoomId >= 0 && r.RoomId < 0) return 0f; // no barging into the flat
            float distance = (other.Position - r.Position).magnitude;
            if (distance > Balance.SocialSearchRadius) return 0f;
            if (r.RecentlyFailed(0, other.Id, sim.ClockImpl.TotalMinutes)) return 0f;
            ActionItem current = other.CurrentAction;
            if (current != null && current.Request.Source == ActionSource.Player && current.Request.Kind != ActionKind.Social) return 0f;
            if (other.ConversationId != 0)
            {
                ConversationInfo info = sim.ConversationsImpl.Get(other.ConversationId);
                if (info != null && info.ParticipantIds.Count >= GameConstants.ConversationMaxParticipants) return 0f;
            }
            float deficit = 100f - r.Needs[(int)NeedType.Social];
            if (deficit <= 0.5f) return 0f;
            float relationship = sim.RelationshipsImpl.Get(r.Id, other.Id);
            float relFactor = relationship < -30f ? 0.3f : 1f + relationship / 200f;
            float utility = deficit / 100f * Mathf.Min(Balance.SocialAdvertGain, deficit) * TraitTable.NeedWeight(r.Traits, NeedType.Social)
                            * TraitTable.ChatEagerness(r.Traits) * relFactor;
            if (r.HasTrait(Trait.Chatty))
            {
                float funDeficit = 100f - r.Needs[(int)NeedType.Fun];
                utility += funDeficit / 100f * Mathf.Min(Balance.SocialAdvertFunChatty, funDeficit);
            }
            if (other.ConversationId != 0) utility *= 1.1f; // joining a group is easy
            utility -= distance * Balance.DistanceCostPerMetre;
            return utility;
        }

        private SocialKind ChatKind(Resident r, int targetId)
        {
            float relationship = sim.RelationshipsImpl.Get(r.Id, targetId);
            if (r.HasTrait(Trait.Cheerful) && sim.Rng.Chance(0.25f)) return SocialKind.TellJoke;
            if (relationship >= 40f && sim.Rng.Chance(0.15f)) return SocialKind.Compliment;
            if (sim.WeatherImpl.TemperatureC > 30f && (r.HasTrait(Trait.Grumpy) || r.HasTrait(Trait.HeatSensitive)) && sim.Rng.Chance(0.3f))
                return SocialKind.ComplainAboutHeat;
            if (relationship >= 10f && sim.Rng.Chance(0.15f)) return SocialKind.AskAboutDay;
            return SocialKind.Chat;
        }

        /// <summary>True when the action helps with the need (critical pre-emption leaves such actions alone).</summary>
        internal bool Addresses(Resident r, ActionItem item, NeedType need)
        {
            if (item == null) return false;
            switch (item.Request.Kind)
            {
                case ActionKind.Social:
                    return need == NeedType.Social;
                case ActionKind.UseObject:
                {
                    InteractionDef def = sim.Library.Get(item.Request.InteractionId);
                    if (def == null) return false;
                    if (def.Gains != null)
                    {
                        for (int i = 0; i < def.Gains.Length; i++) if (def.Gains[i].Need == need && def.Gains[i].Amount > 0f) return true;
                    }
                    if (need == NeedType.Heat)
                    {
                        SmartObject so = sim.SmartObjectsImpl.Get(item.Request.SmartObjectId);
                        if (so != null && HeatImprovement(r, so.Exposure, def.DurationMinutes) > 0f) return true;
                        if (so != null && so.Exposure != SunExposure.Sun && r.Exposure == so.Exposure) return true; // already there
                    }
                    return false;
                }
                case ActionKind.GoHome:
                case ActionKind.VisitHome:
                    return need == NeedType.Heat;
                default:
                    return false;
            }
        }
    }
}
