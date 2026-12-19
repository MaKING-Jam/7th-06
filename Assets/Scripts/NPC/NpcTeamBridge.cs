using System;
using MakingJam.Core;
using MakingJam.Items;
using MakingJam.Player;
using UnityEngine;

namespace MakingJam.NPC
{
    [RequireComponent(typeof(NpcDirector))]
    public sealed partial class NpcTeamBridge : MonoBehaviour
    {
        [SerializeField] GameManager game;
        [SerializeField] PlayerController player;
        [SerializeField] Megaphone megaphone;
        NpcDirector director;
        readonly TrapController[] traps = new TrapController[3];
        readonly float[] ready = new float[4];
        NpcQuest? armed;
        Vector2 site;
        Vector2 bananaPreview;
        const float BananaSeconds = .6f;
        bool placingBanana, resumeBanana, timing, solving;
        bool waitForSpaceRelease;
        float startedAt, cleanupAt;
        public int Strikes { get; private set; }
        public bool Playing => game && game.State == GameState.Playing;
        public enum Outcome { Player, Officer, Miss }
        public event Action<NpcQuest, Outcome, int, float> RescueEnded;
        public event Action<int> StrikeChanged;
        public string Message { get; private set; }
        public float MessageUntil { get; private set; }

        internal void Connect(PlayerController target, Transform[] stops)
        {
            director = GetComponent<NpcDirector>();
            player = target;
            var panel = FindFirstObjectByType<PlayerSandbox>();
            if (panel && panel.player == player)
            {
                game = panel.game;
                megaphone = panel.megaphone;
                panel.NpcLinked = true;
            }
            if (!game) game = FindFirstObjectByType<GameManager>();
            if (!megaphone) megaphone = FindFirstObjectByType<Megaphone>();
            if (!game || !megaphone) { Debug.LogError("NPC requires GameManager and Megaphone", this); return; }
            player.BananaKey = KeyCode.E;
            megaphone.CallKey = KeyCode.Q;
            megaphone.Cooldown = 12;
            for (int i = 0; i < stops.Length; i++)
            {
                if (!stops[i]) continue;
                int index = i;
                var trap = traps[i] = stops[i].GetComponent<TrapController>();
                var quest = (NpcQuest)(i + 1);
                var install = trap.GetComponent<TrapInstall>();
                var solve = trap.GetComponent<TrapSolve>();
                install.Begin = () => TryPlace(quest);
                install.Finish = ok => FinishPlacement(quest, trap.transform.position, ok);
                trap.TryCatchResident = actor => TryCatch(index, actor);
                solve.CanStart = () => StartRescue(quest);
                solve.Finished = ok => Finish(ok ? Outcome.Player : Outcome.Miss);
            }
            director.QuestStopReached += OnVisit;
            director.TrapTriggered += OnBananaHit;
            director.OfficerArrived += OnArrival;
            director.Detected += OnDetected;
            director.InstallationChanged += player.SetInstalling;
            director.AlertRaised += Show;
            player.BananaRequested += OnBanana;
            megaphone.Used += Call;
            game.RoundStarted += OnRound;
            game.GameEnded += StopRound;
            director.enabled = Playing;
            if (Playing) OnRound(game.CurrentRound);
        }

        void OnDestroy()
        {
            if (hudFont) Destroy(hudFont);
            if (bananaIcon) Destroy(bananaIcon);
            if (game) { game.RoundStarted -= OnRound; game.GameEnded -= StopRound; }
            if (player) player.BananaRequested -= OnBanana;
            if (megaphone) megaphone.Used -= Call;
        }

        void Show(string text) { Message = text; MessageUntil = Time.time + 2.5f; }

        void OnRound(Round round)
        {
            director.enabled = true;
            ResetActions();
            director.SetAfternoon(round == Round.Afternoon);
            if (round == Round.Morning)
            {
                Strikes = 0;
                StrikeChanged?.Invoke(0);
            }
        }

        void StopRound()
        {
            ResetActions();
            director.enabled = false;
        }

        void ResetActions()
        {
            Array.Clear(ready, 0, ready.Length);
            foreach (var trap in traps)
            {
                if (!trap) continue;
                trap.GetComponent<TrapInstall>().Cancel();
                ResetTrap(trap);
            }
            armed = null;
            MessageUntil = cleanupAt = 0;
            placingBanana = resumeBanana = solving = timing = waitForSpaceRelease = false;
            player.SetMinigame(false);
            director.ResetRound();
        }

        static void ResetTrap(TrapController trap)
        {
            trap.GetComponent<TrapSolve>().Cancel();
            trap.currentState = TrapController.state.Init;
            trap.Text_Space.SetActive(trap.isInteractable);
            trap.Slider.SetActive(false);
        }

        void OnDetected(NpcAgent actor)
        {
            if (!Playing) return;
            Strikes++;
            StrikeChanged?.Invoke(Strikes);
            if (Strikes >= 3) game.EndGame();
        }

        void Call(Vector2 origin, float radius, float suspicion)
        {
            director.UseMegaphone(origin, radius, suspicion);
            Show("확성기 · 주변 주민 호출 · 의심 +" + suspicion);
        }

        bool TryPlace(NpcQuest quest)
        {
            if (!Playing || !player.CanAct || director.IncidentActive) return false;
            if (armed.HasValue && !(quest == NpcQuest.Banana && armed == quest && director.TrapArmed))
                return false;
            float wait = ready[(int)quest] - Time.time;
            if (wait > 0) { Show($"다시 설치하려면 {Mathf.CeilToInt(wait)}초"); return false; }
            return director.BeginSetup(quest);
        }

        void OnBanana(Vector2 position)
        {
            if (!Playing || director.IncidentActive || (armed.HasValue && armed != NpcQuest.Banana)) return;
            cleanupAt = 0;
            resumeBanana = player.HasMoveInput;
            if (resumeBanana) return;
            if (!TryPlace(NpcQuest.Banana)) return;
            // 재설치가 끝날 때까지 기존 위치의 표시와 주민 판정을 유지한다.
            bananaPreview = position;
            startedAt = Time.time;
            placingBanana = true;
        }

        void UpdateBanana()
        {
            bool held = Input.GetKey(player.BananaKey) && !Input.GetKeyDown(KeyCode.Escape);
            if (resumeBanana)
            {
                if (!held || !player.CanAct || director.IncidentActive) resumeBanana = false;
                else if (!player.HasMoveInput) OnBanana(player.transform.position);
                return;
            }

            // 이동과 완료가 같은 프레임에 들어오면 취소가 우선이다.
            if (!held || player.HasMoveInput)
            {
                placingBanana = false;
                resumeBanana = held;
                director.CancelSetup();
            }
            else if (Time.time - startedAt >= BananaSeconds)
            {
                placingBanana = false;
                FinishPlacement(NpcQuest.Banana, bananaPreview, true);
            }
        }

        void FinishPlacement(NpcQuest quest, Vector2 position, bool success)
        {
            if (!success) { director.CancelSetup(); return; }
            director.CompleteSetup(position);
            armed = quest;
            site = position;
            if (quest == NpcQuest.Banana) director.ArmTrap(position, 0.55f);
            else
            {
                // 설치 때 누르던 Space로 증거까지 바로 치우지 않는다.
                waitForSpaceRelease = true;
                director.PrioritizeStop((int)quest - 1);
            }
            Show(quest == NpcQuest.Banana ? "바나나 설치 완료 · 주민이 밟으면 사고 발생" : "설치 완료 · 지정 주민을 기다리는 중");
        }

        bool TryCatch(int i, NpcAgent actor)
        {
            if (!Playing || armed != (NpcQuest)(i + 1) || !director.IsVisitor(i, actor) ||
                actor.Brain.State != NpcState.Patrol || !director.BeginIncident(site, actor)) return false;
            Show("사고 발생 · 정의로보다 먼저 구출하세요!");
            return true;
        }

        void OnVisit(int index, NpcAgent actor)
        {
            var trap = traps[index];
            if (!trap || trap.currentState != TrapController.state.Installed || !TryCatch(index, actor)) return;
            trap.CompleteState();
            trap.Text_Space.SetActive(trap.isInteractable);
        }

        void OnBananaHit(NpcAgent victim)
        {
            if (placingBanana) director.CancelSetup();
            placingBanana = resumeBanana = false;
            cleanupAt = 0;
            Show("바나나 사고 발생 · 현장에서 Space로 구출!");
        }

        bool StartRescue(NpcQuest quest)
        {
            if (!Playing || !director.IncidentActive || armed != quest || solving || !player.CanAct) return false;
            solving = true;
            player.SetMinigame(true);
            return true;
        }

        void OnArrival(Vector2 point)
        {
            if (!armed.HasValue || !director.IncidentActive) return;
            Finish(Outcome.Officer);
            director.Officer.Brain.Investigate(1.5f);
        }

        // Only the first result owns the audience. A late minigame callback cannot score again.
        void Finish(Outcome result)
        {
            if (!armed.HasValue || !director.IncidentActive) return;
            var quest = armed.Value;
            int audience = director.AudienceCount;
            float factor = result == Outcome.Player ? director.LastSetupBonus * director.LastRepeatFactor : 0;
            director.ResolveIncident(result != Outcome.Miss);
            ClearPlacement();
            Show(result == Outcome.Officer ? $"정의로가 먼저 구출! 관객 {audience}명의 박수는 정의로에게" :
                result == Outcome.Player ? $"구출 성공 · 관객 {audience}명 · 박수 ×{factor:0.##}" : "구출 실패");
            RescueEnded?.Invoke(quest, result, audience, factor);
        }

        void ClearPlacement()
        {
            var quest = armed.Value;
            cleanupAt = 0;
            armed = null;
            ready[(int)quest] = Time.time + 20;
            if (quest == NpcQuest.Banana) director.DisarmTrap();
            else ResetTrap(traps[(int)quest - 1]);
            timing = solving = false;
            player.SetMinigame(false);
        }

        float TimingPosition => Mathf.PingPong((Time.time - startedAt) * 1.8f, 1);

        void Update()
        {
            if (!Playing) return;
            if (!Input.GetKey(KeyCode.Space)) waitForSpaceRelease = false;
            if (placingBanana || resumeBanana)
            {
                UpdateBanana();
                return;
            }
            if (!waitForSpaceRelease && armed.HasValue && !director.IncidentActive && player.CanAct &&
                Vector2.Distance(site, player.transform.position) < 1.4f && Input.GetKey(KeyCode.Space))
            {
                if (cleanupAt == 0) cleanupAt = Time.time;
                if (Time.time - cleanupAt >= .8f) { ClearPlacement(); Show("증거를 치웠습니다"); }
                return;
            }
            cleanupAt = 0;
            if (timing)
            {
                if (Time.time - startedAt > 4) Finish(Outcome.Miss);
                else if (Input.GetKeyDown(KeyCode.Space))
                    Finish(Mathf.Abs(TimingPosition - .5f) <= .14f ? Outcome.Player : Outcome.Miss);
                return;
            }
            if (!armed.HasValue || !Input.GetKeyDown(KeyCode.Space) ||
                Vector2.Distance(player.transform.position, site) > 1.4f) return;
            if (armed == NpcQuest.Banana && StartRescue(NpcQuest.Banana))
            {
                timing = true;
                startedAt = Time.time;
            }
        }
    }
}
