using System.Collections.Generic;
using MakingJam.NPC;
using UnityEngine;

namespace MakingJam.Core
{
    [DisallowMultipleComponent]
    public sealed class IncidentAudio : MonoBehaviour
    {
        NpcDirector director;
        AudioSource tension, crying;
        bool reporting, responding;
        static readonly string[] ComboClips = {
            "sfx_combo_01_do", "sfx_combo_02_mi", "sfx_combo_03_sol", "sfx_combo_04_do2",
            "sfx_combo_05_mi2", "sfx_combo_06_sol2", "sfx_combo_07_do3", "sfx_combo_08_mi3"
        };
        readonly Queue<int> pendingHits = new Queue<int>();
        float nextHit, nextStun, nextReportStep;

        void OnEnable()
        {
            director.ComboScored += QueueHit;
            director.ResidentStunned += PlayStun;
        }

        void QueueHit(int combo, int points)
        {
            if (combo < 1 || combo > ComboClips.Length) return;
            pendingHits.Enqueue(combo - 1);
        }

        void PlayStun()
        {
            if (Time.time < nextStun) return;
            nextStun = Time.time + .65f;
            GameAudio.Play("universfield-cartoon-spring-boing-140378", .19f);
        }

        void Awake()
        {
            director = GetComponent<NpcDirector>();
            tension = gameObject.AddComponent<AudioSource>();
            crying = gameObject.AddComponent<AudioSource>();
            tension.playOnAwake = crying.playOnAwake = false;
            tension.loop = true;
            tension.volume = 0;
            tension.clip = Resources.Load<AudioClip>("GameAudio/s05_alert");
            crying.volume = .22f;
            crying.clip = Resources.Load<AudioClip>("GameAudio/voiceofruthie-crying-338200");
        }

        public void StartCrying() => crying.Play();
        public void StopCrying() => crying.Stop();

        public void ResetSounds()
        {
            pendingHits.Clear();
            nextHit = nextStun = nextReportStep = 0f;
            reporting = responding = false;
            tension.Stop();
            tension.volume = 0;
            crying.Stop();
        }

        void OnDisable()
        {
            director.ComboScored -= QueueHit;
            director.ResidentStunned -= PlayStun;
            ResetSounds();
        }

        void LateUpdate()
        {
            if (!director.isActiveAndEnabled || Time.timeScale == 0) return;
            // 한 프레임에 여러 명이 부딪혀도 음이 차례로 들리게 한다.
            if (pendingHits.Count > 0 && Time.time >= nextHit)
            {
                GameAudio.Play(ComboClips[pendingHits.Dequeue()], .28f);
                nextHit = Time.time + .065f;
            }
            bool witness = false;
            var residents = director.Residents;
            for (int i = 0; i < residents.Count; i++)
            {
                var actor = residents[i];
                if (actor && actor.isActiveAndEnabled && actor.Brain?.State == NpcState.Witness)
                {
                    witness = true;
                    if (director.Frozen || Time.time < nextReportStep) break;
                    if (actor.Brain.Velocity.sqrMagnitude <= .0004f) continue;
                    GameAudio.Play("sfx_wood_step_pitch+5", .1f);
                    nextReportStep = Time.time + .23f;
                    break;
                }
            }
            var officer = director.Officer;
            bool dispatched = officer && officer.isActiveAndEnabled && officer.Brain?.State == NpcState.Responding;
            UpdateAlert(witness, dispatched);
        }

        // 목격음은 CutIn이 담당한다. 출동 중 목적지가 바뀌어도 호루라기는 한 번만 울린다.
        void UpdateAlert(bool witness, bool dispatched)
        {
            if (dispatched && !responding) GameAudio.Play("horror_house_music-police-whistle-fx-2-566722", .28f);
            bool alert = witness || dispatched;
            if (alert && !reporting && !responding && !tension.isPlaying) tension.Play();
            reporting = witness;
            responding = dispatched;
            tension.volume = Mathf.MoveTowards(tension.volume, alert ? .13f : 0, Time.deltaTime * .4f);
            if (!alert && tension.volume == 0 && tension.isPlaying) tension.Stop();
        }
    }
}
