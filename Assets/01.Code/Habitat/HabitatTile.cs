namespace Code.Habitat
{
    /// <summary>
    /// 필드 한 칸의 바닥. None은 걸을 수도 놓을 수도 없는 바깥이다. 노드 하나가 구역 하나다(R1):
    /// Grass = 버섯 굴(버섯밭만), Stone = 수정 동굴(수정 광맥만), Dirt = 야영지(시설 없음), Water = 버섯 굴 안 웅덩이(장식, 걷지 못함).
    /// </summary>
    public enum HabitatTile
    {
        None = 0,
        Grass = 1,
        Dirt = 2,
        Stone = 3,
        Water = 4
    }
}
