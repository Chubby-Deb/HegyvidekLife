using System.Collections.Generic;
using HL.Contracts;
using HL.Core;
using UnityEngine;

namespace HL.Tests.EditMode.Core
{
    /// <summary>Shared helpers for the HL.Core EditMode tests: a simulation with a known roster and simple smart objects.</summary>
    internal static class CoreTestKit
    {
        /// <summary>A new simulation with its own hub, started with the given roster. Household autonomy off unless asked.</summary>
        public static Simulation NewSim(int seed = 1, int household = 2, int neighbours = 0, bool householdAutonomy = false)
        {
            var sim = new Simulation(new EventHub());
            sim.NewGame(new NewGameConfig { Seed = seed, HouseholdCount = household, NeighbourCount = neighbours });
            sim.HouseholdAutonomy = householdAutonomy;
            return sim;
        }

        /// <summary>The same simulation built on a caller-provided hub (to listen to events).</summary>
        public static Simulation NewSim(EventHub hub, int seed = 1, int household = 2, int neighbours = 0, bool householdAutonomy = false)
        {
            var sim = new Simulation(hub);
            sim.NewGame(new NewGameConfig { Seed = seed, HouseholdCount = household, NeighbourCount = neighbours });
            sim.HouseholdAutonomy = householdAutonomy;
            return sim;
        }

        public static Resident R(Simulation sim, int id) { return sim.ResidentsImpl.Find(id); }

        /// <summary>Sets every need (heat included) to one value without publishing.</summary>
        public static void SetAllNeeds(Resident r, float value)
        {
            for (int i = 0; i < GameConstants.NeedCount; i++) r.Needs[i] = value;
            r.RecomputeMood(false);
        }

        public static void SetTraits(Resident r, params Trait[] traits)
        {
            r.SetTraits(new List<Trait>(traits));
        }

        /// <summary>Registers a smart object of a kind with one slot per given count at a position.</summary>
        public static SmartObject AddObject(Simulation sim, SmartObjectKind kind, Vector3 position, SunExposure exposure = SunExposure.Indoors,
            int slots = 1, int roomId = -1)
        {
            var arr = new SmartSlot[slots];
            for (int i = 0; i < slots; i++)
                arr[i] = new SmartSlot { ApproachPosition = position + new Vector3(i, 0f, 1f), UsePosition = position + new Vector3(i, 0f, 0f), Posture = Posture.Sitting };
            var so = new SmartObject { Kind = kind, DisplayName = kind.ToString(), Position = position, Exposure = exposure, RoomId = roomId, Slots = arr };
            sim.SmartObjects.Register(so);
            return so;
        }

        /// <summary>Plays the M3 part of a UseObject action: begin, reserve, arrive, perform.</summary>
        public static ActionItem StartUsing(Simulation sim, Resident r, SmartObject so, string interactionId, ActionSource source = ActionSource.Player)
        {
            ActionItem item = r.Enqueue(ActionRequest.Use(so.Id, interactionId, source));
            if (item == null) return null;
            r.BeginNextAction();
            so.ReserveSlot(r.Id, r.Position);
            r.BeginPerforming();
            return item;
        }

        /// <summary>Advances the simulation in one-minute ticks (as the runner would at speed 1 for that many seconds).</summary>
        public static void Run(Simulation sim, float minutes)
        {
            while (minutes > 0f)
            {
                float step = minutes < 1f ? minutes : 1f;
                sim.Tick(step);
                minutes -= step;
            }
        }

        /// <summary>Moves the clock to the next given hour of day (no residents affected beyond normal ticking).</summary>
        public static void RunUntilHour(Simulation sim, float hour)
        {
            float now = sim.Clock.HourOfDay;
            float delta = hour - now;
            if (delta < 0f) delta += 24f;
            Run(sim, delta * 60f);
        }

        /// <summary>Two residents standing 1 m apart, both placed.</summary>
        public static void PlaceTogether(Resident a, Resident b)
        {
            a.SetPosition(new Vector3(0f, 0f, 0f), 90f);
            b.SetPosition(new Vector3(1f, 0f, 0f), 270f);
        }
    }
}
