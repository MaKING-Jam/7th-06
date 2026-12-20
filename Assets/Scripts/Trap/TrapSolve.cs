using UnityEngine;

// 장치 구출: Space로 미니게임을 시작하고, 끝나면 2초 박수 유도(ClapStarted) → 장치 상태 갱신 → Finished.
public class TrapSolve : MonoBehaviour
{
    const float ClapSeconds = 2f;

    [SerializeField] TrapController trap;
    [SerializeField] GameObject miniGame;

    [SerializeField] ClapScore clapScore;

    [SerializeField] int trap_id;

    public System.Func<bool> CanStart;
    public System.Action<string> Graded;
    public System.Action<int, string> Finished;
    // 미니게임이 끝나고 박수 유도가 시작될 때
    public System.Action ClapStarted;

    MiniGame activeGame;
    float clapElapsed = -1f;
    string result;

    bool Clapping => clapElapsed >= 0f;

    public void Cancel()
    {
        if (!activeGame) return;
        var game = activeGame;
        activeGame = null;
        game.ResultShown -= OnResultShown;
        game.Finished -= OnFinished;
        game.Cancel();
    }

    void OnResultShown(string grade) => Graded?.Invoke(grade);

    void OnFinished(string grade)
    {
        Cancel();
        result = grade;
        clapScore.StartClap(grade);
        clapElapsed = 0f;
        ClapStarted?.Invoke();
    }

    void Update()
    {
        if (MakingJam.Player.PlayerSandbox.Paused) return;
        if (trap.currentState != TrapController.state.Caught || !trap.isInteractable || CutIn.Active) return;

        if (!Clapping)
        {
            if (Input.GetKeyDown(KeyCode.Space)) TryStartGame();
            return;
        }

        clapElapsed += Time.deltaTime;
        if (clapElapsed < ClapSeconds) return;
        clapElapsed = -1f;
        clapScore.EndClap();
        MakingJam.Core.GameAudio.Play("freesound_community-wolf-whistle-6777", .34f);
        trap.CompleteState();
        Finished?.Invoke(trap_id, result);
    }

    void TryStartGame()
    {
        // CanStart freezes the NPC simulation, so validate the game first.
        if (activeGame || !miniGame || !miniGame.TryGetComponent<MiniGame>(out var game)) return;
        if (CanStart != null && !CanStart()) return;

        activeGame = game;
        game.ResultShown += OnResultShown;
        game.Finished += OnFinished;
        game.StartGame();
    }
}
