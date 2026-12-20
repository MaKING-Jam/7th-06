using System;
using System.Collections;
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
                game.npc = this;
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
            game.ChallengeTimeAdvanced += OnChallengeTime;
            game.GameEnded += StopRound;
            director.enabled = Playing;
            if (Playing) OnRound(game.CurrentRound);
            // 챌린지 모드가 NPC 연결보다 먼저 시작됐으면 첫 시간대 안내를 여기서 띄운다.
            if (Playing && game.Mode == GameMode.Challenge) OnChallengeTime(game.CurrentRound, game.Day);
        }

        void OnDestroy()
        {
            if (director) director.AlertRaised -= Notify;
            if (screenShade) Destroy(screenShade.gameObject);
            if (nightMask) Destroy(nightMask);
            if (bananaIcon) Destroy(bananaIcon);
            if (ringSprite) { Destroy(ringSprite.texture); Destroy(ringSprite); }
            if (game)
            {
                game.RoundStarted -= OnRound;
                game.ChallengeTimeAdvanced -= OnChallengeTime;
                game.GameEnded -= StopRound;
            }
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
            comboUntil = 0;
            if (solving.HasValue) EndMinigame();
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
            if (Strikes >= ChallengeMode.MaxStrikes) game.EndGame();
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

        Coroutine bananaResult;
        string bananaGrade;
        float gradedAt;

        IEnumerator ConcludeBanana(string grade)
        {
            timing = false;
            bananaGrade = grade;
            gradedAt = Time.time;
            PlayRescueSound(NpcQuest.Banana, grade);
            yield return MiniGame.ShowGrade(grade, NpcQuest.Banana, () => bananaGrade = null);

            clap.StartClap(grade);
            OnClapStarted(NpcQuest.Banana);
            while (!clap.ClapComplete || CutIn.Active || PlayerSandbox.Paused) yield return null;
            clap.EndClap();
            bananaResult = null;
            Finish(NpcQuest.Banana, grade == RescueResult.Miss ? Outcome.Miss : Outcome.Player);
        }

        void Update()
        {
            if (MakingJam.Player.PlayerSandbox.Paused) return;
            if (pendingCover && !pendingCover.FadingIn) ApplyPopulation(game.CurrentRound);
            if (!Playing || CutIn.Active || pendingCover) return;
            if (!Input.GetKey(KeyCode.Space)) waitForSpaceRelease = false;
            ExpireEvidence();
            var bananaSlot = slots[(int)NpcQuest.Banana];
            if (bananaSlot.ReadyAt > 0f && director.Now >= bananaSlot.ReadyAt)
            {
                bananaSlot.ReadyAt = 0f;
                GameAudio.Play("s18_ready_1", .3f);
            }
            UpdateViews();
            if (placingBanana || resumeBanana)
            {
                UpdateBanana();
                return;
            }
            if (timing)
            {
                if (Time.time - startedAt > TimingSeconds) bananaResult = StartCoroutine(ConcludeBanana(RescueResult.Miss));
                else if (Input.GetKeyDown(KeyCode.Space))
                {
                    GameAudio.PlayBananaPop();
                    float off = Mathf.Abs(TimingPosition - .5f);
                    string grade = off <= TimingPerfect ? RescueResult.Perfect :
                        off <= TimingGood ? RescueResult.Good : RescueResult.Miss;
                    bananaResult = StartCoroutine(ConcludeBanana(grade));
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
    }
}
