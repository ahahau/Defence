namespace Code.UI.Habitat
{
    /// <summary>오른쪽에 여는 창. 한 번에 하나만 열린다(R9).</summary>
    public enum HabitatSideWindow
    {
        None = 0,
        /// <summary>고른 노드의 설치 패널(버섯밭 · 수정 광맥 · 슬라임).</summary>
        Install = 1,
        /// <summary>야영지 패널(손님 부르기 · 일꾼 목록).</summary>
        Camp = 2
    }
}
