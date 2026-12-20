using MakingJam.NPC;
using UnityEngine;

// 풍선 잡기: Space를 누르고 있으면 손이 올라가고, 손이 풍선 높이에 왔을 때 떼면 잡는다.
// 프로토타입 규칙: 시작 전 잠깐 준비 시간, 놓치면 한 번 더 기회(두 번째는 최고 Good), 풍선이 화면 위로 나가면 Miss.
// 높이는 0(바닥)~1(꼭대기). 판 그리기는 MinigameBalloon.Board.cs
public partial class MinigameBalloon : MiniGame
{
    [SerializeField] private float balloonStart = 0.2f;
    [SerializeField] private float autoSpeed = 0.2f;
    [SerializeField] private float playerSpeed = 0.85f;
    // 손과 풍선 높이 차이: [0] 이하면 Perfect, [1] 이하면 Good
    [SerializeField] private float[] successTolerance = { 0.06f, 0.14f };

    const float ReadySeconds = .35f;
    const float HandDropSpeed = 2.5f;
    const float BobAmount = .04f;
    const float EscapeHeight = 1.08f;
    const int Retries = 1;

    bool isPlaying, holding;
    int tries;
    float readyLeft, rise, bobPhase, handHeight;
    string result;
    AudioSource reach;

    void Awake()
    {
        reach = gameObject.AddComponent<AudioSource>();
        reach.playOnAwake = false;
        reach.volume = .28f;
        reach.clip = Resources.Load<AudioClip>("GameAudio/floraphonic-cartoon-slide-whistle-up-1-176649");
    }

    // 위아래로 살랑이는 실제 풍선 높이
    float BalloonHeight => rise + Mathf.Sin(bobPhase * 3) * BobAmount;
    bool Ready => readyLeft <= 0;

    protected override NpcQuest Quest => NpcQuest.Balloon;

    public override void StartGame()
    {
        rise = balloonStart;
        handHeight = 0f;
        readyLeft = ReadySeconds;
        bobPhase = Random.value * 6f;
        holding = false;
        tries = 0;
        result = null;
        isPlaying = true;
        OpenBoard();
    }

    public override void Cancel()
    {
        isPlaying = false;
        if (reach) reach.Stop();
        CloseBoard();
    }

    void Update()
    {
        if (MakingJam.Player.PlayerSandbox.Paused) return;
        if (!isPlaying) return;

        bobPhase += Time.deltaTime;
        if (!Ready) readyLeft -= Time.deltaTime;
        else rise += autoSpeed * Time.deltaTime;

        if (!holding)
        {
            handHeight = Mathf.Max(0, handHeight - HandDropSpeed * Time.deltaTime);
            holding = Ready && Input.GetKeyDown(KeyCode.Space);
            if (holding && reach.clip) reach.Play();
        }
        else if (Input.GetKey(KeyCode.Space)) handHeight = Mathf.Min(1, handHeight + playerSpeed * Time.deltaTime);
        else Release();

        if (isPlaying && BalloonHeight > EscapeHeight) EndGame(RescueResult.Miss);
    }

    void Release()
    {
        holding = false;
        reach.Stop();
        string grade = Grade(Mathf.Abs(handHeight - BalloonHeight));
        if (grade == RescueResult.Miss && tries < Retries)
        {
            tries++;
            Flash();
            return;
        }
        // 두 번째 기회에 잡으면 Perfect가 아니라 Good
        EndGame(grade == RescueResult.Perfect && tries > 0 ? RescueResult.Good : grade);
    }

    string Grade(float gap) =>
        gap <= successTolerance[0] ? RescueResult.Perfect :
        gap <= successTolerance[1] ? RescueResult.Good : RescueResult.Miss;

    void EndGame(string grade)
    {
        isPlaying = false;
        holding = false;
        reach.Stop();
        result = grade;
        if (grade == RescueResult.Miss) Flash();
        else MakingJam.Core.GameAudio.Play("s28_tap_1", .3f);
        Conclude(grade);
    }
}
