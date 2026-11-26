using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using HL.Contracts;
using UnityEngine;
using UnityEngine.Rendering;

namespace HL.Tests.PlayMode
{
    /// <summary>
    /// Renders the game camera into a 1440×900 render texture and writes a PNG. Works in batch mode (no game view needed):
    /// the camera renders through a URP render request, and screen-space overlay canvases (the HUD) are switched to
    /// screen-space camera on that camera for the capture and restored afterwards.
    /// </summary>
    public static class ScreenshotUtil
    {
        /// <summary>Width of every review screenshot (spec 6 reference resolution).</summary>
        public const int Width = 1440;
        /// <summary>Height of every review screenshot.</summary>
        public const int Height = 900;

        private struct CanvasState
        {
            public Canvas Canvas;
            public RenderMode Mode;
            public Camera Camera;
            public float PlaneDistance;
        }

        /// <summary>Folder Logs/screens of the project.</summary>
        public static string ScreensDirectory
        {
            get { return Path.Combine(GameTestUtil.LogsDirectory, "screens"); }
        }

        /// <summary>Path of the file written by the last <see cref="Capture"/>, or null when it failed.</summary>
        public static string LastPath { get; private set; }

        /// <summary>Why the last <see cref="Capture"/> failed, or null.</summary>
        public static string LastError { get; private set; }

        private sealed class Session
        {
            public Camera Camera;
            public RenderTexture Target;
            public RenderTexture PreviousTarget;
            public readonly List<CanvasState> Switched = new List<CanvasState>();
        }

        /// <summary>
        /// Renders <paramref name="camera"/> (with the HUD when <paramref name="includeUi"/>) into Logs/screens/&lt;fileName&gt;.
        /// A coroutine: the camera targets the render texture for two frames first so canvas scalers and layouts settle at
        /// 1440×900. Result in <see cref="LastPath"/> / <see cref="LastError"/>.
        /// </summary>
        public static IEnumerator Capture(Camera camera, string fileName, bool includeUi)
        {
            return Capture(camera, fileName, includeUi, null, null);
        }

        /// <summary>
        /// Like <see cref="Capture(Camera,string,bool)"/>. While the capture frames run, the live camera renders into the
        /// <see cref="Width"/>×<see cref="Height"/> target, so <c>Camera.ScreenPointToRay</c> (game pointer rays) and
        /// the UI raycasts of the switched canvases work in capture pixels. <paramref name="onRetargeted"/> runs right
        /// after the switch (e.g. to queue a pointer at <c>camera.WorldToScreenPoint</c>, which now gives capture pixels);
        /// <paramref name="beforeRender"/> runs after the capture frames, just before the final render (to record state).
        /// </summary>
        public static IEnumerator Capture(Camera camera, string fileName, bool includeUi, Action onRetargeted, Action beforeRender)
        {
            LastPath = null;
            LastError = null;
            Session session = Begin(camera, includeUi);
            if (session == null) yield break;
            if (onRetargeted != null)
            {
                try { onRetargeted(); }
                catch (Exception e) { HLLog.Exception("screenshot onRetargeted callback failed", e); }
            }
            // Warm-up render: culling marks the residents' SkinnedMeshRenderers visible, so the following frames skin them.
            try
            {
                var warmUp = new RenderPipeline.StandardRequest { destination = session.Target };
                if (RenderPipeline.SupportsRenderRequest(camera, warmUp)) RenderPipeline.SubmitRenderRequest(camera, warmUp);
                else camera.Render();
            }
            catch (Exception e) { HLLog.Warn("screenshot warm-up render failed: " + e.Message); }
            yield return null;
            yield return null;
            if (onRetargeted != null) yield return null; // the queued input is read at the start of a frame
            if (beforeRender != null)
            {
                try { beforeRender(); }
                catch (Exception e) { HLLog.Exception("screenshot beforeRender callback failed", e); }
            }
            Finish(session, fileName);
        }

        private static Session Begin(Camera camera, bool includeUi)
        {
            if (camera == null) { LastError = "no camera"; return null; }
            var session = new Session { Camera = camera, PreviousTarget = camera.targetTexture };
            try
            {
                session.Target = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
                {
                    name = "HL screenshot",
                    antiAliasing = 1
                };
                session.Target.Create();
                camera.targetTexture = session.Target;
                camera.aspect = (float)Width / Height;
                // Batch-mode play mode never renders the cameras in the player loop, so every SkinnedMeshRenderer counts as
                // invisible and Unity skips its skinning: residents would be missing from the render request. Skin them
                // every frame for the capture (test-only; the game camera renders normally in a real session).
                foreach (SkinnedMeshRenderer smr in UnityEngine.Object.FindObjectsByType<SkinnedMeshRenderer>())
                    smr.updateWhenOffscreen = true;
                if (includeUi) SwitchOverlayCanvases(camera, session.Switched);
                Canvas.ForceUpdateCanvases();
                return session;
            }
            catch (Exception e)
            {
                LastError = e.Message;
                HLLog.Exception("preparing a screenshot failed", e);
                End(session);
                return null;
            }
        }

        private static void Finish(Session session, string fileName)
        {
            Camera camera = session.Camera;
            RenderTexture previousActive = RenderTexture.active;
            Texture2D image = null;
            try
            {
                if (camera == null) { LastError = "the camera was destroyed"; return; }
                Directory.CreateDirectory(ScreensDirectory);
                string path = Path.Combine(ScreensDirectory, fileName);
                Canvas.ForceUpdateCanvases();
                var request = new RenderPipeline.StandardRequest { destination = session.Target };
                if (RenderPipeline.SupportsRenderRequest(camera, request)) RenderPipeline.SubmitRenderRequest(camera, request);
                else camera.Render();

                RenderTexture.active = session.Target;
                image = new Texture2D(Width, Height, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                image.Apply(false);
                File.WriteAllBytes(path, image.EncodeToPNG());
                LastPath = path;
                HLLog.Info("screenshot written: " + path);
            }
            catch (Exception e)
            {
                LastError = e.Message;
                HLLog.Exception("screenshot " + fileName + " failed", e);
            }
            finally
            {
                RenderTexture.active = previousActive;
                if (image != null) UnityEngine.Object.Destroy(image);
                End(session);
            }
        }

        private static void End(Session session)
        {
            if (session.Camera != null)
            {
                session.Camera.targetTexture = session.PreviousTarget;
                session.Camera.ResetAspect();
            }
            RestoreCanvases(session.Switched);
            if (session.Target != null)
            {
                session.Target.Release();
                UnityEngine.Object.Destroy(session.Target);
            }
        }

        private static void SwitchOverlayCanvases(Camera camera, List<CanvasState> switched)
        {
            Canvas[] canvases = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude);
            float plane = camera.nearClipPlane + 0.02f;
            for (int i = 0; i < canvases.Length; i++)
            {
                Canvas c = canvases[i];
                if (!c.isRootCanvas || c.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                switched.Add(new CanvasState { Canvas = c, Mode = c.renderMode, Camera = c.worldCamera, PlaneDistance = c.planeDistance });
                c.renderMode = RenderMode.ScreenSpaceCamera;
                c.worldCamera = camera;
                c.planeDistance = plane;
            }
        }

        private static void RestoreCanvases(List<CanvasState> switched)
        {
            for (int i = 0; i < switched.Count; i++)
            {
                CanvasState s = switched[i];
                if (s.Canvas == null) continue;
                s.Canvas.renderMode = s.Mode;
                s.Canvas.worldCamera = s.Camera;
                s.Canvas.planeDistance = s.PlaneDistance;
            }
            if (switched.Count > 0) Canvas.ForceUpdateCanvases();
        }

        /// <summary>Mean brightness 0…1 of a written PNG (detects an all-black capture).</summary>
        public static float MeanBrightness(string pngPath)
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGB24, false);
            try
            {
                if (!tex.LoadImage(File.ReadAllBytes(pngPath))) return 0f;
                Color32[] pixels = tex.GetPixels32();
                double sum = 0;
                int step = Math.Max(1, pixels.Length / 20000);
                int n = 0;
                for (int i = 0; i < pixels.Length; i += step)
                {
                    sum += (pixels[i].r + pixels[i].g + pixels[i].b) / (3.0 * 255.0);
                    n++;
                }
                return n > 0 ? (float)(sum / n) : 0f;
            }
            finally
            {
                UnityEngine.Object.Destroy(tex);
            }
        }
    }
}
