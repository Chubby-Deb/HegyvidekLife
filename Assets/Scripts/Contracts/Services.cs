using System;
using System.Collections.Generic;
using UnityEngine;

namespace HL.Contracts
{
    /// <summary>
    /// Logging helper that adds the mandatory "[HL] " prefix (spec rule 2.6).
    /// Implemented here (ARCH). Called by every module instead of Debug.Log.
    /// </summary>
    public static class HLLog
    {
        /// <summary>Prefix required on every log line of the game.</summary>
        public const string Prefix = "[HL] ";

        /// <summary>Logs an informational line. Called by any module.</summary>
        public static void Info(string message) { Debug.Log(Prefix + message); }

        /// <summary>Logs a warning. Called by any module.</summary>
        public static void Warn(string message) { Debug.LogWarning(Prefix + message); }

        /// <summary>Logs an error. Called by any module; an error never replaces listing the gap in the state file.</summary>
        public static void Error(string message) { Debug.LogError(Prefix + message); }

        /// <summary>Logs an exception with context. Called by any module that catches one.</summary>
        public static void Exception(string context, Exception exception)
        {
            Debug.LogError(Prefix + context + ": " + exception);
        }
    }

    /// <summary>
    /// Typed publish/subscribe hub. All cross-module notifications are structs declared in Events.cs.
    /// Implemented by <see cref="EventHub"/> (ARCH). Obtained through <see cref="Services.Events"/>.
    /// Called by every module: subscribe in OnEnable/Start, unsubscribe in OnDisable/OnDestroy.
    /// </summary>
    public interface IEventHub
    {
        /// <summary>Adds a handler for events of type T. Adding the same delegate twice is ignored.</summary>
        void Subscribe<T>(Action<T> handler);

        /// <summary>Removes a handler added with Subscribe. Unknown handlers are ignored.</summary>
        void Unsubscribe<T>(Action<T> handler);

        /// <summary>Delivers the event synchronously to every handler, in subscription order. A throwing handler is logged and skipped.</summary>
        void Publish<T>(T evt);

        /// <summary>Removes every handler. Called only by M9 (bootstrap teardown) and by tests.</summary>
        void Clear();
    }

    /// <summary>
    /// Default <see cref="IEventHub"/>. Allocation-free on Publish; handlers may subscribe or unsubscribe while an event is delivered.
    /// Created by <see cref="Services.Events"/> on first use or by M9's bootstrap; M1 receives it in its constructor.
    /// </summary>
    public sealed class EventHub : IEventHub
    {
        private abstract class Channel { }

        private sealed class Channel<T> : Channel
        {
            public Action<T>[] Handlers = Array.Empty<Action<T>>();
        }

        private readonly Dictionary<Type, Channel> channels = new Dictionary<Type, Channel>();

        private Channel<T> GetChannel<T>(bool create)
        {
            Channel channel;
            if (channels.TryGetValue(typeof(T), out channel)) return (Channel<T>)channel;
            if (!create) return null;
            var made = new Channel<T>();
            channels[typeof(T)] = made;
            return made;
        }

        /// <inheritdoc/>
        public void Subscribe<T>(Action<T> handler)
        {
            if (handler == null) return;
            var channel = GetChannel<T>(true);
            var old = channel.Handlers;
            for (int i = 0; i < old.Length; i++) if (old[i] == handler) return;
            var next = new Action<T>[old.Length + 1];
            Array.Copy(old, next, old.Length);
            next[old.Length] = handler;
            channel.Handlers = next;
        }

        /// <inheritdoc/>
        public void Unsubscribe<T>(Action<T> handler)
        {
            if (handler == null) return;
            var channel = GetChannel<T>(false);
            if (channel == null) return;
            var old = channel.Handlers;
            int index = -1;
            for (int i = 0; i < old.Length; i++) if (old[i] == handler) { index = i; break; }
            if (index < 0) return;
            var next = new Action<T>[old.Length - 1];
            Array.Copy(old, 0, next, 0, index);
            Array.Copy(old, index + 1, next, index, old.Length - index - 1);
            channel.Handlers = next;
        }

        /// <inheritdoc/>
        public void Publish<T>(T evt)
        {
            var channel = GetChannel<T>(false);
            if (channel == null) return;
            var handlers = channel.Handlers; // copy-on-write array: safe against changes during delivery
            for (int i = 0; i < handlers.Length; i++)
            {
                try { handlers[i](evt); }
                catch (Exception e) { HLLog.Exception("event handler for " + typeof(T).Name + " failed", e); }
            }
        }

        /// <inheritdoc/>
        public void Clear() { channels.Clear(); }
    }

    /// <summary>
    /// The only global in the game: a tiny service registry keyed by contract interface.
    /// Rule: register your own services in Awake, resolve other modules' services in Start or later (cache them).
    /// Implemented here (ARCH). Called by every module in HL.Game; HL.Core never calls it (Core receives its hub by constructor).
    /// </summary>
    public static class Services
    {
        private static readonly Dictionary<Type, object> map = new Dictionary<Type, object>();

        /// <summary>Registers (or replaces) the implementation of contract T. Called by the owning module's root component in Awake.</summary>
        public static void Register<T>(T implementation) where T : class
        {
            if (implementation == null) { HLLog.Error("Services.Register<" + typeof(T).Name + "> called with null"); return; }
            map[typeof(T)] = implementation;
        }

        /// <summary>Returns the implementation of T or throws InvalidOperationException with a clear message. Call from Start or later.</summary>
        public static T Get<T>() where T : class
        {
            object found;
            if (map.TryGetValue(typeof(T), out found)) return (T)found;
            throw new InvalidOperationException(HLLog.Prefix + "service " + typeof(T).Name + " is not registered (register in Awake, resolve in Start)");
        }

        /// <summary>Returns false (and null) when T is not registered. Use for optional collaborators.</summary>
        public static bool TryGet<T>(out T service) where T : class
        {
            object found;
            if (map.TryGetValue(typeof(T), out found)) { service = (T)found; return true; }
            service = null;
            return false;
        }

        /// <summary>True when an implementation of T is registered.</summary>
        public static bool Has<T>() where T : class { return map.ContainsKey(typeof(T)); }

        /// <summary>Removes T if the registered instance is the given one. Called by the owning module in OnDestroy.</summary>
        public static void Unregister<T>(T implementation) where T : class
        {
            object found;
            if (map.TryGetValue(typeof(T), out found) && ReferenceEquals(found, implementation)) map.Remove(typeof(T));
        }

        /// <summary>Removes every service and the event hub. Called by M9's bootstrap first thing in Awake, and by tests in SetUp/TearDown.</summary>
        public static void Clear() { map.Clear(); }

        /// <summary>The shared event hub. Created and registered on first use, so it is always available.</summary>
        public static IEventHub Events
        {
            get
            {
                object found;
                if (map.TryGetValue(typeof(IEventHub), out found)) return (IEventHub)found;
                var hub = new EventHub();
                map[typeof(IEventHub)] = hub;
                return hub;
            }
        }

        /// <summary>
        /// Registers the simulation and every sub-service it exposes (IClock, IWeatherService, IEconomy, IResidentRegistry,
        /// ISmartObjectRegistry, IRelationshipService, IConversationService, IInteractionLibrary, IInteractionMenu, IDecorService).
        /// Called once by M9's GameBootstrap.Awake right after it constructs HL.Core.Simulation.
        /// </summary>
        public static void RegisterSimulation(ISimulation simulation)
        {
            if (simulation == null) { HLLog.Error("Services.RegisterSimulation called with null"); return; }
            Register<ISimulation>(simulation);
            Register<IClock>(simulation.Clock);
            Register<IWeatherService>(simulation.Weather);
            Register<IEconomy>(simulation.Economy);
            Register<IResidentRegistry>(simulation.Residents);
            Register<ISmartObjectRegistry>(simulation.SmartObjects);
            Register<IRelationshipService>(simulation.Relationships);
            Register<IConversationService>(simulation.Conversations);
            Register<IInteractionLibrary>(simulation.Interactions);
            Register<IInteractionMenu>(simulation.Menu);
            Register<IDecorService>(simulation.Decor);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay() { map.Clear(); }
    }
}
