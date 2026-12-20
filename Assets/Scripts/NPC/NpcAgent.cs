using UnityEngine;

namespace MakingJam.NPC
{
    // 시야·속도·의심 수치는 NpcTuning(기획안 v2.4)을 따른다.
    [DisallowMultipleComponent]
    public sealed class NpcAgent : MonoBehaviour
    {
        [SerializeField] bool officer;
        [SerializeField, Min(0)] float maxPause = 0.6f;
        [SerializeField] LayerMask walls;
        [SerializeField] Transform[] waypoints;

        readonly NpcNavigator navigator = new NpcNavigator();
        public LayerMask Walls { get => walls; set => walls = value; }
        Vector2 Detour(Vector2 from, Vector2 to) =>
            walls.value == 0 ? to : navigator.Next(from, to, walls, 0.25f);

        public PatrolBrain Brain { get; private set; }
        internal NpcDirector.Attempt Witnessed;
        public bool IsOfficer => officer;
        public float Range => officer ? NpcTuning.OfficerRange : NpcTuning.ResidentRange;
        public float Angle => officer ? NpcTuning.OfficerAngle : NpcTuning.ResidentAngle;
        public float GainScale => officer ? NpcTuning.OfficerGainScale : 1;
        float Decay => officer ? NpcTuning.OfficerDecay : NpcTuning.ResidentDecay;
        float Pause => officer ? NpcTuning.OfficerPatrolPause : maxPause;

        // 주민마다 다른 걷기 속도(50·57·64·71px)와 단골 주민 속도(78px).
        public int WalkVariant { get; private set; }
        public bool QuestWalker { get; private set; }

        void Awake()
        {
            if (Brain != null) return; // Route set before an inactive resident first wakes.
            var points = new System.Collections.Generic.List<Vector2>();
            if (waypoints != null)
                foreach (var point in waypoints)
                    if (point) points.Add(point.position);
            SetRoute(points.ToArray());
        }

        public void Configure(int walkVariant, bool questWalker)
        {
            WalkVariant = walkVariant;
            QuestWalker = questWalker;
            if (Brain != null) ApplySpeeds(Brain);
        }

        // Reinitializes an actor at its current location. Use only at spawn or reset.
        public void SetRoute(params Vector2[] points)
        {
            Brain = new PatrolBrain(officer, transform.position, points, GetInstanceID())
                { Navigate = Detour, Blocked = SlideBlocked };
            ApplySpeeds(Brain);
        }

        void ApplySpeeds(PatrolBrain brain)
        {
            var walk = NpcTuning.ResidentWalk;
            brain.WalkSpeed = officer ? NpcTuning.OfficerPatrol :
                QuestWalker ? NpcTuning.QuestWalk : walk[Mathf.Abs(WalkVariant) % walk.Length];
            brain.HurrySpeed = NpcTuning.OfficerDispatch;
            brain.GatherSpeed = NpcTuning.GatherSpeed;
            brain.ReportSpeed = NpcTuning.ReportSpeed;
            brain.InspectSpeed = NpcTuning.OfficerInvestigate;
            brain.ArrivalTolerance = NpcTuning.WitnessArrival;
            brain.FoundTolerance = NpcTuning.EvidenceFound;
            brain.FixedPause = officer;
            brain.Ordered = QuestWalker;
        }

        public bool Applauding => Time.time < clapUntil;
        float clapUntil;
        internal void Applaud(float seconds = 2) => clapUntil = Time.time + seconds;
        internal void StopApplause() => clapUntil = 0;

        bool SlideBlocked(Vector2 from, Vector2 step) =>
            walls.value != 0 && step.sqrMagnitude > 0.000001f &&
            Physics2D.CircleCast(from, 0.25f, step.normalized, step.magnitude, walls);

        internal void Nudge(Vector2 offset)
        {
            if (Brain.Entering || Brain.WatchingPlayer || Brain.State != NpcState.Patrol || offset.sqrMagnitude < 0.000001f) return;
            Vector2 p = Brain.Position;
            if (walls.value != 0 && Physics2D.CircleCast(p, 0.25f, offset.normalized, offset.magnitude, walls)) return;
            Brain.SyncPosition(p + offset);
            transform.position += (Vector3)offset;
        }

        // gain: 플레이어 행동의 기본 초당 의심(주민 기준). 정의로는 3배를 받는다.
        internal NpcSignal Step(float dt, Transform player, float gain, Vector2 officerPosition, bool canSee = true, bool holdDecay = false)
        {
            Brain.SyncPosition(transform.position);
            bool sees = canSee && player && Brain.InView(player.position, Range, Angle) &&
                (walls.value == 0 || !Physics2D.Linecast(Brain.Position, player.position, walls));
            var result = Brain.Tick(dt, sees, gain * GainScale, officerPosition, holdDecay ? 0 : Decay, Pause,
                sees ? (Vector2)player.position : default);
            Vector2 p = Brain.Position;
            transform.position = new Vector3(p.x, p.y, transform.position.z);
            return result;
        }
    }
}
