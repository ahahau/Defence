namespace Code.Habitat
{
    /// <summary>
    /// 장식 종류(2026-12-10 사용자 "꾸미기 장식": 효과 없음 · 보는 맛만). 값은 HabitatSettings.DecorationCosts의 같은 번호다.
    /// 저장값이라 번호를 바꾸지 않는다.
    /// </summary>
    public enum HabitatDecorationKind
    {
        Candle = 0,
        Pot = 1,
        Bookshelf = 2,
        Campfire = 3,
        Chest = 4
    }
}
