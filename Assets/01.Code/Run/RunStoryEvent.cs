namespace Code.Run
{
    /// <summary>
    /// 글 사건 묶음(2026-12-02 사용자 결정 "사건 묶음에서 하나", 초안 승인). 한 런의 글 사건 칸마다 시드로 섞은 순서대로 하나씩 나온다.
    /// 직렬화하지 않는다(저장은 시드와 지도 위치로 다시 계산한다).
    /// </summary>
    public enum RunStoryEvent
    {
        /// <summary>굴 속 거래(대가 있는 교환 둘, 기존 화면).</summary>
        Exchange,
        LostAdventurer,
        Collapse,
        Smith,
    }

    /// <summary>글 사건의 선택지. ★ 표시는 조건이 맞을 때만 보이는 특별 선택지다.</summary>
    public enum RunStoryChoice
    {
        Leave,
        // 길 잃은 모험가
        Ransom,
        Feed,
        Imprison,
        StealMemory,
        // 무너진 벽 너머
        Dig,
        Defend,
        Ignore,
        TrapHoard,
        // 떠돌이 대장장이
        SmithUpgrade,
        SmithRepair,
        SmithShield,
        SmithHammer,
    }
}
