using UnityEngine;

namespace MakingJam.NPC
{
    // Main and NPCTest share spawning. Only the standalone NPCTest scene uses debug controls.
    [RequireComponent(typeof(NpcDirector))]
    public sealed class NpcSandbox : MonoBehaviour
    {
        public NpcAgent residentPrefab, officerPrefab;
        public Transform dummy;
        // 기획안 4장: 아침·밤 18명(그중 단골 2명), 낮에는 10명이 더 들어온다.
        const int Regulars = 18, AfternoonExtras = 10, QuestWalkers = 2;
        NpcDirector director;
        NpcIncident testIncident;
        int strikes, visits;
        bool wide, integrated;
        float alertUntil;
        string alert;
        readonly Transform[] stops = new Transform[3];
        string notice = "시야 안에서 Space를 누르고 있으면 설치 행동을 테스트합니다.";

        void Start()
        {
            director = GetComponent<NpcDirector>();
            wide = director.UsesPlayerMap;
            integrated = dummy && dummy.TryGetComponent<MakingJam.Player.PlayerController>(out _);
            var police = wide ? Spawn(officerPrefab, -1, NpcDirector.MapPatrol(0, true)) :
                Spawn(officerPrefab, -1, new Vector2(-4, 3), new Vector2(4, 3), new Vector2(4, -3), new Vector2(-4, -3));
            police.name = "정의로";
            int count = wide ? Regulars : 6;
            var citizens = new NpcAgent[count];
            for (int i = 0; i < count; i++)
            {
                float x = (i % 3 - 1) * 4;
                float y = i < 3 ? 2 : -2;
                citizens[i] = wide ? Spawn(residentPrefab, i, NpcDirector.MapPatrol(i)) :
                    Spawn(residentPrefab, i, new Vector2(x, y), new Vector2(x, 0),
                        new Vector2(x + 1.6f, 0), new Vector2(x + 1.6f, y));
                citizens[i].name = (i < QuestWalkers ? "단골 주민 " : "주민 ") + (i + 1);
                citizens[i].Configure(i, i < QuestWalkers);
            }
            director.Bind(dummy, police, citizens);
            int extraCount = wide ? AfternoonExtras : 3;
            var extras = new NpcAgent[extraCount];
            for (int i = 0; i < extras.Length; i++)
            {
                float x = (i - 1) * 4;
                extras[i] = wide ? Spawn(residentPrefab, count + i, NpcDirector.MapPatrol(i + 16)) :
                    Spawn(residentPrefab, count + i, new Vector2(x, 1), new Vector2(x + 1, -1));
                extras[i].name = "낮 주민 " + (i + 1);
                extras[i].Configure(i + 1, false);
            }
            director.SetAfternoonExtras(extras);
            director.SetAfternoon(false);
            for (int i = 0; !integrated && i < stops.Length; i++)
            {
                stops[i] = new GameObject(((NpcQuest)(i + 1)).ToString()).transform;
                stops[i].position = wide ? new Vector2(i == 0 ? -10.6f : i == 1 ? 13.9f : 3.9f, i == 0 ? 1.9f : i == 1 ? .2f : 2.7f)
                    : new Vector2((i - 1) * 4 + 0.8f, 1);
            }
            if (integrated)
            {
                var traps = FindObjectsByType<TrapController>(FindObjectsSortMode.None);
                foreach (var trap in traps)
                {
                    if (trap.gameObject.scene != gameObject.scene) continue;
                    float x = trap.transform.position.x;
                    // 공원 고양이, 공사장 사다리, 상가 풍선
                    int index = x < -6 ? 0 : x > 6 ? 1 : 2;
                    if (stops[index]) continue;
                    stops[index] = trap.transform;
                }
            }
            director.SetQuestStops(stops);
            if (integrated)
            {
                var bridge = GetComponent<NpcTeamBridge>();
                if (!bridge) bridge = gameObject.AddComponent<NpcTeamBridge>();
                bridge.Connect(dummy.GetComponent<MakingJam.Player.PlayerController>(), stops);
                director.CreateShopGuests(residentPrefab, (guest, i) =>
                {
                    if (guest.TryGetComponent<NpcView>(out var view)) view.SetSkin(i + 3);
                });
                return;
            }
            director.QuestStopReached += (index, actor) => visits |= 1 << index;
            director.AlertRaised += text =>
            {
                alertUntil = Time.time + 2;
                alert = text;
            };
            director.TrapTriggered += actor => notice = "주민이 바나나를 밟았습니다.";
            director.Detected += (actor, quest) =>
            {
                strikes++;
                notice = actor.IsOfficer ? "정의로가 직접 목격했습니다." : "주민이 정의로에게 신고했습니다.";
            };
            director.OfficerArrived += incident => notice = "정의로가 현장에 도착했습니다.";
        }

        static NpcAgent Spawn(NpcAgent prefab, int skin, params Vector2[] route)
        {
            var actor = Instantiate(prefab, route[0], Quaternion.identity);
            actor.SetRoute(route);
            if (skin >= 0 && actor.TryGetComponent<NpcView>(out var view)) view.SetSkin(skin);
            return actor;
        }

        void Update()
        {
            if (integrated || Time.timeScale <= 0) return;
            var v = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            Vector2 p = (Vector2)dummy.position + v.normalized * (NpcTuning.PlayerWalk * Time.deltaTime);
            float limit = wide ? 17 : 6;
            dummy.position = new Vector2(Mathf.Clamp(p.x, -limit, limit), Mathf.Clamp(p.y, wide ? -3.5f : -4, 3.5f));
            if (Input.GetKeyDown(KeyCode.Space)) director.BeginSetup(NpcQuest.Banana);
            if (Input.GetKeyUp(KeyCode.Space)) director.CompleteSetup(dummy.position);
            if (Input.GetKeyDown(KeyCode.Escape)) director.CancelSetup();
            if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Alpha3)) director.SetAfternoon(false);
            if (Input.GetKeyDown(KeyCode.Alpha2)) director.SetAfternoon(true);
            if (Input.GetKeyDown(KeyCode.E))
                director.UseMegaphone(dummy.position, NpcTuning.MegaphoneRadius, NpcTuning.MegaphoneResident, NpcTuning.MegaphoneOfficer);
            if (Input.GetKeyDown(KeyCode.B)) director.ArmTrap(dummy.position);
            if (Input.GetKeyDown(KeyCode.F))
            {
                var incident = director.BeginIncident(NpcQuest.Cat, dummy.position, null);
                if (incident != null)
                {
                    testIncident = incident;
                    notice = "사고 발생 · 1.5초 후 정의로 출동";
                }
            }
            if (Input.GetKeyDown(KeyCode.R) && testIncident != null)
            {
                director.ResolveIncident(testIncident, true, Input.GetKey(KeyCode.LeftShift));
                testIncident = null;
                notice = "구출 완료 · 순찰 재개";
            }
        }

        GUIStyle text;
        static readonly string[] StopNames = { "고양이", "사다리", "풍선" };

        void Badge(Rect rect, string value, Color color)
        {
            GUI.color = new Color(0.02f, 0.04f, 0.09f, 0.92f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = Color.white;
            text.normal.textColor = color;
            GUI.Label(rect, value, text);
        }

        void OnGUI()
        {
            if (integrated || !director || !director.Officer || Screen.height == 0) return;
            text ??= new GUIStyle(GUI.skin.label) { font = GameFont.Get(), alignment = TextAnchor.MiddleCenter };
            int w = Screen.width, h = Screen.height;
            int size = Mathf.Clamp(Mathf.RoundToInt(Mathf.Min(w / 64f, h / 36f)), 11, 32);
            int row = size * 2;
            text.fontSize = size;
            var old = GUI.color;
            var mint = new Color(0.45f, 1, 0.84f);
            string action = director.Installing ? "설치 중" : director.TrapArmed ? "함정 대기" : "대기";
            Badge(new Rect(0, 0, w, row),
                $"NPC 테스트     정의로 {director.Officer.Brain.State}     들킴 {strikes}     관객 {director.AudienceCount}     {action}     의심 ×{director.SetupSuspicionMultiplier:0.##}     보너스 ×{director.LastSetupBonus:0.##}", mint);
            Badge(new Rect(0, row, w, row), Time.time < alertUntil ? alert : notice,
                Time.time < alertUntil ? Color.yellow : Color.white);
            Badge(new Rect(0, h - row, w, row),
                "WASD 이동    Space 설치    B 함정    E 확성기    1·2·3 라운드    F 사고    R 구출    Shift+R 완벽 구출", Color.white);
            var cam = Camera.main;
            if (cam)
            {
                for (int i = 0; i < stops.Length; i++)
                {
                    var pt = cam.WorldToScreenPoint(stops[i].position);
                    bool visited = (visits & (1 << i)) != 0;
                    Badge(new Rect(Mathf.Round(pt.x) - size * 3, h - Mathf.Round(pt.y) - row, size * 6, row),
                        StopNames[i] + (visited ? " OK" : ""), visited ? mint : Color.white);
                }
                if (testIncident != null && !testIncident.Resolved)
                {
                    var p = cam.WorldToScreenPoint(testIncident.Position);
                    Badge(new Rect(p.x - size, h - p.y - size, row, row), "!", Color.yellow);
                }
            }
            GUI.color = old;
        }
    }
}
