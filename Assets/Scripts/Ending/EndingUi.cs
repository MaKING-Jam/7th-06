using MakingJam.NPC;
using UnityEngine;
using UnityEngine.UI;

namespace MakingJam.Ending
{
    // 엔딩 화면 uGUI 조각을 코드로 만드는 도우미. 글꼴은 게임 전체와 같은 GameFont를 쓴다.
    static class EndingUi
    {
        public static readonly Color Ink = new Color32(16, 21, 41, 255);
        public static readonly Color Sun = new Color32(255, 218, 67, 255);
        public static readonly Color Cream = new Color32(255, 249, 232, 255);
        public static readonly Color Muted = new Color32(218, 227, 252, 255);

        public static RectTransform Node(Transform parent, string name)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }

        // anchor와 pivot을 같은 점에 두고 그 점에서 position만큼 떨어뜨린다(위로 +y).
        public static RectTransform Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        public static Image Picture(Transform parent, string sprite, float scale = 1)
        {
            var art = EndingArt.Get(sprite);
            var image = Node(parent, sprite).gameObject.AddComponent<Image>();
            image.sprite = art;
            image.raycastTarget = false;
            if (art) image.rectTransform.sizeDelta = art.rect.size * scale;
            return image;
        }

        // 큰 숫자·제목은 KBO 다이아고딕, 그 밖의 글자는 본문 글꼴. 남색 외곽선으로 그림 위에서도 읽히게 한다.
        public static Text Label(Transform parent, string name, int size, Color color, bool title,
            TextAnchor alignment = TextAnchor.MiddleLeft)
        {
            var text = Node(parent, name).gameObject.AddComponent<Text>();
            text.font = title ? GameFont.Title() : GameFont.Get();
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            var outline = text.gameObject.AddComponent<Outline>();
            outline.effectColor = Ink;
            outline.effectDistance = new Vector2(3, -3);
            return text;
        }

        // 기본·호버 그림을 바꿔 끼우는 버튼. 호버 그림이 없으면 살짝 어둡게만 한다.
        public static Button SpriteButton(Transform parent, string normal, string hover, float scale)
        {
            var image = Picture(parent, normal, scale);
            image.raycastTarget = true;
            image.preserveAspect = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var hoverArt = hover != null ? EndingArt.Get(hover) : null;
            if (hoverArt)
            {
                button.transition = Selectable.Transition.SpriteSwap;
                button.spriteState = new SpriteState
                {
                    highlightedSprite = hoverArt, pressedSprite = hoverArt, selectedSprite = image.sprite
                };
            }
            var nav = button.navigation;
            nav.mode = Navigation.Mode.None;
            button.navigation = nav;
            return button;
        }
    }
}
