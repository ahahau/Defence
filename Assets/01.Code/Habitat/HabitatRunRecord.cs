namespace Code.Habitat
{
    /// <summary>끝맺음 카드에 쓰는 판 기록 한 벌(목업 habitat-run-record-20261215). 만들 때의 값이며 상태를 바꾸지 않는다.</summary>
    public readonly struct HabitatRunRecord
    {
        public HabitatRunRecord(double seconds, int satisfied, int fightWins, int fightDuels, string topRegular, int topRegularVisits, int heroLap, int grade, int openNodes, int nodeCount)
        {
            Seconds = seconds;
            Satisfied = satisfied;
            FightWins = fightWins;
            FightDuels = fightDuels;
            TopRegular = topRegular;
            TopRegularVisits = topRegularVisits;
            HeroLap = heroLap;
            Grade = grade;
            OpenNodes = openNodes;
            NodeCount = nodeCount;
        }

        /// <summary>판이 흐른 시간(배속 반영, 멈춘 동안 제외).</summary>
        public double Seconds { get; }
        public int Satisfied { get; }
        public int FightWins { get; }
        public int FightDuels { get; }

        /// <summary>방문이 가장 많은 단골 이름. 단골이 없으면 빈 글.</summary>
        public string TopRegular { get; }
        public int TopRegularVisits { get; }

        /// <summary>이긴 용사 최고 회차. 아직 없으면 0.</summary>
        public int HeroLap { get; }
        public int Grade { get; }
        public int OpenNodes { get; }
        public int NodeCount { get; }
    }
}
