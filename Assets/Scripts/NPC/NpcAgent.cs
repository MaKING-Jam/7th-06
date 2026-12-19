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

        public PatrolBrain Brain { get; private set; }
        internal NpcDirector.Attempt Witnessed;
        public bool IsOfficer => officer;
        public float Range => range;
        public float Angle => angle;

        void Awake()
        {
            var points = new System.Collections.Generic.List<Vector2>();
            if (waypoints != null)
                foreach (var point in waypoints)
                    if (point) points.Add(point.position);
            SetRoute(points.ToArray());
        }

        // Reinitializes an actor at its current location. Use only at spawn or reset.
        public void SetRoute(params Vector2[] points)
        {
            Brain = new PatrolBrain(officer, transform.position, points, GetInstanceID());
        }

        internal NpcSignal Step(float dt, Transform player, bool installing,
            Vector2 officerPosition, float multiplier)
        {
            Brain.SyncPosition(transform.position);
            bool sees = player && Brain.InView(player.position, range, angle) &&
                (walls.value == 0 || !Physics2D.Linecast(Brain.Position, player.position, walls));
            var result = Brain.Tick(dt, sees, installing, officerPosition, speed, hurrySpeed,
                suspicionPerSecond * (officer ? 1 : multiplier), decay, maxPause);
            Vector2 p = Brain.Position;
            transform.position = new Vector3(p.x, p.y, transform.position.z);
            return result;
        }
    }
}
