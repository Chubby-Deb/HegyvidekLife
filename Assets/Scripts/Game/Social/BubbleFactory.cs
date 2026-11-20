using HL.Contracts;
using UnityEngine;
using UnityEngine.UI;

namespace HL.Game.Social
{
    /// <summary>
    /// Builds the bubble hierarchies in code: a world-space canvas (layer Bubbles, order <see cref="CanvasOrders.Bubbles"/>,
    /// canvas group, no raycaster) with uGUI images. Used by <c>HL.EditorTools.SocialBuilder</c> to save
    /// <c>Bubbles/Speech.prefab</c>, <c>Reaction.prefab</c> and <c>Thought.prefab</c>, and by <see cref="BubbleManager"/>
    /// as a fallback when a prefab reference is missing. Text components are added later at run time by
    /// <see cref="BubbleText"/>.
    /// </summary>
    public static class BubbleFactory
    {
        /// <summary>Creates a speech bubble object (the caller saves it as a prefab or pools it).</summary>
        public static SpeechBubble CreateSpeech(IconLibrary library)
        {
            GameObject root = CreateRoot("SpeechBubble", new Vector2(200f, 80f));
            var view = root.AddComponent<SpeechBubble>();
            BindBase(view, root);

            Image body = CreateImage("Body", root.transform, library != null ? library.SpeechBody : null, SocialStyle.Paper);
            body.type = body.sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            body.fillCenter = true;
            Image tail = CreateImage("Tail", root.transform, library != null ? library.SpeechTail : null, SocialStyle.Paper);
            if (tail.sprite == null) tail.enabled = false;
            Image icon = CreateImage("Icon", root.transform, null, SocialStyle.Ink);
            icon.preserveAspect = true;
            var labelGo = new GameObject("Label", typeof(RectTransform));
            labelGo.layer = Layers.Bubbles;
            var label = (RectTransform)labelGo.transform;
            label.SetParent(root.transform, false);
            label.anchorMin = label.anchorMax = Vector2.zero;
            label.pivot = new Vector2(0f, 0.5f);
            label.sizeDelta = new Vector2(SocialStyle.SpeechMaxTextWidth, SocialStyle.SpeechLineHeight);

            // draw order: body, tail over the body's bottom border (hides the seam), icon, text
            view.Bind(body, tail, icon, label);
            view.Show(null, string.Empty);
            return view;
        }

        /// <summary>Creates a reaction bubble object.</summary>
        public static ReactionBubble CreateReaction(IconLibrary library)
        {
            GameObject root = CreateRoot("ReactionBubble", SocialStyle.ReactionSize);
            var view = root.AddComponent<ReactionBubble>();
            BindBase(view, root);
            Sprite sprite = library != null ? library.ReactionBalloon(ReactionType.Nod) : null;
            Image balloon = CreateImage("Balloon", root.transform, sprite, Color.white);
            balloon.preserveAspect = true;
            view.Bind(balloon);
            view.Show(sprite);
            return view;
        }

        /// <summary>Creates a thought bubble object.</summary>
        public static ThoughtBubble CreateThought(IconLibrary library)
        {
            GameObject root = CreateRoot("ThoughtBubble", SocialStyle.ThoughtSize);
            var view = root.AddComponent<ThoughtBubble>();
            BindBase(view, root);
            Image cloud = CreateImage("Cloud", root.transform, library != null ? library.ThoughtCloud : null, Color.white);
            cloud.preserveAspect = true;
            if (cloud.sprite == null) cloud.color = SocialStyle.Paper;
            Image icon = CreateImage("Icon", root.transform, null, SocialStyle.Ink);
            icon.preserveAspect = true;
            view.Bind(cloud, icon);
            view.Show(null, false);
            return view;
        }

        private static GameObject CreateRoot(string name, Vector2 size)
        {
            var root = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup), typeof(CanvasScaler));
            root.layer = Layers.Bubbles;
            var rect = (RectTransform)root.transform;
            rect.pivot = new Vector2(0.5f, 0f);
            rect.sizeDelta = size;
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = CanvasOrders.Bubbles;
            canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.dynamicPixelsPerUnit = 3f;
            scaler.referencePixelsPerUnit = 100f;
            var group = root.GetComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;
            return root;
        }

        private static void BindBase(BubbleView view, GameObject root)
        {
            view.BindBase(root.GetComponent<Canvas>(), root.GetComponent<CanvasGroup>(), (RectTransform)root.transform);
        }

        private static Image CreateImage(string name, Transform parent, Sprite sprite, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.layer = Layers.Bubbles;
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }
    }
}
