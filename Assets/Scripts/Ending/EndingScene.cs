using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class EndingScene : MonoBehaviour
{
    [SerializeField] GameObject[] panels;

    [SerializeField] GameObject text_score;

    public void ShowEnding(int id)
    {
        panels[id].SetActive(true);

        text_score.GetComponentInChildren<TextMeshProUGUI>().text = ((int)PlayerInfo.score).ToString();
        text_score.SetActive(true);
    }

    public void HideEnding()
    {
        for(int i = 0; i < panels.Length; i++)
        {
            panels[i].SetActive(false);

            text_score.SetActive(false);
        }
    }
}
