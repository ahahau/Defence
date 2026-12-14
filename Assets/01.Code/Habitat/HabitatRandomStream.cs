namespace Code.Habitat
{
    /// <summary>채집 던전 난수 줄기. 값을 바꾸면 같은 시드의 결과가 달라지므로 끝에만 더한다.</summary>
    public enum HabitatRandomStream
    {
        GuestPurpose = 1,
        HireCandidate = 2,
        DuelCoin = 3,
        RegularJoin = 4,
        RegularName = 5,
        RegularVisit = 6,
        RegularPick = 7
    }
}
