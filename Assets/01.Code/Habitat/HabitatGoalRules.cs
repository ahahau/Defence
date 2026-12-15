namespace Code.Habitat
{
    /// <summary>
    /// 첫 성장 목표(F1, 2026-12-09 사용자): 등급 3 이상(2026-12-15 사용자 W4 "목표 1 등급 5 → 3", 처음 15분에 볼 것, 케주얼 전환 21장)과 진화 일꾼 1명 이상.
    /// 순서는 상관없고, 다 이뤄도 보상 · 끝 없이 계속 운영한다.
    /// 저장된 등급과 일꾼 진화로 다시 판정하므로 예전 저장도 그대로 맞는다.
    /// </summary>
    public static class HabitatGoalRules
    {
        public const int TargetGrade = 3;

        public static bool GradeDone(HabitatWorld world) => world.Grade >= TargetGrade;

        public static bool EvolveDone(HabitatWorldState state)
        {
            for (int i = 0; i < state.Workers.Count; i++) if (state.Workers[i].Evolved) return true;
            return false;
        }

        public static bool IsComplete(HabitatWorld world) => GradeDone(world) && EvolveDone(world.State);

        /// <summary>목표를 막 이뤘고 아직 알리지 않았으면 알린 것으로 적고 true. 한 판에 한 번만 true다.</summary>
        public static bool TakeCompletionNotice(HabitatWorld world)
        {
            if (world.State.GoalNoticed || !IsComplete(world)) return false;

            world.State.GoalNoticed = true;
            return true;
        }
    }
}
