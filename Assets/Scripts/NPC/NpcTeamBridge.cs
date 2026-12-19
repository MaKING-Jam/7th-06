using UnityEngine;
#if MAKINGJAM_TEAM
using MakingJam.Core;
using MakingJam.Items;
using MakingJam.Player;
#endif

namespace MakingJam.NPC
{
    // Enable MAKINGJAM_TEAM once the player/core/megaphone branch is present.
    // The quest accepts input, then calls BeginSetup and CompleteSetup/CancelSetup.
    [RequireComponent(typeof(NpcDirector))]
    public sealed class NpcTeamBridge : MonoBehaviour
    {
#if MAKINGJAM_TEAM
        [SerializeField] GameManager game;
        [SerializeField] PlayerController player;
        [SerializeField] Megaphone megaphone;
        NpcDirector director;

        void OnEnable()
        {
            director = GetComponent<NpcDirector>();
            if (!game || !player)
            {
                director.enabled = false;
                Debug.LogError("Assign GameManager and PlayerController.", this);
                return;
            }
            director.Player = player.transform;
            game.RoundStarted += OnRound;
            game.GameEnded += StopRound;
            director.InstallationChanged += player.SetInstalling;
            if (megaphone) megaphone.Used += director.UseMegaphone;

            // Re-enabling the bridge mid-morning is not a new game.
            director.enabled = game.State == GameState.Playing;
            if (director.enabled)
            {
                director.SetAfternoon(game.CurrentRound == Round.Afternoon);
                if (director.Installing) player.SetInstalling(true);
            }
            else director.ResetRound();
        }

        void OnDisable()
        {
            if (game)
            {
                game.RoundStarted -= OnRound;
                game.GameEnded -= StopRound;
            }
            if (!director) return;
            if (megaphone) megaphone.Used -= director.UseMegaphone;
            director.CancelSetup();
            if (player) director.InstallationChanged -= player.SetInstalling;
            director.enabled = false;
        }

        void OnRound(Round round)
        {
            director.enabled = true;
            if (round == Round.Morning) director.ResetRound();
            else
            {
                // Match PlayerSandbox: release interrupted actions, not completed placements.
                director.CancelSetup();
                if (director.IncidentActive) director.EndIncident();
                director.SetAfternoon(round == Round.Afternoon);
            }
        }

        void StopRound()
        {
            director.ResetRound();
            director.enabled = false;
        }
#else
        void OnEnable() => Debug.LogWarning("NpcTeamBridge requires MAKINGJAM_TEAM and the player, core and item scripts.", this);
#endif
    }
}
