using System;
using UnityEngine;

namespace MakingJam.NPC
{
    public enum NpcState { Patrol, Witness, Responding, OnSite }
    public enum NpcSignal { None, Report, Spotted, Arrived }

    // One instance per actor. Route points are world coordinates in the XY plane.
    public sealed class PatrolBrain
    {
        public Vector2 Position { get; private set; }
        public Vector2 Facing { get; private set; } = Vector2.right;
        public NpcState State { get; private set; }
        public float Suspicion { get; private set; }
        public bool SeesPlayer { get; private set; }
        public bool Officer { get; }

        readonly Vector2[] route;
        readonly System.Random random;
        int next, direction;
        float wait;
        Vector2 incident;
        bool alerted;

        public void SyncPosition(Vector2 point) => Position = point;

        public void BeginAction()
        {
            alerted = false;
            if (Officer) Suspicion = 0;
        }

        public void ResetObservation()
        {
            ResumePatrol();
            Suspicion = 0;
            SeesPlayer = alerted = false;
        }

        public PatrolBrain(bool officer, Vector2 start, Vector2[] points, int seed)
        {
            Officer = officer;
            Position = start;
            route = points ?? Array.Empty<Vector2>();
            random = new System.Random(seed);
            direction = random.Next(2) == 0 ? -1 : 1;
            for (int i = 1; i < route.Length; i++)
                if ((route[i] - start).sqrMagnitude < (route[next] - start).sqrMagnitude)
                    next = i;
        }

        public bool InView(Vector2 target, float range, float angle)
        {
            Vector2 offset = target - Position;
            if (offset.sqrMagnitude > range * range) return false;
            return offset.sqrMagnitude < 0.000001f ||
                   Vector2.Dot(Facing, offset.normalized) >= Math.Cos(angle * Math.PI / 360) - 0.000001;
        }

        public void Dispatch(Vector2 destination)
        {
            if (!Officer) return;
            incident = destination;
            State = NpcState.Responding;
            wait = 0;
        }

        public void ResumePatrol()
        {
            State = NpcState.Patrol;
            wait = 0;
        }

        public NpcSignal Tick(float dt, bool visible, bool installing, Vector2 officerPosition,
            float walkSpeed, float hurrySpeed, float gain, float decay, float pause)
        {
            if (dt <= 0) return NpcSignal.None;
            SeesPlayer = visible;
            if (!installing) alerted = false;

            if (State == NpcState.Witness)
            {
                if (!Move(officerPosition, hurrySpeed * dt, 0.45f)) return NpcSignal.None;
                ResumePatrol();
                Suspicion = 0;
                return NpcSignal.Report;
            }

            if (visible && installing && !alerted)
            {
                Suspicion = Math.Min(100, Suspicion + gain * dt);
                if (Suspicion >= 99.9999f)
                {
                    alerted = true;
                    if (Officer)
                    {
                        Suspicion = 0;
                        return NpcSignal.Spotted;
                    }
                    Suspicion = 100;
                    State = NpcState.Witness;
                    return NpcSignal.None;
                }
            }
            else
            {
                // Officer needs continuous exposure. Residents remember partial suspicion.
                Suspicion = Officer ? 0 : Math.Max(0, Suspicion - decay * dt);
            }

            if (State == NpcState.Responding)
            {
                if (Move(incident, hurrySpeed * dt, 0.05f))
                {
                    State = NpcState.OnSite;
                    return NpcSignal.Arrived;
                }
            }
            else if (State == NpcState.Patrol && route.Length > 0)
            {
                wait -= dt;
                if (wait <= 0 && Move(route[next], walkSpeed * dt, 0.001f))
                {
                    // Randomize only at the loop boundary so no quest point is skipped.
                    if (next == 0) direction = random.Next(2) == 0 ? -1 : 1;
                    next = (next + direction + route.Length) % route.Length;
                    wait = pause * (float)random.NextDouble();
                }
            }
            return NpcSignal.None;
        }

        bool Move(Vector2 goal, float distance, float tolerance)
        {
            Vector2 delta = goal - Position;
            if (delta.sqrMagnitude <= tolerance * tolerance) return true;
            Facing = delta.normalized;
            Position = Vector2.MoveTowards(Position, goal, distance);
            return (goal - Position).sqrMagnitude <= tolerance * tolerance;
        }
    }
}
