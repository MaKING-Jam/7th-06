using System;
using UnityEditor;
using UnityEngine;

namespace MakingJam.NPC
{
    public static class NpcLogicChecks
    {
        [MenuItem("Tools/NPC/Run Logic Checks")]
        public static void Run()
        {
            CheckTuning();
            CheckPatrol();
            CheckMapPatrol();
            CheckWitness();
            CheckAttention();
            CheckEntrance();
            CheckDeparture();
            CheckOfficer();
            var visitor = new PatrolBrain(false, Vector2.zero, new[] { Vector2.left * 12 }, 5);
            visitor.SetVisits(new[] { Vector2.right });
            visitor.PrioritizeVisit(0);
            for (int i = 0; i < 10; i++) Step(visitor);
            Require(visitor.Position.x > .9f, "prioritize armed quest");
            CheckCrowd();
            CheckLiveFeedback();
            CheckVisits();
            CheckLookAround();
            CheckInspection();
            CheckSlip();
            Debug.Log("NPC patrol, vision, report, dispatch, slip and inspection checks passed.");
        }

        public static void RunBatch()
        {
            try { Run(); EditorApplication.Exit(0); }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }

        static void Require(bool condition, string label)
        {
            if (!condition) throw new InvalidOperationException("NPC check failed: " + label);
        }

        static NpcSignal Step(PatrolBrain actor, bool visible = false, bool installing = false)
        {
            float gain = installing ? 100 * (actor.Officer ? 2.5f : 1) : 0;
            return actor.Tick(0.1f, visible, gain, Vector2.right * 3,
                actor.Officer ? NpcTuning.OfficerDecay : 12, 0);
        }

        static void CheckTuning()
        {
            // 기획안 수치: 1유닛 = 60.33px
            Require(Mathf.Abs(NpcTuning.Px(2172) - 36) < .001f, "map width");
            Require(Mathf.Abs(NpcTuning.ResidentRange - 3.149f) < .01f, "resident range 190px");
            Require(Mathf.Abs(NpcTuning.OfficerDispatch - 2.072f) < .01f, "dispatch speed 125px");
            Require(NpcTuning.NearOfficerMultiplier(NpcTuning.Px(200)) == 2 &&
                    NpcTuning.NearOfficerMultiplier(NpcTuning.Px(400)) == 1.5f &&
                    NpcTuning.NearOfficerMultiplier(NpcTuning.Px(500)) == 1, "officer proximity multiplier");
            Require(NpcTuning.RepeatFactor(0) == 1 && Mathf.Abs(NpcTuning.RepeatFactor(1) - .8f) < .001f &&
                    NpcTuning.RepeatFactor(9) == .4f, "repeat factor -20% min 40%");
            Require(Mathf.Abs(NpcTuning.SlipDistance - NpcTuning.Px(200)) < .001f, "slip 200px");
            Require(Mathf.Abs(NpcTuning.BumpDistance(1) - NpcTuning.Px(150)) < .001f &&
                    Mathf.Abs(NpcTuning.BumpDistance(2) - NpcTuning.Px(100)) < .001f &&
                    Mathf.Abs(NpcTuning.BumpDistance(9) - NpcTuning.Px(50)) < .001f, "bump distance -50px min 50px");
        }

        static void CheckMapPatrol()
        {
            int routes = NpcDirector.RouteCount;
            for (int i = 0; i <= routes * 2; i++)
            {
                bool police = i == routes * 2;
                var path = NpcDirector.MapPatrol(i, police);
                foreach (var point in path)
                {
                    Require(NpcTuning.Walkable.Contains(point), "route inside walkable area");
                    // 분수와 공사장 펜스 위를 지나지 않는다.
                    Require(!InFountain(point), "route avoids obstacles " + i);
                }
                for (int k = 0; k < path.Length; k++)
                {
                    Vector2 a = path[k], b = path[(k + 1) % path.Length];
                    for (float t = 0; t <= 1; t += .02f)
                    {
                        var p = Vector2.Lerp(a, b, t);
                        Require(!InFountain(p), $"segment avoids obstacles {i}:{k}");
                    }
                }
            }
            var officerPath = NpcDirector.MapPatrol(0, true);
            Require(officerPath.Length == 9, "nine officer patrol points");
        }

        static bool InFountain(Vector2 p)
        {
            Vector2 d = p - new Vector2(-13.6f, -1.5f);
            return d.x * d.x / (1.4f * 1.4f) + d.y * d.y / (.8f * .8f) < 1;
        }


        static void CheckPatrol()
        {
            var path = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
            for (int seed = 0; seed < 10; seed++)
            {
                var actor = new PatrolBrain(false, Vector2.zero, path, seed);
                int visited = 0;
                for (int frame = 0; frame < 55; frame++)
                {
                    Step(actor);
                    for (int i = 0; i < path.Length; i++)
                        if (Vector2.Distance(actor.Position, path[i]) < 0.01f) visited |= 1 << i;
                }
                Require(visited == 15, "all waypoints");
            }
        }

        // 경유점에서 멈춘 주민은 제자리에서 시야 방향을 돌린다. 정의로는 두리번거리지 않는다.
        static void CheckLookAround()
        {
            var path = new[] { Vector2.zero, Vector2.right };
            bool looked = false;
            for (int seed = 0; seed < 10 && !looked; seed++)
            {
                var actor = new PatrolBrain(false, Vector2.zero, path, seed);
                for (int frame = 0; frame < 200 && !looked; frame++)
                {
                    Vector2 position = actor.Position, facing = actor.Facing;
                    actor.Tick(0.1f, false, 0, Vector2.right * 3, 12, .6f);
                    looked = actor.Position == position && Vector2.Angle(facing, actor.Facing) > 1;
                }
            }
            Require(looked, "look around while waiting");

            var police = new PatrolBrain(true, Vector2.zero, path, 0);
            for (int frame = 0; frame < 60; frame++)
            {
                Vector2 position = police.Position, facing = police.Facing;
                police.Tick(0.1f, false, 0, Vector2.right * 3, NpcTuning.OfficerDecay, .5f);
                Require(police.Position != position || police.Facing == facing, "officer keeps facing while paused");
            }
        }

        static void CheckLiveFeedback()
        {
            var root = new GameObject("NPC checks");
            try
            {
                var director = root.AddComponent<NpcDirector>();
                var citizen = new GameObject("Resident");
                citizen.transform.SetParent(root.transform);
                var actor = citizen.AddComponent<NpcAgent>();
                actor.SetRoute();
                var player = new GameObject("Player").transform;
                player.SetParent(root.transform);
                player.position = Vector2.right;
                director.Bind(player, null, actor);
                director.SetInstalling(true);
                director.StepSimulation(.05f);
                Require(director.ObserverCount == 1, "visible setup");
                director.SetInstalling(false);
                Require(director.ObserverCount == 0, "cancel warning");
                director.ResetRound();
                director.BeginIncident(NpcQuest.Cat, Vector2.left * 14, null);
                var near = director.BeginIncident(NpcQuest.Ladder, Vector2.right * 11, null);
                director.UseMegaphone(Vector2.zero, 5, 22, 22);
                Require(actor.Brain.Focus == near.Position && actor.Brain.Suspicion == 0, "nearest rescue");
                for (int i = 0; i < 30; i++) director.StepSimulation(.1f);
                Require(Mathf.Abs(actor.Brain.Suspicion - 11) < .01f, "half horn gain");
                for (int i = 0; i < 30; i++) director.StepSimulation(.1f);
                Require(Mathf.Abs(actor.Brain.Suspicion - 22) < .01f, "full horn gain");
                director.ResetRound();
                director.BeginIncident(NpcQuest.Ladder, Vector2.right * 11, null);
                actor.Brain.RaiseSuspicion(80);
                director.UseMegaphone(Vector2.zero, 5, 35, 35);
                for (int i = 0; i < 60; i++) director.StepSimulation(.1f);
                Require(!actor.Brain.IsWitness && actor.Brain.Suspicion <= NpcTuning.MegaphoneSuspicionCap + .01f,
                    "horn never fills suspicion");
                director.ResetRound();
                director.UseMegaphone(actor.Brain.Position, 5, 22, 22);
                Require(actor.Brain.Focus == actor.Brain.Position, "fallback to caller");
                director.ResetRound();
                director.StepSimulation(.1f);
                Require(actor.Brain.Suspicion == 0, "clear horn on reset");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        static void CheckAttention()
        {
            var actor = new PatrolBrain(false, Vector2.zero, new[] { Vector2.right * 6 }, 1);
            Step(actor, true, true);
            var stop = actor.Position;
            Require(stop.x > 0 && !actor.WatchingPlayer, "walk below 20");
            actor.Tick(.1f, true, 100, Vector2.zero, 12, 0, Vector2.right);
            Require(actor.WatchingPlayer && actor.Position == stop, "pause at 20");
            actor.Tick(.3f, true, 100, Vector2.zero, 12, 0, new Vector2(2, .5f));
            Require(actor.HighlySuspicious && actor.Facing.y > 0, "track at 50");
            var facing = actor.Facing;
            actor.ResetObservation(true);
            Require(actor.Suspicion == 50 && actor.WatchingPlayer, "carry suspicion into next round");
            actor.Tick(3, false, 0, Vector2.zero, 12, 0, Vector2.left);
            Require(actor.Position == stop && actor.Facing == facing, "hold last direction at 14");
            actor.Tick(.4f, false, 0, Vector2.zero, 12, 0);
            Require(!actor.WatchingPlayer && actor.Position.x > stop.x, "resume below 10");
            actor.RaiseSuspicion(30);
            Step(actor, true);
            Require(!actor.WatchingPlayer, "horn alone does not stop patrol");
            Step(actor, true, true);
            actor.Gather(Vector2.up, Vector2.up);
            Require(!actor.WatchingPlayer && actor.State == NpcState.Gathering, "incident takes priority");
            actor.ResetObservation();
            Require(actor.Suspicion == 0, "new game clears suspicion");
            actor.RaiseSuspicion(100);
            actor.ResetObservation(true);
            Require(actor.IsWitness && actor.Suspicion == 100, "continue reporting across rounds");
            var officer = new PatrolBrain(true, Vector2.zero, null, 2);
            officer.RaiseSuspicion(60);
            officer.ResetObservation(true);
            Require(officer.Suspicion == 60 && !officer.WatchingPlayer, "carry officer suspicion without pausing");
        }

        static void CheckEntrance()
        {
            var actor = new PatrolBrain(false, Vector2.zero, null, 1);
            actor.EnterFrom(Vector2.up, .3f);
            Step(actor, true, true);
            Require(actor.Entering && actor.EntryAlpha == 0 && actor.Suspicion == 0, "delayed entry");
            for (int i = 0; i < 6; i++) Step(actor);
            Require(!actor.Entering && actor.Position.y < 1 && actor.EntryAlpha == 1, "walk out of door");
            actor.EnterFrom(Vector2.up, 0);
            Step(actor);
            Step(actor, true, true);
            Require(actor.SeesPlayer && actor.Suspicion == 10, "visible newcomer can observe");
        }

        static void CheckDeparture()
        {
            var guest = new PatrolBrain(false, Vector2.zero, null, 1) { GatherSpeed = 1.4f };
            var door = new Vector2(2, 3.5f);
            guest.EnterFrom(door, 0);
            var seat = door + Vector2.down * 6;
            guest.Gather(seat, seat);
            for (int i = 0; i < 50; i++) Step(guest);
            Require(guest.IsWatching && guest.EntryAlpha == 1, "arrive before departure");
            guest.Release(false);
            guest.LeaveThroughDoor();
            for (int i = 0; i < 16; i++) Step(guest, true, true);
            Require(guest.Departing && guest.ExitAlpha == 1 && guest.Position.y < door.y - 3,
                "still walking after old dismissal time");
            Require(guest.Velocity.y > 0 && !guest.SeesPlayer && guest.Suspicion == 0,
                "exit without observing");
            bool faded = false;
            for (int i = 0; i < 40; i++)
            {
                Step(guest);
                if (guest.ExitAlpha > 0 && guest.ExitAlpha < 1)
                {
                    faded = true;
                    Require(Vector2.Distance(door, guest.Position) <= .48f, "fade near original door");
                }
            }
            Require(faded && guest.ExitAlpha == 0, "finish gradual departure");
        }

        static void CheckWitness()
        {
            var a = new PatrolBrain(false, Vector2.zero, null, 0);
            var b = new PatrolBrain(false, Vector2.zero, null, 1);
            Require(a.InView(Vector2.right, 1, 60), "range boundary");
            Require(!a.InView(Vector2.left, 1, 60) && !a.InView(Vector2.up, 1, 60), "behind/side");
            Require(!a.InView(Vector2.right * 2, 1, 60), "outside");
            Step(a, true, true);
            Require(Mathf.Approximately(a.Suspicion, 10) && b.Suspicion == 0, "independent meters");
            Step(a);
            Require(a.Suspicion > 0 && a.Suspicion < 10, "decay");
            for (int i = 0; i < 10; i++)
                Require(Step(a, true, true) == NpcSignal.None, "no instant report");
            Require(a.State == NpcState.Witness, "witness");
            int reports = 0;
            for (int i = 0; i < 25; i++)
                if (Step(a, true, true) == NpcSignal.Report) reports++;
            Require(reports == 1 && a.State == NpcState.Patrol, "single report and return");
            var c = new PatrolBrain(false, Vector2.zero, null, 2);
            c.RaiseSuspicion(100);
            c.ForgetReport();
            Require(c.State == NpcState.Patrol && c.Suspicion == 0, "forget report after strike");
            // 다른 목격자가 있으면 의심이 99에서 멈추고, 상한이 풀리면 바로 목격자가 된다.
            var d = new PatrolBrain(false, Vector2.zero, null, 3) { SuspicionCap = NpcTuning.WitnessWaitCap };
            for (int i = 0; i < 20; i++) Step(d, true, true);
            Require(d.State == NpcState.Patrol && Mathf.Approximately(d.Suspicion, 99), "wait while another witness reports");
            Require(!d.RaiseSuspicion(50) && d.Suspicion <= 99, "megaphone respects witness cap");
            d.SuspicionCap = 100;
            Step(d, true, true);
            Require(d.State == NpcState.Witness, "witness after cap lifts");
        }

        static void CheckCrowd()
        {
            var actor = new PatrolBrain(false, Vector2.zero, null, 0);
            actor.Gather(Vector2.right, Vector2.one);
            Step(actor);
            Require(!actor.IsWatching, "exclude en route");
            Step(actor);
            Step(actor);
            Require(actor.IsWatching && actor.Focus == Vector2.one, "count on arrival");
            actor.Release(false);
            Require(actor.RaiseSuspicion(100), "megaphone witness");
            actor.Gather(Vector2.right, Vector2.one);
            Step(actor);
            actor.Release(false);
            Require(actor.State == NpcState.Witness, "resume report");
            actor.Gather(Vector2.right, Vector2.one);
            Step(actor);
            actor.Release(true);
            Require(actor.State == NpcState.Patrol && actor.Suspicion == 0, "forgive after rescue");
            actor.ResetObservation();
            actor.Fall();
            actor.Gather(Vector2.one, Vector2.one);
            Step(actor, true, true);
            Require(actor.State == NpcState.Victim && !actor.IsWatching, "exclude victim");
        }

        static void CheckVisits()
        {
            var actor = new PatrolBrain(false, Vector2.zero, new[] { Vector2.zero }, 1);
            actor.SetVisits(new[] { Vector2.right, Vector2.up, Vector2.one });
            int visited = 0;
            for (int i = 0; i < 90; i++)
            {
                Step(actor);
                if (Vector2.Distance(actor.Position, Vector2.right) < .1f) visited |= 1;
                if (Vector2.Distance(actor.Position, Vector2.up) < .1f) visited |= 2;
                if (Vector2.Distance(actor.Position, Vector2.one) < .1f) visited |= 4;
            }
            Require(visited == 7, "all fixed quests");

            var ordered = new PatrolBrain(false, Vector2.zero, null, 4) { Ordered = true };
            ordered.SetVisits(new[] { Vector2.right, Vector2.one, Vector2.up });
            int order = 0;
            for (int i = 0; i < 60 && order < 3; i++)
            {
                Step(ordered);
                var expected = order == 0 ? Vector2.right : order == 1 ? Vector2.one : Vector2.up;
                if (Vector2.Distance(ordered.Position, expected) < .01f) order++;
            }
            Require(order == 3, "regulars keep stop order");
        }

        // 정의로 의심은 주민의 3배로 쌓이고 안 보면 초당 8씩 줄어든다.
        static void CheckOfficer()
        {
            var a = new PatrolBrain(true, Vector2.zero, null, 0);
            Step(a, true, true);
            Require(Mathf.Approximately(a.Suspicion, 25), "officer gain");
            Step(a, false, true);
            Require(Mathf.Abs(a.Suspicion - 24.2f) < .01f, "officer decay 8/s");
            for (int i = 0; i < 3; i++)
                Require(Step(a, true, true) == NpcSignal.None, "continuous sight");
            Require(Step(a, true, true) == NpcSignal.Spotted, "officer detection");
            Require(Step(a, true, true) == NpcSignal.None, "no duplicate");
            a.Dispatch(Vector2.up);
            Step(a);
            a.ResumePatrol();
            Require(Step(a) == NpcSignal.None && a.State == NpcState.Patrol, "cancel");
            a.Dispatch(Vector2.right * 2);
            int arrivals = 0;
            for (int i = 0; i < 20; i++)
                if (Step(a) == NpcSignal.Arrived) arrivals++;
            Require(arrivals == 1 && a.State == NpcState.OnSite, "arrival once");
            a.ResetObservation();
            Require(a.State == NpcState.Patrol && a.Suspicion == 0, "reset");
            Require(!new PatrolBrain(true, Vector2.zero, null, 0).RaiseSuspicion(15), "megaphone +15 alone is safe");
        }

        // 구출이 끝나면 3초 기다렸다가 증거로 걸어가 25px 안에서 발견한다.
        static void CheckInspection()
        {
            var police = new PatrolBrain(true, Vector2.zero, null, 0) { InspectSpeed = 1, FoundTolerance = .4f };
            police.Inspect(Vector2.right * 2, 3);
            // 먼저 증거 위까지 걸어간다. 도착 전에는 조사 중이 아니다.
            for (int i = 0; i < 16; i++)
            {
                Require(Step(police) == NpcSignal.None, "walk before inspecting");
                Require(!police.Examining || Vector2.Distance(police.Position, Vector2.right * 2) <= .4f, "examine only on evidence");
            }
            Require(police.Examining && police.Position.x > 1.5f, "standing on evidence");
            // 증거 위에서 3초 조사한 뒤 한 번만 찾는다.
            Vector2 spot = police.Position;
            for (int i = 0; i < 29; i++) Require(Step(police) == NpcSignal.None, "examine before found");
            Require(police.Position == spot, "stay on evidence while examining");
            int found = 0;
            for (int i = 0; i < 40; i++) if (Step(police) == NpcSignal.Found) found++;
            Require(found == 1 && police.State == NpcState.Patrol && !police.Examining, "evidence found once");
        }

        // 바나나: 감속 없이 일정 속도로 미끄러진 뒤 멈추고, 부딪힌 주민은 5초 기절한다.
        static void CheckSlip()
        {
            var victim = new PatrolBrain(false, Vector2.zero, null, 0);
            victim.Slide(Vector2.right, NpcTuning.SlipDistance, true);
            var signal = NpcSignal.None;
            for (int i = 0; i < 10 && signal != NpcSignal.Stopped; i++) signal = Step(victim, true, true);
            Require(signal == NpcSignal.Stopped && victim.State == NpcState.Victim, "victim stops");
            Require(Mathf.Abs(victim.Position.x - NpcTuning.SlipDistance) < .01f, "slide 200px exactly");
            Require(victim.Suspicion == 0, "victim sees nothing");

            // 부딪히면 그 자리에서 멈춘다.
            var stopped = new PatrolBrain(false, Vector2.zero, null, 2);
            stopped.Slide(Vector2.right, NpcTuning.SlipDistance, true);
            Step(stopped);
            float at = stopped.Position.x;
            stopped.StopSlide();
            Require(Step(stopped) == NpcSignal.Stopped && Mathf.Abs(stopped.Position.x - at) < .0001f, "stop at bump");

            // 벽에 닿으면 즉시 멈춘다.
            var walled = new PatrolBrain(false, Vector2.zero, null, 3) { Blocked = (p, step) => p.x + step.x > .6f };
            walled.Slide(Vector2.right, NpcTuning.SlipDistance, true);
            signal = NpcSignal.None;
            for (int i = 0; i < 10 && signal != NpcSignal.Stopped; i++) signal = Step(walled);
            Require(signal == NpcSignal.Stopped && walled.Position.x <= .6f, "stop at wall");

            var bumped = new PatrolBrain(false, Vector2.zero, null, 1);
            bumped.Slide(Vector2.right, NpcTuning.BumpDistance(1), false);
            for (int i = 0; i < 7; i++) Step(bumped);
            Require(bumped.State == NpcState.Stunned, "bumped resident stunned");
            for (int i = 0; i < 52; i++) Step(bumped, true, true);
            Require(bumped.State == NpcState.Patrol, "recover after 5 seconds");
        }
    }
}
