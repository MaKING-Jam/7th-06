using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TrapController : MonoBehaviour
{
    public enum state {Init, Installed, Caught, Solved}

    public GameObject Text_Space;

    public GameObject Slider;

    [SerializeField] private float rescue_cooltime = 20f;
    [SerializeField] private float norescue_cooltime = 25f;

    float time;

    public state currentState;

    public bool isInteractable;
    public System.Func<MakingJam.NPC.NpcAgent, bool> TryCatchResident;

    private void Start()
    {
        currentState = state.Init;

        isInteractable = false;

        if(Text_Space != null) Text_Space.SetActive(false);

        Slider.SetActive(false);
    }

    private void Update()
    {
        if (MakingJam.Player.PlayerSandbox.Paused) return;
        // NpcTeamBridge owns incident and evidence timers while connected.
        if (TryCatchResident != null) return;

        if(currentState == state.Caught)
        {
            time += Time.deltaTime;

            if (time >= norescue_cooltime) currentState = state.Init;
        }
        else if (currentState == state.Solved)
        {
            time += Time.deltaTime;

            if(time >= rescue_cooltime) currentState = state.Init;
        }
    }

    public void CompleteState()
    {
        currentState++;

        time = 0f;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.gameObject.tag == "Player")
        {
            isInteractable = true;

            if(currentState == state.Init || currentState == state.Caught)
            {
                if (TryCatchResident == null && Text_Space != null) Text_Space.SetActive(true);
            }
        }

        else if(other.gameObject.tag == "NPC")
        {
            if(currentState == state.Installed && (TryCatchResident == null ||
                TryCatchResident(other.GetComponentInParent<MakingJam.NPC.NpcAgent>())))
            {
                CompleteState();

                if (TryCatchResident == null && Text_Space != null) Text_Space.SetActive(isInteractable);
            }
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.gameObject.tag == "Player")
        {
            isInteractable = false;

            if (Text_Space != null && Text_Space.activeSelf)
            {
                Text_Space.SetActive(false);
            }
        }
    }

}
