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
        float applauseVolume;
        float previousTime;

        void Awake()
        {
            game = GetComponent<GameManager>();
            active = this;
            music = gameObject.AddComponent<AudioSource>();
            effects = gameObject.AddComponent<AudioSource>();
            music.playOnAwake = effects.playOnAwake = false;
            applause = gameObject.AddComponent<AudioSource>();
            applause.playOnAwake = false;
            applause.clip = Resources.Load<AudioClip>("GameAudio/vvqne-applause-383901");
            music.loop = true;
            music.volume = .24f;
            game.RoundStarted += BeginRound;
            game.GameEnded += music.Stop;
            BeginRound(game.CurrentRound);
        }

        void OnDestroy()
        {
            if (active == this) active = null;
            game.RoundStarted -= BeginRound;
            game.GameEnded -= music.Stop;
        }

        void BeginRound(Round round)
        {
            applause.Stop();
            previousTime = game.RemainingSeconds;
            string track = round == Round.Night ? "s04_night" :
                round == Round.Afternoon ? "s04_day" : "s02_sneak";
            if (music.clip && music.clip.name == track && music.isPlaying) return;
            music.clip = Resources.Load<AudioClip>("GameAudio/" + track);
            if (music.clip) music.Play();
        }

        void LateUpdate()
        {
            if (applause.isPlaying)
            {
                applause.volume = applauseVolume * Mathf.Clamp01(3f - applause.time);
                if (applause.time >= 3f) applause.Stop();
            }
            if (game.State != GameState.Playing) return;
            if (previousTime > 30 && game.RemainingSeconds <= 30)
                Play("s49_hurry_1");
            previousTime = game.RemainingSeconds;
        }

        public static void Applaud(int audience)
        {
            if (!active || audience <= 0 || !active.applause.clip) return;
            active.applauseVolume = Mathf.Min(.55f, .18f + audience * .04f);
            active.applause.volume = active.applauseVolume;
            active.applause.Play();
        }

        public static void Play(string name, float volume = .5f)
        {
            if (!active) return;
            var clip = Resources.Load<AudioClip>("GameAudio/" + name);
            if (clip) active.effects.PlayOneShot(clip, volume);
        }
    }
}
