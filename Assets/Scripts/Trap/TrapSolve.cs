using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class TrapSolve : MonoBehaviour
{
    [SerializeField] TrapController trap;

    [SerializeField] GameObject miniGame;

    private bool isPlayingGame;

    private void Update()
    {
        if (trap.currentState != TrapController.state.Caught) return;
        if (!trap.isInteractable) return;
        if (isPlayingGame) return;

        if (Input.GetKeyDown(KeyCode.Space))
        {
            miniGame.GetComponent<MiniGame>().StartGame();

            isPlayingGame = true;
        }
    }
}
