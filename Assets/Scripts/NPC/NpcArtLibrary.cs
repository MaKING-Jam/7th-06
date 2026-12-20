using System;
using UnityEngine;

namespace MakingJam.NPC
{
    // Tools → NPC → Apply Town Art가 hero_graphic 시트를 잘라 채운다. 런타임은 Resources에서 읽는다.
    public sealed class NpcArtLibrary : ScriptableObject
    {
        [Serializable]
        public sealed class Skin
        {
            public string id;
            // 이동 시트는 위에서부터 정면·후면·오른쪽 행, 행마다 4칸. 왼쪽은 오른쪽을 flipX.
            public Sprite[] walk = Array.Empty<Sprite>();
            public Sprite[] run = Array.Empty<Sprite>();
            // 대기는 같은 방향 순서로 행마다 2칸.
            public Sprite[] idle = Array.Empty<Sprite>();
            public Sprite[] clap = Array.Empty<Sprite>();
            public Sprite[] slip = Array.Empty<Sprite>();
            public Sprite[] inspect = Array.Empty<Sprite>();
            public Sprite[] signal = Array.Empty<Sprite>();
            public Sprite[] setup = Array.Empty<Sprite>();
            public Sprite[] bow = Array.Empty<Sprite>();
            public Sprite witness;
            public Sprite stun;
            [Min(.1f)] public float scale = 1;
        }

        public Skin officer = new Skin();
        public Skin player = new Skin();
        public Skin[] residents = Array.Empty<Skin>();
        // 증거 시트 4종(실뭉치·봉지·공구·실), 각 2칸.
        public Sprite[] evidence = Array.Empty<Sprite>();
        public Font font;

        static NpcArtLibrary cached;
        static bool searched;

        public static NpcArtLibrary Load()
        {
            if (!searched)
            {
                searched = true;
                cached = Resources.Load<NpcArtLibrary>("NpcArtLibrary");
            }
            return cached;
        }

        public Sprite Evidence(NpcQuest quest, int frame)
        {
            // 바나나 봉지, 고양이 실뭉치, 사다리 공구, 풍선 끈
            int sheet = quest switch { NpcQuest.Cat => 0, NpcQuest.Banana => 1, NpcQuest.Ladder => 2, _ => 3 };
            int index = sheet * 2 + (frame & 1);
            return index < evidence.Length ? evidence[index] : null;
        }
    }

    // WebGL에는 OS 글꼴이 없으므로 프로젝트에 포함한 한글 글꼴을 먼저 쓴다.
    public static class GameFont
    {
        static Font fallback, title;

        // WebGL의 Linear 렌더링에서는 IMGUI 글자색이 선형 값으로 전달된다.
        // 화면 기준으로 지정한 팔레트를 변환하되 알파와 이미지 색은 유지한다.
        public static Color ImGuiTextColor(Color srgb)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if (QualitySettings.activeColorSpace == ColorSpace.Linear)
                return srgb.linear;
#endif
            return srgb;
        }

        public static Font Get()
        {
            var art = NpcArtLibrary.Load();
            if (art && art.font) return art.font;
            if (!fallback)
                fallback = Font.CreateDynamicFontFromOSFont(
                    new[] { "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans CJK KR" }, 16);
            return fallback;
        }

        // 라운드 카드·판 제목·판정 도장 같은 큰 제목용 글꼴 (KBO 다이아고딕 Bold). 없으면 본문 글꼴.
        public static Font Title()
        {
            if (!title) title = Resources.Load<Font>("Fonts/KBODiaGothic-Bold");
            return title ? title : Get();
        }
    }
}
