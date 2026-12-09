using System;

namespace Code.Habitat
{
    /// <summary>던전 등급(K10). 점수는 줄지 않으므로 등급도 내려가지 않는다.</summary>
    public static class HabitatGradeRules
    {
        /// <summary>등급 g에 닿는 누적 점수. 문턱이 10 × (n + 1)이면 5 × g × (g + 1)이다.</summary>
        public static int PointsToReach(HabitatSettings settings, int grade)
        {
            if (grade <= 0) return 0;
            return settings.GradeStepPoints * grade * (grade + 1) / 2;
        }

        public static int GradeFromPoints(HabitatSettings settings, int points)
        {
            int grade = 0;
            while (PointsToReach(settings, grade + 1) <= points) grade++;
            return grade;
        }

        /// <summary>
        /// 동시 손님 상한 3 + 0.9 × 등급. .5는 0에서 먼 쪽으로 올린다(기술 기본값 제안, 등급 5 = 8).
        /// 옛 DungeonGradeRules는 Mathf.RoundToInt라 7이었다(점검 보고 P9).
        /// </summary>
        public static int GuestCap(HabitatSettings settings, int grade) =>
            settings.BaseGuestCap + (int)Math.Round(settings.GuestCapPerGrade * grade, MidpointRounding.AwayFromZero);

        /// <summary>옛 이름표를 낮은 등급에 붙인다(K10).</summary>
        public static string Label(int grade)
        {
            if (grade >= 12) return "전설";
            if (grade >= 8) return "악명";
            if (grade >= 5) return "소문난";
            if (grade >= 3) return "알려진";
            if (grade >= 1) return "무명";
            return "빈 굴";
        }
    }
}
