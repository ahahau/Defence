namespace Code.Habitat
{
    /// <summary>
    /// 장식 종류(2026-12-10 사용자 "꾸미기 장식": 효과 없음 · 보는 맛만). 값은 HabitatSettings.DecorationCosts의 같은 번호다.
    /// 저장값이라 번호를 바꾸지 않는다. 테마 세트 얼음 · 용암 · 무덤(2026-12-14 사용자, 케주얼 전환 14-1)은 끝에 더했다.
    /// </summary>
    public enum HabitatDecorationKind
    {
        Candle = 0,
        Pot = 1,
        Bookshelf = 2,
        Campfire = 3,
        Chest = 4,
        IceRock = 5,
        Icicle = 6,
        StoneUrns = 7,
        IceBarrel = 8,
        RedRock = 9,
        Stalagmite = 10,
        OrePile = 11,
        SteamVent = 12,
        Pumpkin = 13,
        Tombstone = 14,
        GraveCross = 15,
        Skull = 16
    }
}
