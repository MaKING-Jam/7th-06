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
            CheckPatrol();
            CheckMapPatrol();
            int assigned = 0;
            for (int stop = 0; stop < 3; stop++)
                for (int slot = 0; slot < 2; slot++)
                    assigned |= 1 << NpcDirector.VisitorIndex(stop, slot, 6);
            Require(assigned == 63, "three distinct pairs of regular visitors");
            CheckWitness();
            CheckOfficer();
            var investigator = new PatrolBrain(true, Vector2.zero, null, 3);
            investigator.Investigate(1.5f);
            Require(investigator.State == NpcState.Searching, "investigation");
            for (int i = 0; i < 16; i++) Step(investigator);
            Require(investigator.State == NpcState.Patrol, "resume after investigation");
            var visitor = new PatrolBrain(false, Vector2.zero, new[] { Vector2.left * 12 }, 5);
            visitor.SetVisits(new[] { Vector2.right });
            visitor.PrioritizeVisit(0);
            for (int i = 0; i < 10; i++) Step(visitor);
            Require(visitor.Position.x > .9f, "prioritize armed quest");
            CheckCrowd();
            CheckChaseAndVisits();
            Debug.Log("NPC patrol, vision, report and dispatch checks passed.");
        }

        static void Require(bool condition, string label)
        {
            if (!condition) throw new InvalidOperationException("NPC check failed: " + label);
        }

        static NpcSignal Step(PatrolBrain actor, bool visible = false, bool installing = false)
        {
            return actor.Tick(0.1f, visible, installing, Vector2.right * 3,
                1, 4, actor.Officer ? 250 : 100, 12, 0);
        }

        static void CheckMapPatrol()
        {
            for (int i = 0; i <= 9; i++)
            {
                bool police = i == 9;
                var path = NpcDirector.MapPatrol(i, police);
                var actor = new PatrolBrain(police, Vector2.zero, path, i);
                int zones = 0;
                bool left = false, right = false;
                for (int tick = 0; tick < 1200; tick++)
                {
                    Step(actor);
                    Vector2 p = actor.Position;
                    Require(Math.Abs(p.x) < 17.4f && Math.Abs(p.y) < 3.8f, "map boundary");
                    if (tick < 180) continue; // Ignore the initial trip from the centre.
                    zones |= p.x < -6 ? 1 : p.x > 6 ? 4 : 2;
                    left |= p.x < -14;
                    right |= p.x > 14;
                }
                if (i == 0) Require(left, "park patrol");
                if (i == 1) Require(right, "construction patrol");
                if (i == 2) Require(zones == 2, "shops patrol");
                if (i == 5 || police) Require(left && right && zones == 7, "cross-map patrol");
                if (i >= 3) Require((zones & (zones - 1)) != 0, "cross-zone patrol");
            }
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

        static void CheckWitness()
        {
            var a = new PatrolBrain(false, Vector2.zero, null, 0);
            var b = new PatrolBrain(false, Vector2.zero, null, 1);
            Require(a.InView(Vector2.right, 1, 60), "range boundary");
            Require(!a.InView(Vector2.left, 1, 60) && !a.InView(Vector2.up, 1, 60), "behind/side");
            Require(!a.InView(Vector2.right * 2, 1, 60), "outside");
            Step(a, true, true);
            Require(a.Suspicion == 10 && b.Suspicion == 0, "independent meters");
            Step(a);
            Require(a.Suspicion > 0 && a.Suspicion < 10, "decay");
            for (int i = 0; i < 10; i++)
                Require(Step(a, true, true) == NpcSignal.None, "no instant report");
            Require(a.State == NpcState.Witness, "witness");
            int reports = 0;
            for (int i = 0; i < 25; i++)
                if (Step(a, true, true) == NpcSignal.Report) reports++;
            Require(reports == 1 && a.State == NpcState.Patrol, "single report and return");
        }

        static void CheckCrowd()
        {
            var actor = new PatrolBrain(false, Vector2.zero, null, 0);
            actor.Gather(Vector2.right, Vector2.one);
            Step(actor);
            Require(!actor.IsWatching, "exclude en route");
            Step(actor);
            Step(actor);
            Require(actor.IsWatching, "count on arrival");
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

        static void CheckChaseAndVisits()
        {
            var police = new PatrolBrain(true, Vector2.zero, null, 0);
            police.Chase(Vector2.right, 5, 1);
            Step(police);
            Require(police.Position.x > 0, "pursuit");
            for (int i = 0; i < 3; i++) Step(police);
            Require(police.State == NpcState.Searching, "search at last sighting");
            police.Track(Vector2.up);
            Require(police.State == NpcState.Chasing, "reacquire");
            for (int i = 0; i < 55; i++) Step(police);
            Require(police.State == NpcState.Patrol, "pursuit timeout");
            police.Chase(Vector2.right, 5, 1);
            police.Dispatch(Vector2.up);
            police.Chase(Vector2.left, 5, 1);
            Require(police.State == NpcState.Responding, "dispatch priority");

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
        }

        static void CheckOfficer()
        {
            var a = new PatrolBrain(true, Vector2.zero, null, 0);
            Step(a, true, true);
            Step(a, false, true);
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
        }
    }
}
