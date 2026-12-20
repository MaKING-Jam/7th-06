using MakingJam.Core;
using UnityEngine;
using C = MinigameColors;
using S = MinigameSkin;
using T = MinigameTextures;

namespace MakingJam.Player
{
    // 계속 나대용 결과 화면. 최종 박수에 맞는 그림(ChallengeResultArt)을 카드로 위에 두고 판 안에 기록을 쓰며,
    // 처음으로·다시 하기 버튼은 엔딩 화면과 같은 그림으로 카드 밖 아래에 둔다.
    public sealed class ChallengeResultView : MonoBehaviour
    {
        const string GameTitle = "영웅은 셀프입니다!";
        const float FadeSeconds = .35f, ButtonScale = .5f, ButtonGap = 16;
        static readonly Rect Screen960 = new Rect(0, 0, S.Width, S.Height);
        // 그림(16:9)을 줄인 카드. 카드 안은 960×540 좌표로 그린 뒤 이 크기로 줄인다.
        static readonly Rect Card = new Rect(72, 10, 816, 459);

        PlayerSandbox sandbox;
        ChallengeRun run;
        ChallengeResultArt art;
        float shownAt = -1;

        public void Bind(PlayerSandbox owner) => sandbox = owner;

        bool Visible => sandbox && sandbox.game && sandbox.game.Mode == GameMode.Challenge &&
                        sandbox.game.State == GameState.Finished && !CutIn.Active && Run && Run.HasResult;

        ChallengeRun Run => run ? run : run = sandbox.game.GetComponent<ChallengeRun>();

        void OnGUI()
        {
            if (!Visible || Screen.height <= 0)
            {
                shownAt = -1;
                return;
            }
            if (shownAt < 0)
            {
                shownAt = Time.unscaledTime;
                art = ChallengeResultArt.For(Run.FinalScore);
                GameAudio.Play(Run.NewRecord ? "s31_judge_1" : "s53_notify_1", .45f);
            }
            float age = Time.unscaledTime - shownAt;
            int depth = GUI.depth;
            GUI.depth = -20;
            S.Begin();
            try
            {
                var tint = GUI.color;
                GUI.color = new Color(1, 1, 1, Mathf.Clamp01(age / FadeSeconds));
                S.Fill(Screen960, C.Navy);
                DrawCard(age);
                DrawButtons();
                GUI.color = tint;
            }
            finally
            {
                S.End();
                GUI.depth = depth;
            }
        }

        void DrawCard(float age)
        {
            var screen = GUI.matrix;
            GUI.matrix = screen * Matrix4x4.TRS(new Vector3(Card.x, Card.y), Quaternion.identity, Vector3.one * (Card.width / S.Width));
            if (S.Repaint) S.Cover(T.Load(art.Picture), Screen960);
            DrawRecord(art.Board, age);
            GUI.matrix = screen;
        }

        // 판 안: 제목과 모드 이름 → 최종 박수(가장 크게) → 기록 2×2 → 마무리 한 줄.
        // 판 오른쪽 위는 나대용의 손이 잡고 있으므로 이름표와 NEW RECORD는 손가락 앞에서 끝낸다.
        void DrawRecord(Rect b, float age)
        {
            var r = Run;
            const float pad = 18;
            float topRight = art.TopRight - 6;
            S.Label(new Rect(b.x + pad, b.y + 8, b.width, 32), GameTitle, 22, C.Ink, TextAnchor.MiddleLeft, false, true);
            var plate = new Rect(topRight - 150, b.y + 12, 150, 30);
            if (S.Repaint) T.Plate.Draw(plate, false, false, false, false);
            S.Label(plate, ChallengeMode.DisplayName, 16, C.Cream, TextAnchor.MiddleCenter, true, true);

            S.Label(new Rect(b.x + pad, b.y + 44, b.width, 22), "최종 박수", 16, C.Muted, TextAnchor.MiddleLeft);
            S.Label(new Rect(b.x + pad, b.y + 62, b.width - 2 * pad, 70), $"{r.FinalScore:N0}", 62, C.Gold,
                TextAnchor.MiddleLeft, true, true);
            if (r.NewRecord) DrawNewRecord(new Vector2(topRight - 75, b.y + 62), age);

            float column = (art.RowsRight - b.x - 2 * pad - 20) / 2, left = b.x + pad, right = left + column + 20;
            float y = b.y + 138, y2 = y;
            Row(ref y, left, column, "개인 최고", $"{r.Best:N0}");
            Row(ref y, left, column, "생존 시간", GameManager.Clock(r.SurvivedSeconds));
            Row(ref y2, right, column, "도달 일차", $"{r.DayReached}일차 {GameManager.TimeName(r.TimeReached)}");
            Row(ref y2, right, column, "구출 성공", $"{r.Rescues}회");

            S.Label(new Rect(b.x, b.yMax - 26, art.RowsRight - b.x, 22),
                $"정의로에게 {ChallengeMode.MaxStrikes}번 들켜 막을 내렸다!", 14, C.Coral);
        }

        static void Row(ref float y, float x, float w, string label, string value)
        {
            S.Fill(new Rect(x, y + 33, w, 2), C.Track);
            S.Label(new Rect(x, y, w, 34), label, 16, C.Muted, TextAnchor.MiddleLeft);
            S.Label(new Rect(x, y, w, 34), value, 20, C.Ink, TextAnchor.MiddleRight);
            y += 36;
        }

        // 최고 기록 갱신: 통통 튀며 나타나 숨 쉬듯 반짝이는 붉은 도장
        static void DrawNewRecord(Vector2 center, float age)
        {
            float pop = Mathf.Lerp(1.6f, 1f, S.EaseOutBack(Mathf.Clamp01((age - .25f) * 3f)));
            if (age < .25f) return;
            float pulse = .5f + .5f * Mathf.Sin(Time.unscaledTime * 6f);
            var badge = new Rect(center.x - 64 * pop, center.y - 15 * pop, 128 * pop, 30 * pop);
            S.Round(S.Inset(badge, -3), C.Gold.WithAlpha(.35f + .4f * pulse));
            S.Round(badge, C.Coral, true);
            S.Label(badge, "NEW RECORD!", Mathf.RoundToInt(16 * pop), C.Cream, TextAnchor.MiddleCenter, true, true);
        }

        // 카드 아래 가운데에 처음으로 · 다시 하기(계속 나대용을 처음부터)를 엔딩 화면과 같은 그림으로 둔다.
        void DrawButtons()
        {
            var home = T.Load("Ending/btn_home_normal");
            var retry = T.Load("Ending/btn_restart_normal");
            if (!home || !retry) return;
            Vector2 homeSize = new Vector2(home.width, home.height) * ButtonScale;
            Vector2 retrySize = new Vector2(retry.width, retry.height) * ButtonScale;
            float x = S.Width / 2 - (homeSize.x + ButtonGap + retrySize.x) / 2;
            float y = Card.yMax + (S.Height - Card.yMax - homeSize.y) / 2;
            if (SpriteButton(new Rect(x, y, homeSize.x, homeSize.y), "btn_home")) sandbox.ReturnToTitle();
            if (SpriteButton(new Rect(x + homeSize.x + ButtonGap, y, retrySize.x, retrySize.y), "btn_restart"))
                sandbox.RetryGame();
        }

        static bool SpriteButton(Rect rect, string art)
        {
            bool hover = rect.Contains(Event.current.mousePosition);
            var texture = T.Load("Ending/" + art + (hover ? "_hover" : "_normal"));
            if (texture && S.Repaint) GUI.DrawTexture(rect, texture, ScaleMode.ScaleToFit);
            return GUI.Button(rect, GUIContent.none, GUIStyle.none);
        }
    }
}
