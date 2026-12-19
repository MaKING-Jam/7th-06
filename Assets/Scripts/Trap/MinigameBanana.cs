using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

public class MinigameBanana : MiniGame
{
    [SerializeField] private RectTransform shrinkingRing; // 시간에 따라 줄어드는 바깥쪽 링
    [SerializeField] private RectTransform targetRing;    // 중심에 고정된 목표 링
    [SerializeField] private Image shrinkingRingImage;    // 색상 피드백용 (선택 사항)

    [SerializeField] private float startScale = 2.5f;     // 바깥쪽 링 시작 크기
    [SerializeField] private float targetScale = 1.0f;    // 목표 링 크기 (targetRing에 자동 적용)
    [SerializeField] private float minScale = 0.2f;       // 이 크기까지 줄어들면 자동 실패
    [SerializeField] private float shrinkSpeed = 1.2f;    // 초당 줄어드는 속도

    [SerializeField] private float perfectTolerance = 0.08f; // 완벽 성공 오차
    [SerializeField] private float goodTolerance = 0.2f;     // 일반 성공 오차

    [SerializeField] GameObject Panel;


    private float currentScale;
    private bool isPlaying = false;

    private string result;

    public override void Cancel()
    {
        isPlaying = false;
        Panel.SetActive(false);
    }

    void Update()
    {
        if (!isPlaying) return;

        currentScale -= shrinkSpeed * Time.deltaTime;
        shrinkingRing.localScale = Vector3.one * currentScale;

        if (Input.GetKeyDown(KeyCode.Space))
        {
            CheckTiming();
            return;
        }

        if (currentScale <= minScale)
        {
            currentScale = minScale;
            shrinkingRing.localScale = Vector3.one * currentScale;
            EndGame(false, false);
        }
    }

    public override void StartGame()
    {
        currentScale = startScale;
        shrinkingRing.localScale = Vector3.one * startScale;
        targetRing.localScale = Vector3.one * targetScale;

        if (shrinkingRingImage != null)
            shrinkingRingImage.color = Color.white;

        isPlaying = true;

        Panel.SetActive(true);
    }

    private void CheckTiming()
    {
        float diff = Mathf.Abs(currentScale - targetScale);

        if (diff <= perfectTolerance)
        {
            EndGame(true, true);
        }
        else if (diff <= goodTolerance)
        {
            EndGame(true, false);
        }
        else
        {
            EndGame(false, false);
        }
    }

    private void EndGame(bool isSuccess, bool isPerfect)
    {
        if (isSuccess)
        {
            if (shrinkingRingImage != null)
                shrinkingRingImage.color = isPerfect ? Color.yellow : Color.green;

            if (isPerfect) result = "Perfect";
            else result = "Good";
        }
        else
        {
            if (shrinkingRingImage != null)
                shrinkingRingImage.color = Color.red;

            result = "Miss";
        }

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
