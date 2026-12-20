using UnityEngine;

namespace MakingJam.NPC
{
    // 기획안 4장 수치표(2026-12-19 수정본). 프로토타입 px는 town_base.png 원본 픽셀과 같은 축척이다.
    // 맵 2172px = 36유닛이므로 1유닛 = 60.33px로 변환한다.
    public static class NpcTuning
    {
        public const float PixelsPerUnit = 2172f / 36f;
        public static float Px(float pixels) => pixels / PixelsPerUnit;

        // 시야
        public static readonly float ResidentRange = Px(190);
        public const float ResidentAngle = 60;
        public static readonly float OfficerRange = Px(230);
        public const float OfficerAngle = 72;

        // 이동 속도 (px/초 → 유닛/초)
        public static readonly float[] ResidentWalk = { Px(50), Px(57), Px(64), Px(71) };
        public static readonly float QuestWalk = Px(78);
        public static readonly float GatherSpeed = Px(85);
        public static readonly float ReportSpeed = Px(75);
        public static readonly float OfficerPatrol = Px(75);
        public static readonly float OfficerDispatch = Px(125);
        public static readonly float OfficerInvestigate = Px(55);
        public static readonly float PlayerWalk = Px(190);

        // 의심 (초당)
        public const float SetupGain = 130;
        public const float CleanupGain = 80;
        public const float OfficerGainScale = 3;
        public const float ResidentDecay = 12;
        // 다른 목격자가 신고하러 가는 동안 나머지 주민의 의심 상한
        public const float WitnessWaitCap = 99;
        public const float OfficerDecay = 8;
        public const float RepeatSuspicionStep = .5f;

        // 판정 범위
        public static readonly float TrapTrigger = Px(80);
        public static readonly float RescueRange = Px(110);
        public static readonly float CrowdRadius = Px(380);
        public static readonly float AudienceRadius = Px(150);
        public static readonly float CleanupRange = Px(60);
        // 정의로가 증거 위에 정확히 올라서야 발견한다(0.05유닛 ≈ 3px).
        public const float EvidenceFound = .05f;
        public static readonly float WitnessArrival = Px(30);
        public static readonly float OfficerPreempt = Px(30);
        public static readonly Vector2 OfficerSpotOffset = new Vector2(Px(40), -Px(40));
        // 구출한 순간 정의로와의 거리로 정하는 박수 배수(장치 4종 모두)
        public static readonly float OfficerNearDouble = Px(220);
        public static readonly float OfficerNearHalf = Px(450);
        public static readonly float MegaphoneRadius = Px(480);
        // 확성기: 호출된 주민마다 6초에 걸쳐 의심이 10~35 사이 무작위로 오르고,
        // 확성기만으로는 90을 넘지 않아 가득 차지(신고하지) 않는다.
        public const float MegaphoneResidentMin = 10;
        public const float MegaphoneResidentMax = 35;
        public const float MegaphoneSuspicionCap = 90;
        public const float MegaphoneOfficer = 15;

        // 시간
        public const float DispatchDelay = 1.5f;
        public const float OfficerPatrolPause = .5f;
        // 일반 주민이 경유점에서 멈춰 두리번거릴 확률과 시간
        public const float LookStopChance = .4f;
        public const float LookStopMin = 1;
        public const float LookStopMax = 2.5f;
        public const float OfficerRescueWait = 2;
        public const float PlayerRescueWait = 3;
        public const float DeviceCooldown = 20;
        public const float IncidentTimeout = 25;
        public const float EvidenceLifetime = 30;
        public const float CleanupSeconds = .8f;
        // 증거가 사고 지점에서 떨어지는 거리
        public static readonly float EvidenceMinOffset = Px(70);
        public static readonly float EvidenceMaxOffset = Px(140);
        public const float RetargetRatio = .85f;

        // 바나나 미끄러짐
        // 피해자는 200px, 부딪힌 주민은 충돌할 때마다 50px씩 줄어든 거리(최소 50px)를 이어서 미끄러진다.
        public static readonly float SlipSpeed = Px(300);
        public static readonly float SlipDistance = Px(200);
        public static readonly float BumpDistanceStep = Px(50);
        public static readonly float BumpMinDistance = Px(50);
        public static readonly float BumpRadius = Px(50);
        public static float BumpDistance(int combo) => Mathf.Max(BumpMinDistance, SlipDistance - BumpDistanceStep * combo);
        public const float StunSeconds = 5;
        public const int ComboPoints = 40;

        // 걸을 수 있는 영역 (맵 배경의 건물 아래부터 차도 위까지)
        public static readonly Rect Walkable = Rect.MinMaxRect(-17.4f, -3.85f, 17.4f, 3.55f);
        public static Vector2 ClampWalkable(Vector2 p) =>
            new Vector2(Mathf.Clamp(p.x, Walkable.xMin, Walkable.xMax), Mathf.Clamp(p.y, Walkable.yMin, Walkable.yMax));

        public static float RepeatFactor(int previousUses) => Mathf.Max(.4f, 1 - .2f * previousUses);

        public static float NearOfficerMultiplier(float officerDistance) =>
            officerDistance <= OfficerNearDouble ? 2 : officerDistance <= OfficerNearHalf ? 1.5f : 1;
    }
}
