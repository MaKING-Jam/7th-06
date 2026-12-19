using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class MinigameCat : MiniGame
{
    [SerializeField] float down_speed;

    [SerializeField] float up_speed;

    [SerializeField] float time_limit;

    [SerializeField] GameObject Slider;

    [SerializeField] Slider Timer;

    private float gauge;
    private float gauge_max = 1f;

    private float remainingTime;

    public override void Cancel()
    {
        isGameActive = false;
        Slider.SetActive(false);
    }
    private bool isGameActive;

    private void Start()
    {
        Slider.SetActive(false);
    }


    private void Update()
    {
        if (!isGameActive) return;

        remainingTime -= Time.deltaTime;
        if (remainingTime <= 0f)
        {
            remainingTime = 0f;
            EndGame();
            return;
        }

        gauge -= down_speed * Time.deltaTime / 100f;
        if (gauge < 0f) gauge = 0f;

        if (Input.GetKeyDown(KeyCode.Space))
        {
            gauge += up_speed / 100f;

            if (gauge >= gauge_max)
            {
                gauge = gauge_max;
                EndGame();
            }
        }

        Slider.GetComponentInChildren<Slider>().value = gauge;

        Timer.value = remainingTime / time_limit;
    }

    public override void StartGame()
    {
        gauge = 0f;

        remainingTime = time_limit;

        isGameActive = true;

        Slider.SetActive(true);
    }

    public void EndGame()
    {
        isGameActive = false;

        if (time_limit - remainingTime <= 2.6f )
        {
            Debug.Log("Perfect Rescue!");
            Finish("Perfect");
        }
        else if (gauge < gauge_max)
        {
            Debug.Log("Good");
            Finish("Good");
        }
        else
        {
            Debug.Log("Miss");
            Finish("Miss");
        }

        Slider.SetActive(false);
    }
}
