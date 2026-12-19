using MakingJam.Player;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class TrapInstall : MonoBehaviour
{
    [SerializeField] TrapController trap;

    [SerializeField] float gage_speed;

    public System.Func<bool> Begin;
    public System.Action<bool> Finish;
    bool placing;

    public void Cancel()
    {
        if (!placing) return;
        placing = false;
        gage = 0f;
        trap.Slider.SetActive(false);
        Finish?.Invoke(false);
    }

    private float gage;
    private float gage_max = 1f;

    private void Start()
    {
        Init();
    }

    public void Init()
    {
        gage = 0f;
    }

    private void Update()
    {
        if (trap.currentState != TrapController.state.Init || !trap.isInteractable ||
            Input.GetKeyDown(KeyCode.Escape))
        {
            Cancel();
            return;
        }

        if (Input.GetKeyDown(KeyCode.Space))
        {
            if (Begin != null && !Begin()) return;
            placing = true;
            trap.Slider.SetActive(true);
        }

        else if (placing && Input.GetKey(KeyCode.Space))
        {
            gage += Time.deltaTime * gage_speed / 100f;

            if (gage >= gage_max) CompleteInstall();

            trap.Slider.GetComponent<Slider>().value = gage;
        }

        else if (Input.GetKeyUp(KeyCode.Space))
        {
            Cancel();
        }
    }

    void CompleteInstall()
    {
        Debug.Log("Install Completed");

        trap.Text_Space.SetActive(false);

        trap.Slider.SetActive(false);

        gage = 0f;

        placing = false;
        trap.CompleteState();
        Finish?.Invoke(true);
    }
}
