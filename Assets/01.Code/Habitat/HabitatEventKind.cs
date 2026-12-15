namespace Code.Habitat
{
    /// <summary>화면 연출에 넘기는 일(2026-12-09 사용자 "대결 결과 · 점수 얻음 · 진화 알림", 조용하게).</summary>
    public enum HabitatEventKind
    {
        Satisfied,
        DuelWon,
        DuelLost,
        Evolved,

        /// <summary>도전에서 일꾼이 이겼다. 값은 단계.</summary>
        ChallengeWon,

        /// <summary>도전에서 일꾼이 졌다(일꾼 없음 패배 포함). 값은 단계.</summary>
        ChallengeLost,

        /// <summary>진행 오류로 도전을 멈추고 낸 마력을 돌려줬다(C5). 값은 돌려준 마력.</summary>
        ChallengeAborted,

        /// <summary>용사 회차 중간에 한 시설이 이겼다. 회차는 이어진다. 값은 이번 회차에서 이긴 시설 수.</summary>
        ChallengeStepWon,

        /// <summary>단골 손님이 다시 들어왔다(2026-12-14 사용자 "단골 손님"). 값은 손님 번호.</summary>
        RegularArrived,

        /// <summary>도전 승리로 주인 레벨이 올랐다(2026-12-15 사용자 승리 보상). 값은 새 주인 레벨.</summary>
        OwnerLevelUp
    }
}
