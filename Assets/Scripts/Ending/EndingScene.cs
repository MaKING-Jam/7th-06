using System.Collections;
using TMPro;
using UnityEngine;

public class EndingScene : MonoBehaviour
{
    [SerializeField] GameObject[] panels;

    [SerializeField] GameObject text_score;

    static readonly string[] Jingles =
    {
        "jingle_ending_s", "jingle_ending_a", "jingle_ending_b_full",
        "freesound_community-wah-wah-sad-trombone-6347",
        "breakzstudios-breaking-news-intro-logo-314320"
    };

    AudioSource audioPlayer;

    public void ShowEnding(int id)
    {
        HideEnding();
        panels[id].SetActive(true);
        text_score.SetActive(true);
        if (!audioPlayer)
        {
            audioPlayer = gameObject.AddComponent<AudioSource>();
            audioPlayer.playOnAwake = false;
        }
        StartCoroutine(PlayResult(id, (int)PlayerInfo.score));
    }

    void PlayClip(string name, float volume)
    {
        var clip = Resources.Load<AudioClip>("GameAudio/" + name);
        if (clip) audioPlayer.PlayOneShot(clip, volume);
    }

    IEnumerator PlayResult(int id, int score)
    {
        var label = text_score.GetComponentInChildren<TextMeshProUGUI>();
        bool ranked = id < 3;
        // All three time-of-day news panels share a single intro.
        if (!ranked) PlayClip(Jingles[Mathf.Min(id, 4)], .29f);
        if (score > 0)
        {
            PlayClip("s51_tally_1", .14f);
            const float duration = 1.5f;
            for (float t = 0; t < duration; t += Time.unscaledDeltaTime)
            {
                label.text = Mathf.FloorToInt(score * (t / duration)).ToString();
                yield return null;
            }
        }
        label.text = score.ToString();
        if (ranked)
        {
            PlayClip("s51_tally_2", .22f);
            yield return new WaitForSecondsRealtime(.25f);
            PlayClip(Jingles[id], .3f);
        }
        else if (id >= 4)
        {
            yield return new WaitForSecondsRealtime(score > 0 ? 1f : 2.5f);
            PlayClip("gaurav_sinha-camera-burst-shutter-sound-fujifilm-xt30ii-258413", .28f);
        }
    }

    void StopResult()
    {
        StopAllCoroutines();
        if (audioPlayer) audioPlayer.Stop();
    }

    void OnDisable() => StopResult();

    public void HideEnding()
    {
        StopResult();
        foreach (var panel in panels) panel.SetActive(false);
        text_score.SetActive(false);
    }
}
