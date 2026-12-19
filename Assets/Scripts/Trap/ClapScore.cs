using MakingJam.NPC;
using System.Collections;
using System.Collections.Generic;
using System.Numerics;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public static class PlayerInfo
{
    public static float score;
}

public class ClapScore : MonoBehaviour
{
    [SerializeField] Transform police;

    [SerializeField] Transform quest;

    [SerializeField] float[] performance;

    [SerializeField] float BASE_APPLAUSE = 15;

    [SerializeField] float clapBonusPoint;

    [SerializeField] float repeatMinus;

    [SerializeField] float[] policeDistanceBonus;


    [SerializeField] TrapSolve[] traps;

    [SerializeField] Slider Timer;

    [SerializeField] TextMeshProUGUI count_text;

    [SerializeField] TextMeshProUGUI score_text;

    [SerializeField] Slider score_slider;

    private bool isClapping = false;

    private float performanceScore;

    private int claps;

    private float remainingTime;
    private float timeLimit = 2f;

    public NpcTeamBridge npc;


    private void Start()
    {
        PlayerInfo.score = 0;

        performanceScore = 1;

        UpdateUI();
    }

    private void Update()
    {
        if (!isClapping) return;

        remainingTime -= Time.deltaTime;

        Timer.value = remainingTime / timeLimit;

        if (Input.GetKeyDown(KeyCode.Space))
        {
            claps++;

            count_text.text = claps.ToString();
        }
    }

    public void StartClap(int id, string result)
    {
        isClapping = true;

        SetPerformanceScore(id, result);

        claps = 0;

        count_text.text = "0";

        remainingTime = timeLimit;
    }

    public void EndClap()
    {
        isClapping = false;
    }

    public void CalculateScore(int audience, float factor)
    {
        float score = audience * BASE_APPLAUSE * performanceScore + clapBonusPoint * claps * factor;

        Debug.Log(audience + " " + performanceScore + " " + claps + " " + factor);
        Debug.Log("Score: " + score);

        PlayerInfo.score += score;

        UpdateUI();
    }

    public void SetPerformanceScore(int id, string result)
    {
        if(result == "Perfect")
        {
            performanceScore = performance[0];
        }
        else if(result == "Good")
        {
            performanceScore = performance[1];
        }
        else
        {
            performanceScore = performance[2];
        }

        Debug.Log(result);

    }

    public void UpdateUI()
    {
        score_text.text = ((int)PlayerInfo.score).ToString() + " / 1000";

        score_slider.value = PlayerInfo.score / 1000;
    }
}
