using System;

namespace Code.Habitat
{
    /// <summary>타이틀 이어하기 아래에 보이는 판 정보 한 줄(2026-12-15 사용자 "판 정보 보이기" · "목업대로").</summary>
    public static class HabitatTitleSummaryRules
    {
        /// <summary>
        /// "등급 12 · 목표 4/8 · 57분". 목표를 모두 마쳤으면 "등급 31 · 목표 완료 · 용사 3회차 · 2시간 40분"이다.
        /// 이긴 용사 회차가 없으면 회차는 뺀다. 판이 없으면 빈 글이다.
        /// </summary>
        public static string Text(HabitatSettings settings, HabitatWorldState state)
        {
            if (settings == null || state == null) return string.Empty;

            int grade = HabitatGradeRules.GradeFromPoints(settings, state.GradePoints);
            string time = Duration(state.Time);
            if (state.GoalsDone < HabitatChallengeRules.GoalCount)
                return $"등급 {grade} · 목표 {Math.Max(0, state.GoalsDone)}/{HabitatChallengeRules.GoalCount} · {time}";

            int laps = HabitatChallengeRules.HeroLapsWon(state);
            return laps > 0 ? $"등급 {grade} · 목표 완료 · 용사 {laps}회차 · {time}" : $"등급 {grade} · 목표 완료 · {time}";
        }

        /// <summary>판이 흐른 게임 시간을 분 단위로 쓴다. 1시간부터 "2시간 40분", 딱 맞으면 "3시간".</summary>
        public static string Duration(double seconds)
        {
            int minutes = (int)Math.Floor(Math.Max(0d, seconds) / 60d);
            if (minutes < 60) return $"{minutes}분";
            int hours = minutes / 60;
            int rest = minutes % 60;
            return rest == 0 ? $"{hours}시간" : $"{hours}시간 {rest}분";
        }
    }
}
