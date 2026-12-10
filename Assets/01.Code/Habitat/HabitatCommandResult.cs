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
        NoFacilityNearby = 11
    }
}
