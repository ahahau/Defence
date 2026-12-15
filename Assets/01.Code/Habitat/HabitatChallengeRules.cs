using System;
using System.Collections.Generic;

namespace Code.Habitat
{
    /// <summary>
    /// 목표 사슬(안 E)과 도전 단계 표(목표 사슬 기획 2 · 3장). 상태를 바꾸지 않는다.
    /// 목표 1은 첫 성장 목표(F1) 그대로다. 목표 n(2 ~ 8)은 도전 n - 1단계 승리와 목표별 조건을 본다.
    /// 목표 6 ~ 8과 도전 5 · 6 · 최종(용사)은 2026-12-10 사용자 "목표 3개 + 최종 도전"이다.
    /// </summary>
    public static class HabitatChallengeRules
    {
        public const int StageCount = 7;
        public const int GoalCount = 8;

        /// <summary>마지막 단계(용사). 목표 7을 마치면 열리고, 이기는 것이 목표 8의 조건이다.</summary>
        public const int FinalStage = StageCount;

        /// <summary>목표 n(1 ~ 5)의 등급 조건.</summary>
        public static int GoalGrade(int goal) => goal switch
        {
            1 => HabitatGoalRules.TargetGrade,
            // 목표 1을 등급 3으로 당긴 뒤 3씩 고르게 오른다(2026-12-15 사용자 "목표 2만 9 → 6" · "3 · 6 · 9 · … · 24로 맞춤", 케주얼 전환 21장).
            2 => 6,
            3 => 9,
            4 => 12,
            5 => 15,
            6 => 18,
            7 => 21,
            // 목표 8도 등급 조건을 둬 목표 7 뒤 몇 분 만에 끝나지 않게 한다(2026-12-10 측정 뒤 사용자, 2026-12-15 27 → 24).
            _ => 24
        };

        /// <summary>목표 n의 진화 일꾼 수 조건. 없으면 0.</summary>
        public static int GoalEvolved(int goal) => goal == 1 ? 1 : goal == 3 ? 2 : 0;

        /// <summary>목표 n이 진화한 골렘 1명 · 꽃눈 1명을 요구하는가(목표 6).</summary>
        public static bool GoalNeedsEvolvedKinds(int goal) => goal == 6;

        /// <summary>목표 n이 노드를 모두 열기를 요구하는가(목표 7).</summary>
        public static bool GoalNeedsAllNodes(int goal) => goal == 7;

        /// <summary>목표 n이 요구하는 최대 강화 시설 수. 없으면 0(목표 8은 2).</summary>
        public static int GoalMaxUpgraded(int goal) => goal == 8 ? 2 : 0;

        /// <summary>목표 n에 더한 행동 조건(케주얼 전환 22장 "안 1"). 목표 1은 없다. 목표 8은 부르기 단계(2026-12-15 처음 장식 13종 → 같은 날 사용자 "장식 13종 → 부름으로 바꾸기", 네 조건은 목표 줄에 들지 않음).</summary>
        public static HabitatGoalAction GoalAction(int goal) => goal switch
        {
            2 => HabitatGoalAction.DecorationKinds,
            3 => HabitatGoalAction.CallLevel,
            4 => HabitatGoalAction.Upgrades,
            5 => HabitatGoalAction.RegularReturns,
            6 => HabitatGoalAction.DecorationKinds,
            7 => HabitatGoalAction.CallLevel,
            8 => HabitatGoalAction.CallLevel,
            _ => HabitatGoalAction.None
        };

        /// <summary>
        /// 목표 n의 행동 조건 수(2026-12-15 사용자 "안 A"). 장식 5종(기본 전부) · 부르기 5단계 · 강화 12번 · 단골 재방문 3번 · 장식 9종(기본 + 얼음) · 부르기 16단계(19에서 낮춤, 같은 날 사용자 "16으로").
        /// 장식 종류 값 합은 등급만 기다리는 동안 들어오는 마력(측정 약 4,000 · 16,000)에 가깝고, 부르기 단계는 봇이 그 목표에 닿는 단계다.
        /// </summary>
        public static int GoalActionNeed(int goal) => goal switch
        {
            2 => 5,
            3 => 5,
            4 => 12,
            5 => 3,
            6 => 9,
            7 => 16,
            8 => 19,
            _ => 0
        };

        /// <summary>
        /// 목표 4 · 5에 하나 더 붙는 행동 조건(2026-12-15 사용자 "안 1: 조건 하나씩 더하기"). 강화 · 재방문은 마력을 거의 쓰지 않아 등급만 10분쯤 기다렸다.
        /// 부르기 단계는 봇이 그 목표에 닿는 단계(8 · 11)로, 목표 7처럼 마지막 조건이 되지 않게 잡았다.
        /// </summary>
        public static HabitatGoalAction GoalExtraAction(int goal) => goal == 4 || goal == 5 ? HabitatGoalAction.CallLevel : HabitatGoalAction.None;

        /// <summary>목표 n의 둘째 행동 조건 수. 목표 4 부르기 8단계 · 목표 5 부르기 11단계.</summary>
        public static int GoalExtraActionNeed(int goal) => goal switch
        {
            4 => 8,
            5 => 11,
            _ => 0
        };

        /// <summary>행동 조건을 지금 상태로 센다.</summary>
        public static int CountGoalAction(HabitatWorld world, HabitatGoalAction action)
        {
            HabitatWorldState state = world.State;
            int count = 0;
            switch (action)
            {
                case HabitatGoalAction.DecorationKinds:
                    int kinds = 0;
                    for (int i = 0; i < state.Decorations.Count; i++) kinds |= 1 << (int)state.Decorations[i].Kind;
                    for (; kinds != 0; kinds &= kinds - 1) count++;
                    return count;
                case HabitatGoalAction.CallLevel:
                    return state.CallLevel;
                case HabitatGoalAction.Upgrades:
                    for (int i = 0; i < state.Facilities.Count; i++) count += state.Facilities[i].Upgrades;
                    return count;
                case HabitatGoalAction.RegularReturns:
                    for (int i = 0; i < state.Regulars.Count; i++) count += Math.Max(0, state.Regulars[i].Visits - 1);
                    return count;
                default:
                    return 0;
            }
        }

        /// <summary>목표 n이 요구하는 도전 단계 승리. 없으면 0.</summary>
        public static int GoalStageWin(int goal) => goal >= 2 ? goal - 1 : 0;

        public static int CountEvolved(HabitatWorldState state)
        {
            int count = 0;
            for (int i = 0; i < state.Workers.Count; i++) if (state.Workers[i].Evolved) count++;
            return count;
        }

        public static bool HasEvolved(HabitatWorldState state, HabitatWorkerKind kind)
        {
            for (int i = 0; i < state.Workers.Count; i++) if (state.Workers[i].Evolved && state.Workers[i].Kind == kind) return true;
            return false;
        }

        /// <summary>진화한 골렘 · 꽃눈 중 갖춘 종류 수(0 ~ 2).</summary>
        public static int CountEvolvedKinds(HabitatWorldState state) =>
            (HasEvolved(state, HabitatWorkerKind.Golem) ? 1 : 0) + (HasEvolved(state, HabitatWorkerKind.Flower) ? 1 : 0);

        public static int CountOpenNodes(HabitatWorld world)
        {
            int count = 0;
            for (int i = 0; i < world.Map.NodeCount; i++) if (world.Map.IsNodeOpen(i)) count++;
            return count;
        }

        public static int CountMaxUpgraded(HabitatWorld world)
        {
            int count = 0;
            List<HabitatFacility> facilities = world.State.Facilities;
            for (int i = 0; i < facilities.Count; i++) if (facilities[i].Upgrades >= world.Settings.MaxUpgrades) count++;
            return count;
        }

        public static bool HasWon(HabitatWorldState state, int stage) => stage >= 1 && (state.ChallengeWinMask & (1 << (stage - 1))) != 0;

        /// <summary>목표 n의 조건을 지금 모두 만족하는가(순서 상관없음).</summary>
        public static bool GoalMet(HabitatWorld world, int goal)
        {
            if (world.Grade < GoalGrade(goal)) return false;
            if (CountEvolved(world.State) < GoalEvolved(goal)) return false;
            if (GoalNeedsEvolvedKinds(goal) && CountEvolvedKinds(world.State) < 2) return false;
            if (GoalNeedsAllNodes(goal) && CountOpenNodes(world) < world.Map.NodeCount) return false;
            if (CountMaxUpgraded(world) < GoalMaxUpgraded(goal)) return false;
            if (CountGoalAction(world, GoalAction(goal)) < GoalActionNeed(goal)) return false;
            if (CountGoalAction(world, GoalExtraAction(goal)) < GoalExtraActionNeed(goal)) return false;
            int stage = GoalStageWin(goal);
            return stage == 0 || HasWon(world.State, stage);
        }

        /// <summary>단계가 열렸는가. 목표 n을 마치면 n단계가 열린다.</summary>
        public static bool IsUnlocked(HabitatWorldState state, int stage) => stage >= 1 && stage <= StageCount && state.GoalsDone >= stage;

        public static int Strength(HabitatSettings settings, int stage) => Pick(settings.ChallengeStrengths, stage);

        public static int MaxHealth(HabitatSettings settings, int stage) => Strength(settings, stage) * settings.FightHealthPerStrength;

        public static int Cost(HabitatSettings settings, int stage) => Pick(settings.ChallengeCosts, stage);

        public static int RewardMana(HabitatSettings settings, int stage) => Pick(settings.ChallengeRewardMana, stage);

        public static int Points(HabitatSettings settings, int stage) => Pick(settings.ChallengePoints, stage);

        // 용사 회차(2026-12-10 사용자 "용사 뒤 끝없는 도전"): n회차는 힘 96 그대로 시설 n곳을 차례로 이겨야 하고, 값 · 마력 · 점수가 n배다. 다음 회차만 부른다.

        /// <summary>이긴 용사 최고 회차. 회차가 생기기 전 저장에서 용사를 이겼으면 1이다.</summary>
        public static int HeroLapsWon(HabitatWorldState state) => Math.Max(state.HeroLapsWon, HasWon(state, FinalStage) ? 1 : 0);

        /// <summary>
        /// 용사 회차 상한(2026-12-15 사용자 "30회차", 케주얼 전환 18장). 노드를 다 열고 시설을 빈틈없이 놓으면 116곳까지 놓을 수 있어(2026-12-15 다시 셈) 상한이 회차를 묶는다.
        /// 상한을 이긴 뒤에는 상한 회차를 같은 값 · 보상으로 다시 부른다(사용자 "상한 회차를 계속 다시 부르기").
        /// </summary>
        public const int MaxHeroLap = 30;

        /// <summary>이 단계를 부르면 몇 회차인가. 용사는 최고 회차 + 1(상한까지), 다른 단계는 1.</summary>
        public static int NextLap(HabitatWorldState state, int stage) => stage == FinalStage ? Math.Min(HeroLapsWon(state) + 1, MaxHeroLap) : 1;

        /// <summary>용사 상한 회차를 이겼는가. 그러면 다음에도 상한 회차를 다시 부른다.</summary>
        public static bool IsHeroLapCapped(HabitatWorldState state) => HeroLapsWon(state) >= MaxHeroLap;

        public static int Cost(HabitatSettings settings, int stage, int lap) => Cost(settings, stage) * Math.Max(1, lap);

        // 용사 회차의 마력 보상은 회차와 상관없이 같다(값만 회차에 비례, 2026-12-10 사용자 "마력 보상 고정 4800").
        public static int RewardMana(HabitatSettings settings, int stage, int lap) => RewardMana(settings, stage);

        public static int Points(HabitatSettings settings, int stage, int lap) => Points(settings, stage) * Math.Max(1, lap);

        /// <summary>활동 일꾼이 있는(힘이 0보다 큰) 시설 수.</summary>
        public static int CountWorkingFacilities(HabitatWorld world)
        {
            int count = 0;
            List<HabitatFacility> facilities = world.State.Facilities;
            for (int i = 0; i < facilities.Count; i++)
            {
                if (HabitatDuelRules.FacilityPower(world.Settings, world.State.Workers, facilities[i]) > 0) count++;
            }

            return count;
        }

        /// <summary>
        /// 도전자가 distances의 출발 칸에 서 있을 때 다음에 갈 시설: 걸어서 가장 가까운, 활동 일꾼이 있는, visited에 없는 시설(거리가 같으면 먼저 놓은 시설).
        /// 없으면 null. 용사 회차 진행과 미리 보기가 같은 규칙을 쓴다.
        /// </summary>
        public static HabitatFacility NextFacility(HabitatWorld world, int[] distances, List<int> visited, out int workCell)
        {
            HabitatFacility next = null;
            workCell = -1;
            int bestDistance = int.MaxValue;
            List<HabitatFacility> facilities = world.State.Facilities;
            for (int i = 0; i < facilities.Count; i++)
            {
                HabitatFacility facility = facilities[i];
                if (visited.Contains(facility.Id)) continue;
                if (HabitatDuelRules.FacilityPower(world.Settings, world.State.Workers, facility) <= 0) continue;
                int cell = HabitatGridRules.FindWorkCell(world.Map, distances, facility.Cell);
                if (cell < 0 || distances[cell] >= bestDistance) continue;
                next = facility;
                workCell = cell;
                bestDistance = distances[cell];
            }

            return next;
        }

        /// <summary>
        /// start에서 용사 lap회차를 부르면 갈 시설 순서를 route에 채운다(지금 배치 · 일꾼 그대로라고 볼 때). 끝까지 갈 수 없으면 route가 lap보다 짧다.
        /// 지도가 바뀔 때만 부른다(거리 배열을 새로 만든다).
        /// </summary>
        public static void PredictRoute(HabitatWorld world, HabitatFacility start, int lap, List<HabitatFacility> route, List<int> visited)
        {
            route.Clear();
            visited.Clear();
            HabitatMap map = world.Map;
            bool[] blocked = HabitatGridRules.BuildBlocked(map, world.State.Facilities, world.State.Decorations);
            int[] distances = HabitatGridRules.Distances(map, blocked, map.ToIndex(map.Entry));
            int cell = HabitatGridRules.FindWorkCell(map, distances, start.Cell);
            if (cell < 0) return;

            route.Add(start);
            visited.Add(start.Id);
            while (route.Count < lap)
            {
                distances = HabitatGridRules.Distances(map, blocked, cell);
                HabitatFacility next = NextFacility(world, distances, visited, out cell);
                if (next == null) return;
                route.Add(next);
                visited.Add(next.Id);
            }
        }

        /// <summary>다음 도전까지 남은 게임 초. 0이면 대기 없음.</summary>
        public static float CooldownLeft(HabitatWorldState state) => (float)Math.Max(0d, state.NextChallengeAt - state.Time);

        /// <summary>이 시설로 이 단계를 지금 부를 수 있는가. 길이 이어졌는지는 부를 때 따로 본다.</summary>
        public static HabitatChallengeAvailability Check(HabitatWorld world, HabitatFacility facility, int stage)
        {
            HabitatWorldState state = world.State;
            if (!IsUnlocked(state, stage)) return HabitatChallengeAvailability.StageLocked;
            if (state.Challenge.IsActive) return HabitatChallengeAvailability.Busy;
            if (CooldownLeft(state) > 0f) return HabitatChallengeAvailability.Cooldown;
            if (facility == null) return HabitatChallengeAvailability.NoFacility;
            if (HabitatDuelRules.FacilityPower(world.Settings, state.Workers, facility) <= 0) return HabitatChallengeAvailability.NoWorkers;
            int lap = NextLap(state, stage);
            if (lap > 1 && CountWorkingFacilities(world) < lap) return HabitatChallengeAvailability.NotEnoughFacilities;
            if (state.Mana < Cost(world.Settings, stage, lap)) return HabitatChallengeAvailability.NotEnoughMana;
            return HabitatChallengeAvailability.Ready;
        }

        /// <summary>마친 목표 수를 알리지 않은 만큼 하나 꺼낸다. 예전 첫 목표 알림(GoalNoticed)은 목표 1로 센다.</summary>
        public static bool TakeGoalNotice(HabitatWorldState state, out int goal)
        {
            if (state.GoalsNoticed == 0 && state.GoalNoticed && state.GoalsDone >= 1) state.GoalsNoticed = 1;
            goal = 0;
            if (state.GoalsNoticed >= state.GoalsDone) return false;

            state.GoalsNoticed++;
            state.GoalNoticed = true;
            goal = state.GoalsNoticed;
            return true;
        }

        private static int Pick(int[] values, int stage)
        {
            if (values == null || values.Length == 0) return 0;
            int index = Math.Clamp(stage - 1, 0, values.Length - 1);
            return values[index];
        }
    }
}
