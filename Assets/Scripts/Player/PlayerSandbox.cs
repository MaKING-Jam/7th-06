using UnityEngine;
using MakingJam.Core;
using MakingJam.Items;
using UnityEngine.SceneManagement;
using C = MinigameColors;
using S = MinigameSkin;

namespace MakingJam.Player
{
    // Main 씬의 종료 화면과 확성기 호출 범위를 그린다.
    public sealed partial class PlayerSandbox : MonoBehaviour
    {
        public PlayerController player;
        public GameManager game;
        public Megaphone megaphone;

        public ClapScore clap;
        public LineRenderer callRange;
        float hideCallAt;
        // Challenge: 어느 경로로 들어오든 씬을 새로 불러 점수·들킴·의심·쿨타임·위치가 모두 처음인 상태에서 시작한다.
        enum Entry { Opening, Title, Retry, Challenge }
        static Entry nextEntry;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetEntry() => nextEntry = Entry.Opening;

        void Start()
        {
            if (!game || game.State != GameState.Ready) return;
            var entry = nextEntry;
            ResetEntry();
            if (entry == Entry.Challenge) game.StartGame(GameMode.Challenge);
            else if (entry == Entry.Retry) game.StartGame();
            else OpeningScreen.Create(game, MakingJam.NPC.GameFont.Get(), entry == Entry.Title, StartChallenge);
        }

        public void ReturnToTitle() => Reload(Entry.Title);
        // 챌린지 모드에서 재도전하면 일반 모드가 아니라 챌린지를 처음부터 다시 한다.
        public void RetryGame() => Reload(game && game.Mode == GameMode.Challenge ? Entry.Challenge : Entry.Retry);
        // S급 엔딩 버튼, 홈 화면 버튼·히든 루트, 챌린지 재도전이 모두 이 길로 들어온다.
        public void StartChallenge() => Reload(Entry.Challenge);

        // 주민 위치와 아이템 쿨타임까지 새 게임 상태로 돌리고, 다음 진입 화면만 전달한다.
        // 홈 화면(Ready)에서 챌린지로 들어갈 때도 쓰므로 플레이 중에만 막는다.
        void Reload(Entry entry)
        {
            if (!game || (game.State == GameState.Playing && pausedBy != this) || nextEntry != Entry.Opening) return;
            nextEntry = entry;
            ReleasePause();
            Time.timeScale = 1f;
            SceneManager.LoadScene(gameObject.scene.buildIndex);
        }

        void OnEnable()
        {
            if (megaphone) megaphone.Used += ShowCall;
            if (game)
            {
                game.RoundStarted += OnRoundStarted;
                game.GameEnded += ResetPractice;
            }
        }

        void OnRoundStarted(Round round) => ResetPractice();

        void ResetPractice()
        {
            if (callRange) callRange.enabled = false;
            hideCallAt = 0;
        }

        void ShowCall(Vector2 origin, float radius, float suspicion)
        {
            hideCallAt = Time.time + 1.2f;
            if (!callRange) return;
            for (int i = 0; i < callRange.positionCount; i++)
            {
                float angle = 2f * Mathf.PI * i / callRange.positionCount;
                callRange.SetPosition(i, origin + radius * new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)));
            }
            callRange.enabled = true;
        }

        void Update()
        {
            TickPause();
            if (callRange && callRange.enabled && Time.time >= hideCallAt)
                callRange.enabled = false;
        }

        void OnDisable()
        {
            ReleasePause();
            if (megaphone) megaphone.Used -= ShowCall;
            if (game)
            {
                game.RoundStarted -= OnRoundStarted;
                game.GameEnded -= ResetPractice;
            }
            ResetPractice();
        }

        static readonly string[] RoundNames = { "아침", "낮", "밤" };

        string EndTitle() => game.Outcome switch
        {
            GameOutcome.Cleared => $"세 라운드 모두 돌파! {EndingRanks.Title(game.Rank)} · 누적 {PlayerInfo.score:N0}",
            GameOutcome.RoundFailed =>
                $"{RoundNames[(int)game.CurrentRound]} 라운드 박수 {game.LastRoundScore} / 1,000 · 못 넘겼다",
            _ => "세 번 들켰다! 게임 종료"
        };

        void OnGUI()
        {
            if (Paused || CanPause) { DrawPause(); return; }
            // 챌린지 모드는 ChallengeResultView가 전용 결과 화면을 그린다.
            if (!game || game.State != GameState.Finished || CutIn.Active || game.Mode == GameMode.Challenge) return;
            S.Begin();
            var badge = new Rect(250, 207, 460, 50);
            S.Round(badge, C.Navy);
            S.Label(badge, EndTitle(), 20, game.Outcome == GameOutcome.Cleared ? C.Gold : C.Sky,
                TextAnchor.MiddleCenter, true, true);
            // 확인창이 떠 있으면 아래 버튼이 같이 눌리지 않게 그리지 않는다.
            if (!ChallengeConfirm.Active)
            {
                DrawEndButtons(new Vector2(480, 302));
                DrawChallengeButton(new Vector2(480, 302));
            }
            S.End();
        }

        // 엔딩 화면에서도 같은 960×540 좌표계로 버튼 한 쌍을 배치한다.
        public void DrawEndButtons(Vector2 center)
        {
            if (EndButton(new Rect(center.x - 67, center.y - 30, 58, 60), MinigameTextures.Home, C.Cream))
                ReturnToTitle();
            if (EndButton(new Rect(center.x + 9, center.y - 30, 58, 60), MinigameTextures.Restart, C.Gold))
                RetryGame();
        }

        internal static bool EndButton(Rect rect, Texture2D icon, Color face)
        {
            bool hover = rect.Contains(Event.current.mousePosition);
            bool pressed = hover && Input.GetMouseButton(0);
            var faceRect = rect;
            if (hover && !pressed) faceRect.y -= 2;
            S.Key(faceRect, "", hover ? C.Mint : face, pressed);
            if (S.Repaint) S.Picture(icon, faceRect.center + Vector2.up * (pressed ? 1 : -3), 30);
            return GUI.Button(rect, GUIContent.none, GUIStyle.none);
        }
    }
}
