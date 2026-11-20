using System;
using System.Collections.Generic;
using HL.Contracts;
using UnityEngine;

namespace HL.Game.UI
{
    /// <summary>
    /// Base of every HUD panel: built in code by <see cref="UIRoot"/> during Awake (<see cref="Init"/>), subscribes to
    /// events in Start through <see cref="On{T}"/> and unsubscribes automatically in OnDestroy.
    /// </summary>
    public abstract class UiPanel : MonoBehaviour
    {
        private readonly List<Action> unsubscribers = new List<Action>();

        /// <summary>Shared context.</summary>
        protected UiContext Ctx { get; private set; }

        /// <summary>Kit shortcut.</summary>
        protected UiKit Kit { get { return Ctx.Kit; } }

        /// <summary>Builds the panel's objects under <paramref name="canvas"/>.</summary>
        public void Init(UiContext context, RectTransform canvas)
        {
            Ctx = context;
            try { Build(canvas); }
            catch (Exception e) { HLLog.Exception("UI: building " + GetType().Name + " failed", e); }
        }

        /// <summary>Creates the objects (called once from <see cref="Init"/>).</summary>
        protected abstract void Build(RectTransform canvas);

        /// <summary>Subscribes a handler that is removed again in OnDestroy.</summary>
        protected void On<T>(Action<T> handler)
        {
            var hub = Services.Events;
            hub.Subscribe(handler);
            unsubscribers.Add(() => hub.Unsubscribe(handler));
        }

        /// <summary>Unsubscribes everything.</summary>
        protected virtual void OnDestroy()
        {
            for (int i = 0; i < unsubscribers.Count; i++) unsubscribers[i]();
            unsubscribers.Clear();
        }
    }
}
