using System;
using System.Collections;
using System.IO;
using HL.Contracts;
using HL.Game.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace HL.Game.Boot
{
    /// <summary>
    /// Self-check of a built player (M9, playable milestone). Off unless the player is started with
    /// <c>-smoke &lt;folder&gt;</c> (usually together with <c>-autostart</c>). It waits for a running game, then checks
    /// residents, HUD and the camera by queueing real Input System events (pan D, orbit E, zoom wheel, Tab cycles the
    /// household), writes screenshots into the folder and logs one line <c>[HL] SMOKE RESULT OK|FAILED …</c>.
    /// <c>-smokequit N</c> quits the player N seconds after start (default: stays open).
    /// No effect on normal play.
    /// </summary>
    public sealed class PlayerSmokeCheck : MonoBehaviour
    {
        private string folder;
        private float quitAfter = -1f;
        private int errorCount;
        private string firstError;
        private int failures;
        private string report = "";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void MaybeStart()
        {
            string dir = null;
            float quit = -1f;
            string[] args;
            try { args = Environment.GetCommandLineArgs(); }
            catch (Exception) { return; }
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], "-smoke", StringComparison.OrdinalIgnoreCase)) dir = args[i + 1];
                else if (string.Equals(args[i], "-smokequit", StringComparison.OrdinalIgnoreCase))
                    float.TryParse(args[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out quit);
            }
            if (string.IsNullOrEmpty(dir)) return;
            // Queued events must reach the game even when another app has the focus.
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            var go = new GameObject("PlayerSmokeCheck");
            DontDestroyOnLoad(go);
            var check = go.AddComponent<PlayerSmokeCheck>();
            check.folder = dir;
            check.quitAfter = quit;
        }

        private void OnEnable() { Application.logMessageReceivedThreaded += OnLog; }
        private void OnDisable() { Application.logMessageReceivedThreaded -= OnLog; }

        private void OnLog(string message, string stack, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
            errorCount++;
            if (firstError == null) firstError = message;
        }

        private void Start()
        {
            try { Directory.CreateDirectory(folder); }
            catch (Exception e) { HLLog.Exception("SMOKE cannot create " + folder, e); }
            HLLog.Info("SMOKE start, screenshots in " + folder);
            StartCoroutine(Run());
        }

        private void Check(bool ok, string what)
        {
            report += (ok ? " ok:" : " FAIL:") + what + ";";
            if (!ok) failures++;
            HLLog.Info("SMOKE " + (ok ? "ok   " : "FAIL ") + what);
        }

        private IEnumerator Run()
        {
            float start = Time.realtimeSinceStartup;
            IGameFlow flow = null;
            IResidentViews views = null;
            while (Time.realtimeSinceStartup - start < 60f)
            {
                if (flow == null) Services.TryGet(out flow);
                if (views == null) Services.TryGet(out views);
                if (flow != null && flow.Phase == GamePhase.Playing && views != null && views.All.Count > 0) break;
                yield return null;
            }
            Check(flow != null && flow.Phase == GamePhase.Playing, "game is playing (phase " + (flow != null ? flow.Phase.ToString() : "none") + ")");
            yield return new WaitForSecondsRealtime(3f);

            // Close the first-run help window so the HUD and the camera get the input.
            HelpOverlay help = FindAnyObjectByType<HelpOverlay>(FindObjectsInactive.Include);
            if (help != null && help.IsOpen) { help.Close(); HLLog.Info("SMOKE closed the first-run help window"); }
            yield return new WaitForSecondsRealtime(1f);

            int household = 0, total = 0, visible = 0;
            IResidentRegistry registry;
            if (views != null)
            {
                Services.TryGet(out registry);
                for (int i = 0; i < views.All.Count; i++)
                {
                    IResidentView v = views.All[i];
                    total++;
                    if (v.IsVisible) visible++;
                    IResident r = registry != null ? registry.Get(v.ResidentId) : null;
                    if (r != null && r.IsHousehold) household++;
                }
            }
            Check(household == 2 && total >= 12, "residents spawned: " + total + " (" + household + " household, " + visible + " visible)");

            GameObject hud = GameObject.Find("HudCanvas");
            Canvas hudCanvas = hud != null ? hud.GetComponent<Canvas>() : null;
            Check(hudCanvas != null && hudCanvas.isActiveAndEnabled, "HUD canvas active");

            IClock clock;
            Services.TryGet(out clock);
            float clockStart = clock != null ? (float)clock.TotalMinutes : -1f;

            Shot("smoke_01_start");
            yield return new WaitForSecondsRealtime(0.5f);

            ICameraRig rig;
            Services.TryGet(out rig);
            Check(rig != null && rig.Camera != null, "camera rig present");
            if (rig != null)
            {
                // Own virtual devices: the real ones are disabled while another app has the focus.
                Keyboard kb = InputSystem.AddDevice<Keyboard>("SmokeKeyboard");
                Mouse mouse = InputSystem.AddDevice<Mouse>("SmokeMouse");
                yield return null;
                HLLog.Info("SMOKE input devices added (app focused " + Application.isFocused + ", kb enabled " + kb.enabled + ")");
                Vector2 centre = new Vector2(Screen.width * 0.5f, Screen.height * 0.45f);

                // Pan: hold D.
                Vector3 p0 = rig.Pivot;
                InputSystem.QueueStateEvent(kb, new KeyboardState(Key.D));
                yield return new WaitForSecondsRealtime(1.2f);
                InputSystem.QueueStateEvent(kb, new KeyboardState());
                yield return new WaitForSecondsRealtime(1f);
                float moved = Vector3.Distance(p0, rig.Pivot);
                Check(moved > 1f, "pan with D moved the pivot " + moved.ToString("0.0") + " m");

                // Orbit: hold E.
                float y0 = rig.Yaw;
                InputSystem.QueueStateEvent(kb, new KeyboardState(Key.E));
                yield return new WaitForSecondsRealtime(1f);
                InputSystem.QueueStateEvent(kb, new KeyboardState());
                yield return new WaitForSecondsRealtime(1f);
                float turned = Mathf.Abs(Mathf.DeltaAngle(y0, rig.Yaw));
                Check(turned > 5f, "orbit with E turned " + turned.ToString("0") + " deg");

                // Zoom: wheel steps over the middle of the screen.
                float d0 = rig.Distance;
                for (int i = 0; i < 4; i++)
                {
                    InputSystem.QueueStateEvent(mouse, new MouseState { position = centre, scroll = new Vector2(0f, 120f) });
                    yield return null;
                    InputSystem.QueueStateEvent(mouse, new MouseState { position = centre });
                    yield return new WaitForSecondsRealtime(0.15f);
                }
                yield return new WaitForSecondsRealtime(1.2f);
                float zoomed = Mathf.Abs(d0 - rig.Distance);
                Check(zoomed > 0.5f, "zoom with the wheel changed the distance " + d0.ToString("0") + " -> " + rig.Distance.ToString("0") + " m");
                Shot("smoke_02_camera_moved");

                // Tab selects a household member; F follows it.
                ISelectionService selection;
                Services.TryGet(out selection);
                InputSystem.QueueStateEvent(kb, new KeyboardState(Key.Tab));
                yield return null;
                yield return null;
                InputSystem.QueueStateEvent(kb, new KeyboardState());
                yield return new WaitForSecondsRealtime(0.5f);
                Check(selection != null && selection.SelectedId != 0 && selection.CanControlSelected,
                    "Tab selected a household member (id " + (selection != null ? selection.SelectedId : 0) + ")");
                int hotkeys = 0;
                Action<HotkeyPressed> onHotkey = e => { hotkeys++; HLLog.Info("SMOKE hotkey " + e.Key); };
                Services.Events.Subscribe(onHotkey);
                InputSystem.QueueStateEvent(kb, new KeyboardState(Key.F));
                int followedAt = -1;
                for (int i = 0; i < 30; i++)
                {
                    yield return null;
                    if (i == 2) InputSystem.QueueStateEvent(kb, new KeyboardState());
                    if (followedAt < 0 && rig.FollowedResidentId != 0) followedAt = i;
                }
                Services.Events.Unsubscribe(onHotkey);
                IResidentView sel = views != null && selection != null ? views.Get(selection.SelectedId) : null;
                HLLog.Info("SMOKE follow diag: hotkeys " + hotkeys + ", followed at frame " + followedAt + ", now " + rig.FollowedResidentId
                    + ", selected view visible " + (sel != null && sel.IsVisible) + ", focused " + Application.isFocused);
                yield return new WaitForSecondsRealtime(2.5f);
                Check(followedAt >= 0, "F follows the selected resident (" + rig.FollowedResidentId + " after 2.5 s)");
                Shot("smoke_03_selected_follow");
                yield return new WaitForSecondsRealtime(0.5f);

                // Zoom back out with the wheel to the street overview (F again stops following).
                InputSystem.QueueStateEvent(kb, new KeyboardState(Key.F));
                yield return null;
                yield return null;
                InputSystem.QueueStateEvent(kb, new KeyboardState());
                for (int i = 0; i < 12; i++)
                {
                    InputSystem.QueueStateEvent(mouse, new MouseState { position = centre, scroll = new Vector2(0f, -120f) });
                    yield return null;
                    InputSystem.QueueStateEvent(mouse, new MouseState { position = centre });
                    yield return new WaitForSecondsRealtime(0.1f);
                }
                yield return new WaitForSecondsRealtime(2f);
                Check(rig.Distance > 60f, "zoom out to the street overview (" + rig.Distance.ToString("0") + " m)");
                Shot("smoke_05_street_overview");
                yield return new WaitForSecondsRealtime(0.5f);
                InputSystem.RemoveDevice(kb);
                InputSystem.RemoveDevice(mouse);
            }

            yield return new WaitForSecondsRealtime(20f);
            float clockNow = clock != null ? (float)clock.TotalMinutes : -1f;
            Check(clock != null && clockNow > clockStart, "clock advances (" + clockStart.ToString("0") + " -> " + clockNow.ToString("0") + " game min)");
            Shot("smoke_04_later");
            yield return new WaitForSecondsRealtime(0.5f);

            Check(errorCount == 0, "no errors or exceptions logged (" + errorCount + (firstError != null ? ", first: " + firstError : "") + ")");
            HLLog.Info("SMOKE RESULT " + (failures == 0 ? "OK" : "FAILED (" + failures + ")") + ":" + report);

            if (quitAfter > 0f)
            {
                float left = quitAfter - (Time.realtimeSinceStartup - start);
                if (left > 0f) yield return new WaitForSecondsRealtime(left);
                HLLog.Info("SMOKE quitting");
                Application.Quit();
            }
        }

        private void Shot(string name)
        {
            string path = Path.Combine(folder, name + ".png");
            ScreenCapture.CaptureScreenshot(path);
            HLLog.Info("SMOKE screenshot " + path);
        }
    }
}
