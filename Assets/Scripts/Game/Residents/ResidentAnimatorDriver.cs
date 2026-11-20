using HL.Contracts;
using UnityEngine;

namespace HL.Game.Residents
{
    /// <summary>
    /// Drives the generated resident animator: cross-fades between the logical states of <see cref="AnimKey"/>, lets the
    /// one-shot clips (sit down, stand up, get up) finish, keeps the walk cadence matched to the agent speed (no foot
    /// sliding) and lifts the body while seated or lying so the hips rest on the seat surface. Configured by
    /// <c>HL.EditorTools.ResidentsBuilder</c>; used by <see cref="ResidentAgent"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ResidentAnimatorDriver : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [SerializeField] private Transform modelRoot;
        [Tooltip("Hips height above the feet in the bind pose (metres, measured by the builder).")]
        [SerializeField] private float hipsHeight;
        [Tooltip("Top of the head above the head bone in the bind pose (metres, measured by the builder).")]
        [SerializeField] private float headTopAboveHeadBone = 0.45f;
        [Tooltip("Top of the head above the feet in the bind pose (metres, measured by the builder).")]
        [SerializeField] private float headTopHeight = GameConstants.ResidentHeight;
        [Tooltip("Ground speed of the walk clip on the source mannequin (m/s).")]
        [SerializeField] private float mannequinWalkSpeed = 1.35f;
        [Tooltip("Hips height of the source mannequin (m).")]
        [SerializeField] private float mannequinHipsHeight = 0.88f;
        [Tooltip("Seated hips height of the source mannequin (m).")]
        [SerializeField] private float mannequinSitHipsHeight = 0.54f;
        [Tooltip("Lying hips height of the source mannequin (m).")]
        [SerializeField] private float mannequinLieHipsHeight = 0.04f;
        [SerializeField] private float sitDownSeconds = 1.3f;
        [SerializeField] private float standUpSeconds = 1.05f;
        [SerializeField] private float getUpSeconds = 1.55f;
        [SerializeField] private float crossFadeSeconds = 0.22f;

        private static readonly int SpeedId = Animator.StringToHash(ResidentAnimStates.SpeedParam);
        private static readonly int MoveMulId = Animator.StringToHash(ResidentAnimStates.MoveMulParam);
        private static readonly int KeyCount = ResidentAnimStates.Names.Length;

        private readonly bool[] hasState = new bool[KeyCount];
        private bool statesChecked;
        private AnimKey current = AnimKey.Locomotion;
        private float elapsed;
        private float lift;
        private float liftTarget;
        private Transform hipsBone;
        private Transform headBone;
        private bool warnedNoController;
        private float baseModelY;

        /// <summary>Logical state currently playing.</summary>
        public AnimKey Current { get { return current; } }
        /// <summary>Seconds (scaled) since the current state started.</summary>
        public float Elapsed { get { return elapsed; } }
        /// <summary>The animator (on the model child).</summary>
        public Animator Animator { get { return animator; } }
        /// <summary>Hips bone, or null for a generic rig.</summary>
        public Transform HipsBone { get { return hipsBone; } }
        /// <summary>Head bone, or null for a generic rig.</summary>
        public Transform HeadBone { get { return headBone; } }
        /// <summary>Top of the head above the head bone (bind pose).</summary>
        public float HeadTopAboveHeadBone { get { return headTopAboveHeadBone; } }
        /// <summary>Top of the head above the feet while standing.</summary>
        public float HeadTopHeight { get { return headTopHeight; } }
        /// <summary>Standing hips height (m).</summary>
        public float HipsHeight { get { return hipsHeight > 0.05f ? hipsHeight : 0.55f; } }
        /// <summary>Walk speed at which the walk clip's feet do not slide on this body (m/s).</summary>
        public float NaturalWalkSpeed { get { return mannequinWalkSpeed * HipsHeight / Mathf.Max(0.1f, mannequinHipsHeight); } }
        /// <summary>Expected seated hips height above the feet before any lift (m).</summary>
        public float SeatedHipsHeight { get { return mannequinSitHipsHeight * HipsHeight / Mathf.Max(0.1f, mannequinHipsHeight); } }
        /// <summary>Expected lying hips height above the root before any lift (m).</summary>
        public float LyingHipsHeight { get { return mannequinLieHipsHeight * HipsHeight / Mathf.Max(0.1f, mannequinHipsHeight); } }
        /// <summary>Length of the stand-up one-shot (scaled seconds).</summary>
        public float StandUpSeconds { get { return HasState(AnimKey.StandUp) ? standUpSeconds : 0.2f; } }
        /// <summary>Length of the get-up one-shot (scaled seconds).</summary>
        public float GetUpSeconds { get { return HasState(AnimKey.GetUp) ? getUpSeconds : 0.3f; } }
        /// <summary>Current vertical body lift (m).</summary>
        public float Lift { get { return lift; } }

        /// <summary>Editor builder only: wires the driver.</summary>
        public void BuilderConfigure(Animator targetAnimator, Transform model, float measuredHipsHeight, float measuredHeadTop,
            float measuredHeadTopAboveHeadBone, float sitDown, float standUp, float getUp)
        {
            animator = targetAnimator;
            modelRoot = model;
            hipsHeight = measuredHipsHeight;
            headTopHeight = measuredHeadTop;
            headTopAboveHeadBone = measuredHeadTopAboveHeadBone;
            if (sitDown > 0f) sitDownSeconds = sitDown;
            if (standUp > 0f) standUpSeconds = standUp;
            if (getUp > 0f) getUpSeconds = getUp;
        }

        private void Awake()
        {
            if (animator == null) animator = GetComponentInChildren<Animator>(true);
            if (modelRoot == null && animator != null) modelRoot = animator.transform;
            if (modelRoot != null) baseModelY = modelRoot.localPosition.y;
            if (animator != null)
            {
                animator.applyRootMotion = false;
                if (animator.isHuman)
                {
                    hipsBone = animator.GetBoneTransform(HumanBodyBones.Hips);
                    headBone = animator.GetBoneTransform(HumanBodyBones.Head);
                }
                if (hipsHeight <= 0.05f && hipsBone != null) hipsHeight = hipsBone.position.y - transform.position.y;
            }
        }

        private void OnEnable()
        {
            current = AnimKey.Locomotion;
            elapsed = 0f;
        }

        /// <summary>True when the controller has the state (missing clips fall back to Locomotion).</summary>
        public bool HasState(AnimKey key)
        {
            if (!statesChecked)
            {
                if (animator == null || animator.runtimeAnimatorController == null || !animator.isActiveAndEnabled) return false;
                statesChecked = true;
                for (int i = 0; i < KeyCount; i++) hasState[i] = animator.HasState(0, ResidentAnimStates.Hash((AnimKey)i));
                if (!hasState[(int)AnimKey.Locomotion]) HLLog.Error("Residents: animator controller of " + name + " has no Locomotion state");
            }
            return hasState[(int)key];
        }

        /// <summary>
        /// Requests a logical state for this frame. <paramref name="normalizedSpeed"/> is ground speed / walk speed and
        /// <paramref name="moveMultiplier"/> the locomotion playback rate. Call once per frame.
        /// </summary>
        public void Request(AnimKey key, float normalizedSpeed, float moveMultiplier, float deltaTime)
        {
            if (animator == null || !animator.isActiveAndEnabled) return;
            if (animator.runtimeAnimatorController == null)
            {
                if (!warnedNoController) { warnedNoController = true; HLLog.Error("Residents: " + name + " has no animator controller (run ResidentsBuilder)"); }
                return;
            }

            animator.SetFloat(SpeedId, normalizedSpeed, 0.12f, deltaTime);
            animator.SetFloat(MoveMulId, moveMultiplier, 0.2f, deltaTime);
            elapsed += deltaTime;

            // one-shots hand over to their follow-up state inside the controller; mirror that logically
            if (current == AnimKey.SitDown && elapsed >= sitDownSeconds) { current = AnimKey.SitIdle; elapsed = 0f; }
            else if ((current == AnimKey.StandUp && elapsed >= standUpSeconds) || (current == AnimKey.GetUp && elapsed >= getUpSeconds))
            {
                current = AnimKey.Locomotion;
                elapsed = 0f;
            }

            AnimKey target = key;
            if (key == AnimKey.SitIdle || key == AnimKey.SitTalk)
            {
                if (!ResidentAnimStates.IsSeated(current)) target = AnimKey.SitDown;
                else if (current == AnimKey.SitDown) return; // let the sit-down clip finish
            }
            else if (current == AnimKey.StandUp || current == AnimKey.GetUp)
            {
                if (key == AnimKey.Locomotion) return; // let the get-up clip finish into locomotion
            }

            if (!HasState(target)) target = FallbackFor(target);
            if (target == current) return;
            float fade = target == AnimKey.Lie || current == AnimKey.Lie ? 0.4f : crossFadeSeconds;
            animator.CrossFadeInFixedTime(ResidentAnimStates.Hash(target), fade, 0);
            current = target;
            elapsed = 0f;
        }

        private AnimKey FallbackFor(AnimKey key)
        {
            switch (key)
            {
                case AnimKey.SitDown: return HasState(AnimKey.SitIdle) ? AnimKey.SitIdle : AnimKey.Locomotion;
                case AnimKey.SitTalk: return HasState(AnimKey.SitIdle) ? AnimKey.SitIdle : AnimKey.Locomotion;
                case AnimKey.Water: return HasState(AnimKey.Use) ? AnimKey.Use : AnimKey.Locomotion;
                case AnimKey.Eat: return HasState(AnimKey.Use) ? AnimKey.Use : AnimKey.Locomotion;
                case AnimKey.Wave: return HasState(AnimKey.Talk) ? AnimKey.Talk : AnimKey.Locomotion;
                default: return AnimKey.Locomotion;
            }
        }

        /// <summary>Sets the target vertical body lift (seat or mattress compensation); smoothed in <see cref="LateUpdate"/>.</summary>
        public void SetLiftTarget(float metres) { liftTarget = metres; }

        /// <summary>Snaps the lift to zero immediately (teleports, hiding).</summary>
        public void ResetLift()
        {
            lift = 0f;
            liftTarget = 0f;
            ApplyLift();
        }

        /// <summary>World height of the hips bone above the resident's feet, excluding the current lift; −1 without a hips bone.</summary>
        public float MeasuredHipsAboveFeet()
        {
            if (hipsBone == null) return -1f;
            return hipsBone.position.y - transform.position.y - lift;
        }

        private void LateUpdate()
        {
            if (Mathf.Abs(lift - liftTarget) > 0.0005f)
            {
                lift = Mathf.MoveTowards(lift, liftTarget, 0.8f * Time.deltaTime);
                ApplyLift();
            }
        }

        private void ApplyLift()
        {
            if (modelRoot == null || modelRoot == transform) return;
            Vector3 p = modelRoot.localPosition;
            p.y = baseModelY + lift;
            modelRoot.localPosition = p;
        }
    }
}
