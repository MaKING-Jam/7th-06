using MakingJam.NPC;
using System.Collections;
using System.Collections.Generic;
using System.Numerics;
using UnityEngine;

public static class PlayerInfo
{
    public static int score;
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

    private int trap_id;

    private bool isClapping = false;

    private float performanceScore;

    private int audience = 10;

    private int claps;

    private float time;

    private int[] repeatCount;


    private void Start()
    {
        PlayerInfo.score = 0;

        repeatCount = new int[traps.Length];

        performanceScore = 1;
    }

    private void Update()
    {
        if (!isClapping) return;

        if (Input.GetKeyDown(KeyCode.Space))
        {
            claps++;
        }
    }

    public void StartClap(int id, string result)
    {
        isClapping = true;

        SetPerformanceScore(id, result);

        claps = 0;
        time = 0f;
    }

    public void EndClap()
    {
        isClapping = false;

        time = 0f;
    }

    public void CalculateScore(int audience, float factor)
    {
        float score = audience * BASE_APPLAUSE * performanceScore + clapBonusPoint * claps * factor;

        Debug.Log("Score: " + score);
    }

    public void SetPerformanceScore(int id, string result)
    {
        repeatCount[id]++;

        trap_id = id;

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
}
