using System.Collections.Generic;
using UnityEngine;

namespace Code.Habitat
{
    /// <summary>
    /// 플레이어 조작(정리본 8장)을 검사하고 적용한다. 결제와 결과는 한 번에 일어나고, 검사에 실패하면 아무것도 바꾸지 않는다.
    /// 시설 놓기 · 옮기기 · 치우기 · 강화와 일꾼 들이기 · 다시 뽑기 · 붙이기 · 레벨 올리기가 있다.
    /// </summary>
    public static class HabitatCommands
    {
        public static bool CanAfford(HabitatWorld world, int cost) => world.State.Mana >= cost;

        public static HabitatCommandResult PlaceFacility(HabitatWorld world, HabitatFacilityKind kind, Vector2Int origin)
        {
            HabitatSettings settings = world.Settings;
            if (!CanAfford(world, settings.FacilityCost)) return HabitatCommandResult.NotEnoughMana;
            if (!HabitatGridRules.CanPlace(world.Map, world.State.Facilities, kind, origin)) return HabitatCommandResult.CannotPlaceHere;

            HabitatWorldState state = world.State;
            state.Mana -= settings.FacilityCost;
            HabitatFacility facility = new HabitatFacility
            {
                Id = state.NextId++,
                Kind = kind,
                Cell = origin,
                Stock = settings.FacilityBaseStock,
                Spent = settings.FacilityCost
            };
            state.Facilities.Add(facility);
            state.FacilitiesPlaced++;
            world.RefreshGuestRoutes(facility.Id);
            return HabitatCommandResult.Ok;
        }

        /// <summary>무료로 옮긴다(K6). 손님이 쓰는 중이면 안 된다(T3). 오는 중인 손님은 새 자리로 간다.</summary>
        public static HabitatCommandResult MoveFacility(HabitatWorld world, int facilityId, Vector2Int origin)
        {
            HabitatFacility facility = world.FindFacility(facilityId);
            if (facility == null) return HabitatCommandResult.NotFound;
            if (world.IsInUse(facility)) return HabitatCommandResult.InUse;
            if (!HabitatGridRules.CanPlace(world.Map, world.State.Facilities, facility.Kind, origin, facility.Id)) return HabitatCommandResult.CannotPlaceHere;

            facility.Cell = origin;
            // 붙은 일꾼은 함께 옮겨지고 쉰다(K6).
            RestWorkersAt(world, facility.Id, false);
            world.RefreshGuestRoutes(facility.Id);
            return HabitatCommandResult.Ok;
        }

        /// <summary>쓴 마력 전체의 절반을 돌려받는다(K6). 손님이 쓰는 중이면 안 된다(T3).</summary>
        public static HabitatCommandResult RemoveFacility(HabitatWorld world, int facilityId)
        {
            HabitatFacility facility = world.FindFacility(facilityId);
            if (facility == null) return HabitatCommandResult.NotFound;
            // 환급 · 일꾼 해제 · 쉼보다 먼저 본다(F3).
            if (HabitatFacilityRules.IsLastFacility(world.State.Facilities)) return HabitatCommandResult.LastFacility;
            if (world.IsInUse(facility)) return HabitatCommandResult.InUse;

            world.State.Mana += HabitatFacilityRules.RemoveRefund(world.Settings, facility);
            world.State.Facilities.Remove(facility);
            // 붙어 있던 일꾼은 빠지고 쉰다(K6, 2026-12-09 사용자 "10초 쉰다").
            RestWorkersAt(world, facility.Id, true);
            world.RefreshGuestRoutes(facility.Id);
            return HabitatCommandResult.Ok;
        }

        /// <summary>+4회분, 최대 2번(K6). 늘어난 회분은 바로 찬다. 재생 중이면 재생이 끝날 때 늘어난 최대치까지 찬다(P13).</summary>
        public static HabitatCommandResult UpgradeFacility(HabitatWorld world, int facilityId)
        {
            HabitatSettings settings = world.Settings;
            HabitatFacility facility = world.FindFacility(facilityId);
            if (facility == null) return HabitatCommandResult.NotFound;
            if (world.IsInUse(facility)) return HabitatCommandResult.InUse;
            if (!HabitatFacilityRules.CanUpgrade(settings, facility)) return HabitatCommandResult.MaxUpgrades;
            if (!CanAfford(world, settings.UpgradeCost)) return HabitatCommandResult.NotEnoughMana;

            world.State.Mana -= settings.UpgradeCost;
            facility.Upgrades++;
            facility.Spent += settings.UpgradeCost;
            if (!HabitatFacilityRules.IsRegenerating(facility)) facility.Stock += settings.StockPerUpgrade;
            return HabitatCommandResult.Ok;
        }

        /// <summary>후보 하나를 들인다(K9-6). 붙지 않은 채로 둔다(E7). 후보는 새로 나오고 다시 뽑기 값은 첫 값으로(T4).</summary>
        public static HabitatCommandResult HireWorker(HabitatWorld world, int candidateIndex)
        {
            HabitatSettings settings = world.Settings;
            HabitatWorldState state = world.State;
            if (candidateIndex < 0 || candidateIndex >= settings.CandidateCount) return HabitatCommandResult.InvalidChoice;

            int cost = HabitatWorkerRules.HireCost(settings, state.HiredCount);
            if (!CanAfford(world, cost)) return HabitatCommandResult.NotEnoughMana;

            state.Mana -= cost;
            state.HiredCount++;
            state.Workers.Add(new HabitatWorker { Id = state.NextId++, Number = state.HiredCount });
            state.RerollsSinceHire = 0;
            state.CandidateRound++;
            return HabitatCommandResult.Ok;
        }

        /// <summary>후보를 마력으로 다시 뽑는다(T4).</summary>
        public static HabitatCommandResult RerollCandidates(HabitatWorld world)
        {
            HabitatWorldState state = world.State;
            int cost = HabitatWorkerRules.RerollCost(world.Settings, state.RerollsSinceHire);
            if (!CanAfford(world, cost)) return HabitatCommandResult.NotEnoughMana;

            state.Mana -= cost;
            state.RerollsSinceHire++;
            state.CandidateRound++;
            return HabitatCommandResult.Ok;
        }

        /// <summary>
        /// 일꾼을 시설에 붙이거나(facilityId) 떼어 낸다(-1). 무료이고 옮긴 일꾼은 10초 쉰다(K1-4).
        /// 쉬던 일꾼은 남은 쉼과 10초 중 긴 쪽(E3 제안). 시설당 3명(K1-6).
        /// </summary>
        public static HabitatCommandResult AssignWorker(HabitatWorld world, int workerId, int facilityId)
        {
            HabitatWorker worker = world.FindWorker(workerId);
            if (worker == null) return HabitatCommandResult.NotFound;
            if (worker.FacilityId == facilityId) return HabitatCommandResult.InvalidChoice;
            if (facilityId >= 0)
            {
                if (world.FindFacility(facilityId) == null) return HabitatCommandResult.NotFound;
                if (HabitatWorkerRules.CountAssigned(world.State.Workers, facilityId) >= world.Settings.WorkersPerFacility) return HabitatCommandResult.FacilityFull;
            }

            worker.FacilityId = facilityId;
            Rest(world.Settings, worker);
            return HabitatCommandResult.Ok;
        }

        /// <summary>지금 레벨 × 25로 한 레벨 올린다(K9-5). 쉬는 중에도 된다(E4 제안). 경험치는 그대로 둔다.</summary>
        public static HabitatCommandResult LevelUpWorker(HabitatWorld world, int workerId)
        {
            HabitatSettings settings = world.Settings;
            HabitatWorker worker = world.FindWorker(workerId);
            if (worker == null) return HabitatCommandResult.NotFound;
            if (!HabitatWorkerRules.CanLevelUp(settings, worker)) return HabitatCommandResult.MaxLevel;

            int cost = HabitatWorkerRules.LevelUpCost(settings, worker);
            if (!CanAfford(world, cost)) return HabitatCommandResult.NotEnoughMana;

            world.State.Mana -= cost;
            worker.Level++;
            return HabitatCommandResult.Ok;
        }

        private static void RestWorkersAt(HabitatWorld world, int facilityId, bool detach)
        {
            List<HabitatWorker> workers = world.State.Workers;
            for (int i = 0; i < workers.Count; i++)
            {
                HabitatWorker worker = workers[i];
                if (worker.FacilityId != facilityId) continue;
                if (detach) worker.FacilityId = -1;
                Rest(world.Settings, worker);
            }
        }

        private static void Rest(HabitatSettings settings, HabitatWorker worker)
        {
            if (worker.RestRemaining < settings.MoveRestSeconds) worker.RestRemaining = settings.MoveRestSeconds;
        }
    }
}
