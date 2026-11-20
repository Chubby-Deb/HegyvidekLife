using System;
using System.Collections.Generic;
using HL.Contracts;
using HL.Game.Residents;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace HL.EditorTools.Residents
{
    /// <summary>Clips that feed the resident animator controller. Null entries are left out (the runtime driver falls back).</summary>
    internal sealed class ResidentClipSet
    {
        public AnimationClip Idle;
        public AnimationClip IdleAlt;
        public AnimationClip Walk;
        public AnimationClip Jog;
        public AnimationClip SitDown;
        public AnimationClip SitIdle;
        public AnimationClip SitTalk;
        public AnimationClip StandUp;
        public AnimationClip Lie;
        public AnimationClip GetUp;
        public AnimationClip Talk;
        public AnimationClip Use;
        public AnimationClip Eat;
        public AnimationClip Wave;
        public AnimationClip Water;
    }

    /// <summary>
    /// Builds <c>Assets/Generated/Residents/ResidentAnimator.controller</c> in code: one state per <see cref="AnimKey"/>
    /// (names from <see cref="ResidentAnimStates.Names"/>), a 1D idle/walk/jog blend tree on <c>Speed</c> whose playback
    /// rate follows <c>MoveMul</c>, and exit-time hand-overs SitDown → SitIdle, StandUp → Locomotion, GetUp → Locomotion.
    /// The asset is rebuilt in place, so its GUID survives every run.
    /// </summary>
    internal static class ResidentAnimatorBuilder
    {
        private const float HandOverSeconds = 0.15f;

        /// <summary>Creates or rebuilds the controller at <paramref name="path"/>. Throws when no locomotion clip exists.</summary>
        public static AnimatorController Build(string path, ResidentClipSet clips)
        {
            if (clips == null) throw new ArgumentNullException("clips");
            AnimationClip idle = clips.Idle != null ? clips.Idle : clips.IdleAlt;
            AnimationClip walk = clips.Walk != null ? clips.Walk : clips.Jog;
            if (idle == null || walk == null)
                throw new InvalidOperationException(HLLog.Prefix + "ResidentsBuilder: no idle or walk clip could be imported; residents would T-pose");

            AnimatorController controller = LoadOrCreate(path);
            Clear(controller, path);

            controller.AddParameter(ResidentAnimStates.SpeedParam, AnimatorControllerParameterType.Float);
            controller.AddParameter(new AnimatorControllerParameter
            {
                name = ResidentAnimStates.MoveMulParam,
                type = AnimatorControllerParameterType.Float,
                defaultFloat = 1f
            });
            controller.AddLayer("Base Layer");
            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            machine.entryPosition = new Vector3(0f, 0f, 0f);
            machine.anyStatePosition = new Vector3(0f, 60f, 0f);
            machine.exitPosition = new Vector3(0f, 120f, 0f);

            // Locomotion: idle (0) → walk (1) → jog (2.2), playback rate × MoveMul
            BlendTree tree;
            AnimatorState locomotion = controller.CreateBlendTreeInController(ResidentAnimStates.Names[(int)AnimKey.Locomotion], out tree, 0);
            tree.name = "LocomotionTree";
            tree.blendType = BlendTreeType.Simple1D;
            tree.blendParameter = ResidentAnimStates.SpeedParam;
            tree.useAutomaticThresholds = false;
            tree.AddChild(idle, 0f);
            tree.AddChild(walk, ResidentAnimStates.WalkThreshold);
            tree.AddChild(clips.Jog != null ? clips.Jog : walk, ResidentAnimStates.JogThreshold);
            locomotion.speedParameterActive = true;
            locomotion.speedParameter = ResidentAnimStates.MoveMulParam;
            locomotion.writeDefaultValues = true;
            locomotion.iKOnFeet = false;
            machine.defaultState = locomotion;
            SetPosition(machine, locomotion, 1);

            AnimatorState sitIdle = AddClipState(machine, AnimKey.SitIdle, clips.SitIdle);
            AddClipState(machine, AnimKey.IdleAlt, clips.IdleAlt);
            AnimatorState sitDown = AddClipState(machine, AnimKey.SitDown, clips.SitDown);
            AddClipState(machine, AnimKey.SitTalk, clips.SitTalk);
            AnimatorState standUp = AddClipState(machine, AnimKey.StandUp, clips.StandUp);
            AddClipState(machine, AnimKey.Lie, clips.Lie);
            AnimatorState getUp = AddClipState(machine, AnimKey.GetUp, clips.GetUp);
            AddClipState(machine, AnimKey.Talk, clips.Talk);
            AddClipState(machine, AnimKey.Use, clips.Use);
            AddClipState(machine, AnimKey.Eat, clips.Eat);
            AddClipState(machine, AnimKey.Wave, clips.Wave);
            AddClipState(machine, AnimKey.Water, clips.Water);

            if (sitDown != null) AddHandOver(sitDown, sitIdle != null ? sitIdle : locomotion, clips.SitDown);
            if (standUp != null) AddHandOver(standUp, locomotion, clips.StandUp);
            if (getUp != null) AddHandOver(getUp, locomotion, clips.GetUp);

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            HLLog.Info("ResidentsBuilder: animator controller with " + machine.states.Length + " states at " + path);
            return controller;
        }

        private static AnimatorController LoadOrCreate(string path)
        {
            var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (existing != null) return existing;
            if (AssetDatabase.LoadMainAssetAtPath(path) != null)
            {
                HLLog.Warn("ResidentsBuilder: replacing a non-controller asset at " + path);
                AssetDatabase.DeleteAsset(path);
            }
            var controller = new AnimatorController { name = System.IO.Path.GetFileNameWithoutExtension(path) };
            AssetDatabase.CreateAsset(controller, path);
            return controller;
        }

        /// <summary>Removes every parameter, layer and sub-asset so the controller can be rebuilt from scratch.</summary>
        private static void Clear(AnimatorController controller, string path)
        {
            while (controller.parameters.Length > 0) controller.RemoveParameter(controller.parameters.Length - 1);
            while (controller.layers.Length > 0) controller.RemoveLayer(controller.layers.Length - 1);
            UnityEngine.Object[] subs = AssetDatabase.LoadAllAssetsAtPath(path);
            for (int i = 0; i < subs.Length; i++)
            {
                if (subs[i] == null || subs[i] == controller) continue;
                UnityEngine.Object.DestroyImmediate(subs[i], true);
            }
        }

        private static AnimatorState AddClipState(AnimatorStateMachine machine, AnimKey key, AnimationClip clip)
        {
            if (clip == null)
            {
                HLLog.Warn("ResidentsBuilder: no clip for state " + ResidentAnimStates.Names[(int)key] + "; the driver falls back at runtime");
                return null;
            }
            AnimatorState state = machine.AddState(ResidentAnimStates.Names[(int)key]);
            state.motion = clip;
            state.writeDefaultValues = true;
            state.iKOnFeet = false;
            SetPosition(machine, state, (int)key + 1);
            return state;
        }

        private static void SetPosition(AnimatorStateMachine machine, AnimatorState state, int slot)
        {
            ChildAnimatorState[] states = machine.states;
            for (int i = 0; i < states.Length; i++)
            {
                if (states[i].state != state) continue;
                states[i].position = new Vector3(260f + 240f * (slot % 3), 60f * (slot / 3), 0f);
            }
            machine.states = states;
        }

        /// <summary>One-shot → follow-up at the end of the clip (fixed-duration cross-fade).</summary>
        private static void AddHandOver(AnimatorState from, AnimatorState to, AnimationClip clip)
        {
            AnimatorStateTransition t = from.AddTransition(to);
            float length = clip != null && clip.length > 0.01f ? clip.length : 1f;
            t.hasExitTime = true;
            t.exitTime = Mathf.Clamp01(1f - HandOverSeconds / length);
            t.hasFixedDuration = true;
            t.duration = HandOverSeconds;
            t.offset = 0f;
            t.interruptionSource = TransitionInterruptionSource.None;
        }

        /// <summary>Picks a clip by name from several imported sets (first match wins).</summary>
        public static AnimationClip Pick(string name, params Dictionary<string, AnimationClip>[] sets)
        {
            for (int i = 0; i < sets.Length; i++)
            {
                AnimationClip clip;
                if (sets[i] != null && sets[i].TryGetValue(name, out clip) && clip != null) return clip;
            }
            return null;
        }
    }
}
