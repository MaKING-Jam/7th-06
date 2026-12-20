using TMPro;
using UnityEngine;
using UnityEngine.UI;

public static class PlayerInfo
{
    // 라운드마다 박수 1,000을 넘겨야 다음 라운드로 간다.
    public const float RoundGoal = 1000f;

    // 누적 박수
    public static float score;
    // 이번 라운드가 시작될 때의 누적 박수
    public static float roundBase;

    public static float RoundScore => score - roundBase;

    public static void Reset() => score = roundBase = 0;
}

// 박수 점수: 구출 직후 2초 동안 Space 연타(박수 유도)를 세고, 관객 수·판정 배수와 합쳐 점수를 더한다.
// 박수 유도 창 그리기는 ClapBoard가 맡는다.
public class ClapScore : MonoBehaviour
{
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
    int claps, shownScore = -1;

    // 마지막 박수 유도 창에서 친 횟수. 창이 닫힌 뒤 주민 머리 위 박수 연출 길이에 쓴다.
    public int LastClaps { get; private set; }

    void Start()
    {
        PlayerInfo.Reset();
        performanceScore = 1;
        UpdateUI();
    }

    void Update()
    {
        // 라운드가 바뀌면 이번 라운드 박수가 0부터 다시 센다.
        if ((int)PlayerInfo.RoundScore != shownScore) UpdateUI();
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

    // 점수판: 이번 라운드 박수 / 1000
    public void UpdateUI()
    {
        shownScore = (int)PlayerInfo.RoundScore;
        score_text.text = $"{shownScore} / {PlayerInfo.RoundGoal:0}";
        score_slider.value = PlayerInfo.RoundScore / PlayerInfo.RoundGoal;
        // 슬라이더 채움 이미지는 값이 0이어도 둥근 끝 너비만큼 남아 보이므로 0점일 때는 숨긴다.
        if (score_slider.fillRect) score_slider.fillRect.gameObject.SetActive(score_slider.value > 0);
    }

    void OnGUI()
    {
        if (isClapping) board.Draw(claps, remainingTime / ClapSeconds);
    }
}
