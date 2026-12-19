using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public interface IMiniGame
{
    void StartGame();

    void Cancel();
}

public abstract class MiniGame: MonoBehaviour, IMiniGame
{
    public GameObject Panel_Perfect;
    public GameObject Panel_Good;

    public GameObject Panel_Miss;

    public Sprite perfect_img;

    public abstract void StartGame();
    public event System.Action<string> Finished;

    public abstract void Cancel();

    public void Finish(string result)
    {
        Finished?.Invoke(result);
    }

    public void ShowCutScene(string result)
    {
        Debug.Log(result);

        if(result == "Perfect")
        {
            Panel_Perfect.SetActive(true);
        }
        else if(result == "Good")
        {
            Panel_Good.SetActive(true);
        }
        else
        {
            Panel_Miss.SetActive(true);
        }
    }

    public void HideCutScene()
    {
        Panel_Perfect.SetActive(false);
        Panel_Good.SetActive(false);
        Panel_Miss.SetActive(false);
    }
}