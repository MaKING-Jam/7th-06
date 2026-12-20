using TMPro;
using UnityEngine;
using UnityEngine.UI;

public static class PlayerInfo
{
    public static float score;
}

// 박수 점수: 구출 직후 2초 동안 Space 연타(박수 유도)를 세고, 관객 수·판정 배수와 합쳐 점수를 더한다.
// 박수 유도 창 그리기는 ClapBoard가 맡는다.
public class ClapScore : MonoBehaviour
{
    const float GoalScore = 1000f;
    const float ClapSeconds = 2f;

    // 판정 배수: [0] Perfect, [1] Good, [2] Miss
    [SerializeField] float[] performance;

    [SerializeField] float BASE_APPLAUSE = 15;

    [SerializeField] float clapBonusPoint;

    [SerializeField] TextMeshProUGUI score_text;

    [SerializeField] Slider score_slider;

    readonly ClapBoard board = new ClapBoard();
    bool isClapping;
    float performanceScore = 1, remainingTime;
    int claps;

    // 마지막 박수 유도 창에서 친 횟수. 창이 닫힌 뒤 주민 머리 위 박수 연출 길이에 쓴다.
    public int LastClaps { get; private set; }

    void Start()
    {
        PlayerInfo.score = 0;
        performanceScore = 1;
        UpdateUI();
    }

    void Update()
    {
        if (!isClapping) return;
        remainingTime -= Time.deltaTime;
        if (remainingTime <= 0 || CutIn.Active || !Input.GetKeyDown(KeyCode.Space)) return;
        claps++;
        board.Clap();
        MakingJam.Core.GameAudio.Play("s33_clap_" + Random.Range(1, 5), .45f);
    }

    public void StartClap(string result)
    {
        isClapping = true;
        performanceScore = Multiplier(result);
        claps = 0;
        remainingTime = ClapSeconds;
        board.Open(result, performanceScore);
    }

    public void EndClap()
    {
        isClapping = false;
        LastClaps = claps;
    }

    public void CalculateScore(int audience, float factor)
    {
        PlayerInfo.score += audience * BASE_APPLAUSE * performanceScore + clapBonusPoint * claps * factor;

        // 박수 유도 창이 없는 바나나 구출에 이전 판정·박수 수가 남지 않게 비운다.
        claps = 0;
        performanceScore = 1;

        UpdateUI();
    }

    float Multiplier(string result) =>
        result == RescueResult.Perfect ? performance[0] :
        result == RescueResult.Good ? performance[1] : performance[2];

    public void UpdateUI()
    {
        score_text.text = $"{(int)PlayerInfo.score} / {GoalScore:0}";
        score_slider.value = PlayerInfo.score / GoalScore;
    }

    void OnGUI()
    {
        if (isClapping) board.Draw(claps, remainingTime / ClapSeconds);
    }
}
