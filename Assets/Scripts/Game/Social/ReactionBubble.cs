using UnityEngine;
using UnityEngine.UI;

namespace HL.Game.Social
{
    /// <summary>
    /// Reaction bubble (spec 5.3): the round Kenney emote balloon of the listener's reaction (laugh, heart, nod, shrug,
    /// annoyed, shocked), popping in above the head. Pooled by <see cref="BubbleManager"/>; built by
    /// <see cref="BubbleFactory.CreateReaction"/>.
    /// </summary>
    public sealed class ReactionBubble : BubbleView
    {
        [SerializeField] private Image balloon;

        /// <inheritdoc/>
        public override BubbleKind Kind { get { return BubbleKind.Reaction; } }

        /// <summary>Stores the child reference. Called by <see cref="BubbleFactory"/>.</summary>
        internal void Bind(Image balloonImage)
        {
            balloon = balloonImage;
        }

        /// <summary>Shows the balloon sprite of a reaction.</summary>
        internal void Show(Sprite reactionBalloon)
        {
            Rect.sizeDelta = SocialStyle.ReactionSize;
            if (balloon == null) return;
            balloon.sprite = reactionBalloon;
            balloon.enabled = reactionBalloon != null;
            balloon.preserveAspect = true;
            var r = balloon.rectTransform;
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = Vector2.zero;
            r.offsetMax = Vector2.zero;
        }
    }
}
