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
// 점수 = 관객 수 × 기본 박수 × 판정 배수 × (1 + 선동 보너스) × 상황 배수(정의로 근처·반복 페널티)
// 박수 유도 창 그리기는 ClapBoard가 맡는다.
public class ClapScore : MonoBehaviour
{
    const float ClapSeconds = 2f;
    // 선동 보너스 상한 (+50%)
    const float MaxClapBonus = .5f;

    // 판정 배수: [0] Perfect, [1] Good, [2] Miss
    [SerializeField] float[] performance;

    [SerializeField] float BASE_APPLAUSE = 15;

    // 박수 유도 한 번당 선동 보너스 비율 (0.05 = 5%)
    [SerializeField] float clapBonusPoint;

    [SerializeField] TextMeshProUGUI score_text;

    [SerializeField] Slider score_slider;

    readonly ClapBoard board = new ClapBoard();
    bool isClapping;
    float performanceScore = 1, remainingTime;
    int claps, shownScore, targetScore, startScore;
    const float CountSeconds = .5f;
    float countElapsed;
    bool showingChallenge;

    // 마지막 박수 유도 창에서 친 횟수. 창이 닫힌 뒤 주민 머리 위 박수 연출 길이에 쓴다.
    public int LastClaps { get; private set; }

    void Start()
    {
        PlayerInfo.Reset();
        performanceScore = 1;
        ShowImmediately(ShownValue);
    }

    void Update()
    {
        if (MakingJam.Player.PlayerSandbox.Paused) return;
        // 라운드가 바뀌면 이번 라운드 박수가 0부터 다시 센다. 챌린지 모드는 누적 박수를 그대로 센다.
        if (ShownValue != targetScore || Challenge != showingChallenge) UpdateUI();
        if (shownScore != targetScore)
        {
            countElapsed += Time.deltaTime;
            float t = Mathf.Clamp01(countElapsed / CountSeconds);
            float eased = t * (2f - t);
            int next = t >= 1f ? targetScore : startScore + Mathf.FloorToInt((targetScore - startScore) * eased);
            if (next != shownScore) DrawScore(next);
        }
        if (!isClapping) return;
        remainingTime -= Time.deltaTime;
        if (remainingTime <= 0 || CutIn.Active || !Input.GetKeyDown(KeyCode.Space)) return;
        claps++;
        board.Clap();
        MakingJam.Core.GameAudio.Play("s33_clap_1", .45f);
    }

    public void StartClap(string result)
    {
        isClapping = true;
        performanceScore = Multiplier(result);
        claps = 0;
        remainingTime = ClapSeconds;
        board.Open(result, performanceScore);
    }

    public bool ClapComplete => isClapping && remainingTime <= 0;

    public void CancelClap()
    {
        isClapping = false;
        claps = 0;
        performanceScore = 1;
    }

    public void EndClap()
    {
        isClapping = false;
        LastClaps = claps;
        MakingJam.Core.GameAudio.Play("freesound_community-wolf-whistle-6777", .34f);
    }

    float ClapBonus => Mathf.Min(MaxClapBonus, claps * clapBonusPoint);

    // factor: 정의로 근처 배수 × 같은 수법 반복 페널티. 정의로가 구하면 0이라 점수가 없다.
    // 반환값: 이번에 더한 박수 (들키면 되돌리기 위해 사고별로 기억해 둔다)
    public int CalculateScore(int audience, float factor)
    {
        int gain = Mathf.RoundToInt(audience * BASE_APPLAUSE * performanceScore * (1 + ClapBonus) * factor);
        PlayerInfo.score += gain;

        // 다음 구출에 이전 판정과 선동 횟수가 남지 않게 비운다.
        claps = 0;
        performanceScore = 1;

        UpdateUI();
        return gain;
    }

    // 바나나 연쇄 충돌 콤보처럼 관객과 상관없이 바로 더하는 박수
    public void AddPoints(int points)
    {
        PlayerInfo.score += points;
        UpdateUI();
    }

    // 들킨 사고로 받은 박수를 0점 처리한다. 누적 박수는 0 아래로 내려가지 않는다.
    public void RemovePoints(int points)
    {
        PlayerInfo.score = Mathf.Max(0, PlayerInfo.score - points);
        UpdateUI();
    }

    float Multiplier(string result) =>
        result == RescueResult.Perfect ? performance[0] :
        result == RescueResult.Good ? performance[1] : performance[2];

    static bool Challenge => MakingJam.Core.GameManager.CurrentMode == MakingJam.Core.GameMode.Challenge;
    int ShownValue => Challenge ? (int)PlayerInfo.score : (int)PlayerInfo.RoundScore;

    // 점수판: 이번 라운드 박수 / 1000
    // 챌린지 모드: 목표 없이 누적 박수만 보이고, 게이지는 노란색으로 가득 채워 둔다.
    public void UpdateUI()
    {
        int value = ShownValue;
        if (value < targetScore || Challenge != showingChallenge)
        {
            ShowImmediately(value);
            return;
        }
        if (value == targetScore) return;

        // 연속 득점은 현재 표시값에서 이어간다. 실제 박수와 라운드 판정은 지연하지 않는다.
        startScore = shownScore;
        targetScore = value;
        countElapsed = 0;
    }

    void ShowImmediately(int value)
    {
        showingChallenge = Challenge;
        targetScore = value;
        DrawScore(value);
    }

    void DrawScore(int value)
    {
        shownScore = value;
        if (Challenge)
        {
            score_text.text = $"{shownScore:N0}";
            score_slider.value = 1;
        }
        else
        {
            score_text.text = $"{shownScore} / {PlayerInfo.RoundGoal:0}";
            score_slider.value = shownScore / PlayerInfo.RoundGoal;
        }
        // 슬라이더 채움 이미지는 값이 0이어도 둥근 끝 너비만큼 남아 보이므로 0점일 때는 숨긴다.
        if (score_slider.fillRect) score_slider.fillRect.gameObject.SetActive(score_slider.value > 0);
    }

    public void ShowScore(bool visible) => score_text.transform.parent.gameObject.SetActive(visible);

    void OnGUI()
    {
        if (isClapping) board.Draw(claps, remainingTime / ClapSeconds, ClapBonus);
    }
}
