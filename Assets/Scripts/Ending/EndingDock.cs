using UnityEngine;
using UnityEngine.UI;

namespace MakingJam.Ending
{
    // 엔딩 아래 남색 바: 누적 박수(올라가는 숫자와 S급 기준 게이지)와 들킴 램프.
    // 버튼은 EndingButtons가 같은 바 오른쪽에 붙인다.
    sealed class EndingDock : MonoBehaviour
    {
        // 집계음(EndingSound)과 함께 바로 올라가기 시작한다.
        const int SRankClaps = 6000, MaxStrikes = 3;
        // caught_plate_blank 그림 안에 그려진 꺼진 램프 3개의 가운데(그림 왼쪽 위 기준).
        // lamp_on(48px)은 판의 램프와 같은 크기로 그려져 있어 1:1로 겹친다. 램프 테두리는 판에서 y 25~58, 그림에서 12~45.
        static readonly float[] LampX = { 126.5f, 184.5f, 243.5f };
        const float LampY = 37, LampSize = 48, LabelY = 41;

        Text count;
        Image meter;
        Image[] lamps;
        Text strikeCount;
        int score;
        float shownAt;

        public static EndingDock Build(RectTransform bar)
        {
            var dock = bar.gameObject.AddComponent<EndingDock>();
            dock.BuildCounter(bar);
            dock.BuildStrikes(bar);
            return dock;
        }

        public void Show(int claps, int strikes)
        {
            score = Mathf.Max(0, claps);
            shownAt = Time.unscaledTime;
            for (int i = 0; i < lamps.Length; i++) lamps[i].enabled = i < strikes;
            strikeCount.text = $"{Mathf.Clamp(strikes, 0, MaxStrikes)}/{MaxStrikes}";
            Tick();
        }

        void Update() => Tick();

        // 0에서 최종 박수까지 처음엔 빠르게, 끝에서 천천히 올라간다.
        public static int CountAt(int score, float age)
        {
            float t = Mathf.Clamp01(age / EndingSound.TallySeconds);
            return t >= 1 ? score : Mathf.RoundToInt(score * (1 - Mathf.Pow(1 - t, 3)));
        }

        void Tick()
        {
            int shown = CountAt(score, Time.unscaledTime - shownAt);
            count.text = shown.ToString("N0");
            meter.fillAmount = Mathf.Clamp01(shown / (float)SRankClaps);
        }

        void BuildCounter(RectTransform bar)
        {
            var left = new Vector2(0, .5f);
            var icon = EndingUi.Node(bar, "Clap Icon").gameObject.AddComponent<RawImage>();
            icon.texture = MinigameTextures.Load("Minigame/clap_motion");
            icon.uvRect = new Rect(.5f, 0, .5f, 1);
            icon.raycastTarget = false;
            EndingUi.Place(icon.rectTransform, left, new Vector2(64, 22), new Vector2(64, 64));

            var label = EndingUi.Label(bar, "Clap Label", 36, EndingUi.Sun, true);
            label.text = "누적 박수";
            EndingUi.Place(label.rectTransform, left, new Vector2(138, 22), new Vector2(190, 50));

            count = EndingUi.Label(bar, "Clap Count", 76, EndingUi.Sun, true, TextAnchor.MiddleRight);
            EndingUi.Place(count.rectTransform, left, new Vector2(400, 14), new Vector2(260, 90));

            var empty = EndingUi.Picture(bar, "clap_meter_empty", 1.65f);
            EndingUi.Place(empty.rectTransform, left, new Vector2(64, -36), empty.rectTransform.sizeDelta);
            meter = EndingUi.Picture(empty.transform, "clap_meter_full");
            meter.type = Image.Type.Filled;
            meter.fillMethod = Image.FillMethod.Horizontal;
            var fill = meter.rectTransform;
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = Vector2.one;
            fill.offsetMin = fill.offsetMax = Vector2.zero;
        }

        void BuildStrikes(RectTransform bar)
        {
            var plate = EndingUi.Picture(bar, "caught_plate_blank", 1.2f);
            var plateRect = plate.rectTransform;
            EndingUi.Place(plateRect, new Vector2(0, .5f), new Vector2(720, 0), plateRect.sizeDelta);
            float scale = plateRect.sizeDelta.x / plate.sprite.rect.width;
            var topLeft = new Vector2(0, 1);

            var label = EndingUi.Label(plate.transform, "Strike Label", 30, EndingUi.Muted, true);
            label.text = "들킴";
            EndingUi.Place(label.rectTransform, topLeft, new Vector2(28, -LabelY * scale + 22), new Vector2(90, 44));

            lamps = new Image[LampX.Length];
            for (int i = 0; i < lamps.Length; i++)
            {
                lamps[i] = EndingUi.Picture(plate.transform, "lamp_on");
                EndingUi.Place(lamps[i].rectTransform, new Vector2(0, 1), Vector2.zero, Vector2.one * LampSize * scale);
                lamps[i].rectTransform.pivot = new Vector2(.5f, .5f);
                lamps[i].rectTransform.anchoredPosition = new Vector2(LampX[i], -LampY) * scale;
            }

            strikeCount = EndingUi.Label(plate.transform, "Strike Count", 30, EndingUi.Muted, true,
                TextAnchor.MiddleCenter);
            EndingUi.Place(strikeCount.rectTransform, topLeft, new Vector2(282 * scale, -LabelY * scale + 22),
                new Vector2(70 * scale, 44));
        }
    }
}
