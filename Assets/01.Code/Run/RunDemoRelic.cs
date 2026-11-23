using System;

namespace Code.Run
{
    /// <summary>시연 런 유물(2026-11-11 사용자 결정, 시연 런 기획 "지도와 경제"). 런 동안 유지한다. 저장 값이므로 번호를 바꾸지 않는다.</summary>
    [Flags]
    public enum RunDemoRelic
    {
        None = 0,

        /// <summary>빠른 태엽: 함정 충전 4초 → 3.5초(2026-11-23 3초에서 바꿈).</summary>
        QuickTrap = 1,

        /// <summary>두꺼운 뼈: 모든 부하 최대 체력 +4.</summary>
        ThickBones = 2,

        /// <summary>마력 결정: 마력 용량 +1(상인의 용량 구매와 따로 쌓인다), 함정 피해 +2(2026-11-23 더함).</summary>
        ManaCrystal = 4,

        /// <summary>
        /// 당번표: 부하가 있는 켜진 방이 더 잘 돈다(방 담당 보너스 <see cref="RunBattleSettings.RoomStaffing"/>를 켬, 2026-11-23 제안 값).
        /// FTL 승무원이 시스템을 맡으면 보너스를 받는 것과 같다. 예전 "무거운 자물쇠"(도적 운반 절반)는 승리를 바꾸지 못하고
        /// 금화만 약 19 지켜 40금화 값도 못 해 바꿨다. 저장 번호 8은 그대로다.
        /// </summary>
        DutyRoster = 8,

        /// <summary>
        /// 넓은 덫: 함정이 함정 방과 이어진 복도의 적도 친다(2026-11-23 제안 값).
        /// 경보 종(예고 +1.5초) → 예열 부싯돌(단계가 쌓인 채 시작) → 넓은 덫. 앞의 둘은 48판에서 효과가 없었다.
        /// </summary>
        WideSnare = 16,

        /// <summary>
        /// 수리 망치: 방어에 이기면 시스템 방(함정·샘·문 제어실)이 모두 고쳐진다(2026-11-22 제안 값).
        /// 처음의 "수리 속도 2배"는 48판에서 효과가 없어 바꿨다.
        /// </summary>
        MendingHammer = 32,

        All = QuickTrap | ThickBones | ManaCrystal | DutyRoster | WideSnare | MendingHammer,
    }
}
