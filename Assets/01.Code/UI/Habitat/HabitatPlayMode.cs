namespace Code.UI.Habitat
{
    /// <summary>필드 클릭이 무엇을 하는가. 기본은 노드 · 시설 고르기다. 나머지는 칸 그리드를 그린다(R9 · R10).</summary>
    public enum HabitatPlayMode
    {
        None = 0,
        Place = 1,
        Move = 2,
        /// <summary>고른 일꾼을 옮길 노드 칸을 누른다. 그 노드에서 가장 가까운 시설에 붙는다.</summary>
        MoveWorker = 3,
        /// <summary>슬라임을 들일 노드 칸을 누른다(누를 때 결제).</summary>
        HireSlime = 4,
        /// <summary>장식을 놓을 빈 바닥 칸을 누른다(누를 때 결제, 2026-12-10 사용자).</summary>
        PlaceDecoration = 5,
        /// <summary>치울 장식을 누른다. 환불 없음(2026-12-10 사용자).</summary>
        ClearDecoration = 6
    }
}
