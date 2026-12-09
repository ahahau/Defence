namespace Code.Habitat
{
    /// <summary>손님 한 명의 지금 단계. 귀환(Leaving) 중에는 마력을 내지 않는다(T5).</summary>
    public enum HabitatGuestPhase
    {
        Walking = 0,
        Waiting = 1,
        Using = 2,
        Staying = 3,
        Leaving = 4,
        Gone = 5,

        /// <summary>전투 모험가가 시설 앞에서 대결 결과를 보이는 중. 결과는 도착한 틱에 정해졌다(E2).</summary>
        Dueling = 6
    }
}
