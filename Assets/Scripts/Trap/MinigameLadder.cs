using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class MinigameLadder : MiniGame
{
    [SerializeField] private float timeLimit = 1.2f;

    [SerializeField] private Sprite[] arrow_sprites;

    [SerializeField] private Image[] arrows;

    [SerializeField] GameObject Panel;

    [SerializeField] Slider Timer;

    private readonly KeyCode[] arrowPool = {
        KeyCode.UpArrow,
        KeyCode.DownArrow,
        KeyCode.LeftArrow,
        KeyCode.RightArrow
    };

    private List<KeyCode> targetSequence = new List<KeyCode>();
    private int currentIndex = 0;
    private float remainingTime = 0f;

    private float totalTime = 0f;

    private bool isPlaying = false;

    private int miss_count = 0;

    private string result;

    public override void Cancel()
    {
        isPlaying = false;
        Panel.SetActive(false);
    }


    void Update()
    {
        if (!isPlaying) return;

        remainingTime -= Time.deltaTime;
        totalTime += Time.deltaTime;

        if (remainingTime <= 0f)
        {
            miss_count++;

            UpdateSequenceUI(currentIndex, false);

            currentIndex++;

            if (currentIndex >= targetSequence.Count)
            {
                EndGame();
            }

            remainingTime = timeLimit;
            return;
        }

        foreach (KeyCode key in arrowPool)
        {
            if (Input.GetKeyDown(key))
            {
                CheckInput(key);
                break;
            }
        }


        Timer.value = remainingTime / timeLimit;
    }

    public override void StartGame()
    {
        targetSequence.Clear();
        currentIndex = 0;
        remainingTime = timeLimit;
        totalTime = 0f;
        isPlaying = true;
        miss_count = 0;

        for (int i = 0; i < 4; i++)
        {
            KeyCode randomKey = arrowPool[Random.Range(0, arrowPool.Length)];
            targetSequence.Add(randomKey);
        }

        InitSequenceUI();

        Panel.SetActive(true);
    }

    private void CheckInput(KeyCode pressedKey)
    {
        if (pressedKey == targetSequence[currentIndex])
        {
            UpdateSequenceUI(currentIndex, true);
        }
        else
        {
            miss_count++;

            UpdateSequenceUI(currentIndex, false);
        }

        currentIndex++;

        if (currentIndex >= targetSequence.Count)
        {
            EndGame();
        }
    }

    public void EndGame()
    {
        isPlaying = false;

        if(miss_count <=1 && totalTime <= 3.6f)
        {
            result = "Perfect";
        }
        else if(miss_count <= 1)
        {
            result = "Good";
        }
        else
        {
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

    private void InitSequenceUI()
    {
        for(int i = 0; i < targetSequence.Count; i++)
        {
            arrows[i].sprite = arrow_sprites[GetKeyCodeID(targetSequence[i])];
            arrows[i].color = Color.white;
        }
    }

    private int GetKeyCodeID(KeyCode key)
    {
        int i;
        for(i = 0; i < arrowPool.Length; i++)
        {
            if (key == arrowPool[i]) return i;
        }

        return -1;
    }

    private void UpdateSequenceUI(int id, bool isSuccess)
    {
        if (isSuccess)
        {
            arrows[id].color = new Color(70 / 255f, 221 / 255f, 176 / 255f);
        }

        else
        {
            arrows[id].color = new Color(246 / 255f, 70 / 255f, 84 / 255f);
        }
    }
}
