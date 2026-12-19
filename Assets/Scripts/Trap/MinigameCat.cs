using UnityEngine;
using UnityEngine.UI;

public class MinigameCat : MiniGame
{
    [SerializeField] float time_limit = 4f;
    [SerializeField] GameObject Slider;

    [SerializeField] Slider Timer;

    const int Target = 14;
    const int Partial = 9;
    const float PerfectSeconds = 2.6f;
    private Slider progress;
    private int presses;
    private int startFrame;
    private float remainingTime;
    private bool isGameActive;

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

        if (!Input.GetKeyDown(KeyCode.Space)) return;
        presses++;
        progress.normalizedValue = (float)presses / Target;
        if (presses >= Target) EndGame();

        Timer.value = remainingTime / time_limit;
    }

    public override void StartGame()
    {
        presses = 0;
        remainingTime = time_limit;
        startFrame = Time.frameCount;
        isGameActive = true;
        Slider.SetActive(true);
        progress = Slider.GetComponentsInChildren<Slider>(true)[1];
        progress.normalizedValue = 0f;
    }

    public void EndGame()
    {
        if (!isGameActive) return;
        Cancel();
        float elapsed = time_limit - remainingTime;
        bool perfect = presses >= Target &&
            (elapsed <= PerfectSeconds || Mathf.Approximately(elapsed, PerfectSeconds));
        Finish(perfect ? "Perfect" : presses >= Partial ? "Good" : "Miss");
    }
}
