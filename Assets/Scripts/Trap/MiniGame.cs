using System.Collections;
using MakingJam.NPC;
using UnityEngine;

public interface IMiniGame
{
    void StartGame();

    void Cancel();
}

// 구출 미니게임 공통: 판 열고 닫기, 실패 번쩍임, 판정 도장 → (PERFECT면 컷인) → Finished.
// 판 내용은 하위 클래스의 DrawBoard가 OnGUI로 그린다.
public abstract class MiniGame : MonoBehaviour, IMiniGame
{
    const float PopSeconds = .22f, FlashSeconds = .25f;
    const float StampSeconds = .8f, PerfectStampSeconds = .45f;

    public event System.Action<string> ResultShown;
    public event System.Action<string> Finished;

    protected bool BoardOpen { get; private set; }
    protected float Pop => Mathf.Clamp01((Time.unscaledTime - openedAt) / PopSeconds);
    protected float FlashAmount => Mathf.Clamp01((flashUntil - Time.unscaledTime) / FlashSeconds);

    // PERFECT 컷인에 쓸 장치
    protected abstract NpcQuest Quest { get; }

    float openedAt, flashUntil, stampedAt;
    string stamped;

    public abstract void StartGame();

    public abstract void Cancel();

    protected abstract void DrawBoard();

    protected void OpenBoard()
    {
        StopAllCoroutines();
        BoardOpen = true;
        openedAt = Time.unscaledTime;
        flashUntil = 0;
        stamped = null;
    }

    protected void CloseBoard()
    {
        // 도장을 찍는 중에 취소되면 결과를 넘기지 않는다.
        if (stamped != null) StopAllCoroutines();
        BoardOpen = false;
        stamped = null;
    }

    protected void Flash() => flashUntil = Time.unscaledTime + FlashSeconds;

    protected void Conclude(string result)
    {
        StopAllCoroutines();
        StartCoroutine(ConcludeRoutine(result));
    }

    IEnumerator ConcludeRoutine(string result)
    {
        stamped = result;
        ResultShown?.Invoke(result);
        stampedAt = Time.unscaledTime;
        yield return ShowGrade(result, Quest, () =>
        {
            BoardOpen = false;
            stamped = null;
        });
        Finished?.Invoke(result);
    }

    internal static IEnumerator ShowGrade(string result, NpcQuest quest, System.Action closeBoard)
    {
        bool perfect = result == RescueResult.Perfect;
        if (!perfect) MakingJam.Core.GameAudio.Play(result == RescueResult.Good ? "s31_judge_2" : "s31_judge_3", .55f);
        // 일시정지 중에는 판정 도장도 멈춰 있도록 게임 시간으로 기다린다.
        yield return new WaitForSeconds(perfect ? PerfectStampSeconds : StampSeconds);
        closeBoard();
        if (perfect) CutIn.Show(CutIn.Kind.Perfect, quest);
        while (CutIn.Active) yield return null;
    }

    void OnGUI()
    {
        if (!BoardOpen || Screen.height <= 0) return;
        GUI.depth = -10;
        MinigameSkin.Begin();
        try
        {
            DrawBoard();
            if (stamped != null)
            {
                var card = MinigameSkin.Card;
                MinigameSkin.Stamp(new Vector2(card.xMax - 92, card.y + 62), stamped, Time.unscaledTime - stampedAt);
            }
        }
        finally
        {
            MinigameSkin.End();
        }
    }
}
