namespace Code.Run
{
    /// <summary>앞의 세 종류와 방 공격 시작·문 앞은 자동 멈춤, 나머지는 알림이다.</summary>
    public enum RunCrisisKind
    {
        Telegraph = 0,
        RoomBroken = 1,
        ThiefAtVault = 2,
        LowHealth = 3,
        HeartEntered = 4,

        /// <summary>방을 노리는 적(궁수·마법사)이 목표 방을 치기 시작했다(2026-11-11 사용자 결정, 자동 멈춤).</summary>
        RoomUnderAttack = 5,

        /// <summary>적이 치유 샘·금고로 가는 잠긴 문을 치기 시작했다(2026-11-11 사용자 결정, 자동 멈춤). Sequence는 문 번호다.</summary>
        DoorUnderAttack = 6,

        /// <summary>심장 침투 적이 곧 나타난다(2026-11-23, 알림만). Room은 나타날 방이다.</summary>
        InfiltrationWarning = 7,

        /// <summary>저체력 자동 후퇴로 함정 방·문 제어실을 맡을 부하가 없어졌다(2026-11-30 사용자 결정 "Add alert C", 알림만). Room은 빈 방이다.</summary>
        RoomLeftEmpty = 8,
    }
}
