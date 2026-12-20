using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EndingScene : MonoBehaviour
{
    [SerializeField] GameObject[] panels;

    public void ShowEnding(int id)
    {
        panels[id].SetActive(true);
    }

    public void HideEnding()
    {
        for(int i = 0; i < panels.Length; i++)
        {
            panels[i].SetActive(false);
        }
    }
}
