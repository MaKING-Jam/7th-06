using System;
using MakingJam.Core;
using MakingJam.Items;
using MakingJam.Player;
using UnityEngine;

namespace MakingJam.NPC
{
    // 장치 4종의 설치 → 사고 → 구출 → 증거 → 쿨타임을 장치마다 따로 관리한다.
    [RequireComponent(typeof(NpcDirector))]
    public sealed partial class NpcTeamBridge : MonoBehaviour
    {
        [SerializeField] ClapScore clap;

        [SerializeField] GameManager game;
        [SerializeField] PlayerController player;
        [SerializeField] Megaphone megaphone;
        NpcDirector director;
        readonly TrapController[] traps = new TrapController[3];

        public enum Phase { Idle, Placed, Slipping, Incident, Evidence }
        sealed class Slot
        {
            public Phase Phase;
            public Vector2 Site;
            public NpcIncident Incident;
            public TrapInstall Installer;
            public float ReadyAt;
            public float EvidenceExpires;
            public bool Inspected;
            // 이 사고로 받은 박수. 증거가 정리되기 전에 들키면 0점 처리된다.
            public int Points;
            public SpriteRenderer EvidenceView;
            public SpriteRenderer Ring;
        }
        readonly Slot[] slots = { new Slot(), new Slot(), new Slot(), new Slot() };

        Vector2 bananaPreview;
        const float BananaSeconds = .6f;
        bool placingBanana, resumeBanana, timing;
        NpcQuest? solving;
        NpcQuest? cleaning;
        float cleanupProgress;
        bool waitForSpaceRelease;
        float startedAt;
        public int Strikes { get; private set; }
        public bool Playing => game && game.State == GameState.Playing;
        public enum Outcome { Player, Officer, Miss }
        // 장치, 결과, 관객 수(사고 지점 150px 안), 플레이어 박수 배수(반복 × 정의로 근처). 정의로 몫이면 0.
        public event Action<NpcQuest, Outcome, int, float> RescueEnded;
        // 바나나 연쇄 충돌: 콤보 번호, 즉시 더할 점수(40 × 콤보 번호)
        public event Action<int, int> ComboScored;
        public event Action<int> StrikeChanged;
        public string Message { get; private set; }
        public float MessageUntil { get; private set; }

        public Phase PhaseOf(NpcQuest quest) => slots[(int)quest].Phase;
        public float CooldownOf(NpcQuest quest) => Mathf.Max(0, slots[(int)quest].ReadyAt - director.Now);

        IncidentAudio incidentAudio;
        float nextNotice;
        int strikeFrame = -1;

        internal void Connect(PlayerController target, Transform[] stops)
        {
            director = GetComponent<NpcDirector>();
            incidentAudio = gameObject.AddComponent<IncidentAudio>();
            player = target;
            var panel = FindFirstObjectByType<PlayerSandbox>();
            if (panel && panel.player == player)
            {
                game = panel.game;
                megaphone = panel.megaphone;
                clap = panel.clap;
            }
            if (!game) game = FindFirstObjectByType<GameManager>();
            if (!megaphone) megaphone = FindFirstObjectByType<Megaphone>();
            if (!clap) clap = FindFirstObjectByType<ClapScore>();
            if (!game || !megaphone) { Debug.LogError("NPC requires GameManager and Megaphone", this); return; }
            if (!player.GetComponent<MakingJam.Art.PlayerArt>()) player.gameObject.AddComponent<MakingJam.Art.PlayerArt>();
            player.BananaKey = KeyCode.E;
            megaphone.CallKey = KeyCode.Q;
            megaphone.Cooldown = 12;
            for (int i = 0; i < stops.Length; i++)
            {
                if (!stops[i]) continue;
                int index = i;
                var trap = traps[i] = stops[i].GetComponent<TrapController>();
                var quest = (NpcQuest)(i + 1);
                var art = trap.GetComponentInChildren<MakingJam.Art.TrapArt>();
                if (art) art.BindActors(quest);
                var install = slots[i + 1].Installer = trap.GetComponent<TrapInstall>();
                var solve = trap.GetComponent<TrapSolve>();
                install.Begin = () => TryPlace(quest);
                install.Finish = ok => FinishPlacement(quest, trap.transform.position, ok);
                trap.TryCatchResident = actor => TryCatch(index, actor);
                solve.CanStart = () => StartRescue(quest);
                solve.Graded = grade => PlayRescueSound(quest, grade);
                solve.ClapStarted = () => OnClapStarted(quest);
                solve.Finished = (id, ok) => Finish(quest, ok != RescueResult.Miss ? Outcome.Player : Outcome.Miss);
            }
            director.QuestStopReached += OnVisit;
            director.TrapTriggered += OnBananaHit;
            director.IncidentStarted += OnIncidentStarted;
            director.IncidentExpired += OnIncidentExpired;
            director.OfficerArrived += OnArrival;
            director.EvidenceFound += OnEvidenceFound;
            director.Detected += OnDetected;
            director.WitnessStarted += OnWitness;
            director.ComboScored += OnCombo;
            director.InstallationChanged += player.SetInstalling;
            director.AlertRaised += Notify;
            player.BananaRequested += OnBanana;
            megaphone.Used += Call;
            game.RoundStarted += OnRound;
            game.GameEnded += StopRound;
            director.enabled = Playing;
            if (Playing) OnRound(game.CurrentRound);
        }

        void OnDestroy()
        {
            if (director) director.AlertRaised -= Notify;
            if (rescueShade) Destroy(rescueShade.gameObject);
            if (nightMask) Destroy(nightMask);
            if (bananaIcon) Destroy(bananaIcon);
            if (ringSprite) { Destroy(ringSprite.texture); Destroy(ringSprite); }
            if (game) { game.RoundStarted -= OnRound; game.GameEnded -= StopRound; }
            if (player) player.BananaRequested -= OnBanana;
            if (megaphone) megaphone.Used -= Call;
        }

        void Show(string text) { Message = text; MessageUntil = Time.time + 1.9f; }

        void Notify(string text)
        {
            Show(text);
            if (strikeFrame == Time.frameCount || Time.time < nextNotice) return;
            nextNotice = Time.time + .4f;
            GameAudio.Play("s53_notify_1", .23f);
        }

        RoundCutscene pendingCover;

        void OnRound(Round round)
        {
            director.enabled = true;
            ResetActions();
            // 라운드 카드가 화면을 덮은 뒤에만 주민을 교체한다.
            pendingCover = game.GetComponent<RoundCutscene>();
            if (!pendingCover || !pendingCover.FadingIn || round == Round.Morning) ApplyPopulation(round);
            if (round == Round.Morning)
            {
                Strikes = 0;
                StrikeChanged?.Invoke(0);
            }
            MessageUntil = 0;
        }

        void ApplyPopulation(Round round)
        {
            pendingCover = null;
            director.ResetRound(round != Round.Morning);
            director.SetAfternoon(round == Round.Afternoon);
        }

        void StopRound()
        {
            pendingCover = null;
            ResetActions();
            director.ResetRound();
            director.enabled = false;
        }

        // 라운드가 바뀌면 진행 중인 사고·증거·쿨타임과 반복 페널티를 모두 비운다.
        void ResetActions()
        {
            incidentAudio.ResetSounds();
            foreach (var trap in traps)
            {
                if (!trap) continue;
                trap.GetComponent<TrapInstall>().Cancel();
                ResetTrap(trap);
            }
            foreach (var slot in slots)
            {
                slot.Phase = Phase.Idle;
                slot.Incident = null;
                slot.ReadyAt = 0;
                slot.Inspected = false;
                slot.Points = 0;
                if (slot.EvidenceView) slot.EvidenceView.enabled = false;
                if (slot.Ring) slot.Ring.enabled = false;
            }
            MessageUntil = 0;
            cleaning = null;
            cleanupProgress = 0;
            solving = null;
            placingBanana = resumeBanana = timing = waitForSpaceRelease = false;
            player.SetMinigame(false);
        }

        static void ResetTrap(TrapController trap)
        {
            trap.GetComponent<TrapSolve>().Cancel();
            trap.currentState = TrapController.state.Init;
            if (trap.Text_Space != null) trap.Text_Space.SetActive(false);
            trap.Slider.SetActive(false);
        }

        void OnDetected(NpcAgent actor, NpcQuest? quest)
        {
            if (!Playing) return;
            strikeFrame = Time.frameCount;
            Strikes++;
            GameAudio.Play("s45_caught_1");
            StrikeChanged?.Invoke(Strikes);
            CutIn.Show(CutIn.Kind.Caught, null, $"들킴 {Strikes} / 3");
            if (quest.HasValue) ForfeitPoints(quest.Value);
            // 들킴이 찍힌 사건의 증거는 바로 사라진다.
            if (quest.HasValue && slots[(int)quest.Value].Phase == Phase.Evidence) ClearEvidence(quest.Value);
            CancelActions();
            if (Strikes >= 3) game.EndGame();
        }

        // 들킨 사고로 받은 박수는 0점 (프로토타입 규칙)
        void ForfeitPoints(NpcQuest quest)
        {
            var slot = slots[(int)quest];
            if (slot.Points <= 0) return;
            clap.RemovePoints(slot.Points);
            Show($"들킨 사고의 박수 {slot.Points}점이 0점 처리됐다");
            slot.Points = 0;
        }

        // 들킨 순간 하던 설치·치우기를 처음부터 다시 하게 한다. 주민 의심과 이미 설치된 장치는 그대로 둔다.
        // 누르고 있던 키를 뗐다가 다시 눌러야 새로 시작된다.
        void CancelActions()
        {
            foreach (var trap in traps)
                if (trap) trap.GetComponent<TrapInstall>().Cancel();
            placingBanana = resumeBanana = false;
            if (cleaning.HasValue) StopCleanup();
            cleanupProgress = 0;
            waitForSpaceRelease = true;
            director.CancelSetup();
        }

        void Call(Vector2 origin, float radius, float suspicion)
        {
            director.UseMegaphone(origin, NpcTuning.MegaphoneRadius, NpcTuning.MegaphoneResidentMin,
                NpcTuning.MegaphoneResidentMax, NpcTuning.MegaphoneOfficer);
            Show($"주민 호출 · 주민마다 의심 +{NpcTuning.MegaphoneResidentMin:0}~{NpcTuning.MegaphoneResidentMax:0}");
        }

        // Space 입력과 하단 안내가 같은 대상을 고른다. 진행 중인 동작은 완료 전까지 유지한다.
        NpcQuest? SpaceTarget()
        {
            if (solving.HasValue) return solving;
            if (director.Installing) return director.ActionQuest;
            var evidence = EvidenceInReach();
            if (evidence.HasValue) return evidence;

            NpcQuest? best = null;
            int priority = 0;
            float nearest = float.PositiveInfinity;
            for (int i = 0; i < slots.Length; i++)
            {
                var slot = slots[i];
                if (slot.Phase == Phase.Evidence || slot.Phase == Phase.Slipping) continue;
                if (i == 0 && slot.Phase != Phase.Incident) continue;
                if (i > 0 && (!traps[i - 1] || !traps[i - 1].isInteractable)) continue;
                float distance = Vector2.Distance(player.transform.position, InteractionPoint(i));
                if (i == 0 && distance > NpcTuning.RescueRange) continue;
                int rank = slot.Phase == Phase.Incident ? 3 :
                    slot.Phase == Phase.Idle && slot.ReadyAt <= director.Now ? 2 : 1;
                if (rank < priority || (rank == priority && distance >= nearest)) continue;
                priority = rank;
                nearest = distance;
                best = (NpcQuest)i;
            }
            return best;
        }

        Vector2 InteractionPoint(int i) => i == 0 || slots[i].Phase == Phase.Evidence
            ? slots[i].Site : (Vector2)traps[i - 1].transform.position;

        bool TryPlace(NpcQuest quest)
        {
            if (!Playing || !player.CanAct || solving.HasValue || cleaning.HasValue) return false;
            var slot = slots[(int)quest];
            if (slot.Phase == Phase.Evidence) { Notify("증거부터 치워야 해요"); return false; }
            if (quest != NpcQuest.Banana && SpaceTarget() != quest) return false;
            bool relocate = quest == NpcQuest.Banana && slot.Phase == Phase.Placed && director.TrapArmed;
            if (slot.Phase != Phase.Idle && !relocate) return false;
            float wait = slot.ReadyAt - director.Now;
            if (wait > 0) { Notify($"다시 쓰려면 {Mathf.CeilToInt(wait)}초"); return false; }
            if (!director.BeginSetup(quest)) return false;
            GameAudio.Play("freesound_community-086374_shaken-bush-40116", .35f);
            return true;
        }

        void OnBanana(Vector2 position)
        {
            var slot = slots[(int)NpcQuest.Banana];
            if (!Playing || (slot.Phase != Phase.Idle && slot.Phase != Phase.Placed)) return;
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
            var slot = slots[(int)NpcQuest.Banana];
            bool usable = slot.Phase == Phase.Idle || slot.Phase == Phase.Placed;
            if (resumeBanana)
            {
                if (!held || !usable) resumeBanana = false;
                else if (!player.HasMoveInput && player.CanAct) OnBanana(player.transform.position);
                return;
            }

            // 이동과 완료가 같은 프레임에 들어오면 취소가 우선이다.
            if (!held || player.HasMoveInput || !usable)
            {
                placingBanana = false;
                resumeBanana = held && usable;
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
            var slot = slots[(int)quest];
            director.CompleteSetup();
            GameAudio.Play(quest == NpcQuest.Banana ? "floraphonic-slime-squish-5-218569" : "s14_armed_1");
            slot.Phase = Phase.Placed;
            slot.Site = position;
            if (quest == NpcQuest.Banana) director.ArmTrap(position);
            else
            {
                // 설치 때 누르던 Space로 다른 행동이 바로 시작되지 않게 한다.
                waitForSpaceRelease = true;
                director.PrioritizeStop((int)quest - 1);
            }
            Show($"{DeviceNames[(int)quest]} 설치 완료");
        }

        bool TryCatch(int i, NpcAgent actor)
        {
            var quest = (NpcQuest)(i + 1);
            var slot = slots[(int)quest];
            if (!Playing || slot.Phase != Phase.Placed || actor.Brain.State != NpcState.Patrol) return false;
            return director.BeginIncident(quest, slot.Site, actor) != null;
        }

        void OnVisit(int index, NpcAgent actor)
        {
            var trap = traps[index];
            if (!trap || trap.currentState != TrapController.state.Installed || !TryCatch(index, actor)) return;
            trap.CompleteState();
        }

        void OnBananaHit(NpcAgent victim)
        {
            if (placingBanana) director.CancelSetup();
            placingBanana = resumeBanana = false;
            slots[(int)NpcQuest.Banana].Phase = Phase.Slipping;
            slots[(int)NpcQuest.Banana].Points = 0;
            GameAudio.Play("universfield-whistle-slide-down-03-352451");
            Show("주민이 바나나를 밟았다!");
        }

        void OnCombo(int combo, int points)
        {
            Show($"연쇄 충돌 {combo}콤보! +{points}");
            clap.AddPoints(points);
            slots[(int)NpcQuest.Banana].Points += points;
            ComboScored?.Invoke(combo, points);
        }

        void OnIncidentStarted(NpcIncident incident)
        {
            var slot = slots[(int)incident.Quest];
            slot.Phase = Phase.Incident;
            slot.Incident = incident;
            GameAudio.Play("s19_alarm_1", .3f);
            if (incident.Quest == NpcQuest.Balloon) incidentAudio.StartCrying();
            if (incident.Quest == NpcQuest.Cat) GameAudio.Play("sound_garage-cat-meow-8-fx-306184");
            if (incident.Quest == NpcQuest.Ladder) GameAudio.Play("dragon-studio-door-opening-397990");
            slot.Site = incident.Position;
            Show($"{DeviceNames[(int)incident.Quest]} 사고! Space로 구출");
            CutIn.Show(CutIn.Kind.Accident, incident.Quest);
        }

        bool StartRescue(NpcQuest quest)
        {
            var slot = slots[(int)quest];
            if (!Playing || slot.Phase != Phase.Incident || slot.Incident == null || slot.Incident.Resolved ||
                solving.HasValue || cleaning.HasValue || !player.CanAct) return false;
            if (SpaceTarget() != quest) return false;
            solving = quest;
            GameAudio.Play("s26_start_1");
            player.SetMinigame(true);
            director.Frozen = true;
            director.Rescuing = slot.Incident;
            return true;
        }

        // 미니게임 동안만 주민·정의로를 멈춘다. 박수 유도 2초 동안은 다시 움직이고(프로토타입 규칙),
        // 관객 수와 정의로 거리는 박수 유도가 끝나는 순간(Finish) 값으로 점수를 낸다.
        // 구출 중인 사건은 director.Rescuing이라 정의로가 먼저 구하지 않는다.
        void OnClapStarted(NpcQuest quest)
        {
            if (solving == quest) director.Frozen = false;
        }

        void OnArrival(NpcIncident incident)
        {
            if (solving == incident.Quest) return;
            Finish(incident.Quest, Outcome.Officer);
        }

        void OnIncidentExpired(NpcIncident incident)
        {
            var slot = slots[(int)incident.Quest];
            if (slot.Incident != incident) return;
            if (incident.Quest == NpcQuest.Balloon) incidentAudio.StopCrying();
            if (solving == incident.Quest) EndMinigame();
            LeaveEvidence(incident.Quest, false, 0);
            Notify("주민이 스스로 일어났어요");
        }

        // 판정 순간에 소리만 내고, 점수는 기존대로 박수 유도 종료 시 계산한다.
        void PlayRescueSound(NpcQuest quest, string grade)
        {
            if (grade != RescueResult.Perfect && grade != RescueResult.Good) return;
            var slot = slots[(int)quest];
            if (slot.Phase != Phase.Incident || slot.Incident == null || slot.Incident.Resolved) return;
            GameAudio.Cheer(slot.Incident.Audience, grade == RescueResult.Perfect);
        }

        // 먼저 끝난 결과만 관객을 가진다. 늦게 들어온 미니게임 콜백은 다시 점수를 내지 못한다.
        void Finish(NpcQuest quest, Outcome result)
        {
            var slot = slots[(int)quest];
            var incident = slot.Incident;
            if (slot.Phase != Phase.Incident || incident == null || incident.Resolved) return;
            if (quest == NpcQuest.Balloon) incidentAudio.StopCrying();
            int audience = incident.Audience;
            var cheering = result == Outcome.Player ? AudienceOf(incident) : null;
            // 정의로 근처 배수: 구출한 순간 정의로와 220px 안 ×2, 450px 안 ×1.5
            float near = director.NearOfficerMultiplier(player ? (Vector2)player.transform.position : incident.Position);
            // 반복 페널티는 구출하는 순간의 연속 구출 횟수로 정하고, 나대용이 구출했으면 횟수를 갱신한다.
            float factor = result == Outcome.Officer ? 0 : near * director.RepeatFactorOf(quest);
            if (result != Outcome.Officer) director.RecordRescue(quest);
            if (solving == quest) EndMinigame();
            director.ResolveIncident(incident, true, result == Outcome.Player);
            if (cheering != null) CheerAudience(cheering, incident, quest == NpcQuest.Banana ? 0 : clap.LastClaps);
            LeaveEvidence(quest, true, result == Outcome.Officer ? NpcTuning.OfficerRescueWait : NpcTuning.PlayerRescueWait);
            Show(result == Outcome.Officer ? $"정의로 구출 성공 · 관객 {audience}명" :
                result == Outcome.Player ? $"구출! 관객 {audience}명 · 박수 ×{factor:0.##}" :
                $"아슬아슬 구출 · 관객 {audience}명");
            RescueEnded?.Invoke(quest, result, audience, factor);
            slot.Points += clap.CalculateScore(audience, factor);
        }

        void EndMinigame()
        {
            solving = null;
            timing = false;
            player.SetMinigame(false);
            director.Frozen = false;
            director.Rescuing = null;
        }

        // 사고마다 증거가 하나 남는다. 정의로가 조사하러 오지 않는 증거는 30초 뒤 사라진다.
        void LeaveEvidence(NpcQuest quest, bool inspect, float delay)
        {
            var slot = slots[(int)quest];
            slot.Phase = Phase.Evidence;
            slot.Incident = null;
            slot.Site = director.EvidenceSpot(slot.Site);
            slot.Inspected = inspect;
            slot.EvidenceExpires = director.Now + NpcTuning.EvidenceLifetime;
            if (quest == NpcQuest.Banana) director.DisarmTrap();
            else
            {
                var trap = traps[(int)quest - 1];
                trap.GetComponent<TrapSolve>().Cancel();
                trap.currentState = TrapController.state.Solved;
                if (trap.Text_Space != null) trap.Text_Space.SetActive(false);
            }
            if (inspect) director.RequestInspection(quest, slot.Site, delay);
        }

        void ClearEvidence(NpcQuest quest)
        {
            var slot = slots[(int)quest];
            if (slot.Phase != Phase.Evidence) return;
            director.CancelInspection(quest);
            if (cleaning == quest) StopCleanup();
            slot.Phase = Phase.Idle;
            slot.Inspected = false;
            // 증거가 정리되면 그 사고의 박수는 확정된다.
            slot.Points = 0;
            slot.ReadyAt = director.Now + NpcTuning.DeviceCooldown;
            if (quest != NpcQuest.Banana) ResetTrap(traps[(int)quest - 1]);
        }

        void OnEvidenceFound(NpcQuest quest)
        {
            if (!Playing || slots[(int)quest].Phase != Phase.Evidence) return;
            GameAudio.Play("s44_clue_1", .28f);
            director.RegisterStrike(director.Officer, quest, "정의로가 증거를 찾았습니다!");
        }

        void StopCleanup()
        {
            cleaning = null;
            director.EndCleanup();
        }

        NpcQuest? EvidenceInReach()
        {
            Vector2 p = player.transform.position;
            NpcQuest? best = null;
            float distance = NpcTuning.CleanupRange;
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i].Phase != Phase.Evidence) continue;
                float d = Vector2.Distance(p, slots[i].Site);
                if (d > distance) continue;
                distance = d;
                best = (NpcQuest)i;
            }
            return best;
        }

        void Update()
        {
            if (pendingCover && !pendingCover.FadingIn) ApplyPopulation(game.CurrentRound);
            if (!Playing || CutIn.Active || pendingCover) return;
            if (!Input.GetKey(KeyCode.Space)) waitForSpaceRelease = false;
            ExpireEvidence();
            UpdateViews();
            if (placingBanana || resumeBanana)
            {
                UpdateBanana();
                return;
            }
            if (timing)
            {
                if (Time.time - startedAt > TimingSeconds) Finish(NpcQuest.Banana, Outcome.Miss);
                else if (Input.GetKeyDown(KeyCode.Space))
                {
                    GameAudio.PlayBananaPop();
                    float off = Mathf.Abs(TimingPosition - .5f);
                    if (off <= TimingGood) PlayRescueSound(NpcQuest.Banana,
                        off <= TimingPerfect ? RescueResult.Perfect : RescueResult.Good);
                    Finish(NpcQuest.Banana, off <= TimingGood ? Outcome.Player : Outcome.Miss);
                    if (off <= TimingPerfect) CutIn.Show(CutIn.Kind.Perfect, NpcQuest.Banana);
                }
                return;
            }
            if (solving.HasValue) return;
            UpdateCleanup();
            if (cleaning.HasValue || waitForSpaceRelease || !Input.GetKeyDown(KeyCode.Space)) return;
            var banana = slots[(int)NpcQuest.Banana];
            if (banana.Phase == Phase.Incident &&
                Vector2.Distance(player.transform.position, banana.Site) <= NpcTuning.RescueRange &&
                StartRescue(NpcQuest.Banana))
            {
                timing = true;
                startedAt = Time.time;
            }
        }

        // Space 꾹 0.8초. 중간에 놓으면 게이지가 줄어든다.
        void UpdateCleanup()
        {
            var target = EvidenceInReach();
            bool held = Input.GetKey(KeyCode.Space) && !waitForSpaceRelease && player.CanMove && target.HasValue;
            if (cleaning.HasValue && (!held || target != cleaning)) StopCleanup();
            if (held && !cleaning.HasValue && !director.Installing && director.BeginCleanup(target.Value))
            {
                cleaning = target;
                if (target == NpcQuest.Banana) GameAudio.Play("freesound_community-086374_shaken-bush-40116", .35f);
            }
            if (cleaning.HasValue)
            {
                cleanupProgress += Time.deltaTime / NpcTuning.CleanupSeconds;
                if (cleanupProgress >= 1)
                {
                    var quest = cleaning.Value;
                    cleanupProgress = 0;
                    ClearEvidence(quest);
                    Notify("증거 제거 · 20초 후 재사용");
                }
            }
            else cleanupProgress = Mathf.Max(0, cleanupProgress - Time.deltaTime / NpcTuning.CleanupSeconds);
        }

        void ExpireEvidence()
        {
            for (int i = 0; i < slots.Length; i++)
            {
                var slot = slots[i];
                if (slot.Phase == Phase.Evidence && !slot.Inspected && director.Now >= slot.EvidenceExpires)
                    ClearEvidence((NpcQuest)i);
            }
        }
    }
}
