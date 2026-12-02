namespace Code.Run
{
    /// <summary>감지한 순간의 식별 정보. 재사용 예고 객체를 보관하지 않는다.</summary>
    public readonly struct RunCrisis
    {
        public RunCrisis(RunCrisisKind kind, int actor, int room, int sequence = 0)
        {
            Kind = kind;
            Actor = actor;
            Room = room;
            Sequence = sequence;
        }

        public RunCrisisKind Kind { get; }
        public int Actor { get; }
        public int Room { get; }
        public int Sequence { get; }
        /// <summary>
        /// 자동 멈춤이 있던 때의 분류다. 2026-11-12에 자동 멈춤을 없앤 뒤로 게임 코드는 이 값을 읽지 않는다(테스트만 쓴다).
        /// </summary>
        public bool Pauses => Kind <= RunCrisisKind.ThiefAtVault || Kind is RunCrisisKind.RoomUnderAttack or RunCrisisKind.DoorUnderAttack;
    }
}
