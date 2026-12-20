using UnityEngine;
using MakingJam.Core;
using MakingJam.Items;
using UnityEngine.SceneManagement;
using C = MinigameColors;
using S = MinigameSkin;

namespace MakingJam.Player
{
    // Main 씬의 종료 화면과 확성기 호출 범위를 그린다.
    public sealed class PlayerSandbox : MonoBehaviour
    {
        public PlayerController player;
        public GameManager game;
        public Megaphone megaphone;

        public ClapScore clap;
        public LineRenderer callRange;
        float hideCallAt;
        enum Entry { Opening, Title, Retry }
        static Entry nextEntry;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetEntry() => nextEntry = Entry.Opening;

        void Start()
        {
            if (!game || game.State != GameState.Ready) return;
            var entry = nextEntry;
            ResetEntry();
            if (entry == Entry.Retry) game.StartGame();
            else OpeningScreen.Create(game, MakingJam.NPC.GameFont.Get(), entry == Entry.Title);
        }

        public void ReturnToTitle() => Reload(Entry.Title);
        public void RetryGame() => Reload(Entry.Retry);

        // 주민 위치와 아이템 쿨타임까지 새 게임 상태로 돌리고, 다음 진입 화면만 전달한다.
        void Reload(Entry entry)
        {
            if (!game || game.State != GameState.Finished || nextEntry != Entry.Opening) return;
            nextEntry = entry;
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
            if (callRange && callRange.enabled && Time.time >= hideCallAt)
                callRange.enabled = false;
        }

        void OnDisable()
        {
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
            GameOutcome.Cleared => "세 라운드 모두 박수 1,000 돌파!",
            GameOutcome.RoundFailed =>
                $"{RoundNames[(int)game.CurrentRound]} 라운드 박수 {game.LastRoundScore} / 1,000 · 못 넘겼다",
            _ => "세 번 들켰다! 게임 종료"
        };

        void OnGUI()
        {
            if (!game || game.State != GameState.Finished || CutIn.Active) return;
            //S.Begin();
            //var badge = new Rect(250, 207, 460, 50);
            //S.Round(badge, C.Navy);
            //S.Label(badge, EndTitle(), 20, game.Outcome == GameOutcome.Cleared ? C.Gold : C.Sky,
            //    TextAnchor.MiddleCenter, true, true);
            DrawEndButtons(new Vector2(1800, 1000));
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

        static bool EndButton(Rect rect, Texture2D icon, Color face)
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
