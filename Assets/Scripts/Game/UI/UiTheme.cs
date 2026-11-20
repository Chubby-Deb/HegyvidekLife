using HL.Contracts;
using UnityEngine;

namespace HL.Game.UI
{
    /// <summary>Colours, sizes and layout numbers of the HUD (reference canvas 1920×1080, see <see cref="CanvasOrders"/>).</summary>
    public static class UiTheme
    {
        /// <summary>Dark translucent panel tint (multiplied with the light grey panel sprite).</summary>
        public static readonly Color Panel = new Color(0.13f, 0.15f, 0.19f, 0.93f);
        /// <summary>Slightly lighter inner panel / row background.</summary>
        public static readonly Color PanelInner = new Color(0.22f, 0.25f, 0.31f, 0.95f);
        /// <summary>Row hover / selected background.</summary>
        public static readonly Color RowSelected = new Color(0.25f, 0.45f, 0.75f, 0.95f);
        /// <summary>Modal backdrop.</summary>
        public static readonly Color Backdrop = new Color(0.03f, 0.04f, 0.06f, 0.62f);
        /// <summary>Main text.</summary>
        public static readonly Color Text = new Color(0.95f, 0.96f, 0.98f, 1f);
        /// <summary>Secondary text.</summary>
        public static readonly Color TextDim = new Color(0.70f, 0.74f, 0.80f, 1f);
        /// <summary>Text on light buttons.</summary>
        public static readonly Color TextDark = new Color(0.12f, 0.14f, 0.18f, 1f);
        /// <summary>Accent (selected, primary).</summary>
        public static readonly Color Accent = new Color(0.33f, 0.64f, 0.98f, 1f);
        /// <summary>Positive values.</summary>
        public static readonly Color Good = new Color(0.40f, 0.85f, 0.48f, 1f);
        /// <summary>Negative values.</summary>
        public static readonly Color Bad = new Color(0.96f, 0.38f, 0.33f, 1f);
        /// <summary>Warnings and money.</summary>
        public static readonly Color Warn = new Color(0.99f, 0.78f, 0.28f, 1f);
        /// <summary>Need/relationship bar background.</summary>
        public static readonly Color BarBack = new Color(0.08f, 0.09f, 0.12f, 1f);
        /// <summary>Neutral button tint.</summary>
        public static readonly Color Button = new Color(0.30f, 0.34f, 0.42f, 1f);
        /// <summary>Icon tint on dark backgrounds.</summary>
        public static readonly Color Icon = new Color(0.93f, 0.95f, 0.98f, 1f);

        /// <summary>Title font size.</summary>
        public const float TitleSize = 34f;
        /// <summary>Header font size.</summary>
        public const float HeaderSize = 26f;
        /// <summary>Body font size.</summary>
        public const float BodySize = 21f;
        /// <summary>Small font size.</summary>
        public const float SmallSize = 17f;

        /// <summary>Gap between panels and the screen edge.</summary>
        public const float Margin = 14f;
        /// <summary>Height of the top bar.</summary>
        public const float TopBarHeight = 64f;
        /// <summary>Width of the resident panel (bottom left).</summary>
        public const float ResidentPanelWidth = 600f;
        /// <summary>Height of the resident panel.</summary>
        public const float ResidentPanelHeight = 392f;
        /// <summary>Width of the tabbed relationships/household panel (bottom right).</summary>
        public const float SidePanelWidth = 400f;
        /// <summary>Height of the tabbed panel.</summary>
        public const float SidePanelHeight = 392f;
        /// <summary>Width of the notification feed (top right).</summary>
        public const float FeedWidth = 400f;
        /// <summary>Height of the build catalogue panel (bottom, full width).</summary>
        public const float BuildPanelHeight = 330f;

        /// <summary>
        /// Smooth need colour 0…100: red (0) → amber (35) → green (70+), anchored on <see cref="MoodPalette.ForNeed"/>'s
        /// three colours so the HUD and other modules agree.
        /// </summary>
        public static Color NeedRamp(float value)
        {
            Color red = MoodPalette.ForNeed(0f);
            Color amber = MoodPalette.ForNeed(30f);
            Color green = MoodPalette.ForNeed(100f);
            if (value <= 15f) return red;
            if (value < 40f) return Color.Lerp(red, amber, (value - 15f) / 25f);
            if (value < 70f) return Color.Lerp(amber, green, (value - 40f) / 30f);
            return green;
        }

        /// <summary>Colour of a relationship value −100…100.</summary>
        public static Color RelationshipColor(float value)
        {
            if (value < -30f) return Bad;
            if (value < 10f) return TextDim;
            if (value < 40f) return new Color(0.55f, 0.78f, 0.95f, 1f);
            if (value < 75f) return Good;
            return new Color(0.98f, 0.55f, 0.75f, 1f);
        }

        /// <summary>Accent colour of a notification kind.</summary>
        public static Color ForNotification(NotificationKind kind)
        {
            switch (kind)
            {
                case NotificationKind.Good: return Good;
                case NotificationKind.Warning: return Bad;
                case NotificationKind.Money: return Warn;
                case NotificationKind.Social: return new Color(0.98f, 0.55f, 0.75f, 1f);
                default: return Accent;
            }
        }
    }
}
