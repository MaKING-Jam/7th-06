using UnityEngine;
using UnityEngine.UI;

public class TrapInstall : MonoBehaviour
{
    [SerializeField] TrapController trap;

    [SerializeField, Min(.01f)] float installSeconds = 2.6f;

    public System.Func<bool> Begin;
    public System.Action<bool> Finish;
    bool placing;
    Slider progress;
    float elapsed;
    public float Progress => placing ? Mathf.Clamp01(elapsed / installSeconds) : 0f;

    void Awake() => progress = trap.Slider.GetComponent<Slider>();

    public void Cancel()
    {
        if (!placing) return;
        placing = false;
        elapsed = progress.value = 0f;
        trap.Slider.SetActive(false);
        Finish?.Invoke(false);
    }

    private void Update()
    {
        if (MakingJam.Player.PlayerSandbox.Paused) return;
        if (trap.currentState != TrapController.state.Init || !trap.isInteractable ||
            Input.GetKeyDown(KeyCode.Escape) || !Input.GetKey(KeyCode.Space))
        {
            Cancel();
            return;
        }

        if (Input.GetKeyDown(KeyCode.Space))
        {
            if (Begin != null && !Begin()) return;
            placing = true;
            elapsed = progress.value = 0f;
            if (Begin == null) trap.Slider.SetActive(true);
        }
        else if (placing)
        {
            elapsed += Time.deltaTime;
            progress.normalizedValue = elapsed / installSeconds;
            if (elapsed >= installSeconds) CompleteInstall();
        }
    }

    void CompleteInstall()
    {
        Debug.Log("Install Completed");

        if(trap.Text_Space != null) trap.Text_Space.SetActive(false);

        trap.Slider.SetActive(false);

        placing = false;
        trap.CompleteState();
        Finish?.Invoke(true);
    }
}
