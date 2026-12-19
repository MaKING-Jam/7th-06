using UnityEngine;

namespace MakingJam.NPC
{
    // NPCTest only. Does not subscribe to the main game's input or event system.
    [RequireComponent(typeof(NpcDirector))]
    public sealed class NpcSandbox : MonoBehaviour
    {
        public NpcAgent residentPrefab, officerPrefab;
        public Transform dummy;
        NpcDirector director;
        Vector2 accident;
        int strikes, visits;
        float alertUntil;
        string alert;
        readonly Transform[] stops = new Transform[3];
        string notice = "Hold SPACE in a cone to simulate installation";

        void Start()
        {
            director = GetComponent<NpcDirector>();
            var police = Spawn(officerPrefab, new Vector2(-4, 3), new Vector2(4, 3),
                new Vector2(4, -3), new Vector2(-4, -3));
            var citizens = new NpcAgent[6];
            for (int i = 0; i < citizens.Length; i++)
            {
                float x = (i % 3 - 1) * 4;
                float y = i < 3 ? 2 : -2;
                citizens[i] = Spawn(residentPrefab, new Vector2(x, y), new Vector2(x, 0),
                    new Vector2(x + 1.6f, 0), new Vector2(x + 1.6f, y));
            }
            director.Bind(dummy, police, citizens);
            var extras = new NpcAgent[3];
            for (int i = 0; i < extras.Length; i++)
            {
                float x = (i - 1) * 4;
                extras[i] = Spawn(residentPrefab, new Vector2(x, 1), new Vector2(x + 1, -1));
            }
            director.SetAfternoonExtras(extras);
            director.SetAfternoon(false);
            for (int i = 0; i < stops.Length; i++)
            {
                stops[i] = new GameObject(((NpcQuest)(i+1)).ToString()).transform;
                stops[i].position = new Vector2((i-1)*4 + 0.8f, 1);
            }
            director.SetQuestStops(stops);
            director.QuestStopReached += (index, actor) => visits |= 1 << index;
            director.AlertRaised += text =>
            {
                alertUntil = Time.time + 2;
                alert = text;
            };
            director.TrapTriggered += actor =>
            {
                accident = actor.transform.position;
                notice = "Trap triggered";
            };
            director.Detected += actor =>
            {
                strikes++;
                notice = actor.IsOfficer ? "Spotted by officer" : "Witness reported to officer";
            };
            director.OfficerArrived += point => notice = "Officer arrived at the scene";
        }

        static NpcAgent Spawn(NpcAgent prefab, params Vector2[] route)
        {
            var actor = Instantiate(prefab, route[0], Quaternion.identity);
            actor.SetRoute(route);
            return actor;
        }

        void Update()
        {
            if (Time.timeScale <= 0) return;
            var v = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            Vector2 p = (Vector2)dummy.position + v.normalized * (3f * Time.deltaTime);
            dummy.position = new Vector2(Mathf.Clamp(p.x, -6, 6), Mathf.Clamp(p.y, -4, 3.5f));
            if (Input.GetKeyDown(KeyCode.Space)) director.BeginSetup(NpcQuest.Banana);
            if (Input.GetKeyUp(KeyCode.Space)) director.CompleteSetup(dummy.position);
            if (Input.GetKeyDown(KeyCode.Escape)) director.CancelSetup();
            if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Alpha3)) director.SetAfternoon(false);
            if (Input.GetKeyDown(KeyCode.Alpha2)) director.SetAfternoon(true);
            if (Input.GetKeyDown(KeyCode.E)) director.UseMegaphone(dummy.position, 4, 10);
            if (Input.GetKeyDown(KeyCode.B)) director.ArmTrap(dummy.position);
            if (Input.GetKeyDown(KeyCode.F) && director.BeginIncident(dummy.position))
            {
                accident = dummy.position;
                notice = "Incident! Officer dispatch in 6 seconds";
            }
            if (Input.GetKeyDown(KeyCode.R))
            {
                director.ResolveIncident(true, Input.GetKey(KeyCode.LeftShift));
                notice = "Resolved. Patrol resumed";
            }
        }

        void OnGUI()
        {
            if (!director || !director.Officer) return;
            GUI.Box(new Rect(10, 10, 590, 126), "TEST ONLY    WASD Move    SPACE Mock setup    F Simulate accident    R Simulate rescue");
            GUI.Label(new Rect(24, 34, 500, 22), "Officer (auto): " + director.Officer.Brain.State +
                "     Detected: " + strikes + (director.Installing ? "     INSTALLING" : ""));
            GUI.Label(new Rect(24, 54, 500, 22), notice);
            GUI.Label(new Rect(24, 76, 540, 22), "1/2/3 Round   E Call   B Trap     Audience " +
                director.AudienceCount +
                (director.TrapArmed ? "    Trap armed" : ""));
            GUI.Label(new Rect(24, 98, 565, 22), $"Repeat suspicion x{director.SetupSuspicionMultiplier:F2}    Last banana x{director.LastSetupBonus:F2}    Shift+R Perfect");
            if (Time.time < alertUntil)
                GUI.Box(new Rect(Screen.width / 2f - 145, 143, 290, 30), alert);
            if (!Camera.main) return;
            for (int i = 0; i < stops.Length; i++)
            {
                var pt = Camera.main.WorldToScreenPoint(stops[i].position);
                GUI.Box(new Rect(pt.x - 42, Screen.height - pt.y - 12, 84, 24),
                    stops[i].name + ((visits & (1 << i)) != 0 ? " OK" : ""));
            }
            if (!director.IncidentActive) return;
            var p = Camera.main.WorldToScreenPoint(accident);
            GUI.Box(new Rect(p.x - 16, Screen.height - p.y - 16, 32, 32), "!");
        }
    }
}
