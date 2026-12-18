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
        int strikes;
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
            director.SetInstalling(Input.GetKey(KeyCode.Space));
            if (Input.GetKeyDown(KeyCode.F) && director.BeginIncident(dummy.position))
            {
                accident = dummy.position;
                notice = "Incident! Officer dispatch in 6 seconds";
            }
            if (Input.GetKeyDown(KeyCode.R))
            {
                director.EndIncident();
                notice = "Resolved. Patrol resumed";
            }
        }

        void OnGUI()
        {
            if (!director || !director.Officer) return;
            GUI.Box(new Rect(10, 10, 520, 74), "NPC TEST    WASD Move    SPACE Install    F Incident    R Resolve");
            GUI.Label(new Rect(24, 34, 500, 22), "Officer: " + director.Officer.Brain.State +
                "     Detected: " + strikes + (director.Installing ? "     INSTALLING" : ""));
            GUI.Label(new Rect(24, 54, 500, 22), notice);
            if (!director.IncidentActive || !Camera.main) return;
            var p = Camera.main.WorldToScreenPoint(accident);
            GUI.Box(new Rect(p.x - 16, Screen.height - p.y - 16, 32, 32), "!");
        }
    }
}
