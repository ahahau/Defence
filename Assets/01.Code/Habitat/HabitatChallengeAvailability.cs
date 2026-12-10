namespace Code.Habitat
{
    /// <summary>도전을 지금 부를 수 있는가와 그 이유(목표 사슬 기획 6-2). Ready만 부를 수 있다.</summary>
    public enum HabitatChallengeAvailability
    {
        Ready = 0,
        StageLocked = 1,
        Busy = 2,
        Cooldown = 3,
        NoFacility = 4,
        NoWorkers = 5,
        NotEnoughMana = 6,

        /// <summary>용사 n회차에 필요한 활동 일꾼 있는 시설 n곳이 없다.</summary>
        NotEnoughFacilities = 7
    }
}
