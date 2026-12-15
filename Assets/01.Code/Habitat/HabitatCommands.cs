using System.Collections.Generic;
using UnityEngine;

namespace Code.Habitat
{
    /// <summary>
    /// 플레이어 조작(정리본 8장)을 검사하고 적용한다. 결제와 결과는 한 번에 일어나고, 검사에 실패하면 아무것도 바꾸지 않는다.
    /// 시설 놓기 · 옮기기 · 치우기 · 강화, 일꾼 들이기 · 붙이기 · 레벨 올리기, 장식 놓기 · 치우기가 있다.
    /// </summary>
    public static class HabitatCommands
    {
        public static bool CanAfford(HabitatWorld world, int cost) => world.State.Mana >= cost;

        public static HabitatCommandResult PlaceFacility(HabitatWorld world, HabitatFacilityKind kind, Vector2Int origin)
        {
            HabitatSettings settings = world.Settings;
            if (!CanAfford(world, settings.FacilityCost)) return HabitatCommandResult.NotEnoughMana;
            if (!HabitatGridRules.CanPlace(world.Map, world.State.Facilities, world.State.Decorations, kind, origin)) return HabitatCommandResult.CannotPlaceHere;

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

        /// <summary>장식을 빈 바닥 한 칸에 놓는다(2026-12-10 사용자 "꾸미기 장식"). 값은 종류별 고정, 개수 제한 없음. 손님이 선 칸에는 놓지 않는다.</summary>
        public static HabitatCommandResult PlaceDecoration(HabitatWorld world, HabitatDecorationKind kind, Vector2Int cell)
        {
            HabitatWorldState state = world.State;
            int cost = DecorationCost(world.Settings, kind);
            if (cost <= 0) return HabitatCommandResult.InvalidChoice;
            if (!HabitatDecorationRules.IsOpen(world.Settings, world.Grade, kind)) return HabitatCommandResult.DecorationLocked;
            if (!CanAfford(world, cost)) return HabitatCommandResult.NotEnoughMana;
            if (!HabitatGridRules.CanPlaceDecoration(world.Map, state.Facilities, state.Decorations, cell) || IsGuestStanding(world, cell)) return HabitatCommandResult.CannotPlaceHere;

            state.Mana -= cost;
            state.Decorations.Add(new HabitatDecoration { Id = state.NextId++, Kind = kind, Cell = cell });
            world.RefreshGuestRoutes(-1);
            return HabitatCommandResult.Ok;
        }

        /// <summary>그 칸의 장식을 치운다. 마력은 돌려주지 않는다(2026-12-10 사용자).</summary>
        public static HabitatCommandResult RemoveDecoration(HabitatWorld world, Vector2Int cell)
        {
            List<HabitatDecoration> decorations = world.State.Decorations;
            for (int i = 0; i < decorations.Count; i++)
            {
                if (decorations[i].Cell != cell) continue;
                decorations.RemoveAt(i);
                world.RefreshGuestRoutes(-1);
                return HabitatCommandResult.Ok;
            }

            return HabitatCommandResult.NotFound;
        }

        public static int DecorationCost(HabitatSettings settings, HabitatDecorationKind kind)
        {
            int[] costs = settings.DecorationCosts;
            int index = (int)kind;
            return costs != null && index >= 0 && index < costs.Length ? costs[index] : 0;
        }

        // 손님 · 도전자가 지금 서 있는 칸이면 true. 그 칸을 막으면 손님이 장식 위에 남는다.
        private static bool IsGuestStanding(HabitatWorld world, Vector2Int cell)
        {
            int index = world.Map.ToIndex(cell);
            List<HabitatGuest> guests = world.State.Guests;
            for (int i = 0; i < guests.Count; i++) if (guests[i].CurrentCellIndex == index) return true;
            HabitatChallenge challenge = world.State.Challenge;
            return challenge != null && challenge.IsActive && challenge.Guest.CurrentCellIndex == index;
        }

        /// <summary>무료로 옮긴다(K6). 손님이 쓰는 중이면 안 된다(T3). 오는 중인 손님은 새 자리로 간다.</summary>
        public static HabitatCommandResult MoveFacility(HabitatWorld world, int facilityId, Vector2Int origin)
        {
            HabitatFacility facility = world.FindFacility(facilityId);
            if (facility == null) return HabitatCommandResult.NotFound;
            if (world.IsChallengeLocked(facility.Id)) return HabitatCommandResult.ChallengeLocked;
            if (world.IsInUse(facility)) return HabitatCommandResult.InUse;
            if (!HabitatGridRules.CanPlace(world.Map, world.State.Facilities, world.State.Decorations, facility.Kind, origin, facility.Id)) return HabitatCommandResult.CannotPlaceHere;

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
            if (world.IsChallengeLocked(facility.Id)) return HabitatCommandResult.ChallengeLocked;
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

        /// <summary>손님 부르기를 한 단계 올린다. 값은 단계마다 300씩 오르고, 끝이 없다(2026-12-09 사용자, 두 배에서 "300씩 더하기"로).</summary>
        /// <summary>손님 유치 방침을 바꾼다. 무료 · 즉시이며 새로 뽑는 손님부터 적용한다(2026-12-15 사용자).</summary>
        public static HabitatCommandResult SetGuestPolicy(HabitatWorld world, HabitatGuestPolicy policy)
        {
            if (policy < HabitatGuestPolicy.Normal || policy > HabitatGuestPolicy.Fight) return HabitatCommandResult.InvalidChoice;
            world.State.GuestPolicy = policy;
            return HabitatCommandResult.Ok;
        }

        public static HabitatCommandResult CallGuests(HabitatWorld world)
        {
            int cost = HabitatGradeRules.CallCost(world.Settings, world.State.CallLevel);
            if (!CanAfford(world, cost)) return HabitatCommandResult.NotEnoughMana;

            world.State.Mana -= cost;
            world.State.CallLevel++;
            return HabitatCommandResult.Ok;
        }

        /// <summary>
        /// 고른 시설로 도전을 부른다(최종 버튼에서만 결제, C11). 화면이 열린 사이 상태가 바뀌었을 수 있어 모든 조건을 여기서 다시 본다.
        /// 실패하면 마력 · 대기 · 잠금 · 예약을 하나도 바꾸지 않는다.
        /// </summary>
        public static HabitatCommandResult CallChallenge(HabitatWorld world, int facilityId, int stage)
        {
            HabitatFacility facility = world.FindFacility(facilityId);
            HabitatChallengeAvailability availability = HabitatChallengeRules.Check(world, facility, stage);
            if (availability == HabitatChallengeAvailability.NoFacility) return HabitatCommandResult.NotFound;
            if (availability == HabitatChallengeAvailability.NotEnoughMana) return HabitatCommandResult.NotEnoughMana;
            if (availability != HabitatChallengeAvailability.Ready) return HabitatCommandResult.ChallengeUnavailable;

            int lap = HabitatChallengeRules.NextLap(world.State, stage);
            int cost = HabitatChallengeRules.Cost(world.Settings, stage, lap);
            return world.TryStartChallenge(facility, stage, lap, cost) ? HabitatCommandResult.Ok : HabitatCommandResult.NoPath;
        }

        /// <summary>노드를 하나 여는 값. 100부터 연 개수마다 +100(R6).</summary>
        public static int NodeOpenCost(HabitatSettings settings, int nodesOpened) =>
            settings.NodeOpenBaseCost + settings.NodeOpenCostStep * Mathf.Max(0, nodesOpened);

        /// <summary>열린 노드와 사다리로 이어진 잠긴 노드를 마력으로 연다(R6).</summary>
        public static HabitatCommandResult OpenNode(HabitatWorld world, int node)
        {
            HabitatMap map = world.Map;
            if (node < 0 || node >= map.NodeCount) return HabitatCommandResult.NotFound;
            if (!map.CanOpenNode(node)) return HabitatCommandResult.NodeLocked;

            int cost = NodeOpenCost(world.Settings, world.State.NodesOpened);
            if (!CanAfford(world, cost)) return HabitatCommandResult.NotEnoughMana;

            world.State.Mana -= cost;
            world.State.NodesOpened++;
            world.State.OpenNodes.Add(node);
            world.SyncOpenNodes();
            PlaceStarterFacility(world, node);
            world.RefreshGuestRoutes(-1);
            return HabitatCommandResult.Ok;
        }

        // 연 노드에 역할 시설 하나를 무료로 놓는다. 처음 열린 굴의 시작 시설처럼 쓴 값 0이라 치워도 돌려받는 마력이 없다.
        private static void PlaceStarterFacility(HabitatWorld world, int node)
        {
            HabitatMap map = world.Map;
            if (!map.TryGetStarterCell(node, out Vector2Int cell)) return;

            HabitatTile tile = map.NodeTile(node);
            HabitatFacilityKind kind = tile == HabitatTile.Grass ? HabitatFacilityKind.Plant : HabitatFacilityKind.Ore;
            if (HabitatGridRules.ZoneTile(kind) != tile) return;
            if (!HabitatGridRules.CanPlace(map, world.State.Facilities, world.State.Decorations, kind, cell)) return;

            HabitatWorldState state = world.State;
            state.Facilities.Add(new HabitatFacility
            {
                Id = state.NextId++,
                Kind = kind,
                Cell = cell,
                Stock = world.Settings.FacilityBaseStock,
                Spent = 0
            });
        }

        /// <summary>
        /// 슬라임을 노드 칸에 놓아 들이면서 그 노드에서 자리가 남은 가장 가까운 시설에 붙인다(R10, 2026-12-10 사용자:
        /// 직선 거리 · 동률은 먼저 놓은 시설, 누를 때 결제, 첫 배정은 쉬지 않고 바로 일함).
        /// </summary>
        public static HabitatCommandResult HireWorkerAt(HabitatWorld world, Vector2Int cell, HabitatWorkerKind kind = HabitatWorkerKind.Slime)
        {
            if (!HabitatWorkerRules.IsKindUnlocked(world.State, kind)) return HabitatCommandResult.InvalidChoice;
            if (!world.Map.IsWalkable(cell.x, cell.y)) return HabitatCommandResult.CannotPlaceHere;

            HabitatFacility facility = HabitatWorkerRules.NearestOpenFacility(world, cell, -1);
            if (facility == null) return HabitatCommandResult.NoFacilityNearby;

            HabitatCommandResult result = HireWorker(world, kind);
            if (result != HabitatCommandResult.Ok) return result;

            List<HabitatWorker> workers = world.State.Workers;
            workers[workers.Count - 1].FacilityId = facility.Id;
            return HabitatCommandResult.Ok;
        }

        /// <summary>일꾼을 노드 칸 쪽으로 옮긴다. 그 노드에서 자리가 남은 가장 가까운 시설에 붙고 10초 쉰다(2026-12-10 사용자 "시설 패널 · 야영지 일꾼 목록에서").</summary>
        public static HabitatCommandResult MoveWorkerTo(HabitatWorld world, int workerId, Vector2Int cell)
        {
            HabitatWorker worker = world.FindWorker(workerId);
            if (worker == null) return HabitatCommandResult.NotFound;
            if (!world.Map.IsWalkable(cell.x, cell.y)) return HabitatCommandResult.CannotPlaceHere;

            HabitatFacility facility = HabitatWorkerRules.NearestOpenFacility(world, cell, worker.FacilityId);
            if (facility == null) return HabitatCommandResult.NoFacilityNearby;

            HabitatCommandResult result = AssignWorker(world, workerId, facility.Id);
            if (result == HabitatCommandResult.Ok)
            {
                world.State.HasMovedWorker = true;
            }
            return result;
        }

        /// <summary>레벨 1 일꾼을 단일 영입한다. 붙지 않은 채로 둔다(E7, 2026-12-09 단일 영입).</summary>
        public static HabitatCommandResult HireWorker(HabitatWorld world, HabitatWorkerKind kind = HabitatWorkerKind.Slime)
        {
            HabitatSettings settings = world.Settings;
            HabitatWorldState state = world.State;
            // 골렘 · 꽃눈은 맞는 시설이 생긴 뒤에만(2026-12-10 사용자). 값은 세 종류가 같다.
            if (!HabitatWorkerRules.IsKindUnlocked(state, kind)) return HabitatCommandResult.InvalidChoice;

            int cost = HabitatWorkerRules.HireCost(settings, state.HiredCount);
            if (!CanAfford(world, cost)) return HabitatCommandResult.NotEnoughMana;

            state.Mana -= cost;
            state.HiredCount++;
            state.Workers.Add(new HabitatWorker { Id = state.NextId++, Number = state.HiredCount, Kind = kind });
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
            if (!HabitatWorkerRules.CanLevelUp(settings, world.State, worker)) return HabitatCommandResult.MaxLevel;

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
