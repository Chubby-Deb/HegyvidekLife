using UnityEngine;

namespace HL.Game.Social
{
    /// <summary>The three bubble types M4 shows above residents' heads (spec 5.3).</summary>
    public enum BubbleKind
    {
        /// <summary>Speech: topic icon plus one short line (also used for the goodbye line).</summary>
        Speech = 0,
        /// <summary>Reaction: round emote balloon (laugh, heart, nod, shrug, annoyed, shocked).</summary>
        Reaction = 1,
        /// <summary>Thought: cloud with the icon of a low need.</summary>
        Thought = 2
    }

    /// <summary>
    /// Shared look of the bubbles: sizes in canvas units (one unit = one pixel at 1080 p when the bubble is shown at its
    /// natural size) and colours. Used by <see cref="BubbleFactory"/> (prefab layout), the bubble views and
    /// <c>HL.EditorTools.SocialBuilder</c> (generated bubble art).
    /// </summary>
    public static class SocialStyle
    {
        /// <summary>Dark ink for text, outlines and icons drawn on light bubbles.</summary>
        public static readonly Color Ink = new Color(0.13f, 0.15f, 0.20f, 1f);
        /// <summary>Warm white fill of the speech bubble.</summary>
        public static readonly Color Paper = new Color(1f, 0.99f, 0.95f, 1f);
        /// <summary>Icon tint of a thought about a critical need (below <see cref="HL.Contracts.GameConstants.CriticalNeed"/>).</summary>
        public static readonly Color Critical = new Color(0.82f, 0.20f, 0.16f, 1f);

        /// <summary>Inner padding of the speech bubble body.</summary>
        public const float SpeechPadding = 12f;
        /// <summary>Side of the topic icon in the speech bubble.</summary>
        public const float SpeechIconSize = 40f;
        /// <summary>Gap between topic icon and text.</summary>
        public const float SpeechIconGap = 8f;
        /// <summary>Widest text block of a speech bubble before it wraps.</summary>
        public const float SpeechMaxTextWidth = 250f;
        /// <summary>Font size of the speech line.</summary>
        public const float SpeechFontSize = 22f;
        /// <summary>Most lines a speech bubble shows (longer lines end with an ellipsis).</summary>
        public const int SpeechMaxLines = 2;
        /// <summary>Line height used to clamp the text block (font size × 1.3).</summary>
        public const float SpeechLineHeight = 29f;
        /// <summary>Width of the tail under the speech body.</summary>
        public const float TailWidth = 28f;
        /// <summary>Height of the tail under the speech body.</summary>
        public const float TailHeight = 18f;
        /// <summary>How far the tail overlaps the body so that the seam is hidden.</summary>
        public const float TailOverlap = 4f;

        /// <summary>Size of the reaction balloon.</summary>
        public static readonly Vector2 ReactionSize = new Vector2(72f, 86f);
        /// <summary>Size of the thought cloud.</summary>
        public static readonly Vector2 ThoughtSize = new Vector2(76f, 90f);
        /// <summary>Side of the need icon inside the thought cloud.</summary>
        public const float ThoughtIconSize = 40f;
        /// <summary>Height of the icon centre inside the cloud as a fraction of the cloud height, from the bottom (the cloud body is the upper 80 %).</summary>
        public const float ThoughtIconCentre01 = 0.60f;

        /// <summary>Corner radius of the generated speech body sprite, in texture pixels.</summary>
        public const int BodyCornerRadius = 18;
        /// <summary>Border width of the generated speech body sprite, in texture pixels.</summary>
        public const int BodyBorderWidth = 3;
        /// <summary>Texture size of the generated speech body sprite (9-sliced).</summary>
        public const int BodyTextureSize = 64;
        /// <summary>9-slice border of the generated speech body sprite, in texture pixels.</summary>
        public const int BodySliceBorder = 24;
    }
}
