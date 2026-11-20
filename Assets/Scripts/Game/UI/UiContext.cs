using HL.Contracts;
using UnityEngine;

namespace HL.Game.UI
{
    /// <summary>
    /// What every HUD panel shares: the element kit, the modal tracker and lazily resolved services (each getter retries
    /// <see cref="Services.TryGet{T}"/> until the service exists, so panels survive missing or late modules). Created by
    /// <see cref="UIRoot"/>.
    /// </summary>
    public sealed class UiContext
    {
        /// <summary>Element factory.</summary>
        public readonly UiKit Kit;
        /// <summary>Modal tracker (input blocks, clock hold).</summary>
        public readonly UiModals Modals;
        /// <summary>The UI root (panel lookup, Escape routing).</summary>
        public readonly UIRoot Root;

        private IClock clock;
        private IWeatherService weather;
        private IEconomy economy;
        private IResidentRegistry residents;
        private IRelationshipService relationships;
        private ISelectionService selection;
        private IInteractionMenu menu;
        private ICatalogue catalogue;
        private IBuildService build;
        private IHomeService home;
        private ISettingsService settings;
        private ISaveService saves;
        private IGameFlow flow;
        private IIconService icons;
        private ICameraRig cameraRig;
        private IInputService input;
        private IDecorService decor;
        private BuildServiceExtras buildExtras;

        /// <summary>Creates the context.</summary>
        public UiContext(UiKit kit, UiModals modals, UIRoot root)
        {
            Kit = kit;
            Modals = modals;
            Root = root;
        }

        private static T Get<T>(ref T cache) where T : class
        {
            if (cache == null) Services.TryGet(out cache);
            return cache;
        }

        /// <summary>Game clock, or null.</summary>
        public IClock Clock { get { return Get(ref clock); } }
        /// <summary>Weather, or null.</summary>
        public IWeatherService Weather { get { return Get(ref weather); } }
        /// <summary>Money, or null.</summary>
        public IEconomy Economy { get { return Get(ref economy); } }
        /// <summary>Residents, or null.</summary>
        public IResidentRegistry Residents { get { return Get(ref residents); } }
        /// <summary>Relationships, or null.</summary>
        public IRelationshipService Relationships { get { return Get(ref relationships); } }
        /// <summary>Selection, or null.</summary>
        public ISelectionService Selection { get { return Get(ref selection); } }
        /// <summary>Context-menu option builder, or null.</summary>
        public IInteractionMenu Menu { get { return Get(ref menu); } }
        /// <summary>Catalogue, or null.</summary>
        public ICatalogue Catalogue { get { return Get(ref catalogue); } }
        /// <summary>Build service, or null.</summary>
        public IBuildService Build { get { return Get(ref build); } }
        /// <summary>Home, or null.</summary>
        public IHomeService Home { get { return Get(ref home); } }
        /// <summary>Settings, or null.</summary>
        public ISettingsService Settings { get { return Get(ref settings); } }
        /// <summary>Saves, or null.</summary>
        public ISaveService Saves { get { return Get(ref saves); } }
        /// <summary>Game flow, or null.</summary>
        public IGameFlow Flow { get { return Get(ref flow); } }
        /// <summary>Icons, or null.</summary>
        public IIconService Icons { get { return Get(ref icons); } }
        /// <summary>Camera, or null.</summary>
        public ICameraRig Camera { get { return Get(ref cameraRig); } }
        /// <summary>Pointer state, or null.</summary>
        public IInputService Input { get { return Get(ref input); } }
        /// <summary>Décor scores, or null.</summary>
        public IDecorService Decor { get { return Get(ref decor); } }

        /// <summary>Optional build-service members (bound once the build service exists).</summary>
        public BuildServiceExtras BuildExtras
        {
            get
            {
                if (buildExtras == null && Build != null) buildExtras = new BuildServiceExtras(build);
                return buildExtras;
            }
        }

        /// <summary>The selected resident, or null.</summary>
        public IResident Selected
        {
            get
            {
                var s = Selection;
                return s != null ? s.Selected : null;
            }
        }

        /// <summary>True while build mode is on.</summary>
        public bool IsBuildMode
        {
            get
            {
                var b = Build;
                return b != null && b.IsActive;
            }
        }

        /// <summary>Icon sprite through M4's icon service, or null when the service is missing.</summary>
        public Sprite Icon(string iconKey)
        {
            if (string.IsNullOrEmpty(iconKey)) return null;
            var service = Icons;
            return service != null ? service.GetSprite(iconKey) : null;
        }

        /// <summary>Plays a UI sound.</summary>
        public void Play(UiSound sound)
        {
            if (Kit.Audio != null) Kit.Audio.Play(sound);
        }

        /// <summary>Posts a line to the notification feed (through the event hub, so other listeners see it too).</summary>
        public void Notify(string text, NotificationKind kind, string iconKey = null, int residentId = 0)
        {
            Services.Events.Publish(new NotificationPosted(text, kind, iconKey, residentId));
        }

        /// <summary>Selects a resident and glides the camera to them (household list, notifications, relationships).</summary>
        public void SelectAndFocus(int residentId)
        {
            var sel = Selection;
            var reg = Residents;
            if (sel == null || reg == null) return;
            var r = reg.Get(residentId);
            if (r == null || r.IsAway) return;
            sel.Select(residentId);
            var cam = Camera;
            if (cam != null && r.HasPosition) cam.FocusOn(r.Position, -1f, false);
        }
    }
}
