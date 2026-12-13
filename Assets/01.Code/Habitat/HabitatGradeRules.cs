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
        /// 0.9f를 double로 곱하면 4.4999999가 돼 7로 내려가므로 decimal(0.9 그대로)로 곱한다(2026-12-09 사용자 "고쳐 줘").
        /// </summary>
        public static int GuestCap(HabitatSettings settings, int grade, int callLevel = 0) =>
            settings.BaseGuestCap + (int)Math.Round((decimal)settings.GuestCapPerGrade * grade, MidpointRounding.AwayFromZero)
            + settings.CallCapPerLevel * callLevel;

        /// <summary>
        /// 빈자리가 있을 때 다음 손님까지 초. 등급이 오를수록 짧아진다(2026-12-09 사용자 "등급마다 더 자주 오게").
        /// 손님 부르기 단계로 한 번 더 나눈다(등급 몫과 곱해진다). 시작 뒤 연 노드 수로도 한 번 더 나눈다(2026-12-13 노드마다 +3%).
        /// </summary>
        public static float GuestInterval(HabitatSettings settings, int grade, int callLevel = 0, int nodesOpened = 0) =>
            settings.GuestIntervalSeconds / (1f + settings.GuestRatePerGrade * grade) / (1f + settings.CallSpeedPerLevel * callLevel)
            / (1f + settings.NodeSpeedPerOpen * nodesOpened);

        /// <summary>손님 부르기 다음 단계 값: 첫 값 + 오름 × 단계(300 · 600 · 900 …). 정수를 넘으면 int 최대값으로 묶는다.</summary>
        public static int CallCost(HabitatSettings settings, int callLevel)
        {
            long cost = settings.CallBaseCost + (long)settings.CallCostStep * Math.Max(0, callLevel);
            return cost >= int.MaxValue ? int.MaxValue : (int)cost;
        }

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
