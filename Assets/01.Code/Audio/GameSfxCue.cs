namespace Code.Audio
{
    public enum GameSfxCue
    {
        UiClick,
        UiConfirm,
        UiOpen,
        UiReward,
        BuildInstall,
        UnitPlace,
        WaveStart,
        WaveClear,
        Attack,
        AttackBow,

        /// <summary>
        /// 지금 아무도 쓰지 않는다. 물고 있는 소리가 Fire Spell_Sorcerer 라서 사제가 쓰면
        /// 성직자가 불 마법을 쓰는 것처럼 들렸고, 사제 둘을 SkillCast 로 옮기면서 비었다.
        /// 값을 지우면 에셋에 저장된 열거 번호가 밀리므로 자리는 남겨 둔다.
        /// 다시 쓰려면 카탈로그의 소리부터 마법사용으로 바꿔야 한다.
        /// </summary>
        AttackMagic,
        Hit,
        Dodge,
        Trap,
        SkillCast,
        Explosion,

        /// <summary>전투원이 쓰러질 때. 타격음과 겹치지 않게 별도로 둔다.</summary>
        Death,

        /// <summary>회복 권능처럼 아군에게 좋은 일이 일어날 때.</summary>
        Heal,

        /// <summary>돈이나 마력이 모자라 눌러도 안 될 때. 아무 반응이 없으면 버그로 읽힌다.</summary>
        UiFail,

        /// <summary>패널을 닫을 때. 여는 소리와 달라야 방향이 느껴진다.</summary>
        UiClose,

        /// <summary>발톱과 이빨. 슬라임·거미·늑대·박쥐에 쇠붙이 소리는 어울리지 않는다.</summary>
        AttackClaw,

        // 채집 던전(2026-12-15 사용자 "에셋 적용" → 우선 1). 맨 끝에만 더한다.

        /// <summary>던전 등급이 오를 때.</summary>
        GradeUp,

        /// <summary>목표를 마쳤을 때.</summary>
        GoalDone,

        /// <summary>일꾼이 진화했을 때.</summary>
        Evolve,

        /// <summary>도전(용사 포함)에서 이겼을 때. 짧은 승리 마무리 곡.</summary>
        ChallengeWon,

        /// <summary>도전에서 졌을 때. 짧은 패배 마무리 곡.</summary>
        ChallengeLost,

        /// <summary>시설을 강화했을 때.</summary>
        FacilityUpgrade,

        /// <summary>손님을 불렀을 때.</summary>
        CallGuests,

        /// <summary>새 노드를 열었을 때.</summary>
        OpenNode,

        /// <summary>일꾼을 다른 시설로 옮기거나 시설에서 뗄 때.</summary>
        WorkerMove,

        /// <summary>일꾼 레벨을 올릴 때.</summary>
        WorkerLevelUp,

        /// <summary>장식을 놓을 때.</summary>
        DecorationPlace,

        /// <summary>장식을 치울 때.</summary>
        DecorationRemove,

        /// <summary>시설을 옮길 때.</summary>
        FacilityMove,

        /// <summary>시설을 철거할 때.</summary>
        FacilityRemove,

        /// <summary>용사 회차 사이의 중간 승리.</summary>
        ChallengeStepWon,

        /// <summary>단골 손님이 다시 왔을 때.</summary>
        RegularArrived,

        /// <summary>손님이 만족했을 때. 자주 나므로 아주 작게, 간격을 둔다.</summary>
        GuestSatisfied,

        /// <summary>전투 대결에서 일꾼이 이겼을 때. 자주 나므로 아주 작게, 간격을 둔다.</summary>
        DuelWon,

        /// <summary>전투 대결에서 일꾼이 졌을 때. 자주 나므로 아주 작게, 간격을 둔다.</summary>
        DuelLost,

        /// <summary>배속을 올렸을 때(2배 · 3배).</summary>
        SpeedUp,

        /// <summary>배속을 1배로 되돌렸을 때.</summary>
        SpeedDown,

        /// <summary>도전 승리로 주인 레벨이 오름(채집 던전, 2026-12-15).</summary>
        OwnerLevelUp,
    }
}
