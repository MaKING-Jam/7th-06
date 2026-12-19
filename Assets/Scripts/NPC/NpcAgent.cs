using UnityEngine;

namespace MakingJam.NPC
{
    [DisallowMultipleComponent]
    public sealed class NpcAgent : MonoBehaviour
    {
        [SerializeField] bool officer;
        [SerializeField, Min(0)] float speed = 1.2f;
        [SerializeField, Min(0)] float hurrySpeed = 4f;
        [SerializeField, Min(0)] float maxPause = 0.6f;
        [SerializeField, Min(0)] float range = 2.6f;
        [SerializeField, Range(1, 360)] float angle = 60;
        [SerializeField, Min(1)] float suspicionPerSecond = 100;
        [SerializeField, Min(0)] float decay = 12;
        [SerializeField] LayerMask walls;
        [SerializeField] Transform[] waypoints;

        readonly NpcNavigator navigator = new NpcNavigator();
        public LayerMask Walls { get => walls; set => walls = value; }
        Vector2 Detour(Vector2 from, Vector2 to) =>
            walls.value == 0 ? to : navigator.Next(from, to, walls, 0.25f);

        public PatrolBrain Brain { get; private set; }
        internal NpcDirector.Attempt Witnessed;
        public bool IsOfficer => officer;
        public float Range => range;
        public float Angle => angle;

        void Awake()
        {
            if (Brain != null) return; // Route set before an inactive resident first wakes.
            var points = new System.Collections.Generic.List<Vector2>();
            if (waypoints != null)
                foreach (var point in waypoints)
                    if (point) points.Add(point.position);
            SetRoute(points.ToArray());
        }

        // Reinitializes an actor at its current location. Use only at spawn or reset.
        public void SetRoute(params Vector2[] points)
        {
            Brain = new PatrolBrain(officer, transform.position, points, GetInstanceID()) { Navigate = Detour };
        }

        public bool Applauding => Time.time < clapUntil;
        float clapUntil;
        internal void Applaud() => clapUntil = Time.time + 1.4f;
        internal void StopApplause() => clapUntil = 0;

        internal void Nudge(Vector2 offset)
        {
            if (Brain.State != NpcState.Patrol || offset.sqrMagnitude < 0.000001f) return;
            Vector2 p = Brain.Position;
            if (walls.value != 0 && Physics2D.CircleCast(p, 0.25f, offset.normalized, offset.magnitude, walls)) return;
            Brain.SyncPosition(p + offset);
            transform.position += (Vector3)offset;
        }

        internal NpcSignal Step(float dt, Transform player, bool installing,
            Vector2 officerPosition, float multiplier)
        {
            Brain.SyncPosition(transform.position);
            bool sees = player && Brain.InView(player.position, range, angle) &&
                (walls.value == 0 || !Physics2D.Linecast(Brain.Position, player.position, walls));
            if (sees && Brain.Pursuing) Brain.Track(player.position);
            var result = Brain.Tick(dt, sees, installing, officerPosition, speed, hurrySpeed,
                suspicionPerSecond * (officer ? 1 : multiplier), decay, maxPause);
            Vector2 p = Brain.Position;
            transform.position = new Vector3(p.x, p.y, transform.position.z);
            return result;
        }
    }
}
