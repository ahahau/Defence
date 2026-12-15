namespace Code.Habitat
{
    /// <summary>
    /// 주인 레벨(2026-12-15 사용자, 승리 보상 기획). 이긴 도전 단계 수로 계산하므로 저장 항목이 없다.
    /// 주인 레벨이 일꾼 최대 레벨을 정한다. 상태를 바꾸지 않는다.
    /// </summary>
    public static class HabitatOwnerRules
    {
        /// <summary>이긴 도전 단계 수(용사 회차는 7단계 한 번으로 센다).</summary>
        public static int WinsCounted(HabitatWorldState state)
        {
            int mask = state.ChallengeWinMask;
            int count = 0;
            while (mask != 0)
            {
                count += mask & 1;
                mask >>= 1;
            }
            return count;
        }

        /// <summary>일꾼 레벨 표 끝에 닿는 주인 레벨. 그 위로는 오르지 않는다.</summary>
        public static int MaxLevel(HabitatSettings settings) =>
            System.Math.Max(1, HabitatWorkerRules.MaxLevel(settings) - settings.OwnerFirstWorkerCap + 1);

        public static int Level(HabitatSettings settings, HabitatWorldState state)
        {
            int perLevel = System.Math.Max(1, settings.OwnerWinsPerLevel);
            return System.Math.Min(1 + WinsCounted(state) / perLevel, MaxLevel(settings));
        }

        /// <summary>그 주인 레벨에서 일꾼이 오를 수 있는 최대 레벨.</summary>
        public static int WorkerCap(HabitatSettings settings, int ownerLevel) =>
            System.Math.Min(settings.OwnerFirstWorkerCap + ownerLevel - 1, HabitatWorkerRules.MaxLevel(settings));

        public static int WorkerCap(HabitatSettings settings, HabitatWorldState state) => WorkerCap(settings, Level(settings, state));

        /// <summary>일꾼 레벨 workerLevel을 여는 주인 레벨.</summary>
        public static int LevelFor(HabitatSettings settings, int workerLevel) =>
            System.Math.Max(1, workerLevel - settings.OwnerFirstWorkerCap + 1);

        /// <summary>다음 주인 레벨까지 남은 도전 승리 수. 이미 끝이면 0.</summary>
        public static int WinsToNext(HabitatSettings settings, HabitatWorldState state)
        {
            if (Level(settings, state) >= MaxLevel(settings)) return 0;
            int perLevel = System.Math.Max(1, settings.OwnerWinsPerLevel);
            return perLevel - WinsCounted(state) % perLevel;
        }
    }
}
