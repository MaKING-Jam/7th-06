using MakingJam.NPC;
using UnityEngine;

// 고양이 구출: 제한 시간 안에 Space를 연타해 나무를 오른다.
// 판 그리기는 MinigameCat.Board.cs
public partial class MinigameCat : MiniGame
{
    [SerializeField] float time_limit = 4f;

    const int Target = 14;
    const int Partial = 9;
    const float PerfectSeconds = 2.6f;

    int presses, startFrame;
    float remainingTime, pressedAt = -1;
    bool isGameActive;

    protected override NpcQuest Quest => NpcQuest.Cat;

    public override void StartGame()
    {
        presses = 0;
        remainingTime = time_limit;
        pressedAt = -1;
        startFrame = Time.frameCount;
        isGameActive = true;
        OpenBoard();
    }

    public override void Cancel()
    {
        isGameActive = false;
        CloseBoard();
    }

    void Update()
    {
        if (MakingJam.Player.PlayerSandbox.Paused) return;
        if (!isGameActive || Time.frameCount == startFrame) return;

        remainingTime -= Time.deltaTime;
        if (remainingTime <= 0f)
        {
            remainingTime = 0f;
            EndGame();
            return;
        }

        if (!Input.GetKeyDown(KeyCode.Space)) return;
        MakingJam.Core.GameAudio.Play("s28_tap_1", .25f);
        presses++;
        pressedAt = Time.unscaledTime;
        if (presses >= Target) EndGame();
    }

    void EndGame()
    {
        if (!isGameActive) return;
        isGameActive = false;
        float elapsed = time_limit - remainingTime;
        bool perfect = presses >= Target &&
            (elapsed <= PerfectSeconds || Mathf.Approximately(elapsed, PerfectSeconds));
        string result = perfect ? RescueResult.Perfect : presses >= Partial ? RescueResult.Good : RescueResult.Miss;
        if (result == RescueResult.Miss) Flash();
        Conclude(result);
    }
}
