namespace Code.Run
{
    /// <summary>
    /// 시연 런 난이도(2026-11-23 사용자 결정 "B안 팝업": 새 런 첫 진입 때 고르고 런 동안 바꾸지 않는다).
    /// 저장 값이므로 번호를 바꾸지 않는다. 보통이 0이라 값이 없는 예전 저장은 보통으로 읽는다.
    /// </summary>
    public enum RunDemoDifficulty
    {
        /// <summary>지금 값.</summary>
        Normal = 0,

        /// <summary>정비 치료가 잃은 체력 1당 금화 1(한 번 30 대신). 48판 기본 배치 거의 48/48.</summary>
        Easy = 1,

        /// <summary>모험가(침입·원정 적) 최대 체력 +10%. 48판 기본 배치 25/48, 예고를 피하면 34.</summary>
        Hard = 2,
    }
}
