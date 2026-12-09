namespace Code.Habitat
{
    /// <summary>화면 연출에 넘기는 일(2026-12-09 사용자 "대결 결과 · 점수 얻음 · 진화 알림", 조용하게).</summary>
    public enum HabitatEventKind
    {
        Satisfied,
        DuelWon,
        DuelLost,
        Evolved
    }
}
