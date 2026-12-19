using UnityEngine;
using MakingJam.Core;
using MakingJam.Items;

namespace MakingJam.Player
{
    // Main 씬의 시작·종료 화면, 라운드 시간, 확성기와 구역 표시를 그린다.
    public sealed class PlayerSandbox : MonoBehaviour
    {
        public PlayerController player;
        public GameManager game;
        public Megaphone megaphone;
        public LineRenderer callRange;
        float hideCallAt;
        string callMessage;
        static readonly string[] RoundNames = { "아침", "낮", "밤" };
        Font font;
        GUIStyle label;
        static readonly string[] Zones = { "공원", "상가 거리", "공사장" };

        void Awake()
        {
            // WebGL에는 OS 글꼴이 없으므로 프로젝트에 포함한 한글 글꼴을 쓴다.
            font = MakingJam.NPC.GameFont.Get();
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
            callMessage = $"주민 호출 · 의심 +{suspicion:0.##} 요청";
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

        void Badge(Rect rect, string text, Color color)
        {
            GUI.color = new Color(0.035f, 0.06f, 0.14f, 0.96f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = color;
            GUI.Label(rect, text, label);
            GUI.color = Color.white;
        }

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
            if (game && game.State != GameState.Playing)
            {
                bool ready = game.State == GameState.Ready;
                float center = Screen.width / 2f;
                float mid = Screen.height / 2f;
                Badge(new Rect(center - 155 * scale, mid - 60 * scale, 310 * scale, 50 * scale),
                    ready ? "아침 · 낮 · 밤" : "게임 종료", Color.cyan);
                GUI.color = Color.white;
                var button = new GUIStyle(GUI.skin.button) { font = font, fontSize = label.fontSize };
                if (GUI.Button(new Rect(center - 100 * scale, mid, 200 * scale, 48 * scale),
                    ready ? "게임 시작" : "다시 시작", button))
                    game.StartGame();
                GUI.color = oldColor;
                return;
            }
            if (game)
            {
                int index = (int)game.CurrentRound;
                int time = Mathf.CeilToInt(game.RemainingSeconds);
                Badge(new Rect(10 * scale, 8 * scale, 200 * scale, 32 * scale),
                    $"{index + 1}R   {RoundNames[index]}   {time / 60:00}:{time % 60:00}", Color.white);
            }
            if (megaphone)
            {
                string key = megaphone.CallKey.ToString();
                int wait = Mathf.CeilToInt(megaphone.CooldownRemaining);
                string item = wait > 0 ? $"{key}  확성기  {wait}초" :
                    player.CanAct ? $"{key}  확성기  준비" : $"{key}  확성기  사용 불가";
                Badge(new Rect(Screen.width - 210 * scale, 8 * scale, 200 * scale, 32 * scale),
                    item, wait == 0 && player.CanAct ? Color.cyan : Color.white);
                if (Time.time < hideCallAt)
                    Badge(new Rect(Screen.width / 2f - 135 * scale, 44 * scale, 270 * scale, 30 * scale),
                        callMessage, Color.yellow);
            }
            int zone = player.transform.position.x < -6 ? 0 : player.transform.position.x < 6 ? 1 : 2;
            for (int i = 0; i < Zones.Length; i++)
                Badge(new Rect(Screen.width / 2f + (i - 1.5f) * 110 * scale, 8 * scale,
                    108 * scale, 32 * scale), Zones[i], i == zone ? Color.cyan : Color.gray);

            GUI.color = oldColor;
        }
    }
}
