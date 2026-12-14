namespace Code.Habitat
{
    /// <summary>플레이어 조작 결과. Ok가 아니면 상태는 하나도 바뀌지 않았다.</summary>
    public enum HabitatCommandResult
    {
        Ok = 0,
        NotEnoughMana = 1,
        CannotPlaceHere = 2,
        InUse = 3,
        MaxUpgrades = 4,
        NotFound = 5,
        FacilityFull = 6,
        MaxLevel = 7,
        InvalidChoice = 8,
        LastFacility = 9,
        NodeLocked = 10,
        NoFacilityNearby = 11,

        /// <summary>도전이 이 시설을 잠그고 있다(C3 · C9).</summary>
        ChallengeLocked = 12,

        /// <summary>도전을 지금 부를 수 없다(단계 잠김 · 진행 중 · 대기 · 일꾼 없음, C2 · C4).</summary>
        ChallengeUnavailable = 13,

        /// <summary>입구에서 대상 시설까지 길이 없다.</summary>
        NoPath = 14,

        /// <summary>그 장식 세트가 아직 등급 문턱에 닿지 않았다(2026-12-14 사용자, 케주얼 전환 14-1).</summary>
        DecorationLocked = 15
    }
}
