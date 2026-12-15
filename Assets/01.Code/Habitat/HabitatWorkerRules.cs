using System.Collections.Generic;

namespace Code.Habitat
{
    /// <summary>일꾼 수치 계산(K9-4 · K9-5 · K9-6 · T4). 상태를 바꾸지 않는다.</summary>
    public static class HabitatWorkerRules
    {
        /// <summary>레벨 표 끝. 실제로 오를 수 있는 레벨은 주인 레벨이 막는다(<see cref="HabitatOwnerRules.WorkerCap(HabitatSettings, HabitatWorldState)"/>).</summary>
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

        /// <summary>
        /// 시설 궁합(2026-12-10 사용자): 골렘은 수정 광맥 · 꽃눈은 버섯밭에서 좋은 값, 다른 시설에서 나쁜 값. 슬라임은 어디서나 1.
        /// </summary>
        public static float Affinity(HabitatSettings settings, HabitatWorkerKind kind, HabitatFacilityKind facilityKind)
        {
            if (kind == HabitatWorkerKind.Slime) return 1f;
            return GoodFacility(kind) == facilityKind ? settings.AffinityGoodMultiplier : settings.AffinityBadMultiplier;
        }

        /// <summary>종류가 잘 맞는 시설. 슬라임은 맞는 시설이 따로 없어 광맥을 돌려주지만 궁합에는 쓰지 않는다.</summary>
        public static HabitatFacilityKind GoodFacility(HabitatWorkerKind kind) =>
            kind == HabitatWorkerKind.Flower ? HabitatFacilityKind.Plant : HabitatFacilityKind.Ore;

        /// <summary>그 시설에서의 힘(궁합 반영). 반올림하고 최소 1.</summary>
        public static int Strength(HabitatSettings settings, HabitatWorker worker, HabitatFacilityKind facilityKind)
        {
            int value = UnityEngine.Mathf.RoundToInt(Strength(settings, worker) * Affinity(settings, worker.Kind, facilityKind));
            return value < 1 ? 1 : value;
        }

        /// <summary>그 종류를 최고 레벨로 진화시켜 시설 하나를 채웠을 때 힘 합(궁합 반영). 용사 안내 글에 쓴다.</summary>
        public static int FullTeamPower(HabitatSettings settings, HabitatWorkerKind kind, HabitatFacilityKind facilityKind)
        {
            HabitatWorker top = new HabitatWorker { Kind = kind, Level = MaxLevel(settings), Evolved = true };
            return Strength(settings, top, facilityKind) * settings.WorkersPerFacility;
        }

        /// <summary>그 시설에서의 재생 효과(궁합 반영).</summary>
        public static float RegenEffect(HabitatSettings settings, HabitatWorker worker, HabitatFacilityKind facilityKind) =>
            RegenEffect(settings, worker) * Affinity(settings, worker.Kind, facilityKind);

        /// <summary>그 종류를 들일 수 있는가. 슬라임은 처음부터, 골렘 · 꽃눈은 맞는 시설이 생긴 뒤(2026-12-10 사용자).</summary>
        public static bool IsKindUnlocked(HabitatWorldState state, HabitatWorkerKind kind)
        {
            switch (kind)
            {
                case HabitatWorkerKind.Golem: return state.GolemUnlocked;
                case HabitatWorkerKind.Flower: return state.FlowerUnlocked;
                default: return true;
            }
        }

        public static bool IsResting(HabitatWorker worker) => worker.RestRemaining > 0f;

        /// <summary>시설에 붙어 있고 쉬지 않으면 일한다.</summary>
        public static bool IsWorking(HabitatWorker worker) => worker.FacilityId >= 0 && !IsResting(worker);

        public static bool CanLevelUp(HabitatSettings settings, HabitatWorldState state, HabitatWorker worker) =>
            worker.Level < HabitatOwnerRules.WorkerCap(settings, state);

        /// <summary>레벨 표 끝은 아니지만 주인 레벨 때문에 더 오르지 못한다.</summary>
        public static bool IsOwnerCapped(HabitatSettings settings, HabitatWorldState state, HabitatWorker worker) =>
            worker.Level < MaxLevel(settings) && !CanLevelUp(settings, state, worker);

        /// <summary>지금 레벨 × 25(K9-5).</summary>
        public static int LevelUpCost(HabitatSettings settings, HabitatWorker worker) => worker.Level * settings.LevelCostPerLevel;

        /// <summary>50 · 60 · 70 …(K9-6).</summary>
        public static int HireCost(HabitatSettings settings, int hiredCount) => settings.HireBaseCost + settings.HireCostStep * hiredCount;

        /// <summary>시설에서 일하는 일꾼 재생 효과 합(K1-6). 쉬는 일꾼은 빠진다.</summary>
        public static float FacilityRegenSum(HabitatSettings settings, IReadOnlyList<HabitatWorker> workers, HabitatFacility facility)
        {
            float sum = 0f;
            for (int i = 0; i < workers.Count; i++)
            {
                HabitatWorker worker = workers[i];
                if (worker.FacilityId == facility.Id && IsWorking(worker)) sum += RegenEffect(settings, worker, facility.Kind);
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

        /// <summary>
        /// cell이 속한 노드에서 자리(3명)가 남은 가장 가까운 시설. 거리는 칸에서 시설 가운데까지 직선, 동률은 먼저 놓은 시설(R10,
        /// 2026-12-10 사용자). ignoreId 시설은 뺀다(옮기는 일꾼의 지금 시설). 없으면 null.
        /// </summary>
        public static HabitatFacility NearestOpenFacility(HabitatWorld world, UnityEngine.Vector2Int cell, int ignoreId)
        {
            int node = world.Map.NodeOf(cell);
            if (node < 0) return null;

            HabitatFacility best = null;
            float bestDistance = float.MaxValue;
            List<HabitatFacility> facilities = world.State.Facilities;
            for (int i = 0; i < facilities.Count; i++)
            {
                HabitatFacility facility = facilities[i];
                if (facility.Id == ignoreId || world.Map.NodeOf(facility.Cell) != node) continue;
                if (CountAssigned(world.State.Workers, facility.Id) >= world.Settings.WorkersPerFacility) continue;

                float dx = facility.Cell.x + 1f - (cell.x + 0.5f);
                float dy = facility.Cell.y + 1f - (cell.y + 0.5f);
                float distance = dx * dx + dy * dy;
                // 같은 거리면 목록 앞(먼저 놓은 시설)을 그대로 둔다.
                if (distance < bestDistance)
                {
                    best = facility;
                    bestDistance = distance;
                }
            }

            return best;
        }

        private static int LevelIndex(HabitatSettings settings, int level)
        {
            int max = settings.StrengthByLevel.Length - 1;
            int index = level - 1;
            return index < 0 ? 0 : index > max ? max : index;
        }
    }
}
