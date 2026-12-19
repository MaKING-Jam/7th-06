using UnityEngine;

public class TrapSolve : MonoBehaviour
{
    [SerializeField] TrapController trap;
    [SerializeField] GameObject miniGame;

    public System.Func<bool> CanStart;
    public System.Action<string> Finished;
    private MiniGame activeGame;

    public void Cancel()
    {
        if (!activeGame) return;
        var game = activeGame;
        activeGame = null;
        game.Finished -= OnFinished;
        game.Cancel();
    }

    void OnFinished(string result)
    {
        Cancel();
        if (trap.currentState == TrapController.state.Caught) trap.CompleteState();
        Finished?.Invoke(result);
    }

    private void Update()
    {
        if (trap.currentState != TrapController.state.Caught || !trap.isInteractable) return;
        if (Input.GetKeyDown(KeyCode.Space)) TryStartGame();
    }

    private void TryStartGame()
    {
        // CanStart freezes the NPC simulation, so validate the game first.
        if (activeGame || !miniGame || !miniGame.TryGetComponent<MiniGame>(out var game)) return;
        if (CanStart != null && !CanStart()) return;

        activeGame = game;
        game.Finished += OnFinished;
        game.StartGame();
    }
}
