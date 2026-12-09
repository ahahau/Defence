using System.Collections.Generic;

namespace Code.Habitat
{
    /// <summary>시설 회분 · 강화 · 재생 · 치우기 계산(K1-6 · K6 · T3).</summary>
    public static class HabitatFacilityRules
    {
        public static int MaxStock(HabitatSettings settings, HabitatFacility facility) =>
            settings.FacilityBaseStock + settings.StockPerUpgrade * facility.Upgrades;

        public static bool IsRegenerating(HabitatFacility facility) => facility.RegenRemaining > 0f;

        /// <summary>지금 손님이 와서 바로 쓸 수 있는가(회분이 남고 재생 중이 아님).</summary>
        public static bool HasStock(HabitatFacility facility) => facility.Stock > 0 && !IsRegenerating(facility);

        /// <summary>재생 시간 = 기본 ÷ (1 + 일하는 일꾼 재생 효과 합). 효과 합은 0.1 = +10%다(K1-6).</summary>
        public static float RegenSeconds(HabitatSettings settings, float workerRegenSum) =>
            settings.BaseRegenSeconds / (1f + (workerRegenSum < 0f ? 0f : workerRegenSum));

        /// <summary>치우면 돌려받는 마력. 쓴 마력 전체의 절반이고 소수는 그대로 둔다(마력은 소수로 쌓는다).</summary>
        /// <summary>지금 일꾼 효과로 다시 차기까지 남은 실제 초.</summary>
        public static float RegenSecondsLeft(HabitatFacility facility, float workerRegenSum) =>
            facility.RegenRemaining / (1f + (workerRegenSum < 0f ? 0f : workerRegenSum));

        public static double RemoveRefund(HabitatSettings settings, HabitatFacility facility) =>
            facility.Spent * (double)settings.RemoveRefundRatio;

        /// <summary>광맥 · 식물을 합쳐 하나만 남은 시설은 치울 수 없다(F3, 2026-12-09 사용자 "마지막 자원 시설 1개는 치우지 못함").</summary>
        public static bool IsLastFacility(IReadOnlyList<HabitatFacility> facilities) => facilities.Count <= 1;

        public static bool CanUpgrade(HabitatSettings settings, HabitatFacility facility) =>
            facility.Upgrades < settings.MaxUpgrades;
    }
}
