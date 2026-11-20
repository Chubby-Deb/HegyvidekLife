using HL.Contracts;
using UnityEngine;
using UnityEngine.UI;

namespace HL.Game.UI
{
    /// <summary>
    /// Mode strip under the top bar (spec 5.6): Live / Build, Home view, and the three wall modes (up, cut-away, down).
    /// Buttons call <see cref="IBuildService.SetActive"/>, <see cref="IHomeService.SetHomeView"/> (+ <see cref="ICameraRig.FocusHome"/>)
    /// and <see cref="IHomeService.SetWallMode"/>; their highlight follows the matching events.
    /// </summary>
    public sealed class ModeButtons : UiPanel
    {
        private Button live;
        private Button build;
        private Button homeView;
        private readonly Button[] walls = new Button[3];
        private float pollTimer;

        /// <inheritdoc/>
        protected override void Build(RectTransform canvas)
        {
            var bg = Kit.Image(canvas, "ModeButtons", UiSprites.Panel, UiTheme.Panel, true);
            var rt = UiKit.Place((RectTransform)bg.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(UiTheme.Margin, -(UiTheme.Margin + UiTheme.TopBarHeight + 10f)), Vector2.zero);
            var fitter = bg.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            UiKit.Row(rt, 8f, TextAnchor.MiddleLeft, 8);

            live = Kit.TextButton(rt, "Live", "Live", UiSprites.ButtonGrey, UiTheme.Button, UiTheme.Text, UiTheme.BodySize, () => SetBuild(false));
            UiKit.Size(live, 104f, 46f);
            Kit.Tip(live, "Live mode: direct your household.");
            build = Kit.TextButton(rt, "Build", "Build", UiSprites.ButtonGrey, UiTheme.Button, UiTheme.Text, UiTheme.BodySize, () => SetBuild(true));
            UiKit.Size(build, 104f, 46f);
            Kit.Tip(build, "Build mode (B): buy, move and sell furniture, paint walls and floors. Time stops.");

            var gap = UiKit.Rect("Gap", rt);
            UiKit.Size(gap, 8f, 10f);

            homeView = Kit.TextButton(rt, "HomeView", "Home view", UiSprites.ButtonGrey, UiTheme.Button, UiTheme.Text, UiTheme.BodySize, ToggleHomeView);
            UiKit.Size(homeView, 140f, 46f);
            Kit.Tip(homeView, "Home view (F1 / Home): look inside the flat; the house shell is hidden.");

            string[] icons = { UiSprites.IconWallsUp, UiSprites.IconWallsCut, UiSprites.IconWallsDown };
            string[] tips = { "Walls up (V cycles)", "Walls cut away towards the camera (V cycles)", "Walls down (V cycles)" };
            for (int i = 0; i < 3; i++)
            {
                WallViewMode mode = (WallViewMode)i;
                walls[i] = Kit.IconButton(rt, "Walls" + mode, UiSprites.RoundGrey, UiTheme.Button, Kit.Sprite(icons[i]), UiTheme.Icon, 11f, () => SetWalls(mode));
                UiKit.Size(walls[i], 46f, 46f);
                Kit.Tip(walls[i], tips[i]);
            }
        }

        private void Start()
        {
            On<BuildModeChanged>(OnBuild);
            On<HomeViewChanged>(OnHomeView);
            On<WallModeChanged>(OnWallMode);
            Refresh();
        }

        private void OnBuild(BuildModeChanged e) { Refresh(); }
        private void OnHomeView(HomeViewChanged e) { Refresh(); }
        private void OnWallMode(WallModeChanged e) { Refresh(); }

        private void Update()
        {
            // Services of other modules may register late; re-check availability once a second.
            pollTimer -= Time.unscaledDeltaTime;
            if (pollTimer > 0f) return;
            pollTimer = 1f;
            Refresh();
        }

        private void SetBuild(bool on)
        {
            var b = Ctx.Build;
            if (b == null) { Ctx.Play(UiSound.Error); HLLog.Warn("UI: no IBuildService; build mode is unavailable"); return; }
            if (b.IsActive != on) b.SetActive(on);
            Refresh();
        }

        private void ToggleHomeView()
        {
            var home = Ctx.Home;
            if (home == null) { Ctx.Play(UiSound.Error); HLLog.Warn("UI: no IHomeService; home view is unavailable"); return; }
            if (Ctx.IsBuildMode && home.IsHomeView)
            {
                // Build mode needs the flat visible; leaving home view would hide what is being edited.
                Ctx.Play(UiSound.Error);
                Ctx.Notify("Home view stays on in build mode.", NotificationKind.Info);
                return;
            }
            bool on = !home.IsHomeView;
            home.SetHomeView(on);
            if (on)
            {
                var cam = Ctx.Camera;
                if (cam != null) cam.FocusHome();
            }
            Refresh();
        }

        private void SetWalls(WallViewMode mode)
        {
            var home = Ctx.Home;
            if (home == null) { Ctx.Play(UiSound.Error); return; }
            home.SetWallMode(mode);
            Refresh();
        }

        private void Refresh()
        {
            var b = Ctx.Build;
            var home = Ctx.Home;
            bool buildOn = b != null && b.IsActive;
            Tint(live, !buildOn);
            Tint(build, buildOn);
            build.interactable = b != null;
            bool homeOn = home != null && home.IsHomeView;
            homeView.interactable = home != null;
            Tint(homeView, homeOn);
            for (int i = 0; i < walls.Length; i++)
            {
                walls[i].interactable = homeOn;
                Tint(walls[i], homeOn && home.WallMode == (WallViewMode)i);
            }
        }

        private static void Tint(Button b, bool active)
        {
            var img = (Image)b.targetGraphic;
            Color c = active ? UiTheme.Accent : UiTheme.Button;
            if (img.color != c) img.color = c;
        }
    }
}
