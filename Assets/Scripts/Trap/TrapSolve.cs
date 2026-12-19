using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class TrapSolve : MonoBehaviour
{
    [SerializeField] TrapController trap;

    [SerializeField] GameObject miniGame;

    public System.Func<bool> CanStart;
    public System.Action<bool> Finished;
    private bool isPlayingGame;
    public void Cancel()
    {
        if (!isPlayingGame) return;
        isPlayingGame = false;
        var cat = miniGame.GetComponent<MinigameCat>();
        if (!cat) return;
        cat.Finished -= OnFinished;
        cat.Cancel();
    }

    void OnFinished(bool success)
    {
        Cancel();
        Finished?.Invoke(success);
    }

    private void Update()
    {
        if (trap.currentState != TrapController.state.Caught) return;
        if (!trap.isInteractable) return;
        if (isPlayingGame) return;

        if (Input.GetKeyDown(KeyCode.Space))
        {
            if (CanStart != null && !CanStart()) return;
            var cat = miniGame.GetComponent<MinigameCat>();
            if (cat) cat.Finished += OnFinished;
            miniGame.GetComponent<MiniGame>().StartGame();

            isPlayingGame = true;
        }
    }
}
