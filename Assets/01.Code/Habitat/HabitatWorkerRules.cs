using System.Collections.Generic;

namespace Code.Habitat
{
    /// <summary>일꾼 수치 계산(K9-4 · K9-5 · K9-6 · T4). 상태를 바꾸지 않는다.</summary>
    public static class HabitatWorkerRules
    {
        public static int MaxLevel(HabitatSettings settings) => settings.StrengthByLevel.Length;

        /// <summary>레벨 힘. 진화하면 레벨 2개만큼 더한다(상한 5와 상관없이 표의 마지막 오름폭으로 늘린다, K9-2).</summary>
        public static int Strength(HabitatSettings settings, HabitatWorker worker)
        {
            int[] table = settings.StrengthByLevel;
            int value = table[LevelIndex(settings, worker.Level)];
            if (!worker.Evolved) return value;
            int step = table.Length > 1 ? table[table.Length - 1] - table[table.Length - 2] : 0;
            return value + step * settings.EvolveBonusLevels;
        }

        /// <summary>재생 효과(0.1 = +10%).</summary>
        public static float RegenEffect(HabitatSettings settings, HabitatWorker worker)
        {
            float[] table = settings.RegenEffectByLevel;
            float value = table[LevelIndex(settings, worker.Level)];
            if (!worker.Evolved) return value;
            float step = table.Length > 1 ? table[table.Length - 1] - table[table.Length - 2] : 0f;
            return value + step * settings.EvolveBonusLevels;
        }

        public static bool IsResting(HabitatWorker worker) => worker.RestRemaining > 0f;

        /// <summary>시설에 붙어 있고 쉬지 않으면 일한다.</summary>
        public static bool IsWorking(HabitatWorker worker) => worker.FacilityId >= 0 && !IsResting(worker);

        public static bool CanLevelUp(HabitatSettings settings, HabitatWorker worker) => worker.Level < MaxLevel(settings);

        /// <summary>지금 레벨 × 25(K9-5).</summary>
        public static int LevelUpCost(HabitatSettings settings, HabitatWorker worker) => worker.Level * settings.LevelCostPerLevel;

        /// <summary>50 · 60 · 70 …(K9-6).</summary>
        public static int HireCost(HabitatSettings settings, int hiredCount) => settings.HireBaseCost + settings.HireCostStep * hiredCount;

        /// <summary>10 · 20 · 30 …, 들이면 10으로(T4).</summary>
        public static int RerollCost(HabitatSettings settings, int rerollsSinceHire) => settings.RerollBaseCost + settings.RerollCostStep * rerollsSinceHire;

        /// <summary>시설에서 일하는 일꾼 재생 효과 합(K1-6). 쉬는 일꾼은 빠진다.</summary>
        public static float FacilityRegenSum(HabitatSettings settings, IReadOnlyList<HabitatWorker> workers, int facilityId)
        {
            float sum = 0f;
            for (int i = 0; i < workers.Count; i++)
            {
                HabitatWorker worker = workers[i];
                if (worker.FacilityId == facilityId && IsWorking(worker)) sum += RegenEffect(settings, worker);
            }

            return sum;
        }

        /// <summary>시설에 붙은 일꾼 수(쉬는 일꾼 포함, 상한 3 판정용).</summary>
        public static int CountAssigned(IReadOnlyList<HabitatWorker> workers, int facilityId)
        {
            int count = 0;
            for (int i = 0; i < workers.Count; i++)
            {
                if (workers[i].FacilityId == facilityId) count++;
            }

            return count;
        }

        private static int LevelIndex(HabitatSettings settings, int level)
        {
            int max = settings.StrengthByLevel.Length - 1;
            int index = level - 1;
            return index < 0 ? 0 : index > max ? max : index;
        }
    }
}
