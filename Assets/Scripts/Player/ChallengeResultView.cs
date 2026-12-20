using MakingJam.Core;
using UnityEngine;
using C = MinigameColors;
using S = MinigameSkin;
using T = MinigameTextures;

namespace MakingJam.Player
{
    // 챌린지 모드 결과 화면. 960×540 가상 좌표에 결과 카드를 그리고, 조작 버튼은 카드 밖 아래에 둔다.
    // 이미지 저장은 카드 영역만 찍으므로 버튼과 안내 문구는 그림에 들어가지 않는다.
    public sealed class ChallengeResultView : MonoBehaviour
    {
        const string GameTitle = "영웅은 셀프입니다!";
        const string HeroPicture = "CutIns/perfect";
        const float FadeSeconds = .35f, NoticeSeconds = 4f;
        static readonly Rect Card = new Rect(200, 26, 560, 394);

        PlayerSandbox sandbox;
        ChallengeRun run;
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
                S.Fill(new Rect(0, 0, S.Width, S.Height), C.Shade);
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
            var r = Run;
            if (S.Repaint)
            {
                // 저장한 그림의 깎인 모서리가 게임 화면 대신 남색 테두리로 보이게 깐다.
                S.Fill(Card, C.Navy);
                T.Panel.Draw(Card, false, false, false, false);
            }
            S.Label(new Rect(Card.x, Card.y + 14, Card.width, 42), GameTitle, 32, C.Ink, TextAnchor.MiddleCenter, false, true);
            var plate = new Rect(Card.center.x - 100, Card.y + 60, 200, 34);
            if (S.Repaint) T.Plate.Draw(plate, false, false, false, false);
            S.Fill(new Rect(plate.x + 9, plate.center.y - 2, 4, 4), C.Gold);
            S.Fill(new Rect(plate.xMax - 13, plate.center.y - 2, 4, 4), C.Gold);
            S.Label(plate, ChallengeMode.DisplayName, 19, C.Cream, TextAnchor.MiddleCenter, true, true);

            // 왼쪽: 나대용 구출 컷
            var frame = new Rect(Card.x + 24, Card.y + 110, 236, 236);
            S.Round(frame, C.Navy);
            S.Cover(T.Load(HeroPicture), S.Inset(frame, 4));

            // 오른쪽: 최종 박수(가장 크게) → 기록
            float x = Card.x + 282, w = Card.xMax - 24 - x;
            S.Label(new Rect(x, Card.y + 108, w, 24), "최종 박수", 17, C.Muted, TextAnchor.MiddleLeft);
            S.Label(new Rect(x, Card.y + 130, w, 66), $"{r.FinalScore:N0}", 56, C.Gold, TextAnchor.MiddleLeft, true, true);
            if (r.NewRecord) DrawNewRecord(new Vector2(Card.xMax - 88, Card.y + 116), age);

            float y = Card.y + 206;
            Row(ref y, x, w, "개인 최고", $"{r.Best:N0}");
            Row(ref y, x, w, "생존 시간", GameManager.Clock(r.SurvivedSeconds));
            Row(ref y, x, w, "도달 일차", $"{r.DayReached}일차 {GameManager.TimeName(r.TimeReached)}");
            Row(ref y, x, w, "구출 성공", $"{r.Rescues}회");

            S.Label(new Rect(Card.x, Card.yMax - 40, Card.width, 26),
                $"정의로에게 {ChallengeMode.MaxStrikes}번 들켜 막을 내렸다!", 15, C.Coral);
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

        void DrawButtons()
        {
            float y = Card.yMax + 18;
            var save = new Rect(S.Width / 2 - 148, y, 150, 56);
            if (TextButton(save, "이미지 저장", C.Gold) && !capturing) StartCoroutine(SaveImage());
            if (IconButton(new Rect(save.xMax + 14, y - 2, 58, 60), T.Restart, C.Gold))
                sandbox.RetryGame();
            if (IconButton(new Rect(save.xMax + 86, y - 2, 58, 60), T.Home, C.Cream))
                sandbox.ReturnToTitle();

            if (Time.unscaledTime >= noticeUntil || string.IsNullOrEmpty(notice)) return;
            var area = new Rect(S.Width / 2 - 260, y + 66, 520, 28);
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
