using System.Collections.Generic;
using HL.Contracts;
using UnityEngine;

namespace HL.Game.Residents
{
    /// <summary>
    /// The scene object of one resident (root of a generated <c>Resident_&lt;n&gt;</c> prefab, tagged
    /// <see cref="Tags.Resident"/>, capsule on <see cref="Layers.Residents"/>). Implements <see cref="IResidentView"/> for
    /// M4/M5/M9 and <see cref="IClickTarget"/> for M5's click resolver; owns the visibility of the body and wires its
    /// sibling components (agent, animator driver, exposure sampler, neighbour routine, mood ring).
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(ResidentAgent))]
    public sealed class ResidentView : MonoBehaviour, IResidentView, IClickTarget
    {
        /// <summary>Gap between the top of the head and <see cref="HeadAnchor"/> (contract: 0.15 m).</summary>
        public const float HeadAnchorGap = 0.15f;

        [SerializeField] private Transform headAnchor;
        [SerializeField] private CapsuleCollider capsule;
        [SerializeField] private Renderer[] bodyRenderers = new Renderer[0];
        [SerializeField] private ResidentAgent agent;
        [SerializeField] private ResidentAnimatorDriver driver;
        [SerializeField] private ExposureSampler exposure;
        [SerializeField] private NeighbourRoutine routine;
        [SerializeField] private MoodRing moodRing;

        private IResident resident;
        private bool visible = true;

        /// <summary>The resident shown.</summary>
        public IResident Resident { get { return resident; } }
        /// <summary>The queue executor.</summary>
        public ResidentAgent Agent { get { return agent; } }
        /// <summary>The animator driver.</summary>
        public ResidentAnimatorDriver Driver { get { return driver; } }
        /// <summary>The exposure sampler.</summary>
        public ExposureSampler Exposure { get { return exposure; } }
        /// <summary>The neighbour schedule (disabled for household members).</summary>
        public NeighbourRoutine Routine { get { return routine; } }
        /// <summary>The mood indicator.</summary>
        public MoodRing MoodRing { get { return moodRing; } }

        // IResidentView
        /// <inheritdoc/>
        public int ResidentId { get { return resident != null ? resident.Id : 0; } }
        /// <inheritdoc/>
        public Transform Root { get { return transform; } }
        /// <inheritdoc/>
        public Transform HeadAnchor { get { return headAnchor; } }
        /// <inheritdoc/>
        public bool IsVisible { get { return visible; } }
        /// <inheritdoc/>
        public void FaceTowards(Vector3 worldPoint) { if (agent != null) agent.FaceTowards(worldPoint); }
        /// <inheritdoc/>
        public void PlayGesture(ResidentAnim anim, float seconds) { if (agent != null) agent.PlayGesture(anim, seconds); }
        /// <inheritdoc/>
        public void MoveToConversationSpot(Vector3 worldPoint) { if (agent != null) agent.MoveToConversationSpot(worldPoint); }

        // IClickTarget
        /// <inheritdoc/>
        public ClickTargetKind TargetKind { get { return visible && resident != null ? ClickTargetKind.Resident : ClickTargetKind.None; } }
        /// <inheritdoc/>
        public int TargetId { get { return ResidentId; } }
        /// <inheritdoc/>
        public string DisplayName
        {
            get
            {
                if (resident == null) return name;
                string extra = NeighbourGates.HoverLine(resident.Id);
                return string.IsNullOrEmpty(extra) ? resident.FullName : resident.FullName + "\n" + extra;
            }
        }
        /// <inheritdoc/>
        public Bounds HighlightBounds
        {
            get
            {
                if (capsule != null && capsule.enabled) return capsule.bounds;
                return new Bounds(transform.position + Vector3.up * (GameConstants.ResidentHeight * 0.5f), new Vector3(0.6f, GameConstants.ResidentHeight, 0.6f));
            }
        }
        /// <inheritdoc/>
        public void GetHighlightRenderers(List<Renderer> into)
        {
            if (into == null || !visible) return;
            for (int i = 0; i < bodyRenderers.Length; i++) if (bodyRenderers[i] != null) into.Add(bodyRenderers[i]);
        }

        /// <summary>Editor builder only: wires the prefab.</summary>
        public void BuilderConfigure(Transform anchor, CapsuleCollider click, Renderer[] renderers, ResidentAgent executor,
            ResidentAnimatorDriver animatorDriver, ExposureSampler sampler, NeighbourRoutine schedule, MoodRing ring)
        {
            headAnchor = anchor;
            capsule = click;
            bodyRenderers = renderers ?? new Renderer[0];
            agent = executor;
            driver = animatorDriver;
            exposure = sampler;
            routine = schedule;
            moodRing = ring;
        }

        private void Awake()
        {
            if (agent == null) agent = GetComponent<ResidentAgent>();
            if (driver == null) driver = GetComponent<ResidentAnimatorDriver>();
            if (exposure == null) exposure = GetComponent<ExposureSampler>();
            if (routine == null) routine = GetComponent<NeighbourRoutine>();
            if (moodRing == null) moodRing = GetComponent<MoodRing>();
            if (capsule == null) capsule = GetComponent<CapsuleCollider>();
            if (bodyRenderers == null || bodyRenderers.Length == 0) bodyRenderers = GetComponentsInChildren<SkinnedMeshRenderer>(true);
            if (headAnchor == null)
            {
                var anchor = new GameObject("HeadAnchor");
                anchor.transform.SetParent(transform, false);
                anchor.transform.localPosition = Vector3.up * (GameConstants.ResidentHeight + HeadAnchorGap);
                headAnchor = anchor.transform;
            }
            gameObject.layer = Layers.Residents;
            if (capsule != null) capsule.gameObject.layer = Layers.Residents;
        }

        /// <summary>Binds the view to its resident and wires every sibling component. Called by <see cref="ResidentsRoot"/>.</summary>
        public void Initialize(IResident target, ResidentServices services, ResidentsRoot owner, Sprite ringSprite)
        {
            resident = target;
            name = "Resident " + target.Id + " " + target.FullName;
            if (agent != null) agent.Initialize(target, services, this, owner);
            if (exposure != null) exposure.Initialize(target, services, this);
            if (moodRing != null) moodRing.Initialize(target, services, this, ringSprite);
            if (routine != null)
            {
                routine.enabled = !target.IsHousehold;
                if (!target.IsHousehold) routine.Initialize(target, services, this, owner);
            }
        }

        /// <summary>Shows or hides the body, click capsule, mood ring and agent (the GameObject stays active so the routine keeps running).</summary>
        public void SetVisible(bool show)
        {
            if (visible == show) return;
            visible = show;
            for (int i = 0; i < bodyRenderers.Length; i++) if (bodyRenderers[i] != null) bodyRenderers[i].enabled = show;
            if (capsule != null) capsule.enabled = show;
            if (driver != null && driver.Animator != null) driver.Animator.enabled = show;
            if (agent != null) agent.SetHidden(!show);
            if (!show && exposure != null) exposure.ReportAway();
            if (show && exposure != null) exposure.SampleNow();
        }

        /// <summary>Called by the agent when a neighbour reached their own door after GoHome.</summary>
        public void OnNeighbourArrivedHome()
        {
            if (routine != null && routine.enabled) routine.OnArrivedHome();
            else if (resident != null && !resident.IsHousehold)
            {
                resident.ClearQueue();
                resident.SetAway(true);
            }
        }

        private void LateUpdate()
        {
            if (!visible || headAnchor == null || driver == null) return;
            Transform head = driver.HeadBone;
            if (head != null)
                headAnchor.position = head.position + Vector3.up * (driver.HeadTopAboveHeadBone + HeadAnchorGap);
            else
                headAnchor.localPosition = Vector3.up * (driver.HeadTopHeight + HeadAnchorGap + driver.Lift);
        }
    }
}
