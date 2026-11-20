using System.Collections.Generic;
using UnityEngine;

namespace HL.Contracts
{
    // Scene-side contracts between the HL.Game modules: resident views (M3), clicking (M5), camera (M5), icons (M4), audio (M8).

    /// <summary>
    /// The scene object of one resident. Implemented by M3 (component on the character's root). Used by M4 (bubble anchor,
    /// conversation choreography), M5 (follow, highlight) and M9 (tests). Obtain through <see cref="IResidentViews"/>.
    /// </summary>
    public interface IResidentView
    {
        /// <summary>Id of the resident it shows.</summary>
        int ResidentId { get; }
        /// <summary>Root transform: feet on the ground, +Z forward.</summary>
        Transform Root { get; }
        /// <summary>Transform 0.15 m above the top of the head that follows the body (sitting, lying). Bubbles and the mood ring attach here.</summary>
        Transform HeadAnchor { get; }
        /// <summary>False while the resident is away (hidden).</summary>
        bool IsVisible { get; }
        /// <summary>Turns the body smoothly towards a world point (ignored while sitting, lying or walking). Called by M4 on every turn.</summary>
        void FaceTowards(Vector3 worldPoint);
        /// <summary>
        /// Plays a one-off gesture (Talk, Wave) for the given real seconds, then returns to the animation of the current
        /// action. Ignored while lying. Called by M4 when the resident speaks or reacts.
        /// </summary>
        void PlayGesture(ResidentAnim anim, float seconds);
        /// <summary>
        /// Walks a standing resident who is Performing a Social action to a spot of the conversation circle (at most 2 m
        /// away) and stops there. Called by M4 when a conversation starts or someone joins. Ignored in other states.
        /// </summary>
        void MoveToConversationSpot(Vector3 worldPoint);
    }

    /// <summary>
    /// Lookup of resident views. Implemented by M3 (HL.Game.Residents.ResidentsRoot registers it in Awake). M3 creates a
    /// view for every resident on <see cref="GameStarted"/> and publishes <see cref="ResidentViewSpawned"/> /
    /// <see cref="ResidentViewRemoved"/>. Called by M4, M5, M9.
    /// </summary>
    public interface IResidentViews
    {
        /// <summary>The view of a resident, or null when it has none (not spawned yet).</summary>
        IResidentView Get(int residentId);
        /// <summary>Every existing view.</summary>
        IReadOnlyList<IResidentView> All { get; }
    }

    /// <summary>
    /// Component interface that makes a collider clickable. Implemented by M3 (resident capsule), M2 (street smart objects,
    /// home shell) and M6 (placed objects). M5 resolves a hit with <c>hit.collider.GetComponentInParent&lt;IClickTarget&gt;()</c>;
    /// a hit on <see cref="Layers.GroundMask"/> without the component is <see cref="ClickTargetKind.Ground"/>.
    /// </summary>
    public interface IClickTarget
    {
        /// <summary>What it is. <see cref="ClickTargetKind.None"/> (décor without interactions) makes M5 fall through to the ground behind it.</summary>
        ClickTargetKind TargetKind { get; }
        /// <summary>Resident id or smart-object id; 0 for the home shell.</summary>
        int TargetId { get; }
        /// <summary>Short English name for the hover tooltip, e.g. "Bench", "Kovács Anna".</summary>
        string DisplayName { get; }
        /// <summary>World bounds used for the hover highlight when there are no renderers (objects baked into the street mesh).</summary>
        Bounds HighlightBounds { get; }
        /// <summary>Adds the renderers M5 should highlight on hover (may add none).</summary>
        void GetHighlightRenderers(List<Renderer> into);
    }

    /// <summary>
    /// The god camera (spec 5.6). Implemented by M5 (HL.Game.CameraInput.CameraInputRoot creates the camera object tagged
    /// MainCamera and registers this in Awake). Called by M6 (home view, cut-away), M7 (build mode), M8 (buttons), M4
    /// (billboards read <see cref="Camera"/>), M9 (screenshots).
    /// </summary>
    public interface ICameraRig
    {
        /// <summary>The main camera.</summary>
        Camera Camera { get; }
        /// <summary>Point on the ground the camera orbits.</summary>
        Vector3 Pivot { get; }
        /// <summary>Distance from the pivot in metres (zoom).</summary>
        float Distance { get; }
        /// <summary>Orbit heading in degrees.</summary>
        float Yaw { get; }
        /// <summary>Elevation in degrees above the horizon.</summary>
        float Pitch { get; }
        /// <summary>Moves the pivot to a world point; <paramref name="distance"/> ≤ 0 keeps the zoom; <paramref name="instant"/> skips the glide.</summary>
        void FocusOn(Vector3 worldPoint, float distance, bool instant);
        /// <summary>Jumps to the flat (<see cref="IHomeService.FocusPoint"/>) at a close zoom. Does not switch home view itself.</summary>
        void FocusHome();
        /// <summary>Keeps the pivot on a resident until the player pans or <see cref="StopFollowing"/> is called.</summary>
        void Follow(int residentId);
        /// <summary>Stops following.</summary>
        void StopFollowing();
        /// <summary>Resident being followed, 0 = none.</summary>
        int FollowedResidentId { get; }
        /// <summary>Sets the whole pose at once (screenshots, tests, restoring a view).</summary>
        void SetPose(Vector3 pivot, float yaw, float pitch, float distance);
    }

    /// <summary>
    /// Selection of a resident (spec 5.6). Implemented by M5. Read by M8 (resident panel) and M3 (selection marker);
    /// changed by M5 (clicks, Tab) and M8 (portraits, "Select" menu entry).
    /// </summary>
    public interface ISelectionService
    {
        /// <summary>Selected resident id, 0 = none.</summary>
        int SelectedId { get; }
        /// <summary>Selected resident, or null.</summary>
        IResident Selected { get; }
        /// <summary>True when the selected resident is a household member (can be given orders).</summary>
        bool CanControlSelected { get; }
        /// <summary>Selects a resident (0 clears); publishes <see cref="SelectionChanged"/>.</summary>
        void Select(int residentId);
        /// <summary>Selects the next household member; publishes <see cref="SelectionChanged"/>.</summary>
        void CycleHousehold();
    }

    /// <summary>
    /// Pointer state from the Input System (spec 5.6). Implemented by M5, the only module that reads devices. Polled by
    /// M7 (ghost under the pointer) and M8; clicks and keys arrive as <see cref="PointerClicked"/> and <see cref="HotkeyPressed"/>.
    /// </summary>
    public interface IInputService
    {
        /// <summary>Pointer position in screen pixels (origin bottom-left).</summary>
        Vector2 PointerPosition { get; }
        /// <summary>Ray from the main camera through the pointer.</summary>
        Ray PointerRay { get; }
        /// <summary>True when the pointer is over a uGUI element (clicks then belong to the UI).</summary>
        bool IsPointerOverUI { get; }
        /// <summary>True while Shift is held (M7: place several items in a row).</summary>
        bool IsShiftHeld { get; }
        /// <summary>
        /// Blocks or unblocks camera keys, world clicks and hotkeys other than <see cref="Hotkey.Cancel"/> and
        /// <see cref="Hotkey.ToggleHelp"/> (reasons: "menu", "start", "help"). Called by M8 while a modal panel is open.
        /// </summary>
        void SetBlocked(string reason, bool blocked);
    }

    /// <summary>
    /// Icons for needs, feelings, topics, reactions, interactions (keys in <see cref="IconKeys"/>). Implemented by M4
    /// (icon library built from the CC0 emote/icon packs; HL.Game.Social.SocialRoot registers it in Awake). Called by M4 and M8.
    /// </summary>
    public interface IIconService
    {
        /// <summary>Sprite for a key; the fallback sprite (never null) for an unknown key.</summary>
        Sprite GetSprite(string iconKey);
    }

    /// <summary>
    /// Non-speech sound (spec 5.6). Implemented by M8 (HL.Game.UI.UIRoot registers it in Awake; it also plays the day
    /// ambience). Called by M7 (place, rotate, sell, error), M5 (select) and M8.
    /// </summary>
    public interface IAudioService
    {
        /// <summary>Plays a short sound once.</summary>
        void Play(UiSound sound);
    }
}
