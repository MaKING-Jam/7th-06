using UnityEngine;

namespace MakingJam.NPC
{
    // Main 씬의 주민·정의로를 만들고 장치와 팀 코드(NpcTeamBridge)에 연결한다.
    [RequireComponent(typeof(NpcDirector))]
    public sealed class NpcSpawner : MonoBehaviour
    {
        public NpcAgent residentPrefab, officerPrefab;
        // 이름은 기존 씬 직렬화 값을 유지하기 위해 그대로 둔다. 나대용(PlayerController)을 가리킨다.
        public Transform dummy;
        // 기획안 4장: 아침·밤 18명(그중 단골 2명), 낮에는 10명이 더 들어온다.
        const int Regulars = 18, AfternoonExtras = 10, QuestWalkers = 2;

        void Start()
        {
            var director = GetComponent<NpcDirector>();
            if (!dummy || !dummy.TryGetComponent<MakingJam.Player.PlayerController>(out var player))
            {
                Debug.LogError("NpcSpawner needs the player", this);
                return;
            }

            var police = Spawn(officerPrefab, -1, NpcDirector.MapPatrol(0, true));
            police.name = "정의로";
            var citizens = new NpcAgent[Regulars];
            for (int i = 0; i < Regulars; i++)
            {
                citizens[i] = Spawn(residentPrefab, i, NpcDirector.MapPatrol(i));
                citizens[i].name = (i < QuestWalkers ? "단골 주민 " : "주민 ") + (i + 1);
                citizens[i].Configure(i, i < QuestWalkers);
            }
            director.Bind(dummy, police, citizens);

            var extras = new NpcAgent[AfternoonExtras];
            for (int i = 0; i < extras.Length; i++)
            {
                extras[i] = Spawn(residentPrefab, Regulars + i, NpcDirector.MapPatrol(i + 16));
                extras[i].name = "낮 주민 " + (i + 1);
                extras[i].Configure(i + 1, false);
            }
            director.SetAfternoonExtras(extras);
            director.SetAfternoon(false);

            // 공원 고양이, 공사장 사다리, 상가 풍선 순서로 장치를 찾는다.
            var stops = new Transform[3];
            foreach (var trap in FindObjectsByType<TrapController>(FindObjectsSortMode.None))
            {
                if (trap.gameObject.scene != gameObject.scene) continue;
                float x = trap.transform.position.x;
                int index = x < -6 ? 0 : x > 6 ? 1 : 2;
                if (!stops[index]) stops[index] = trap.transform;
            }
            director.SetQuestStops(stops);

            var bridge = GetComponent<NpcTeamBridge>();
            if (!bridge) bridge = gameObject.AddComponent<NpcTeamBridge>();
            bridge.Connect(player, stops);
            director.CreateShopGuests(residentPrefab, (guest, i) =>
            {
                if (guest.TryGetComponent<NpcView>(out var view)) view.SetSkin(i + 3);
            });
        }

        static NpcAgent Spawn(NpcAgent prefab, int skin, params Vector2[] route)
        {
            var actor = Instantiate(prefab, route[0], Quaternion.identity);
            actor.SetRoute(route);
            if (skin >= 0 && actor.TryGetComponent<NpcView>(out var view)) view.SetSkin(skin);
            return actor;
        }
    }
}
