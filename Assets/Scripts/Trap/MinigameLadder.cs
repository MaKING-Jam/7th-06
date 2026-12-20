using System.Collections.Generic;
using MakingJam.NPC;
using MakingJam.Player;
using UnityEngine;

// 사다리 구출: 화면에 뜬 방향 4개를 왼쪽부터 순서대로 누른다. W·A·S·D와 방향키 모두 된다.
// 프로토타입 규칙: 틀리거나 한 칸 시간이 지나면 실수 1회지만 같은 칸을 다시 누를 수 있다.
// 다 누르면 실수 1회 이하·3.6초 안이면 Perfect, 아니면 Good. 전체 6초가 지나면 3칸 이상 Good, 아니면 Miss.
// 판 그리기는 MinigameLadder.Board.cs
public partial class MinigameLadder : MiniGame
{
    // 한 칸을 누를 수 있는 시간
    [SerializeField] private float timeLimit = 1.2f;

    const int Count = 4;
    const int PerfectMisses = 1;
    const float PerfectSeconds = 3.6f;
    const float TotalSeconds = 6f;
    const int GoodOnTimeout = 3;

    readonly List<int> sequence = new List<int>();
    readonly float[] pressedAt = new float[Count];
    int currentIndex, missCount, startFrame;
    float remainingTime, totalTime;
    bool isPlaying;

    protected override NpcQuest Quest => NpcQuest.Ladder;

    public override void StartGame()
    {
        sequence.Clear();
        for (int i = 0; i < Count; i++)
        {
            sequence.Add(NextDirection(i));
            pressedAt[i] = -1;
        }
        currentIndex = 0;
        missCount = 0;
        remainingTime = timeLimit;
        totalTime = 0f;
        startFrame = Time.frameCount;
        isPlaying = true;
        OpenBoard();
    }

    // 같은 방향이 연달아 나오지 않게 한다.
    int NextDirection(int index)
    {
        int direction;
        do direction = Random.Range(0, MoveInput.Count);
        while (index > 0 && direction == sequence[index - 1]);
        return direction;
    }

    public override void Cancel()
    {
        isPlaying = false;
        CloseBoard();
    }

    void Update()
    {
        if (MakingJam.Player.PlayerSandbox.Paused) return;
        if (!isPlaying || Time.frameCount == startFrame) return;

        remainingTime -= Time.deltaTime;
        totalTime += Time.deltaTime;
        if (totalTime > TotalSeconds)
        {
            EndGame(currentIndex >= GoodOnTimeout ? RescueResult.Good : RescueResult.Miss);
            return;
        }
        if (remainingTime <= 0f) Miss();

        int pressed = MoveInput.PressedIndex();
        if (pressed < 0) return;
        if (pressed == sequence[currentIndex]) Hit();
        else Miss();
    }

    void Hit()
    {
        pressedAt[currentIndex] = Time.unscaledTime;
        MakingJam.Core.GameAudio.Play("s28_tap_1", .3f);
        currentIndex++;
        remainingTime = timeLimit;
        if (currentIndex < Count) return;
        EndGame(missCount <= PerfectMisses && totalTime <= PerfectSeconds ? RescueResult.Perfect : RescueResult.Good);
    }

    void Miss()
    {
        missCount++;
        remainingTime = timeLimit;
        Flash();
    }

    void EndGame(string result)
    {
        isPlaying = false;
        Conclude(result);
    }
}
