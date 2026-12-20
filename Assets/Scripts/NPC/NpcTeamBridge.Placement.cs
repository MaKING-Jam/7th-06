using MakingJam.Core;
using UnityEngine;

namespace MakingJam.NPC
{
    public sealed partial class NpcTeamBridge
    {
        bool TryPlace(NpcQuest quest)
        {
            if (!Playing || !player.CanAct || solving.HasValue || cleaning.HasValue) return false;
            var slot = slots[(int)quest];
            if (slot.Phase == Phase.Evidence) { Notify("증거부터 치워야 해요"); return false; }
            if (quest != NpcQuest.Banana && SpaceTarget() != quest) return false;
            bool relocate = quest == NpcQuest.Banana && slot.Phase == Phase.Placed && director.TrapArmed;
            if (slot.Phase != Phase.Idle && !relocate) return false;
            float wait = slot.ReadyAt - director.Now;
            if (wait > 0) { Notify($"다시 쓰려면 {Mathf.CeilToInt(wait)}초"); return false; }
            if (!director.BeginSetup(quest)) return false;
            GameAudio.Play("freesound_community-086374_shaken-bush-40116", .35f);
            return true;
        }

        void OnBanana(Vector2 position)
        {
            var slot = slots[(int)NpcQuest.Banana];
            if (!Playing || (slot.Phase != Phase.Idle && slot.Phase != Phase.Placed)) return;
            resumeBanana = player.HasMoveInput;
            if (resumeBanana) return;
            if (!TryPlace(NpcQuest.Banana)) return;
            // 재설치가 끝날 때까지 기존 위치의 표시와 주민 판정을 유지한다.
            bananaPreview = position;
            startedAt = Time.time;
            placingBanana = true;
        }

        void UpdateBanana()
        {
            bool held = Input.GetKey(player.BananaKey) && !Input.GetKeyDown(KeyCode.Escape);
            var slot = slots[(int)NpcQuest.Banana];
            bool usable = slot.Phase == Phase.Idle || slot.Phase == Phase.Placed;
            if (resumeBanana)
            {
                if (!held || !usable) resumeBanana = false;
                else if (!player.HasMoveInput && player.CanAct) OnBanana(player.transform.position);
                return;
            }

            // 이동과 완료가 같은 프레임에 들어오면 취소가 우선이다.
            if (!held || player.HasMoveInput || !usable)
            {
                placingBanana = false;
                resumeBanana = held && usable;
                director.CancelSetup();
            }
            else if (Time.time - startedAt >= BananaSeconds)
            {
                placingBanana = false;
                FinishPlacement(NpcQuest.Banana, bananaPreview, true);
            }
        }

        void FinishPlacement(NpcQuest quest, Vector2 position, bool success)
        {
            if (!success) { director.CancelSetup(); return; }
            var slot = slots[(int)quest];
            director.CompleteSetup();
            GameAudio.Play(quest == NpcQuest.Banana ? "floraphonic-slime-squish-5-218569" : "s14_armed_1");
            slot.Phase = Phase.Placed;
            slot.Site = position;
            if (quest == NpcQuest.Banana) director.ArmTrap(position);
            else
            {
                // 설치 때 누르던 Space로 다른 행동이 바로 시작되지 않게 한다.
                waitForSpaceRelease = true;
                director.PrioritizeStop((int)quest - 1);
            }
            Show($"{DeviceNames[(int)quest]} 설치 완료");
        }

        bool TryCatch(int i, NpcAgent actor)
        {
            var quest = (NpcQuest)(i + 1);
            var slot = slots[(int)quest];
            if (!Playing || slot.Phase != Phase.Placed || actor.Brain.State != NpcState.Patrol) return false;
            return director.BeginIncident(quest, slot.Site, actor) != null;
        }

        void OnVisit(int index, NpcAgent actor)
        {
            var trap = traps[index];
            if (!trap || trap.currentState != TrapController.state.Installed || !TryCatch(index, actor)) return;
            trap.CompleteState();
        }

        void OnBananaHit(NpcAgent victim)
        {
            if (placingBanana) director.CancelSetup();
            placingBanana = resumeBanana = false;
            slots[(int)NpcQuest.Banana].Phase = Phase.Slipping;
            slots[(int)NpcQuest.Banana].Points = 0;
            GameAudio.Play("universfield-whistle-slide-down-03-352451");
            Show("주민이 바나나를 밟았다!");
        }

        string comboMessage;
        float comboUntil;

        void OnCombo(int combo, int points)
        {
            comboMessage = $"바나나 콤보 {combo}!  +{points}";
            comboUntil = Time.time + 1.9f;
            clap.AddPoints(points);
            slots[(int)NpcQuest.Banana].Points += points;
            ComboScored?.Invoke(combo, points);
        }
    }
}
