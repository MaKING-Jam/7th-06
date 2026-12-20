using UnityEngine;

namespace MakingJam.Core
{
    [DisallowMultipleComponent]
    public sealed class GameAudio : MonoBehaviour
    {
        static GameAudio active;
        GameManager game;
        AudioSource music, effects, applause;
        internal float MusicVolume
        {
            get => music.volume;
            set => music.volume = value;
        }
        float CrowdDuration => ovation ? 3f : 2.5f;
        bool ovation;

        void Awake()
        {
            game = GetComponent<GameManager>();
            active = this;
            music = gameObject.AddComponent<AudioSource>();
            effects = gameObject.AddComponent<AudioSource>();
            music.playOnAwake = effects.playOnAwake = false;
            applause = gameObject.AddComponent<AudioSource>();
            applause.playOnAwake = false;

            music.loop = true;
            music.volume = .24f;
            game.RoundStarted += BeginRound;
            game.TimeOfDayChanged += PlayMusic;
            game.GameEnded += StopPlayback;
            PlayMusic(game.CurrentRound);
        }

        void OnDestroy()
        {
            if (active == this) active = null;
            game.RoundStarted -= BeginRound;
            game.TimeOfDayChanged -= PlayMusic;
            game.GameEnded -= StopPlayback;
        }

        // 새 라운드에만 남은 환호를 끊는다. 챌린지 모드의 시간대 변경에서는 박수가 이어진다.
        void BeginRound(Round round) => applause.Stop();

        void PlayMusic(Round round)
        {
            string track = round == Round.Night ? "s04_night" :
                round == Round.Afternoon ? "s04_day" : "s02_sneak";
            if (music.clip && music.clip.name == track && music.isPlaying) return;
            music.clip = Resources.Load<AudioClip>("GameAudio/" + track);
            if (music.clip) music.Play();
        }

        void StopPlayback()
        {
            music.Stop();
            applause.Stop();
        }

        void LateUpdate()
        {
            if (!applause.isPlaying) return;
            float elapsed = applause.time;
            applause.volume = CrowdVolume(elapsed);
            if (elapsed >= CrowdDuration) applause.Stop();
        }

        float CrowdVolume(float elapsed)
        {
            float left = CrowdDuration - elapsed;
            if (ovation) return .48f * Mathf.Clamp01(left / .75f);

            // 결과 화면에서 일반 환호가 갑자기 튀지 않도록 서서히 키운다.
            float gain = Mathf.Min(elapsed / .35f, left / 1f);
            return Mathf.SmoothStep(0f, .28f, gain);
        }

        // S-34와 S-37은 중첩하지 않고 구출 판정에 따라 하나만 재생한다.
        public static void Cheer(int audience, bool perfect)
        {
            if (!active) return;
            active.ovation = perfect && audience >= 10;
            string name = active.ovation ? "vvqne-applause-383901" : "dragon-studio-crowd-cheer-406646";
            active.applause.clip = Resources.Load<AudioClip>("GameAudio/" + name);
            if (!active.applause.clip) return;
            active.applause.volume = active.CrowdVolume(0f);
            active.applause.Play();
        }

        public static void PlayBananaPop() => Play("dragon-studio-clean-minimal-pop-467466", .42f);

        public static void Play(string name, float volume = .5f)
        {
            if (!active) return;
            var clip = Resources.Load<AudioClip>("GameAudio/" + name);
            if (clip) active.effects.PlayOneShot(clip, volume);
        }
    }
}
