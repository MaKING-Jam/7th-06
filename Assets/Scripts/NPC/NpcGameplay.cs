using System;
using System.Collections.Generic;
using UnityEngine;

namespace MakingJam.NPC
{
    public enum NpcQuest { Banana, Cat, Ladder, Balloon }

    public sealed partial class NpcDirector
    {
        [Header("Quest integration")]
        [Tooltip("Walkable interaction points for cat, ladder and balloon. Exclude free-placement bananas.")]
        [SerializeField] Transform[] fixedQuestStops;
        [SerializeField, Range(0, 1)] float personalSpace = 0.55f;
        NpcQuest? pendingQuest;
        readonly int[] uses = new int[4];
        public float LastRepeatFactor { get; private set; } = 1;
        public int UsesThisRound(NpcQuest quest) => uses[(int)quest];
        bool started;
        public float LastSetupBonus { get; private set; } = 1;
        public event Action<NpcQuest, float> SetupCompleted;
        public event Action<int, NpcAgent> QuestStopReached;

        void Start()
        {
            started = true;
            ConfigurePatrols();
        }

        // 설치 시작. 같은 장치를 이번 라운드에 쓴 횟수만큼 주민 의심이 50%씩 빨리 쌓인다.
        public bool BeginSetup(NpcQuest quest)
        {
            if (!isActiveAndEnabled || Installing) return false;
            pendingQuest = quest;
            SetAction(true, quest, NpcTuning.SetupGain, 1 + NpcTuning.RepeatSuspicionStep * UsesThisRound(quest));
            pendingQuest = quest;
            return true;
        }

        public void CancelSetup()
        {
            if (Installing && ActionQuest.HasValue && pendingQuest.HasValue) SetAction(false, null, 0);
        }

        // 증거 치우기: 주민 +80, 정의로 +240 (초당).
        public bool BeginCleanup(NpcQuest quest)
        {
            if (!isActiveAndEnabled || Installing) return false;
            SetAction(true, quest, NpcTuning.CleanupGain);
            return true;
        }

        public void EndCleanup()
        {
            if (Installing && !pendingQuest.HasValue) SetAction(false, null, 0);
        }

        public float BananaMultiplier(Vector2 position) => NpcTuning.BananaMultiplier(OfficerDistance(position));

        // 배수는 구출이 끝날 때가 아니라 설치한 순간에 정한다.
        public float CompleteSetup(Vector2 position)
        {
            if (!pendingQuest.HasValue || !Installing) return 1;
            var quest = pendingQuest.Value;
            LastRepeatFactor = NpcTuning.RepeatFactor(uses[(int)quest]++);
            LastSetupBonus = quest == NpcQuest.Banana ? BananaMultiplier(position) : 1;
            SetAction(false, null, 0);
            SetupCompleted?.Invoke(quest, LastSetupBonus);
            return LastSetupBonus;
        }

        void ResetQuestHistory()
        {
            pendingQuest = null;
            Array.Clear(uses, 0, uses.Length);
            LastRepeatFactor = 1;
            LastSetupBonus = 1;
        }

        // ---- 단골 주민 ----
        // 고정 장치 세 곳을 차례로 도는 단골 주민 2명. 이들이 들러야 고정 장치 사고가 터진다.
        NpcAgent[] questWalkers = Array.Empty<NpcAgent>();
        int[] stopSlots = Array.Empty<int>();
        bool[] inside = Array.Empty<bool>();
        public IReadOnlyList<NpcAgent> QuestWalkers => questWalkers;

        public void SetQuestStops(params Transform[] stops)
        {
            fixedQuestStops = stops;
            ApplyVisits();
        }

        void ApplyVisits()
        {
            var pool = regulars ?? residents;
            int count = fixedQuestStops?.Length ?? 0;
            if (pool == null || count == 0) return;
            var walkers = new List<NpcAgent>();
            foreach (var actor in pool)
                if (Active(actor) && actor.QuestWalker && !walkers.Contains(actor)) walkers.Add(actor);
            if (walkers.Count == 0)
                foreach (var actor in pool)
                    if (Active(actor) && walkers.Count < 2) walkers.Add(actor);
            questWalkers = walkers.ToArray();
            inside = new bool[questWalkers.Length * count];

            // 장치 사이에 경유점을 둬서 공사장 펜스와 분수를 돌아간다. 각 장치 바로 앞에 경유점이 있다.
            var path = new List<Vector2>();
            stopSlots = new int[count];
            Vector2[] approach = { new Vector2(-6.5f, 1.0f), new Vector2(10.8f, -.2f), new Vector2(-.5f, 2.0f) };
            int[] order = { 0, 2, 1 }; // 고양이 → 풍선 → 사다리
            foreach (int stop in order)
            {
                if (stop >= count || !fixedQuestStops[stop]) continue;
                path.Add(approach[stop % approach.Length]);
                stopSlots[stop] = path.Count;
                path.Add(fixedQuestStops[stop].position);
            }
            path.Add(new Vector2(1f, -1.2f));
            var route = path.ToArray();
            for (int i = 0; i < questWalkers.Length; i++)
            {
                questWalkers[i].Configure(questWalkers[i].WalkVariant, true);
                questWalkers[i].SetRoute();
                questWalkers[i].Brain.SetVisits(route);
                // 두 사람은 동선의 반대편에서 출발한다.
                questWalkers[i].Brain.PrioritizeVisit(i * route.Length / 2);
            }
        }

        // 장치가 꾸며지면 단골 주민 중 가까운 사람이 그 장치 앞 경유점부터 들른다.
        public void PrioritizeStop(int stop)
        {
            if (stop < 0 || stop >= stopSlots.Length || questWalkers.Length == 0 || !fixedQuestStops[stop]) return;
            NpcAgent best = null;
            float distance = float.PositiveInfinity;
            foreach (var actor in questWalkers)
            {
                if (!Active(actor) || actor.Brain.State != NpcState.Patrol) continue;
                float d = Vector2.Distance(actor.transform.position, fixedQuestStops[stop].position);
                if (d < distance) { distance = d; best = actor; }
            }
            if (best) best.Brain.PrioritizeVisit(Mathf.Max(0, stopSlots[stop] - 1));
        }

        public bool IsVisitor(int stop, NpcAgent actor) =>
            actor && stop >= 0 && Array.IndexOf(questWalkers, actor) >= 0;

        void CheckVisits()
        {
            int count = fixedQuestStops?.Length ?? 0;
            for (int w = 0; w < questWalkers.Length; w++)
            for (int stop = 0; stop < count; stop++)
            {
                int i = w * count + stop;
                var actor = questWalkers[w];
                bool near = fixedQuestStops[stop] && Active(actor) &&
                    actor.Brain.State == NpcState.Patrol &&
                    Vector2.Distance(actor.Brain.Position, fixedQuestStops[stop].position) <= 0.45f;
                bool entered = near && !inside[i];
                inside[i] = near;
                if (entered) QuestStopReached?.Invoke(stop, actor);
            }
        }

        // Soft separation only. Avoid moving a victim, observer or reporting witness.
        void SeparateResidents(float dt)
        {
            if (residents == null || personalSpace <= 0) return;
            for (int i = 0; i < residents.Length; i++)
            {
                var a = residents[i];
                if (!Active(a)) continue;
                for (int j = i + 1; j < residents.Length; j++)
                {
                    var b = residents[j];
                    if (!Active(b) || a == b) continue;
                    Vector2 gap = a.Brain.Position - b.Brain.Position;
                    if (gap.sqrMagnitude >= personalSpace * personalSpace) continue;
                    Vector2 away = gap.sqrMagnitude < 0.00001f ? Vector2.up : gap.normalized;
                    float amount = Mathf.Min(dt * 0.75f, (personalSpace - gap.magnitude) * 0.5f);
                    a.Nudge(away * amount);
                    b.Nudge(-away * amount);
                }
            }
        }

        // ---- 맵 순찰 ----
        // town_base.png 기준 경로. 분수(-13.6, -1.5), 공사장 펜스(x 11.5~16.4, y 0.8~2.9),
        // 나무 밑동과 화분을 피한다. 맵 밖과 건물 안으로 나가지 않는다.
        static readonly Vector2[][] Routes =
        {
            Rect(-16.5f, -9.5f, 1.3f, 0f),            // 공원 잔디
            Line(-17f, -3.05f, -6.6f, -3.05f),       // 공원 아래 잔디
            Rect(-11f, -6.2f, 3.2f, 1.4f),           // 공원 위쪽
            Rect(-4.5f, 4.5f, 3.2f, .5f),            // 상가 앞
            Rect(-3f, 3f, -.8f, -3.3f),              // 상가 광장 아래
            Line(-5f, 1.8f, 5f, 1.8f),               // 상가 가운데
            Rect(-1.5f, 5.5f, 2.5f, -2f),            // 상가 오른쪽
            Rect(7f, 16.5f, .3f, -.9f),              // 공사장 앞길
            Line(7f, -3.1f, 17f, -3.1f),             // 공사장 아래
            Rect(6.8f, 10.8f, 3.2f, .6f),            // 펜스 왼쪽
            Line(11f, 3.3f, 17f, 3.3f),              // 학교 앞
            new[] { new Vector2(-16f, -2.9f), new Vector2(-11f, -2f), new Vector2(16f, -2f) },
            new[] { new Vector2(-9f, .6f), new Vector2(9.5f, .6f) },
            new[] { new Vector2(-15f, -.1f), new Vector2(-6f, -1f), new Vector2(6f, -1f),
                    new Vector2(10f, -1.6f), new Vector2(16.5f, -1.6f) },
            new[] { new Vector2(-12f, 2.2f), new Vector2(0f, 3.3f), new Vector2(10.5f, 3.3f) },
        };

        // 정의로 순찰 지점 9곳. 각 지점에서 0.5초 멈춘다.
        static readonly Vector2[] OfficerRoute =
        {
            new Vector2(-15.5f, .6f), new Vector2(-10f, -2.3f), new Vector2(-5f, 1.5f),
            new Vector2(.5f, 3f), new Vector2(5f, 1f), new Vector2(10f, -.5f),
            new Vector2(16f, -1.5f), new Vector2(9.5f, -3.2f), new Vector2(0f, -2.6f)
        };

        static Vector2[] Rect(float left, float right, float top, float bottom) => new[]
        {
            new Vector2(left, top), new Vector2(right, top), new Vector2(right, bottom), new Vector2(left, bottom)
        };

        static Vector2[] Line(float x1, float y1, float x2, float y2) =>
            new[] { new Vector2(x1, y1), new Vector2(x2, y2) };

        public static int RouteCount => Routes.Length;

        public static Vector2[] MapPatrol(int index, bool police = false)
        {
            if (police) return (Vector2[])OfficerRoute.Clone();
            var source = Routes[Mathf.Abs(index) % Routes.Length];
            // 같은 경로를 두 번째로 쓰는 주민은 0.4 아래 줄로 걸어 겹치지 않게 한다.
            float shift = (Mathf.Abs(index) / Routes.Length) % 2 == 0 ? 0 : -.4f;
            var path = new Vector2[source.Length];
            for (int i = 0; i < path.Length; i++)
                path[i] = NpcTuning.ClampWalkable(source[i] + Vector2.up * shift);
            return path;
        }

        void ConfigurePatrols()
        {
            if (UsesPlayerMap)
            {
                if (officer) officer.SetRoute(MapPatrol(0, true));
                ConfigureResidents(regulars ?? residents, 0);
                ConfigureResidents(afternoonExtras, 16);
            }
            ApplyVisits();
        }

        static void ConfigureResidents(NpcAgent[] actors, int offset)
        {
            if (actors == null) return;
            for (int i = 0; i < actors.Length; i++)
                if (actors[i] && !actors[i].IsOfficer && !actors[i].QuestWalker)
                    actors[i].SetRoute(MapPatrol(offset + i));
        }
    }
}
