using UnityEngine;
using MakingJam.Core;
using MakingJam.Items;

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
        Font font;
        GUIStyle label;

        void Awake()
        {
            // WebGL에는 OS 글꼴이 없으므로 프로젝트에 포함한 한글 글꼴을 쓴다.
            font = MakingJam.NPC.GameFont.Get();
            if (game && game.State == GameState.Ready) OpeningScreen.Create(game, font);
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

        GUIStyle titleLabel;

        // 종료 화면 제목: 큰 제목 글꼴(KBO 다이아고딕)
        void Badge(Rect rect, string text, Color color)
        {
            GUI.color = new Color(0.035f, 0.06f, 0.14f, 0.96f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = color;
            titleLabel ??= new GUIStyle(label) { font = MakingJam.NPC.GameFont.Title(), fontStyle = FontStyle.Normal };
            titleLabel.fontSize = Mathf.RoundToInt(label.fontSize * 1.25f);
            GUI.Label(rect, text, titleLabel);
            GUI.color = Color.white;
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
            if (!player || !Camera.main) return;
            label ??= new GUIStyle(GUI.skin.label) {
                font = font, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold,
                normal = { textColor = Color.white }
            };
            float scale = Mathf.Min(Screen.width / 960f, Screen.height / 540f);
            if (scale <= 0) return;
            label.fontSize = Mathf.RoundToInt(16 * scale);
            var oldColor = GUI.color;
            if (game && game.State == GameState.Finished)
            {

                float center = Screen.width / 2f;
                float mid = Screen.height / 2f;
                Badge(new Rect(center - 230 * scale, mid - 60 * scale, 460 * scale, 50 * scale),
                    EndTitle(), game.Outcome == GameOutcome.Cleared ? new Color(1, .82f, .25f) : Color.cyan);
                GUI.color = Color.white;
                var button = new GUIStyle(GUI.skin.button) { font = font, fontSize = label.fontSize };
                if (GUI.Button(new Rect(center - 100 * scale, mid, 200 * scale, 48 * scale),
                    "다시 시작", button))
                    game.StartGame();
                GUI.color = oldColor;
                return;
            }
            GUI.color = oldColor;
        }
    }
}
