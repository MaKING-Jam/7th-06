using System;
using UnityEngine;

namespace MakingJam.NPC
{
    public enum NpcState
    {
        Patrol, Witness, Responding, OnSite, Gathering, Audience, Victim, Chasing, Searching,
        Sliding, Stunned, Investigating
    }
    public enum NpcSignal { None, Report, Spotted, Arrived, Found, Stopped }

    // One instance per actor. Route points are world coordinates in the XY plane.
    public sealed class PatrolBrain
    {
        public Vector2 Position { get; private set; }
        public Vector2 Facing { get; private set; } = Vector2.right;
        public NpcState State { get; private set; }
        public float Suspicion { get; private set; }
        public bool SeesPlayer { get; private set; }
        public bool Officer { get; }
        public Vector2 Focus => focus;
        public Vector2 Velocity { get; private set; }

        // 유닛/초. 기본값은 로직 검사용이며 NpcAgent가 기획 수치로 덮어쓴다.
        public float WalkSpeed { get; set; } = 1;
        public float HurrySpeed { get; set; } = 4;
        public float GatherSpeed { get; set; } = 4;
        public float ReportSpeed { get; set; } = 4;
        public float InspectSpeed { get; set; } = 1;
        public float ArrivalTolerance { get; set; } = .45f;
        public float FoundTolerance { get; set; } = .4f;
        public bool FixedPause { get; set; }

        Vector2[] route;
        readonly Vector2[] baseRoute;
        Vector2 lastSeen;
        float pursuitLeft, searchLeft;
        public bool Pursuing => State == NpcState.Chasing || State == NpcState.Searching;
        public bool Busy => State == NpcState.Responding || State == NpcState.OnSite || State == NpcState.Investigating;
        public bool Incapacitated => State == NpcState.Victim || State == NpcState.Sliding || State == NpcState.Stunned;

        public void Chase(Vector2 position, float seconds, float searchSeconds)
        {
            if (!Officer || Busy || seconds <= 0) return;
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

        // 제자리에서 둘러본다. 추격이 시야를 잃었을 때 쓴다.
        public void Search(float seconds)
        {
            if (!Officer) return;
            State = NpcState.Searching;
            searchLeft = pursuitLeft = seconds;
        }

        // 증거 조사: delay초 서 있다가 증거로 걸어가 FoundTolerance 안에 닿으면 Found.
        public void Inspect(Vector2 evidence, float delay)
        {
            if (!Officer) return;
            inspectTarget = evidence;
            inspectDelay = Math.Max(0, delay);
            State = NpcState.Investigating;
        }

        public Vector2 InspectTarget => inspectTarget;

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

        // 고정 장치 순서대로만 걷는 단골 주민. 순서가 바뀌면 사고 지점을 놓친다.
        public bool Ordered { get; set; }

        readonly System.Random random;
        int next, direction;
        float wait;
        Vector2 incident;
        bool alerted, interruptedReport;
        Vector2 seat, focus;
        float gatherRemaining;
        Vector2 inspectTarget;
        float inspectDelay;
        Vector2 slideDirection;
        float slideLeft, stunLeft;
        bool slideIsVictim;
        internal Func<Vector2, Vector2, Vector2> Navigate;
        // 미끄러지는 길에 벽이나 장애물이 있는지(위치, 이동량). 없으면 걸을 수 있는 영역 끝에서만 멈춘다.
        public Func<Vector2, Vector2, bool> Blocked;
        public bool IsWatching => State == NpcState.Audience;
        public bool IsWitness => State == NpcState.Witness || interruptedReport;

        public void Gather(Vector2 slot, Vector2 center)
        {
            if (Officer || Incapacitated) return;
            interruptedReport = IsWitness;
            gatherRemaining = 8;
            seat = slot;
            focus = center;
            State = NpcState.Gathering;
        }

        // 고정 장치 피해자. 제자리에서 넘어진다.
        public void Fall()
        {
            State = NpcState.Victim;
            SeesPlayer = false;
            interruptedReport = false;
        }

        // 바나나 피해자(victim) 또는 부딪힌 주민. 처음 방향 그대로 일정 속도로 distance만큼 미끄러지고,
        // 감속 없이 바로 멈춘다. 벽이나 장애물에 닿으면 그 자리에서 멈춘다.
        public void Slide(Vector2 direction, float distance, bool victim)
        {
            if (Officer) return;
            slideDirection = direction.sqrMagnitude > 0.000001f ? direction.normalized : Facing;
            slideLeft = Math.Max(0.01f, distance);
            slideIsVictim = victim;
            stunLeft = victim ? 0 : NpcTuning.StunSeconds;
            interruptedReport = false;
            SeesPlayer = false;
            State = NpcState.Sliding;
            Facing = slideDirection;
        }

        // 다른 주민과 부딪힌 주민은 그 자리에서 멈추고, 부딪힌 주민이 미끄러짐을 이어받는다.
        public void StopSlide()
        {
            if (State == NpcState.Sliding) slideLeft = 0;
        }

        public Vector2 SlideDirection => slideDirection;
        public bool SlideEnding => State == NpcState.Sliding && slideLeft <= 0;
        public bool SlidingVictim => State == NpcState.Sliding && slideIsVictim;

        public void Release(bool impressive)
        {
            if (State == NpcState.Patrol || State == NpcState.Witness ||
                State == NpcState.Sliding || State == NpcState.Stunned) return;
            bool forget = impressive && IsWatching;
            if (interruptedReport && !forget) State = NpcState.Witness;
            else
            {
                if (interruptedReport) Suspicion = 0;
                ResumePatrol();
            }
            interruptedReport = false;
        }

        // 확성기처럼 한 번에 오르는 의심. 주민은 목격자가 되고 정의로는 들킴 신호를 돌려준다.
        public bool RaiseSuspicion(float amount)
        {
            if (IsWitness || Incapacitated) return false;
            Suspicion = Math.Min(100, Suspicion + Math.Max(0, amount));
            if (Suspicion < 99.9999f) return false;
            if (Officer)
            {
                Suspicion = 0;
                return true;
            }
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

        public void BeginAction() => alerted = false;

        public void ForgetReport()
        {
            if (!IsWitness) return;
            interruptedReport = false;
            Suspicion = 0;
            if (State == NpcState.Witness) ResumePatrol();
        }

        public void ResetObservation()
        {
            ResumePatrol();
            Suspicion = 0;
            SeesPlayer = alerted = interruptedReport = false;
            slideLeft = stunLeft = 0;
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

        public Vector2 DispatchTarget => incident;

        public void ResumePatrol()
        {
            State = NpcState.Patrol;
            wait = 0;
        }

        // gain: 이번 프레임 플레이어 행동의 초당 의심 증가량. 0이면 행동 중이 아니다.
        public NpcSignal Tick(float dt, bool visible, float gain, Vector2 officerPosition, float decay, float pause)
        {
            if (dt <= 0) return NpcSignal.None;
            Vector2 before = Position;
            var result = Advance(dt, visible, gain, officerPosition, decay, pause);
            Velocity = (Position - before) / dt;
            return result;
        }

        NpcSignal Advance(float dt, bool visible, float gain, Vector2 officerPosition, float decay, float pause)
        {
            SeesPlayer = visible && !Incapacitated;
            if (State == NpcState.Sliding)
            {
                if (slideLeft > 0)
                {
                    float move = Math.Min(slideLeft, NpcTuning.SlipSpeed * dt);
                    Vector2 step = slideDirection * move;
                    Vector2 target = NpcTuning.ClampWalkable(Position + step);
                    if ((target - (Position + step)).sqrMagnitude > 0.000001f ||
                        (Blocked != null && Blocked(Position, step))) slideLeft = 0;
                    else
                    {
                        Position = target;
                        slideLeft -= move;
                    }
                    if (slideLeft > 0) return NpcSignal.None;
                }
                if (slideIsVictim)
                {
                    State = NpcState.Victim;
                    return NpcSignal.Stopped;
                }
                State = NpcState.Stunned;
                return NpcSignal.None;
            }
            if (State == NpcState.Stunned)
            {
                stunLeft -= dt;
                if (stunLeft <= 0) ResumePatrol();
                return NpcSignal.None;
            }
            if (State == NpcState.Victim) return NpcSignal.None;
            bool acting = gain > 0;
            if (!acting) alerted = false;

            if (State == NpcState.Witness)
            {
                if (!Move(officerPosition, ReportSpeed * dt, ArrivalTolerance)) return NpcSignal.None;
                ResumePatrol();
                Suspicion = 0;
                return NpcSignal.Report;
            }

            if (!interruptedReport && visible && acting && !alerted)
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
            else if (!interruptedReport) Suspicion = Math.Max(0, Suspicion - decay * dt);

            if (Pursuing)
            {
                pursuitLeft -= dt;
                if (pursuitLeft <= 0) ResumePatrol();
                else if (State == NpcState.Chasing)
                {
                    if (Move(lastSeen, HurrySpeed * dt, 0.32f) && !visible)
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
                else if (Move(seat, GatherSpeed * dt, 0.04f))
                {
                    State = NpcState.Audience;
                    LookAt(focus);
                }
            }
            else if (State == NpcState.Responding)
            {
                if (Move(incident, HurrySpeed * dt, 0.05f))
                {
                    State = NpcState.OnSite;
                    return NpcSignal.Arrived;
                }
            }
            else if (State == NpcState.Investigating)
            {
                if (inspectDelay > 0)
                {
                    inspectDelay -= dt;
                    LookAt(inspectTarget);
                }
                else if (Move(inspectTarget, InspectSpeed * dt, FoundTolerance))
                {
                    ResumePatrol();
                    return NpcSignal.Found;
                }
            }
            else if (State == NpcState.Patrol && route.Length > 0)
            {
                wait -= dt;
                if (wait <= 0 && Move(route[next], WalkSpeed * dt, 0.001f))
                {
                    // Randomize only at the loop boundary so no quest point is skipped.
                    if (next == 0 && !Ordered) direction = random.Next(2) == 0 ? -1 : 1;
                    if (Ordered) direction = 1;
                    next = (next + direction + route.Length) % route.Length;
                    wait = FixedPause ? pause : pause * (float)random.NextDouble();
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
