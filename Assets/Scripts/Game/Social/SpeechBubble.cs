using UnityEngine;
using UnityEngine.UI;

namespace HL.Game.Social
{
    /// <summary>
    /// Speech bubble (spec 5.3): rounded paper body with a tail pointing at the speaker, the topic icon on the left and one
    /// short line of text. Also shows the goodbye line when a resident leaves a conversation. Pooled by
    /// <see cref="BubbleManager"/>; built by <see cref="BubbleFactory.CreateSpeech"/>.
    /// </summary>
    public sealed class SpeechBubble : BubbleView
    {
        [SerializeField] private Image body;
        [SerializeField] private Image tail;
        [SerializeField] private Image icon;
        [SerializeField] private RectTransform label;

        private BubbleText text;

        /// <inheritdoc/>
        public override BubbleKind Kind { get { return BubbleKind.Speech; } }

        /// <summary>Stores the child references. Called by <see cref="BubbleFactory"/>.</summary>
        internal void Bind(Image bodyImage, Image tailImage, Image iconImage, RectTransform labelRect)
        {
            body = bodyImage;
            tail = tailImage;
            icon = iconImage;
            label = labelRect;
        }

        internal override void Prepare(Camera camera, BubbleFonts fonts)
        {
            base.Prepare(camera, fonts);
            if (label != null)
                text = BubbleText.Ensure(label, fonts, SocialStyle.SpeechFontSize, SocialStyle.SpeechMaxLines);
        }

        /// <summary>Sets icon and line and lays the bubble out around the measured text.</summary>
        internal void Show(Sprite topicIcon, string line)
        {
            const float pad = SocialStyle.SpeechPadding;
            float maxTextHeight = SocialStyle.SpeechLineHeight * SocialStyle.SpeechMaxLines;
            Vector2 textSize = text != null ? text.SetAndMeasure(line, SocialStyle.SpeechMaxTextWidth, maxTextHeight) : Vector2.zero;

            bool hasIcon = topicIcon != null && icon != null;
            if (icon != null)
            {
                icon.enabled = hasIcon;
                icon.sprite = topicIcon;
            }
            float iconBlock = hasIcon ? SocialStyle.SpeechIconSize + (textSize.x > 0f ? SocialStyle.SpeechIconGap : 0f) : 0f;
            float contentHeight = Mathf.Max(hasIcon ? SocialStyle.SpeechIconSize : 0f, textSize.y);
            float bodyWidth = Mathf.Max(pad * 2f + iconBlock + textSize.x, SocialStyle.TailWidth + 2f * SocialStyle.BodySliceBorder);
            float bodyHeight = Mathf.Max(pad * 2f + contentHeight, 2f * SocialStyle.BodySliceBorder);
            float tailVisible = SocialStyle.TailHeight - SocialStyle.TailOverlap;
            Vector2 total = new Vector2(Mathf.Ceil(bodyWidth), Mathf.Ceil(bodyHeight + tailVisible));
            Rect.sizeDelta = total;

            if (body != null)
            {
                var r = body.rectTransform;
                r.anchorMin = new Vector2(0f, 0f);
                r.anchorMax = new Vector2(1f, 1f);
                r.offsetMin = new Vector2(0f, tailVisible);
                r.offsetMax = Vector2.zero;
            }
            if (tail != null)
            {
                var r = tail.rectTransform;
                r.anchorMin = r.anchorMax = new Vector2(0.5f, 0f);
                r.pivot = new Vector2(0.5f, 0f);
                r.sizeDelta = new Vector2(SocialStyle.TailWidth, SocialStyle.TailHeight);
                r.anchoredPosition = Vector2.zero;
            }
            float midY = tailVisible + bodyHeight * 0.5f;
            float left = (total.x - (iconBlock + textSize.x)) * 0.5f;
            if (icon != null && hasIcon)
            {
                var r = icon.rectTransform;
                r.anchorMin = r.anchorMax = new Vector2(0f, 0f);
                r.pivot = new Vector2(0f, 0.5f);
                r.sizeDelta = new Vector2(SocialStyle.SpeechIconSize, SocialStyle.SpeechIconSize);
                r.anchoredPosition = new Vector2(left, midY);
            }
            if (label != null)
            {
                label.anchorMin = label.anchorMax = new Vector2(0f, 0f);
                label.pivot = new Vector2(0f, 0.5f);
                label.anchoredPosition = new Vector2(left + iconBlock, midY);
                label.gameObject.SetActive(textSize.x > 0f);
            }
        }
    }
}
