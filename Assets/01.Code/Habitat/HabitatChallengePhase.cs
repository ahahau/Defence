namespace Code.Habitat
{
    /// <summary>진행 중 도전의 단계(목표 사슬 기획 5-1). 이동 · 차례 기다림 · 결과 표시 동안 대상 시설이 잠긴다(C3 · C9).</summary>
    public enum HabitatChallengePhase
    {
        None = 0,
        Walking = 1,
        WaitingTurn = 2,
        Showing = 3,
        Returning = 4
    }
}
