using System;
using UnityEngine;

namespace MakingJam.NPC
{
    public enum NpcState { Patrol, Witness, Responding, OnSite, Gathering, Audience, Victim, Chasing, Searching }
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

        Vector2[] route;
        readonly Vector2[] baseRoute;
        Vector2 lastSeen;
        float pursuitLeft, searchLeft;
        public bool Pursuing => State == NpcState.Chasing || State == NpcState.Searching;

        public void Chase(Vector2 position, float seconds, float searchSeconds)
        {
            if (!Officer || State == NpcState.Responding || State == NpcState.OnSite || seconds <= 0) return;
            lastSeen = position;
            pursuitLeft = seconds;
            searchLeft = Math.Max(0, searchSeconds);
            State = NpcState.Chasing;
            LookAt(position);
        }

        // Called only with a visible target. Losing sight freezes the last known position.
        public void Track(Vector2 position)
        {
            if (!Pursuing) return;
            lastSeen = position;
            State = NpcState.Chasing;
        }

        public void Investigate(float seconds)
        {
            if (!Officer) return;
            State = NpcState.Searching;
            searchLeft = pursuitLeft = seconds;
        }

        public void PrioritizeVisit(int slot)
        {
            int index = baseRoute.Length + slot;
            if (slot < 0 || index >= route.Length) return;
            next = index;
            wait = 0;
        }

        public void SetVisits(Vector2[] stops)
        {
            route = new Vector2[baseRoute.Length + stops.Length];
            baseRoute.CopyTo(route, 0);
            stops.CopyTo(route, baseRoute.Length);
            next = 0;
            wait = 0;
        }
        readonly System.Random random;
        int next, direction;
        float wait;
        Vector2 incident;
        bool alerted, interruptedReport;
        Vector2 seat, focus;
        float gatherRemaining;
        internal Func<Vector2, Vector2, Vector2> Navigate;
        public bool IsWatching => State == NpcState.Audience;
        public bool IsWitness => State == NpcState.Witness || interruptedReport;

        public void Gather(Vector2 slot, Vector2 center)
        {
            if (Officer || State == NpcState.Victim) return;
            interruptedReport = IsWitness;
            gatherRemaining = 8;
            seat = slot;
            focus = center;
            State = NpcState.Gathering;
        }

        public void Fall()
        {
            State = NpcState.Victim;
            SeesPlayer = false;
        }

        public void Release(bool impressive)
        {
            if (State == NpcState.Patrol || State == NpcState.Witness) return;
            bool forget = impressive && IsWatching;
            if (interruptedReport && !forget) State = NpcState.Witness;
            else
            {
                if (interruptedReport) Suspicion = 0;
                ResumePatrol();
            }
            interruptedReport = false;
        }

        public bool RaiseSuspicion(float amount)
        {
            if (Officer || IsWitness || State == NpcState.Victim) return false;
            Suspicion = Math.Min(100, Suspicion + Math.Max(0, amount));
            if (Suspicion < 99.9999f) return false;
            State = NpcState.Witness;
            Suspicion = 100;
            return true;
        }

        void LookAt(Vector2 point)
        {
            Vector2 delta = point - Position;
            if (delta.sqrMagnitude > 0.000001f) Facing = delta.normalized;
        }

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
            SeesPlayer = alerted = interruptedReport = false;
        }

        public PatrolBrain(bool officer, Vector2 start, Vector2[] points, int seed)
        {
            Officer = officer;
            Position = start;
            baseRoute = route = points ?? Array.Empty<Vector2>();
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
            SeesPlayer = visible && State != NpcState.Victim;
            if (State == NpcState.Victim) return NpcSignal.None;
            if (!installing) alerted = false;

            if (State == NpcState.Witness)
            {
                if (!Move(officerPosition, hurrySpeed * dt, 0.45f)) return NpcSignal.None;
                ResumePatrol();
                Suspicion = 0;
                return NpcSignal.Report;
            }

            if (!interruptedReport && visible && installing && !alerted)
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
                if (!interruptedReport) Suspicion = Officer ? 0 : Math.Max(0, Suspicion - decay * dt);
            }

            if (Pursuing)
            {
                pursuitLeft -= dt;
                if (pursuitLeft <= 0) ResumePatrol();
                else if (State == NpcState.Chasing)
                {
                    if (Move(lastSeen, hurrySpeed * dt, 0.32f) && !visible)
                        State = NpcState.Searching;
                }
                else
                {
                    searchLeft -= dt;
                    double turn = dt * Math.PI * 2;
                    Facing = new Vector2((float)(Facing.x * Math.Cos(turn) - Facing.y * Math.Sin(turn)),
                        (float)(Facing.x * Math.Sin(turn) + Facing.y * Math.Cos(turn)));
                    if (searchLeft <= 0) ResumePatrol();
                }
            }
            else if (State == NpcState.Gathering)
            {
                gatherRemaining -= dt;
                if (gatherRemaining <= 0) Release(false);
                else if (Move(seat, hurrySpeed * dt, 0.04f))
                {
                    State = NpcState.Audience;
                    LookAt(focus);
                }
            }
            else if (State == NpcState.Responding)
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
            Vector2 nextPoint = Navigate == null ? goal : Navigate(Position, goal);
            LookAt(nextPoint);
            Position = Vector2.MoveTowards(Position, nextPoint, distance);
            return (goal - Position).sqrMagnitude <= tolerance * tolerance;
        }
    }
}
