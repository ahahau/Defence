using System.Collections.Generic;

namespace Code.Habitat
{
    /// <summary>
    /// 새 판 안내 카드 10단계(2026-12-09 사용자 "본판 안 단계 카드" · "새 게임마다" · 9단계 안 그대로,
    /// 10단계 손님 부르기는 같은 날 사용자 "마지막에 10단계 추가", 11 장식 · 12 용사 회차는 2026-12-10 사용자 "이어 붙이기").
    /// 단계마다 넘어가는 조건이 있고, 이미 된 단계는 바로 넘긴다. 진행은 판 상태에 남아 이어 하면 그 단계부터 보인다.
    /// </summary>
    public static class HabitatTutorialRules
    {
        public const int StepCount = 12;

        public static bool IsVisible(HabitatWorldState state) => !state.TutorialClosed && state.TutorialStep < StepCount;

        /// <summary>조건이 된 단계를 모두 넘긴다. 단계가 바뀌었으면 true.</summary>
        public static bool Advance(HabitatWorld world)
        {
            HabitatWorldState state = world.State;
            int before = state.TutorialStep;
            while (state.TutorialStep < StepCount && IsDone(state, state.TutorialStep)) state.TutorialStep++;
            return state.TutorialStep != before;
        }

        public static void Close(HabitatWorldState state) => state.TutorialClosed = true;

        /// <summary>닫아 둔 안내를 지금 단계부터 다시 보인다(2026-12-09 사용자 설정 창 "안내 다시 보기").</summary>
        public static void Reopen(HabitatWorldState state) => state.TutorialClosed = false;

        /// <summary>다시 볼 수 있는 안내인가. 이미 보이거나 10단계를 다 마쳤으면 false.</summary>
        public static bool CanReopen(HabitatWorldState state) => state.TutorialClosed && state.TutorialStep < StepCount;

        // 매 프레임 불리므로 람다 없이 목록을 직접 훑는다.
        private static bool IsDone(HabitatWorldState state, int step)
        {
            List<HabitatFacility> facilities = state.Facilities;
            List<HabitatWorker> workers = state.Workers;
            switch (step)
            {
                case 0: return state.FacilitiesPlaced > 0;
                case 1: return state.GradePoints > 0;
                case 2:
                    for (int i = 0; i < facilities.Count; i++) if (facilities[i].Upgrades > 0) return true;
                    return false;
                case 3: return workers.Count > 0;
                case 4:
                    for (int i = 0; i < workers.Count; i++) if (workers[i].FacilityId >= 0) return true;
                    return false;
                case 5: return state.DuelsFought > 0;
                case 6:
                    for (int i = 0; i < facilities.Count; i++) if (HabitatWorkerRules.CountAssigned(workers, facilities[i].Id) >= 2) return true;
                    return false;
                case 7:
                    for (int i = 0; i < workers.Count; i++) if (workers[i].Level >= 2) return true;
                    return false;
                case 8:
                    for (int i = 0; i < workers.Count; i++) if (workers[i].Evolved) return true;
                    return false;
                case 9: return state.CallLevel > 0;
                case 10: return state.Decorations.Count > 0;
                case 11: return HabitatChallengeRules.HeroLapsWon(state) >= 2;
                default: return true;
            }
        }
    }
}
