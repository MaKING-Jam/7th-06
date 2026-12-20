using MakingJam.Core;
using UnityEngine;
using C = MinigameColors;
using S = MinigameSkin;

namespace MakingJam.Player
{
    public sealed partial class PlayerSandbox
    {
        static PlayerSandbox pausedBy;
        public static bool Paused => pausedBy;
        float resumeAt;
        bool previousAudioPause;

        bool CanPause => game && game.State == GameState.Playing && Time.timeScale == 1f && !CutIn.Active;

        void Pause()
        {
            pausedBy = this;
            previousAudioPause = AudioListener.pause;
            AudioListener.pause = true;
            Time.timeScale = 0;
            if (clap) clap.ShowScore(false);
        }

        void ReleasePause()
        {
            if (pausedBy != this) return;
            pausedBy = null;
            resumeAt = 0;
            Time.timeScale = 1;
            AudioListener.pause = previousAudioPause;
            if (clap) clap.ShowScore(true);
        }

        void TickPause()
        {
            if (pausedBy == this)
            {
                if (resumeAt > 0 && Time.unscaledTime >= resumeAt) ReleasePause();
            }
            else if (CanPause && Input.GetKeyDown(KeyCode.P)) Pause();
        }

        void DrawPause()
        {
            if (Screen.width <= 0 || Screen.height <= 0) return;
            int depth = GUI.depth;
            GUI.depth = -80;
            S.Begin();
            try
            {
                GUI.color = Color.white;
                if (!Paused)
                {
                    // 점수판 Canvas는 1920 기준 너비에 맞춰 배율이 정해진다.
                    GUI.matrix = Matrix4x4.Scale(Vector3.one * (Screen.width / S.Width));
                    var r = new Rect(12, 12, 46, 47);
                    bool hover = r.Contains(Event.current.mousePosition);
                    bool down = hover && Input.GetMouseButton(0);
                    S.Key(r, "", hover ? C.Gold : C.Cream, down);
                    float y = r.y + (down ? 14 : 10);
                    S.Fill(new Rect(r.x + 14, y, 6, 21), C.Ink);
                    S.Fill(new Rect(r.x + 26, y, 6, 21), C.Ink);
                    if (GUI.Button(r, GUIContent.none, GUIStyle.none)) Pause();
                    return;
                }

                // 확인창과 카운트다운을 포함해 플레이 화면 전체를 가린다.
                S.Fill(new Rect(0, 0, S.Width, S.Height), C.Navy);
                if (ChallengeConfirm.Active) return;
                if (resumeAt > 0)
                {
                    float left = Mathf.Clamp(resumeAt - Time.unscaledTime, .001f, 3);
                    int count = Mathf.CeilToInt(left);
                    S.Label(new Rect(0, 148, S.Width, 40), "잠시 후 계속!", 23, C.Cream);
                    S.Label(new Rect(0, 190, S.Width, 152), count.ToString(), 110, C.Gold,
                        TextAnchor.MiddleCenter, false, true);
                    for (int i = 0; i < 3; i++)
                        S.Round(new Rect(402 + i * 54, 358, 48, 8), i < count ? C.Gold : C.Muted);
                    return;
                }

                bool challenge = game.Mode == GameMode.Challenge;
                var card = S.Board("일시정지", challenge ? ChallengeMode.DisplayName : "일반 모드");
                if (PauseChoice(new Rect(302, 197, 356, 64), "계속", C.Gold))
                    resumeAt = Time.unscaledTime + 3;
                if (PauseChoice(new Rect(302, 270, 172, 54), "홈", C.Cream)) ReturnToTitle();
                if (PauseChoice(new Rect(486, 270, 172, 54), "다시", C.Cream)) RetryGame();
                if (!challenge)
                {
                    bool open = GameRecords.ChallengeUnlocked;
                    if (ChallengeButton(new Rect(370, 337, 220, 46), open) && open)
                        ChallengeConfirm.Show(StartChallenge);
                    if (!open) S.Label(new Rect(card.x, 385, card.width, 26), "S급을 달성하면 열려요!", 15, C.Muted);
                }
                else S.Label(new Rect(card.x, 342, card.width, 40), "다시 누르면 처음부터 도전해요!", 16, C.Muted);
            }
            finally
            {
                S.End();
                GUI.depth = depth;
            }
        }

        static bool PauseChoice(Rect rect, string label, Color face)
        {
            bool hover = rect.Contains(Event.current.mousePosition);
            S.Key(rect, label, hover ? C.Mint : face, hover && Input.GetMouseButton(0), 23);
            return GUI.Button(rect, GUIContent.none, GUIStyle.none);
        }
    }
}
