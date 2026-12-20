using UnityEngine;

public class TrapSolve : MonoBehaviour
{
    [SerializeField] TrapController trap;
    [SerializeField] GameObject miniGame;

    [SerializeField] GameObject Panel_Clap;

    [SerializeField] ClapScore clapScore;

    [SerializeField] int trap_id;

    public System.Func<bool> CanStart;
    public System.Action<int, string> Finished;
    private MiniGame activeGame;

    private float clappingTime = -2f;

    private string result;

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

        clapScore.StartClap(trap_id, result);

        this.result = result;
        Panel_Clap.SetActive(true);
        clappingTime = 0f;

    }

    private void Update()
    {
        if (trap.currentState != TrapController.state.Caught || !trap.isInteractable) return;
        if (Input.GetKeyDown(KeyCode.Space)) TryStartGame();

        if(clappingTime >= 0f)
        {
            clappingTime += Time.deltaTime;

            if(clappingTime >= 2f)
            {
                clappingTime = -2f;

                Panel_Clap.SetActive(false);

                if (trap.currentState == TrapController.state.Caught) trap.CompleteState();
                Finished?.Invoke(trap_id, result);

                clapScore.EndClap();
            }
        }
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
