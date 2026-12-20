using MakingJam.Core;
using MakingJam.Ending;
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
        bool tallied;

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
                tallied = false;
                art = ChallengeResultArt.For(Run.FinalScore);
                if (Run.FinalScore > 0) GameAudio.Play("s51_tally_1", .14f);
            }
            float age = Time.unscaledTime - shownAt;
            if (!tallied && (Run.FinalScore == 0 || age >= EndingSound.TallySeconds))
            {
                tallied = true;
                GameAudio.Play(Run.NewRecord ? "s31_judge_1" : "s53_notify_1", .45f);
            }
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

        // 위쪽 손 바로 아래까지 판 전체를 쓰고, 아래쪽 세 칸만 가리키는 손 앞에서 끝낸다.
        void DrawRecord(Rect b, float age)
        {
            if (!S.Repaint) return;
            var r = Run;
            float left = b.x + 18, right = b.xMax - 18, top = b.y;
            S.Label(new Rect(left, top + 10, 330, 34), GameTitle, 24, C.Ink, TextAnchor.MiddleLeft, false, true);
            var plate = new Rect(right - 166, top + 16, 166, 30);
            T.Plate.Draw(plate, false, false, false, false);
            S.Label(plate, ChallengeMode.DisplayName, 17, C.Cream, TextAnchor.MiddleCenter, true, true);

            float split = left + 284;
            S.Fill(new Rect(split, top + 58, 2, 70), C.Track);
            S.Label(new Rect(left, top + 49, 284, 24), "최종 박수", 17, C.Muted);
            int shown = EndingDock.CountAt(r.FinalScore, age);
            int digits = r.FinalScore.ToString("N0").Length;
            S.Label(new Rect(left, top + 70, 284, 64), shown.ToString("N0"), Mathf.Min(56, 340 / digits),
                C.Gold, TextAnchor.MiddleCenter, true, true);
            float best = split + 12, width = right - best;
            if (r.NewRecord && tallied)
                DrawNewRecord(new Vector2(best + width / 2, top + 66), age - EndingSound.TallySeconds);
            else
                S.Label(new Rect(best, top + 51, width, 24), "개인 최고", 17, C.Muted);
            int record = tallied ? r.Best : r.PreviousBest;
            S.Label(new Rect(best, top + 79, width, 50), record.ToString("N0"),
                Mathf.Min(39, 275 / r.Best.ToString("N0").Length), C.Ink, TextAnchor.MiddleCenter, false, true);

            float span = art.RowsRight - 18 - left, cell = span / 3;
            S.Fill(new Rect(left, top + 138, span, 2), C.Track);
            Stat(left, top + 145, cell, "생존 시간", GameManager.Clock(r.SurvivedSeconds));
            Stat(left + cell, top + 145, cell, "도달 일차", $"{r.DayReached}일차 {GameManager.TimeName(r.TimeReached)}");
            Stat(left + cell * 2, top + 145, cell, "구출 성공", $"{r.Rescues}회");
            S.Label(new Rect(left, b.yMax - 32, span, 24),
                $"정의로에게 {ChallengeMode.MaxStrikes}번 들켜 막을 내렸다!", 15, C.Coral);
        }

        static void Stat(float x, float y, float width, string label, string value)
        {
            S.Label(new Rect(x, y, width, 22), label, 15, C.Muted);
            S.Label(new Rect(x, y + 21, width, 31), value, 20, C.Ink);
        }
        // 최고 기록 갱신: 통통 튀며 나타나 숨 쉬듯 반짝이는 붉은 도장
        static void DrawNewRecord(Vector2 center, float age)
        {
            float pop = Mathf.Lerp(1.12f, 1f, S.EaseOutBack(Mathf.Clamp01(age * 4f)));

            float pulse = .5f + .5f * Mathf.Sin(Time.unscaledTime * 6f);
            var badge = new Rect(center.x - 72 * pop, center.y - 12 * pop, 144 * pop, 24 * pop);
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
