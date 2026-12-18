using MakingJam.Player;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class TrapInstall : MonoBehaviour
{
    [SerializeField] TrapController trap;

    [SerializeField] float gage_speed;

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
        if (trap.currentState != TrapController.state.Init) return;
        if (!trap.isInteractable) return;

        if (Input.GetKeyDown(KeyCode.Space))
        {
            trap.Slider.SetActive(true);
        }

        else if (Input.GetKey(KeyCode.Space))
        {
            gage += Time.deltaTime * gage_speed / 100f;

            if (gage >= gage_max) CompleteInstall();

            trap.Slider.GetComponent<Slider>().value = gage;
        }

        else if (Input.GetKeyUp(KeyCode.Space))
        {
            gage = 0f;

            trap.Slider.GetComponent<Slider>().value = gage;

            trap.Slider.SetActive(false);
        }
    }

    void CompleteInstall()
    {
        Debug.Log("Install Completed");

        trap.Text_Space.SetActive(false);

        trap.Slider.SetActive(false);

        gage = 0f;

        trap.CompleteState();
    }
}
