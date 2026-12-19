using System;
using System.Collections.Generic;
using UnityEngine;

namespace MakingJam.NPC
{
    public enum NpcQuest { Banana, Cat, Ladder, Balloon }

    public sealed partial class NpcDirector
    {
        [Header("Officer")]
        [SerializeField] bool chaseEnabled = true;
        [SerializeField, Min(0)] float chaseSeconds = 5;
        [SerializeField, Min(0)] float searchSeconds = 1.5f;
        public event Action<string> AlertRaised;

        [Header("Quest integration")]
        [Tooltip("Walkable interaction points for cat, ladder and balloon. Exclude free-placement bananas.")]
        [SerializeField] Transform[] fixedQuestStops;
        [SerializeField, Min(1)] float repeatSuspicion = 1.5f;
        [SerializeField, Min(0.1f)] float bonusRange = 4;
        [SerializeField, Min(1)] float maxBananaMultiplier = 1.5f;
        [SerializeField, Range(0, 1)] float personalSpace = 0.55f;
        NpcQuest? pendingQuest;
        readonly int[] uses = new int[4];
        public float LastRepeatFactor { get; private set; } = 1;
        public int UsesThisRound(NpcQuest quest) => uses[(int)quest];
        bool started;
        public float SetupSuspicionMultiplier => multiplier;
        public float LastSetupBonus { get; private set; } = 1;
        public event Action<NpcQuest, float> SetupCompleted;
        public event Action<int, NpcAgent> QuestStopReached;

        void Start()
        {
            started = true;
            ConfigurePatrols();
        }

        // Install requests can be cancelled without adding to the repeat history.
        public bool BeginSetup(NpcQuest quest)
        {
            if (!isActiveAndEnabled || Installing) return false;
            pendingQuest = quest;
            SetInstalling(true, 1 + (repeatSuspicion - 1) * UsesThisRound(quest));
            return true;
        }

        public void CancelSetup() => SetInstalling(false);

        public float BananaMultiplier(Vector2 position)
        {
            float proximity = 1 - Mathf.Clamp01(OfficerDistance(position) / bonusRange);
            return Mathf.Lerp(1, maxBananaMultiplier, proximity);
        }

        // Capture at placement, not when rescue ends. Score ownership stays with the quest.
        public float CompleteSetup(Vector2 position)
        {
            if (!pendingQuest.HasValue || !Installing) return 1;
            var quest = pendingQuest.Value;
            LastRepeatFactor = 1f / (1 + 0.25f * uses[(int)quest]++);
            LastSetupBonus = quest == NpcQuest.Banana ? BananaMultiplier(position) : 1;
            SetInstalling(false);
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

        NpcAgent[] visitors = Array.Empty<NpcAgent>();
        bool[] inside = Array.Empty<bool>();
        public void SetQuestStops(params Transform[] stops)
        {
            fixedQuestStops = stops;
            ApplyVisits();
        }

        // Only permanent residents cover mandatory stops. Never depend on afternoon extras.
        void ApplyVisits()
        {
            var pool = regulars ?? residents;
            if (pool == null) return;
            var actors = new List<NpcAgent>();
            foreach (var actor in pool)
                if (Active(actor) && !actors.Contains(actor)) actors.Add(actor);
            int count = fixedQuestStops?.Length ?? 0;
            if (count == 0 && visitors.Length == 0) return;
            visitors = new NpcAgent[count * 2];
            inside = new bool[visitors.Length];
            var visits = new List<Vector2>[actors.Count];
            for (int j = 0; j < actors.Count; j++) visits[j] = new List<Vector2>();
            for (int i = 0; i < count; i++)
            {
                if (!fixedQuestStops[i]) continue;
                Vector2 point = fixedQuestStops[i].position;
                int assigned = 0;
                for (int k = 0; k < actors.Count && assigned < 2; k++)
                {
                    int j = VisitorIndex(i, k, actors.Count);
                    var walls = actors[j].Walls;
                    if (walls.value != 0 && Physics2D.OverlapCircle(point, 0.33f, walls)) continue;
                    visitors[2 * i + assigned++] = actors[j];
                    visits[j].Add(point);
                }
                if (assigned < 2) Debug.LogWarning("Missing patrol partner: " + fixedQuestStops[i].name, this);
            }
            for (int j = 0; j < actors.Count; j++) actors[j].Brain.SetVisits(visits[j].ToArray());
        }

        // Pair a local walker with a crossing walker. Try remaining actors if a route is blocked.
        public static int VisitorIndex(int stop, int attemptIndex, int count)
        {
            int stride = (count + 1) / 2;
            return (stop + (attemptIndex % 2) * stride + attemptIndex / 2) % count;
        }

        public void PrioritizeStop(int stop)
        {
            if (stop < 0 || stop >= visitors.Length / 2) return;
            for (int i = 2 * stop; i < 2 * stop + 2; i++)
            {
                var actor = visitors[i];
                if (!Active(actor)) continue;
                int slot = 0;
                for (int k = 0; k < i; k++) if (visitors[k] == actor) slot++;
                actor.Brain.PrioritizeVisit(slot);
            }
        }

        public bool IsVisitor(int stop, NpcAgent actor) =>
            actor && stop >= 0 && stop < visitors.Length / 2 &&
            (visitors[stop * 2] == actor || visitors[stop * 2 + 1] == actor);

        void CheckVisits()
        {
            for (int i = 0; i < visitors.Length; i++)
            {
                int stop = i / 2;
                var actor = visitors[i];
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
    }
}
