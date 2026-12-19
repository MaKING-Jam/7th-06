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
    public abstract void StartGame();
    public event System.Action<string> Finished;

    public abstract void Cancel();

    public void Finish(string result)
    {
        Finished?.Invoke(result);
    }
}