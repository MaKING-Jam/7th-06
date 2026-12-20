using System;
using UnityEngine;

namespace MakingJam.NPC
{
    public enum NpcState
    {
        Patrol, Witness, Responding, OnSite, Gathering, Audience, Victim,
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
        bool wary;
        public bool WatchingPlayer => wary && State == NpcState.Patrol;
        public bool HighlySuspicious => WatchingPlayer && Suspicion >= 50;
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
        // 목격자는 한 번에 한 명. 다른 목격자가 신고하러 가는 동안 NpcDirector가 99로 낮춰 둔다.
        public float SuspicionCap { get; set; } = 100;

        Vector2[] route;
        readonly Vector2[] baseRoute;
        public bool Busy => State == NpcState.Responding || State == NpcState.OnSite || State == NpcState.Investigating;
        public bool Incapacitated => State == NpcState.Victim || State == NpcState.Sliding || State == NpcState.Stunned;

        // 증거 조사: 증거 위(FoundTolerance 안)까지 걸어간 뒤 그 자리에서 delay초 조사하고 Found.
        // 플레이어는 정의로가 도착해 조사를 마치기 전에 치우면 된다.
        public void Inspect(Vector2 evidence, float delay)
        {
            if (!Officer) return;
            inspectTarget = evidence;
            inspectDelay = Math.Max(0, delay);
            State = NpcState.Investigating;
        }

        // 증거 위에 올라서서 조사하는 중. 걸어가는 동안은 false.
        public bool Examining => State == NpcState.Investigating && onEvidence;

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
        // 경유점에서 기다리는 동안 두리번거린다. 도착할 때 보던 방향을 기준으로 한쪽으로 고개를 돌렸다 돌아온다.
        Vector2 lookBase;
        float lookTime, lookSide = 1;
        Vector2 incident;
        bool alerted, interruptedReport;
        Vector2 seat, focus;
        float gatherRemaining;
        Vector2 inspectTarget;
        float inspectDelay;
        bool onEvidence;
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
            wary = false;
            State = NpcState.Gathering;
        }

        // 고정 장치 피해자. 제자리에서 넘어진다.
        public void Fall()
        {
            Entering = false;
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
            Entering = false;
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

        // 한 번에 오르는 의심. 가득 차면 주민은 목격자가 되고 정의로는 들킴 신호를 돌려준다.
        public bool RaiseSuspicion(float amount)
        {
            if (IsWitness || Incapacitated) return false;
            Suspicion = Math.Min(Officer ? 100 : SuspicionCap, Suspicion + Math.Max(0, amount));
            if (Suspicion < 99.9999f) return false;
            if (Officer)
            {
                Suspicion = 0;
                return true;
            }
            wary = false;
            State = NpcState.Witness;
            Suspicion = 100;
            return true;
        }

        void LookAt(Vector2 point)
        {
            Vector2 delta = point - Position;
            if (delta.sqrMagnitude > 0.000001f) Facing = delta.normalized;
        }

        // 출입구 안쪽에서 조금씩 시차를 두고 도로까지 걸어 나온다.
        const float EntryDistance = .72f;
        Vector2 doorway;
        // 양수는 등장까지 남은 시간, 음수는 걸어 나오기 시작한 뒤의 경과 시간.
        float entryDelay;
        public bool Entering { get; private set; }
        public bool WaitingToEnter => Entering && entryDelay >= 0;
        public float EntryAlpha => Entering ? Mathf.Clamp01(-entryDelay / .24f) : 1;

        public void EnterFrom(Vector2 door, float delay)
        {
            doorway = door + Vector2.down * EntryDistance;
            entryDelay = Mathf.Max(0, delay);
            Position = door;
            Facing = Vector2.down;
            Velocity = Vector2.zero;
            Entering = true;
            // 챌린지 모드에서 밤에 나갔던 낮 주민이 다음 날 다시 들어온다.
            Departing = false;
            ExitAlpha = 1;
        }

        public bool Departing { get; private set; }
        public float ExitAlpha { get; private set; } = 1;
        float exitTime;

        public void LeaveThroughDoor()
        {
            ExitAlpha = EntryAlpha;
            ResetObservation();
            Departing = true;
            exitTime = 0;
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

        public void ResetObservation(bool keepSuspicion = false)
        {
            Entering = false;
            bool reporting = keepSuspicion && IsWitness;
            ResumePatrol();
            if (reporting) State = NpcState.Witness;
            if (!keepSuspicion)
            {
                Suspicion = 0;
                wary = false;
            }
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
        public NpcSignal Tick(float dt, bool visible, float gain, Vector2 officerPosition, float decay, float pause, Vector2 playerPosition = default)
        {
            if (dt <= 0) return NpcSignal.None;
            Vector2 before = Position;
            var result = Advance(dt, visible, gain, officerPosition, decay, pause, playerPosition);
            Velocity = (Position - before) / dt;
            return result;
        }

        NpcSignal Advance(float dt, bool visible, float gain, Vector2 officerPosition, float decay, float pause, Vector2 playerPosition)
        {
            if (Departing)
            {
                var door = doorway + Vector2.up * EntryDistance;
                Move(door, GatherSpeed * dt, .04f);
                exitTime += dt;
                // 문 앞에서 서서히 숨긴다. 경로가 막힌 경우에도 화면에 영구히 남지 않는다.
                if (Vector2.Distance(Position, door) <= .48f || exitTime >= 16f)
                    ExitAlpha = Mathf.Max(0, ExitAlpha - dt / .35f);
                return NpcSignal.None;
            }
            if (Entering)
            {
                if (WaitingToEnter) visible = false;
                entryDelay -= dt;
                if (entryDelay >= 0)
                {
                    SeesPlayer = false;
                    return NpcSignal.None;
                }
            }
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
                Suspicion = Math.Min(Officer ? 100 : SuspicionCap, Suspicion + gain * dt);
                if (Suspicion >= 99.9999f)
                {
                    alerted = true;
                    if (Officer)
                    {
                        Suspicion = 0;
                        return NpcSignal.Spotted;
                    }
                    Entering = false;
                    wary = false;
                    Suspicion = 100;
                    State = NpcState.Witness;
                    return NpcSignal.None;
                }
            }
            else if (!interruptedReport) Suspicion = Math.Max(0, Suspicion - decay * dt);

            // 확성기만으로는 멈추지 않는다. 시야를 벗어나면 마지막으로 본 방향을 유지한다.
            if (!Officer && State == NpcState.Patrol)
            {
                if (Suspicion <= 10) wary = false;
                else if (visible && acting && Suspicion >= 20) wary = true;
                if (wary)
                {
                    Entering = false;
                    wait = 0;
                    if (visible) LookAt(playerPosition);
                    return NpcSignal.None;
                }
            }

            if (Entering)
            {
                Position = Vector2.MoveTowards(Position, doorway, Mathf.Min(dt, -entryDelay) * GatherSpeed);
                Entering = Position != doorway;
                return NpcSignal.None;
            }
            if (State == NpcState.Gathering)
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
                onEvidence = Move(inspectTarget, InspectSpeed * dt, FoundTolerance);
                if (onEvidence)
                {
                    if (inspectDelay > 0) inspectDelay -= dt;
                    else
                    {
                        onEvidence = false;
                        ResumePatrol();
                        return NpcSignal.Found;
                    }
                }
            }
            else if (State == NpcState.Patrol && route.Length > 0)
            {
                wait -= dt;
                if (wait > 0 && !Officer) LookAround(dt);
                else if (wait <= 0 && Move(route[next], WalkSpeed * dt, 0.001f))
                {
                    // Randomize only at the loop boundary so no quest point is skipped.
                    if (next == 0 && !Ordered) direction = random.Next(2) == 0 ? -1 : 1;
                    if (Ordered) direction = 1;
                    next = (next + direction + route.Length) % route.Length;
                    // 일반 주민은 프로토타입처럼 경유점 40%에서 1~2.5초 멈춰 두리번거린다. pause 0이면 멈추지 않는다.
                    wait = FixedPause ? pause : Ordered || pause <= 0 ? pause * (float)random.NextDouble() :
                        random.NextDouble() < NpcTuning.LookStopChance ?
                            NpcTuning.LookStopMin + (NpcTuning.LookStopMax - NpcTuning.LookStopMin) * (float)random.NextDouble() : 0;
                    lookBase = Facing;
                    lookTime = 0;
                    lookSide = random.Next(2) == 0 ? -1 : 1;
                }
            }
            return NpcSignal.None;
        }

        // 프로토타입: 회전 속도 sin(2t)×1.2rad/s → 기준 방향에서 0~69도 사이를 오간다.
        void LookAround(float dt)
        {
            lookTime += dt;
            float angle = lookSide * LookSwing * (1 - (float)Math.Cos(2 * lookTime));
            float c = (float)Math.Cos(angle), s = (float)Math.Sin(angle);
            Facing = new Vector2(lookBase.x * c - lookBase.y * s, lookBase.x * s + lookBase.y * c);
        }

        const float LookSwing = .6f;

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
