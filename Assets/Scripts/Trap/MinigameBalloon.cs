using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class MinigameBalloon : MiniGame
{
    [SerializeField] private Slider Slider_Balloon;
    [SerializeField] private Slider Slider_Hand;

    [SerializeField] private float autoSpeed = 0.2f;
    [SerializeField] private float playerSpeed = 0.85f;
    [SerializeField] private float[] successTolerance;

    [SerializeField] GameObject Panel;

    private int startFrame;
    private bool isPlaying = false;
    private bool hasStartedCharging = false;

    private string result;

    public override void Cancel()
    {
        isPlaying = false;
        Panel.SetActive(false);
    }

    void Update()
    {
        if (!isPlaying || Time.frameCount == startFrame) return;

        Slider_Balloon.value += autoSpeed * Time.deltaTime;

        if (Slider_Balloon.value >= Slider_Balloon.maxValue)
        {
            Slider_Balloon.value = Slider_Balloon.maxValue;
            result = "Miss";

            EndGame();

            return;
        }

        if(hasStartedCharging) Slider_Hand.value += playerSpeed * Time.deltaTime;

        if (!hasStartedCharging && Input.GetKeyDown(KeyCode.Space))
        {
            hasStartedCharging = true;
        }

        if (hasStartedCharging && Input.GetKeyUp(KeyCode.Space))
        {
            float diff = Mathf.Abs(Slider_Balloon.value - Slider_Hand.value);

            if (diff <= successTolerance[0])
            {
                result = "Perfect";
            }
            else if (diff <= successTolerance[1])
            {
                result = "Good";
            }
            else
            {
                result = "Miss";
            }

            EndGame();

            hasStartedCharging = false;
        }
    }

    public override void StartGame()
    {
        Slider_Balloon.value = Slider_Balloon.minValue;
        Slider_Hand.value = Slider_Hand.minValue;
        hasStartedCharging = false;
        startFrame = Time.frameCount;
        isPlaying = true;

        Panel.SetActive(true);
    }

    private void EndGame()
    {
        isPlaying = false;

        Debug.Log(result);

        Panel.SetActive(false);

        StartCoroutine(ShowResult());
    }

    IEnumerator ShowResult()
    {
        ShowCutScene(result);

        yield return new WaitForSeconds(1.5f);

        HideCutScene();

        Finish(result);
    }
}
