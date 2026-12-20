using UnityEngine;

namespace MakingJam.Ending
{
    // 엔딩 패널에 얹는 그림 한 장. 위치는 1920×1080 엔딩 캔버스의 왼쪽 위 기준 좌표이고,
    // RightAligned면 x가 그림의 오른쪽 끝이다(시간대마다 길이가 다른 인용구 상자용).
    public readonly struct EndingLayer
    {
        public readonly string Sprite;
        public readonly Vector2 Position;
        public readonly float Scale, Angle, Delay;
        public readonly bool RightAligned;

        public EndingLayer(string sprite, float x, float y, float scale = 1, float angle = 0, float delay = 0,
            bool rightAligned = false)
        {
            Sprite = sprite;
            Position = new Vector2(x, y);
            Scale = scale;
            Angle = angle;
            Delay = delay;
            RightAligned = rightAligned;
        }
    }

    // 엔딩 7종의 구성. 순서는 GameManager.GetGrade()의 번호(0 S급 … 6 밤 검거)와 같다.
    // 배경 그림과 빈 띠는 Main 씬의 EndingCanvas 패널에 있고, 여기에는 그 위에 얹는 그림과 글만 둔다.
    public sealed class EndingStory
    {
        public const int Count = 7;
        public const int RankS = 0, Citizen = 3;

        public readonly EndingLayer[] Layers;
        // 관종 엔딩의 빨간 띠: 등급 제목 그림과 남색 상자 안의 두 줄 설명(리치 텍스트). 그 밖의 엔딩은 null.
        public readonly string Title, Caption;

        EndingStory(params EndingLayer[] layers) => Layers = layers;

        EndingStory(string title, string caption, params EndingLayer[] layers) : this(layers)
        {
            Title = title;
            Caption = caption;
        }

        const string Hero = "<color=#ff6262>나대용</color>", Officer = "<color=#66baff>정의로</color>";

        public static EndingStory Of(int id) => All[Mathf.Clamp(id, 0, Count - 1)];

        static readonly EndingStory[] All =
        {
            // S급: 명예의 전당 태그와 S 엠블럼
            new EndingStory("title_S_rank",
                $"광장 한가운데 {Hero}의 동상이 세워졌다.\n햇살동의 사람들은 대대로 그를 기억할 것이다.",
                new EndingLayer("black_tag_hall_of_fame", 44, 36, 1, 4, .25f),
                new EndingLayer("emblem_S", 1510, 18, .74f, -10, .9f)),
            // A급: 신문 1면. 신문 그림의 도장은 띠에 가려 조각만 보이므로 그 위를 덮어 글씨가 비치는 호외 도장을 크게 찍는다.
            new EndingStory("title_A_rank",
                $"신문 1면에 실리자 싸인 요청이 세 건 들어왔다.\n그중 한 명은 {Officer}였다.",
                new EndingLayer("stamp_overlay", 1625, 478, 1.35f, 8, 1.1f)),
            // B급: 알아보는 주민들의 말풍선
            new EndingStory("title_B_rank",
                $"이제는 길을 걷기만 해도 주민들이 먼저 알아본다.\n{Hero}은 오늘도 괜히 광장을 세 바퀴 더 돌았다.",
                new EndingLayer("bubble1_text", 1250, 60, 1.15f, -4, .35f),
                new EndingLayer("bubble2_text", 880, 200, 1, 6, .8f)),
            // 평범한 시민: 생각 상자와 제목이 씬에 있다.
            new EndingStory(),
            News("morning"),
            News("day"),
            News("night"),
        };

        // 검거 뉴스 3종은 시간대만 다르다: 채널 태그, LIVE 시계, 나대용의 한마디.
        static EndingStory News(string time) => new EndingStory(
            new EndingLayer("channel_tag_" + time, 44, 40, 1.1f, 0, .2f),
            new EndingLayer("live_clock_" + time, 1876, 40, 1.1f, 0, .3f, true),
            new EndingLayer("quote_box_" + time, 1876, 616, 1.15f, 0, 1f, true));
    }
}
