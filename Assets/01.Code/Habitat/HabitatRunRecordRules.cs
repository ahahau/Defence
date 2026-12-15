using System.Collections.Generic;

namespace Code.Habitat
{
    /// <summary>
    /// 끝맺음 카드(W10, 2026-12-15 사용자 "이대로 구현", 목업 habitat-run-record-20261215). 목표 8을 마칠 때와 용사 상한 회차를 처음 이길 때 한 번씩 띄우고,
    /// 보여 줬다는 표시는 판에 저장한다. 예전 저장이 이미 그 지점을 지났으면 불러온 뒤 한 번 뜬다.
    /// </summary>
    public static class HabitatRunRecordRules
    {
        /// <summary>띄울 카드가 있으면 보여 줬다고 표시하고 돌려준다. 목표 8 카드가 먼저다.</summary>
        public static HabitatRunRecordCard TakeCard(HabitatWorldState state)
        {
            if (!state.RecordGoalShown && state.GoalsDone >= HabitatChallengeRules.GoalCount)
            {
                state.RecordGoalShown = true;
                return HabitatRunRecordCard.GoalsDone;
            }

            if (!state.RecordCapShown && HabitatChallengeRules.IsHeroLapCapped(state))
            {
                state.RecordCapShown = true;
                return HabitatRunRecordCard.HeroCap;
            }

            return HabitatRunRecordCard.None;
        }

        /// <summary>설정 창의 "판 기록" 단추는 목표 8을 마친 뒤에만 보인다.</summary>
        public static bool CanReplay(HabitatWorldState state) => state.GoalsDone >= HabitatChallengeRules.GoalCount;

        public static HabitatRunRecord Build(HabitatWorld world)
        {
            HabitatWorldState state = world.State;
            HabitatRegular top = TopRegular(state.Regulars);
            int heroLap = HabitatChallengeRules.HasWon(state, HabitatChallengeRules.FinalStage) ? HabitatChallengeRules.HeroLapsWon(state) : 0;
            return new HabitatRunRecord(state.Time, state.SatisfiedGuests, state.FightWins, state.FightDuels, top != null ? top.Name : string.Empty, top != null ? top.Visits : 0,
                heroLap, world.Grade, HabitatChallengeRules.CountOpenNodes(world), world.Map.NodeCount);
        }

        // 방문이 가장 많은 단골. 같으면 명부에 먼저 든 쪽.
        private static HabitatRegular TopRegular(List<HabitatRegular> regulars)
        {
            HabitatRegular top = null;
            if (regulars == null) return null;
            for (int i = 0; i < regulars.Count; i++)
            {
                if (regulars[i] != null && (top == null || regulars[i].Visits > top.Visits)) top = regulars[i];
            }

            return top;
        }
    }
}
