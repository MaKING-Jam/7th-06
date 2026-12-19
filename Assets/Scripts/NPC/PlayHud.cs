using UnityEngine;

namespace MakingJam.NPC
{
    public sealed partial class NpcTeamBridge
    {
        Texture2D layout, variants;
        GUIStyle hudText;
        static readonly Color Paper = new Color(1, .973f, .925f);
        static readonly Color Navy = new Color(.035f, .055f, .15f);

        // 원본 PNG의 좌상단 기준 픽셀 좌표. UV로 필요한 조각만 표시한다.
        static void Slice(Texture2D image, Rect source, Rect dest)
        {
            GUI.DrawTextureWithTexCoords(dest, image, new Rect(source.x / image.width,
                1 - source.yMax / image.height, source.width / image.width, source.height / image.height));
        }

        void Value(Rect rect, string value, int size)
        {
            Fill(rect, Paper);
            hudText.fontSize = size;
            GUI.Label(rect, value, hudText);
        }

        void DrawPlayHud()
        {
            if (Event.current.type != EventType.Repaint) return;
            if (!layout) layout = Resources.Load<Texture2D>("HudLayout");
            if (!variants) variants = Resources.Load<Texture2D>("HudVariants");
            hudText ??= new GUIStyle {
                font = GameFont.Get(), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter,
                normal = { textColor = Navy }
            };
            var previous = GUI.matrix;
            float scale = Mathf.Min(Screen.width / 1670f, Screen.height / 941f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            float w = Screen.width / scale, h = Screen.height / scale;
            GUI.color = Color.white;

            // 점수 시스템 연동 전에는 초기 상태만 표시한다.
            const float side = 20, top = 14, bottom = 18;
            Slice(layout, new Rect(58, 63, 343, 86), new Rect(side, top, 343, 86));
            Value(new Rect(side + 81, top + 12, 149, 32), "0 / 1000", 24);
            Value(new Rect(side + 240, top + 12, 85, 32), "누적 0", 18);
            // 빈 트랙을 먼저 덮어 원본 예시 점수가 남지 않게 한다.
            Fill(new Rect(side + 87, top + 50, 228, 15), Navy);
            Fill(new Rect(side + 86, top + 53, 3, 9), Navy);
            float center = w / 2;
            Slice(variants, new Rect(646, 66 + 306 * (int)game.CurrentRound, 380, 111),
                new Rect(center - 148, top, 296, 82));
            if (game.CurrentRound == MakingJam.Core.Round.Afternoon)
            {
                // 리본의 빈 부분으로 원본 오자를 가리고 한글 폰트로 표시한다.
                var title = new Rect(center + 20, top + 13, 48, 52);
                Slice(variants, new Rect(925, 390, 30, 70), title);
                hudText.fontSize = 39;
                hudText.normal.textColor = new Color(1f, .8f, .02f);
                GUI.Label(title, "낮", hudText);
                hudText.normal.textColor = Navy;
            }
            Slice(layout, new Rect(735, 145, 200, 69), new Rect(center - 100, top + 82, 200, 69));
            int time = Mathf.CeilToInt(game.RemainingSeconds);
            Value(new Rect(center - 10, top + 102, 91, 34), $"{time / 60}:{time % 60:00}", 30);

            float right = w - side - 325;
            Slice(layout, new Rect(1264, 63, 325, 82), new Rect(right, top, 325, 82));
            for (int i = 0; i < 3; i++)
                Slice(layout, new Rect(i < Strikes ? 1381 : 1442, 73, 54, 60),
                    new Rect(right + 117 + i * 61, top + 10, 54, 60));
            float x = player.transform.position.x;
            int row = x < -6 ? 1 : x < 6 ? 0 : 2;
            Slice(variants, new Rect(1191, 180 + 306 * row, 428, 89), new Rect(right, top + 86, 325, 67));

            float y = h - bottom - 159;
            Slice(layout, new Rect(89, 731, 245, 77), new Rect(side, y, 245, 77));
            Slice(layout, new Rect(89, 812, 245, 78), new Rect(side, y + 81, 245, 78));
            int wait = Mathf.CeilToInt(megaphone.CooldownRemaining);
            if (wait > 0 || !player.CanAct)
                Value(new Rect(side + 93, y + 42, 132, 22), wait > 0 ? $"재사용 {wait}초" : "사용 불가", 16);
            var banana = slots[0];
            int cooldown = Mathf.CeilToInt(CooldownOf(NpcQuest.Banana));
            string status = placingBanana ? "설치 중" :
                banana.Phase == Phase.Placed && director.TrapArmed ? "꾹 눌러 옮기기" :
                banana.Phase == Phase.Evidence ? "증거 남음" :
                banana.Phase != Phase.Idle ? "사고 발생" :
                cooldown > 0 ? $"재사용 {cooldown}초" : null;
            if (status != null) Value(new Rect(side + 92, y + 122, 134, 23), status, 16);
            GUI.matrix = previous;
            if (director.AudienceCount > 0)
                Label(34, 58, 150, $"관객 {director.AudienceCount}명", Gold);
        }
    }
}
