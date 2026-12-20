using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class MinigameCat : MiniGame
{
    [SerializeField] float time_limit = 4f;
    [SerializeField] GameObject Slider;

    [SerializeField] Slider Timer;

    [SerializeField] Slider Progress;

    const int Target = 14;
    const int Partial = 9;
    const float PerfectSeconds = 2.6f;
    private int presses;
    private int startFrame;
    private float remainingTime;
    private bool isGameActive;

    private string result;

    public override void Cancel()
    {
        isGameActive = false;
        Slider.SetActive(false);
    }

    private void Start()
    {
        if (!isGameActive) Slider.SetActive(false);
    }

    private void Update()
    {
        if (!isGameActive || Time.frameCount == startFrame) return;

        remainingTime -= Time.deltaTime;
        if (remainingTime <= 0f)
        {
            EndGame();
            return;
        }

        Timer.value = remainingTime / time_limit;

        if (!Input.GetKeyDown(KeyCode.Space)) return;
        MakingJam.Core.GameAudio.Play("s28_tap_1", .25f);
        presses++;
        Progress.normalizedValue = (float)presses / Target;
        if (presses >= Target) EndGame();
    }

    public override void StartGame()
    {
        presses = 0;
        remainingTime = time_limit;
        startFrame = Time.frameCount;
        isGameActive = true;
        Slider.SetActive(true);
        Progress.normalizedValue = 0f;
    }

    public void EndGame()
    {
        if (!isGameActive) return;
        Cancel();
        float elapsed = time_limit - remainingTime;
        bool perfect = presses >= Target &&
            (elapsed <= PerfectSeconds || Mathf.Approximately(elapsed, PerfectSeconds));

        result = perfect ? "Perfect" : presses >= Partial ? "Good" : "Miss";
        StartCoroutine(ShowResult());
    }

    IEnumerator ShowResult()
    {
        ShowCutScene(result);

        yield return new WaitForSeconds(1.5f);

        HideCutScene();

        Finish(result);
    }
}
