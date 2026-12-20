using UnityEngine;
using MakingJam.Core;
using MakingJam.Items;
using UnityEngine.SceneManagement;

namespace MakingJam.Player
{
    // Main 씬의 게임 진입·재시작과 확성기 호출 범위를 맡는다.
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
                game.GameEnded += OnGameEnded;
            }
        }

        void OnRoundStarted(Round round) => ResetPractice();

        // 엔딩·결과 화면 Canvas가 점수판 Canvas보다 아래 정렬이라, 끝나면 점수판을 내린다.
        void OnGameEnded()
        {
            ResetPractice();
            if (clap) clap.ShowScore(false);
        }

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
                game.GameEnded -= OnGameEnded;
            }
            ResetPractice();
        }

        // 게임이 끝난 뒤 화면은 EndingScene(uGUI)과 ChallengeResultView가 그리고, 여기서는 일시정지만 그린다.
        void OnGUI()
        {
            if (Paused || CanPause) DrawPause();
        }
    }
}
