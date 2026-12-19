using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TrapController : MonoBehaviour
{
    public enum state {Init, Installed, Caught, Solved}

    public GameObject Text_Space;

    public GameObject Slider;

    public state currentState;

    public bool isInteractable;
    public System.Func<MakingJam.NPC.NpcAgent, bool> TryCatchResident;

    private void Start()
    {
        currentState = state.Init;

        isInteractable = false;

        Text_Space.SetActive(false);

        Slider.SetActive(false);
    }

    public void CompleteState()
    {
        currentState++;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.gameObject.tag == "Player")
        {
            isInteractable = true;

            if(currentState == state.Init || currentState == state.Caught)
            {
                Text_Space.SetActive(true);
            }
        }

        else if(other.gameObject.tag == "NPC")
        {
            if(currentState == state.Installed && (TryCatchResident == null ||
                TryCatchResident(other.GetComponentInParent<MakingJam.NPC.NpcAgent>())))
            {
                CompleteState();

                Text_Space.SetActive(isInteractable);
            }
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.gameObject.tag == "Player")
        {
            isInteractable = false;

            if (Text_Space.activeSelf)
            {
                Text_Space.SetActive(false);
            }
        }
    }

}
