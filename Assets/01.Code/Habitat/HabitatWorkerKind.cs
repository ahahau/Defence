namespace Code.Habitat
{
    /// <summary>
    /// 일꾼 종류(2026-12-10 사용자: 슬라임 · 돌 골렘 · 꽃눈, 시설 궁합). 슬라임은 어디서나 보통,
    /// 골렘은 수정 광맥 · 꽃눈은 버섯밭과 맞는다. 저장값이라 번호를 바꾸지 않는다.
    /// </summary>
    public enum HabitatWorkerKind
    {
        Slime = 0,
        Golem = 1,
        Flower = 2
    }
}
