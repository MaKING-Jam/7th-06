using MakingJam.Core;
using UnityEngine;

namespace MakingJam.NPC
{
    public sealed partial class NpcTeamBridge
    {
        Texture2D frames;
        readonly Texture2D[] ribbons = new Texture2D[3];
        GUIStyle hudText, hudTitle;
        static readonly Color Navy = new Color32(16, 23, 51, 255);
        static readonly string[] Times = { "아침", "낮", "밤" };
        static readonly string[] Places = { "상가 거리", "공원", "공사장" };
        const float Side = 20, Top = 14, Bottom = 18;
        static float HudScale => Mathf.Min(Screen.width / 1670f, Screen.height / 941f);

        // HudFrames의 글자 없는 패널을 좌상단 기준 픽셀 좌표로 읽는다.
        static void Slice(Texture2D image, Rect source, Rect dest)
        {
            GUI.DrawTextureWithTexCoords(dest, image, new Rect(source.x / image.width,
                1 - source.yMax / image.height, source.width / image.width, source.height / image.height));
        }

        // 화면 픽셀 크기로 직접 그려 소수 배율에서 글자가 번지지 않게 한다.
        // title: 큰 제목 글꼴(KBO 다이아고딕)
        void HudLabel(Rect r, string text, int size, Color color, bool title = false)
        {
            var style = title ? hudTitle : hudText;
            float s = HudScale;
            var matrix = GUI.matrix;
            GUI.matrix = Matrix4x4.identity;
            style.fontSize = Mathf.RoundToInt(size * s);
            style.normal.textColor = GameFont.ImGuiTextColor(color);
            // 마우스를 올려도 호버 색으로 바뀌지 않게 normal 상태로 그리고, 넘친 글자를 자르지 않는다.
            style.clipping = TextClipping.Overflow;
            style.Draw(new Rect(Mathf.Round(r.x * s), Mathf.Round(r.y * s),
                Mathf.Round(r.width * s), Mathf.Round(r.height * s)), new GUIContent(text), false, false, false, false);
            GUI.matrix = matrix;
        }

        public void DrawScore()
        {
            // Slice(frames, new Rect(58, 63, 343, 86), new Rect(Side, Top, 343, 86));
            // 점수 연동 전에는 빈 트랙 부분으로 시안의 예시 점수를 가린다.
            // Slice(frames, new Rect(238, 113, 80, 15), new Rect(Side + 87, Top + 50, 80, 15));
            //HudLabel(new Rect(Side + 79, Top + 7, 150, 38), PlayerInfo.score.ToString() + " / 1000", 27, Navy);
            // HudLabel(new Rect(Side + 236, Top + 7, 90, 38), "누적 0", 20, Navy);
        }

        void DrawClock(float center)
        {
            int index = (int)game.CurrentRound;
            if (!ribbons[index])
                ribbons[index] = Resources.Load<Texture2D>("HudRibbon" + game.CurrentRound);
            GUI.DrawTexture(new Rect(center - 148, Top, 296, 81), ribbons[index]);
            Slice(frames, new Rect(735, 144, 200, 71), new Rect(center - 100, Top + 81, 200, 71));
            HudLabel(new Rect(center - 1, Top, 86, 82), Times[index], 34,
                game.CurrentRound == Round.Night ? Gold : Navy, true);
            // 챌린지 모드: 남은 시간 대신 전체 경과 시간
            int time = Mathf.Max(0, Mathf.CeilToInt(game.RemainingSeconds));
            string clock = game.Mode == GameMode.Challenge ? GameManager.Clock(game.ElapsedSeconds) : $"{time / 60}:{time % 60:00}";
            HudLabel(new Rect(center - 11, Top + 96, 90, 48), clock, game.Mode == GameMode.Challenge && clock.Length > 5 ? 24 : 30, Navy);
        }

        void DrawLocation(float right)
        {
            Slice(frames, new Rect(1264, 63, 325, 82), new Rect(right, Top, 325, 82));
            HudLabel(new Rect(right + 7, Top, 96, 82), "들킴", 29, Navy);
            for (int i = 0; i < 3; i++)
                Slice(frames, new Rect(i < Strikes ? 1381 : 1442, 73, 54, 60), new Rect(right + 117 + i * 61, Top + 10, 54, 60));

            float x = player.transform.position.x;
            int row = x < -6 ? 1 : x < 6 ? 0 : 2;
            float y = Top + 86;
            Slice(frames, new Rect(1264, 149, 325, 67), new Rect(right, y, 325, 67));
            if (row != 0)
            {
                Slice(frames, new Rect(1420, 162, 70, 41), new Rect(right + 45, y + 13, 70, 41));
                var icon = row == 1 ? new Rect(1376, 757, 46, 35) : new Rect(1368, 827, 49, 34);
                Slice(frames, icon, new Rect(right + 53, y + 13, 54, 41));
            }
            HudLabel(new Rect(right + 134, y, 165, 67), Places[row], 26, Color.white);
        }

        void ItemCard(float y, bool banana, string description, float remaining, float duration)
        {
            var source = new Rect(89, banana ? 812 : 731, 245, 77);
            var card = new Rect(Side, y, source.width, source.height);
            if (remaining > 0 && duration > 0)
            {
                float darkHeight = card.height * Mathf.Clamp01(remaining / duration);
                GUI.color = new Color(.55f, .58f, .65f);
                Slice(frames, new Rect(source.x, source.y, source.width, darkHeight),
                    new Rect(card.x, card.y, card.width, darkHeight));
                GUI.color = Color.white;
                source.yMin += darkHeight;
                card.yMin += darkHeight;
            }
            if (card.height > 0) Slice(frames, source, card);
            if (banana && placingBanana)
            {
                float width = card.width * Mathf.Clamp01((Time.time - startedAt) / BananaSeconds);
                GUI.color = new Color(1f, .78f, .35f);
                Slice(frames, new Rect(source.x, source.y, width, source.height),
                    new Rect(card.x, card.y, width, card.height));
                GUI.color = Color.white;
            }
            HudLabel(new Rect(Side + 98, y + 13, 26, 24), banana ? "E" : "Q", 17, Color.white);
            HudLabel(new Rect(Side + 136, y + 9, 86, 33), banana ? "바나나" : "확성기", 22, Navy);
            HudLabel(new Rect(Side + 89, y + 36, 148, 29), description, 17, Navy);
        }

        void DrawPlayHud()
        {
            if (Event.current.type != EventType.Repaint) return;
            if (!frames) frames = Resources.Load<Texture2D>("HudFrames");
            hudText ??= new GUIStyle { font = GameFont.Get(), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            hudTitle ??= new GUIStyle { font = GameFont.Title(), alignment = TextAnchor.MiddleCenter };
            var previous = GUI.matrix;
            float scale = HudScale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            float w = Screen.width / scale, h = Screen.height / scale;
            GUI.color = Color.white;
            DrawScore();
            DrawClock(w / 2);
            DrawLocation(w - Side - 325);
            float y = h - Bottom - 159;
            float wait = megaphone.CooldownRemaining;
            ItemCard(y, false, wait > 0 ? $"재사용 {Mathf.CeilToInt(wait)}초" : player.CanAct ? "호출 · 의심 조금씩" : "사용 불가",
                wait, megaphone.Cooldown);
            var banana = slots[0];
            float cooldown = CooldownOf(NpcQuest.Banana);
            string status = placingBanana ? "설치 중" :
                banana.Phase == Phase.Placed && director.TrapArmed ? "꾹 눌러 옮기기" :
                banana.Phase == Phase.Evidence ? "증거 남음" :
                banana.Phase != Phase.Idle ? "사고 발생" :
                cooldown > 0 ? $"재사용 {Mathf.CeilToInt(cooldown)}초" : "꾹 눌러 설치";
            ItemCard(y + 81, true, status, cooldown, NpcTuning.DeviceCooldown);
            GUI.matrix = previous;
            if (director.AudienceCount > 0)
                Note(54, 61, $"관객 {director.AudienceCount}명", Tone.Info, 104, 12, compact: true);
        }
    }
}
