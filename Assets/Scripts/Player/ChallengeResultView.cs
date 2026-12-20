using MakingJam.Core;
using UnityEngine;
using C = MinigameColors;
using S = MinigameSkin;
using T = MinigameTextures;

namespace MakingJam.Player
{
    // 계속 나대용 결과 화면. 최종 박수에 맞는 그림(ChallengeResultArt)을 카드로 위에 두고 판 안에 기록을 쓰며,
    // 조작 버튼은 카드 밖 아래에 둔다. 이미지 저장은 카드 영역만 찍으므로 버튼은 그림에 들어가지 않는다.
    public sealed class ChallengeResultView : MonoBehaviour
    {
        const string GameTitle = "영웅은 셀프입니다!";
        const float FadeSeconds = .35f, NoticeSeconds = 4f;
        static readonly Rect Screen960 = new Rect(0, 0, S.Width, S.Height);
        // 그림(16:9)을 줄인 카드. 카드 안은 960×540 좌표로 그린 뒤 이 크기로 줄인다.
        static readonly Rect Card = new Rect(72, 10, 816, 459);
        // 그림 속 노란 판과 같은 색
        static readonly Color BoardYellow = new Color32(252, 212, 28, 255), BoardCream = new Color32(253, 246, 224, 255);

        PlayerSandbox sandbox;
        ChallengeRun run;
        ChallengeResultArt art;
        float shownAt = -1, noticeUntil;
        string notice;
        bool capturing, saved;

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
                GUI.color = new Color(1, 1, 1, capturing ? 1 : Mathf.Clamp01(age / FadeSeconds));
                S.Fill(Screen960, C.Navy);
                DrawCard(age);
                if (!capturing) DrawButtons();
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
            if (S.Repaint)
            {
                S.Cover(T.Load(art.Picture), Screen960);
                if (art.DrawsBoard) DrawBoard(art.Board);
            }
            DrawRecord(art.Board, age);
            GUI.matrix = screen;
        }

        // 달리기 그림처럼 판이 없는 그림에 그림 속 판과 같은 모양(남색 외곽선·노란 테두리·크림색 안쪽)을 그린다.
        static void DrawBoard(Rect inner)
        {
            S.Round(S.Inset(inner, -19), C.Ink);
            S.Round(S.Inset(inner, -16), BoardYellow);
            S.Round(S.Inset(inner, -3), C.Ink);
            S.Round(inner, BoardCream);
        }

        // 판 안: 제목과 모드 이름 → 최종 박수(가장 크게) → 기록 2×2 → 마무리 한 줄
        void DrawRecord(Rect b, float age)
        {
            var r = Run;
            const float pad = 18;
            S.Label(new Rect(b.x + pad, b.y + 8, b.width, 32), GameTitle, 22, C.Ink, TextAnchor.MiddleLeft, false, true);
            var plate = new Rect(b.xMax - pad - 150, b.y + 10, 150, 30);
            if (S.Repaint) T.Plate.Draw(plate, false, false, false, false);
            S.Label(plate, ChallengeMode.DisplayName, 16, C.Cream, TextAnchor.MiddleCenter, true, true);

            S.Label(new Rect(b.x + pad, b.y + 44, b.width, 22), "최종 박수", 16, C.Muted, TextAnchor.MiddleLeft);
            S.Label(new Rect(b.x + pad, b.y + 62, b.width - 2 * pad, 70), $"{r.FinalScore:N0}", 62, C.Gold,
                TextAnchor.MiddleLeft, true, true);
            if (r.NewRecord) DrawNewRecord(new Vector2(b.xMax - pad - 70, b.y + 58), age);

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

        static bool IconButton(Rect rect, Texture2D icon, Color face)
        {
            bool hover = rect.Contains(Event.current.mousePosition);
            bool pressed = hover && Input.GetMouseButton(0);
            var faceRect = rect;
            if (hover && !pressed) faceRect.y -= 2;
            S.Key(faceRect, "", hover ? C.Mint : face, pressed);
            if (S.Repaint) S.Picture(icon, faceRect.center + Vector2.up * (pressed ? 1 : -3), 30);
            return GUI.Button(rect, GUIContent.none, GUIStyle.none);
        }

        // 카드 아래 가운데에 저장 · 다시 · 홈 버튼을 한 줄로 둔다.
        void DrawButtons()
        {
            float y = Card.yMax + 12;
            var save = new Rect(S.Width / 2 - 147, y, 150, 56);
            if (TextButton(save, "이미지 저장", C.Gold) && !capturing) StartCoroutine(SaveImage());
            if (IconButton(new Rect(save.xMax + 14, y - 2, 58, 60), T.Restart, C.Gold))
                sandbox.RetryGame();
            if (IconButton(new Rect(save.xMax + 86, y - 2, 58, 60), T.Home, C.Cream))
                sandbox.ReturnToTitle();

            if (Time.unscaledTime >= noticeUntil || string.IsNullOrEmpty(notice)) return;
            // 안내는 카드 아래쪽 위에 잠깐 띄운다(저장할 때는 버튼과 함께 숨는다).
            var area = new Rect(S.Width / 2 - 260, Card.yMax - 36, 520, 26);
            S.Round(area, C.Navy);
            S.Label(area, notice, 14, C.Cream);
            // 다운로드가 보이지 않는 브라우저를 위해 같은 그림을 직접 띄워 저장할 수 있게 한다.
            if (saved && GUI.Button(area, GUIContent.none, GUIStyle.none)) ResultImageSaver.ShowLast();
        }

        static bool TextButton(Rect rect, string label, Color face)
        {
            bool hover = rect.Contains(Event.current.mousePosition);
            bool pressed = hover && Input.GetMouseButton(0);
            var faceRect = rect;
            if (hover && !pressed) faceRect.y -= 2;
            S.Key(faceRect, label, hover ? C.Mint : face, pressed, 20);
            return GUI.Button(rect, GUIContent.none, GUIStyle.none);
        }

        System.Collections.IEnumerator SaveImage()
        {
            capturing = true;
            GameAudio.Play("s52_button_1");
            string file = $"hero-self-{ChallengeMode.Id.ToLowerInvariant()}-{Run.FinalScore}-{System.DateTime.Now:yyyyMMdd-HHmmss}.png";
            ResultImageSaver.Result result = ResultImageSaver.Result.Failed;
            // 버튼을 숨긴 프레임이 그려진 뒤 카드만 읽는다.
            yield return null;
            yield return ResultImageSaver.Capture(Card, file, value => result = value);
            capturing = false;
            saved = result != ResultImageSaver.Result.Failed;
            notice = result switch
            {
                ResultImageSaver.Result.Downloaded => "이미지를 내려받았어요! 안 보이면 여기를 눌러 직접 저장하세요",
                ResultImageSaver.Result.ShownForManualSave => "이미지를 길게 누르거나 오른쪽 클릭으로 저장하세요",
                ResultImageSaver.Result.SavedToFile => "저장했어요: " + System.IO.Path.GetFileName(ResultImageSaver.LastPath),
                _ => "저장하지 못했어요. 화면을 캡처해 주세요"
            };
            noticeUntil = Time.unscaledTime + NoticeSeconds * (result == ResultImageSaver.Result.Downloaded ? 2 : 1);
        }
    }
}
