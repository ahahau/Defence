namespace Code.Habitat
{
    /// <summary>
    /// 야영지에서 고르는 손님 유치 방침(2026-12-15 사용자, 개선 기획 6장). 새로 뽑는 일반 손님의 목적 표에만 쓴다.
    /// 저장에 정수로 남으므로 중간에 끼우거나 지우지 않는다.
    /// </summary>
    public enum HabitatGuestPolicy
    {
        /// <summary>시설 표 그대로(옛 저장 · 새 판 기본).</summary>
        Normal = 0,

        /// <summary>채굴 · 채집 표에 배율.</summary>
        Gather = 1,

        /// <summary>전투 표에 배율.</summary>
        Fight = 2,
    }
}
