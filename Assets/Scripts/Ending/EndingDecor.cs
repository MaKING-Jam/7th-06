using UnityEngine;

namespace MakingJam.Ending
{
    // 엔딩 패널 위에 EndingStory의 그림을 얹는다. 패널마다 처음 열 때 한 번만 만들고,
    // 다시 열면 EndingPop이 등장 연출만 다시 재생한다.
    static class EndingDecor
    {
        const string RootName = "Decor";
        const float EndingCanvasWidth = 1920;
        static readonly Vector2 TopLeft = new Vector2(0, 1), TopRight = new Vector2(1, 1);
        // 씬의 빨간 띠(red_band_with_plate_blank) 위 등급 제목 자리(캔버스 왼쪽 위 기준).
        // 문구가 그려진 원래 띠(red_band_*_full)의 제목 자리(46, 678)에서 10px 내렸다. 띠와 같은 0.98배.
        static readonly Vector2 TitleAt = new Vector2(46, 688);
        const float TitleScale = .98f;
        // 남색 상자는 오른쪽으로 갈수록 올라가는 사다리꼴이다. 글 가운데를 상자 가운데(y≈745)에 두고
        // 한글 글꼴이 아래로 앉는 만큼 4px 올린 뒤, 상자 기울기만큼 함께 기울인다.
        static readonly Vector2 CaptionCenter = new Vector2(1235, 741), CaptionSize = new Vector2(1150, 124);
        const float CaptionTilt = 1.4f;

        public static void Apply(GameObject panel, EndingStory story)
        {
            if (panel.transform.Find(RootName)) return;
            var root = EndingUi.Node(panel.transform, RootName);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;
            if (story.Title != null) AddBand(root, story);
            foreach (var layer in story.Layers) Add(root, layer);
        }

        static void AddBand(RectTransform root, EndingStory story)
        {
            Add(root, new EndingLayer(story.Title, TitleAt.x, TitleAt.y, TitleScale, 0, .15f));
            var caption = EndingUi.Label(root, "Caption", 40, EndingUi.Cream, true, TextAnchor.MiddleCenter);
            caption.supportRichText = true;
            caption.lineSpacing = 1.15f;
            caption.text = story.Caption;
            var rect = EndingUi.Place(caption.rectTransform, TopLeft, Vector2.zero, CaptionSize);
            rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = new Vector2(CaptionCenter.x, -CaptionCenter.y);
            rect.localEulerAngles = new Vector3(0, 0, CaptionTilt);
        }

        static void Add(RectTransform root, EndingLayer layer)
        {
            var image = EndingUi.Picture(root, layer.Sprite, layer.Scale);
            var rect = image.rectTransform;
            float x = layer.RightAligned ? layer.Position.x - EndingCanvasWidth : layer.Position.x;
            EndingUi.Place(rect, layer.RightAligned ? TopRight : TopLeft, new Vector2(x, -layer.Position.y),
                rect.sizeDelta);
            rect.localEulerAngles = new Vector3(0, 0, layer.Angle);
            bool stamp = layer.Sprite == "title_S_rank" || layer.Sprite == "emblem_S";
            if (stamp)
            {
                // 왼쪽 위 기준 배치를 유지한 채 그림 중심에서 확대한다.
                var center = rect.TransformPoint(rect.rect.center);
                rect.pivot = new Vector2(.5f, .5f);
                rect.position = center;
            }
            EndingPop.Attach(image.gameObject, layer.Delay, stamp);
        }
    }
}
