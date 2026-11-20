using UnityEngine;
using UnityEngine.UI;

namespace HL.Game.Social
{
    /// <summary>
    /// Thought bubble (spec 5.3): the Kenney thought cloud with the icon of a need below
    /// <see cref="HL.Contracts.GameConstants.ThoughtThreshold"/>; the icon turns red when the need is critical. Pooled by
    /// <see cref="BubbleManager"/>; built by <see cref="BubbleFactory.CreateThought"/>.
    /// </summary>
    public sealed class ThoughtBubble : BubbleView
    {
        [SerializeField] private Image cloud;
        [SerializeField] private Image icon;

        /// <inheritdoc/>
        public override BubbleKind Kind { get { return BubbleKind.Thought; } }

        /// <summary>Stores the child references. Called by <see cref="BubbleFactory"/>.</summary>
        internal void Bind(Image cloudImage, Image iconImage)
        {
            cloud = cloudImage;
            icon = iconImage;
        }

        /// <summary>Shows a need icon in the cloud.</summary>
        internal void Show(Sprite needIcon, bool critical)
        {
            Vector2 size = SocialStyle.ThoughtSize;
            Rect.sizeDelta = size;
            if (cloud != null)
            {
                var r = cloud.rectTransform;
                r.anchorMin = Vector2.zero;
                r.anchorMax = Vector2.one;
                r.offsetMin = Vector2.zero;
                r.offsetMax = Vector2.zero;
            }
            if (icon == null) return;
            icon.sprite = needIcon;
            icon.enabled = needIcon != null;
            icon.preserveAspect = true;
            icon.color = critical ? SocialStyle.Critical : SocialStyle.Ink;
            var ir = icon.rectTransform;
            ir.anchorMin = ir.anchorMax = new Vector2(0.5f, 0f);
            ir.pivot = new Vector2(0.5f, 0.5f);
            ir.sizeDelta = new Vector2(SocialStyle.ThoughtIconSize, SocialStyle.ThoughtIconSize);
            ir.anchoredPosition = new Vector2(0f, size.y * SocialStyle.ThoughtIconCentre01);
        }
    }
}
