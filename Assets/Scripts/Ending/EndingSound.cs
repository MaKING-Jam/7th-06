using System.Collections;
using UnityEngine;

namespace MakingJam.Ending
{
    // 엔딩 효과음: 누적 박수가 올라가는 동안의 집계음과 엔딩별 징글.
    // 관종 엔딩은 집계가 끝난 뒤 징글을, 뉴스·시민 엔딩은 시작할 때 징글을 울린다.
    sealed class EndingSound : MonoBehaviour
    {
        // EndingDock의 숫자가 0에서 최종 박수까지 올라가는 시간과 같다.
        public const float TallySeconds = 1.5f;

        // 엔딩 번호(EndingStory) 순서. 뉴스 3종은 같은 속보 인트로를 쓴다.
        static readonly string[] Jingles =
        {
            "jingle_ending_s", "jingle_ending_a", "jingle_ending_b_full",
            "freesound_community-wah-wah-sad-trombone-6347",
            "breakzstudios-breaking-news-intro-logo-314320"
        };
        const string TallyStart = "s51_tally_1", TallyEnd = "s51_tally_2",
            Shutter = "gaurav_sinha-camera-burst-shutter-sound-fujifilm-xt30ii-258413";
        const int FirstNews = 4;

        AudioSource player;

        public static EndingSound Attach(GameObject host)
        {
            var sound = host.AddComponent<EndingSound>();
            sound.player = host.AddComponent<AudioSource>();
            sound.player.playOnAwake = false;
            return sound;
        }

        public void Play(int id, int score)
        {
            Stop();
            StartCoroutine(Run(id, score));
        }

        public void Stop()
        {
            StopAllCoroutines();
            if (player) player.Stop();
        }

        void OnDisable() => Stop();

        IEnumerator Run(int id, int score)
        {
            bool ranked = id < EndingStory.Citizen;
            if (!ranked) PlayClip(Jingles[Mathf.Min(id, FirstNews)], .29f);
            if (score > 0)
            {
                PlayClip(TallyStart, .14f);
                yield return new WaitForSecondsRealtime(TallySeconds);
            }
            if (ranked)
            {
                PlayClip(TallyEnd, .22f);
                yield return new WaitForSecondsRealtime(.25f);
                PlayClip(Jingles[id], .3f);
            }
            else if (id >= FirstNews)
            {
                // 박수 집계가 끝나면 기자들의 카메라 셔터가 터진다.
                yield return new WaitForSecondsRealtime(score > 0 ? 1f : 2.5f);
                PlayClip(Shutter, .28f);
            }
        }

        void PlayClip(string name, float volume)
        {
            var clip = Resources.Load<AudioClip>("GameAudio/" + name);
            if (clip) player.PlayOneShot(clip, volume);
        }
    }
}
