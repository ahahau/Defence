namespace Code.Habitat
{
    /// <summary>
    /// 목표 2 ~ 7에 하나씩 더하는 행동 조건(2026-12-15 사용자 W3 "행동 조건 더하기" · "안 1: 마력 쓰기 위주", 케주얼 전환 22장).
    /// 모두 지금 상태로 센다(사용자 "지금 상태로"). 크기는 같은 날 "안 A: 장식은 종류 수, 부름은 봇 속도"(측정한 대기 중 마력에 맞춤).
    /// </summary>
    public enum HabitatGoalAction
    {
        None = 0,

        /// <summary>지금 놓인 장식의 서로 다른 종류 수.</summary>
        DecorationKinds = 1,

        /// <summary>손님 부르기 단계.</summary>
        CallLevel = 2,

        /// <summary>지금 있는 시설의 강화 횟수 합.</summary>
        Upgrades = 3,

        /// <summary>명부에 있는 단골의 재방문(방문 - 1) 합.</summary>
        RegularReturns = 4
    }
}
