using System.Collections.Generic;

namespace Code.Habitat
{
    /// <summary>
    /// 손님 목적 추첨표. 광맥 수 : 버섯밭 수 : 일꾼이 붙은 시설 수에 손님 유치 방침 배율을 곱한 값이다.
    /// 추첨(<see cref="HabitatWorld"/>)과 화면의 비율 표시가 같은 표를 쓴다(개선 기획 5 · 6장).
    /// </summary>
    public readonly struct HabitatGuestMix
    {
        public HabitatGuestMix(double ore, double plant, double fight)
        {
            Ore = ore;
            Plant = plant;
            Fight = fight;
        }

        public double Ore { get; }
        public double Plant { get; }
        public double Fight { get; }
        public double Total => Ore + Plant + Fight;

        /// <summary>비교용 한 값(같은 판에서 바뀌었는지만 본다).</summary>
        public int Key
        {
            get
            {
                Percents(out int ore, out int plant, out int fight);
                return (ore * 1000 + plant) * 1000 + fight;
            }
        }

        /// <summary>시설 표에 방침 배율을 곱한 표. 일반이면 시설 표 그대로다.</summary>
        public static HabitatGuestMix Of(HabitatSettings settings, HabitatWorldState state) =>
            Count(state.Facilities, state.Workers).Weighted(state.GuestPolicy, settings.GuestPolicyWeight);

        /// <summary>시설 표(광맥 수 · 버섯밭 수 · 일꾼이 붙은 시설 수).</summary>
        public static HabitatGuestMix Count(IReadOnlyList<HabitatFacility> facilities, IReadOnlyList<HabitatWorker> workers)
        {
            int ore = 0;
            int plant = 0;
            int fight = 0;
            for (int i = 0; i < facilities.Count; i++)
            {
                if (facilities[i].Kind == HabitatFacilityKind.Ore) ore++;
                else plant++;
                if (HabitatWorkerRules.CountAssigned(workers, facilities[i].Id) > 0) fight++;
            }
            return new HabitatGuestMix(ore, plant, fight);
        }

        /// <summary>방침이 고른 목적에 배율을 곱한다. 0인 목적은 0으로 남는다(없는 목적을 만들지 않음).</summary>
        public HabitatGuestMix Weighted(HabitatGuestPolicy policy, double weight)
        {
            if (policy == HabitatGuestPolicy.Gather) return new HabitatGuestMix(Ore * weight, Plant * weight, Fight);
            if (policy == HabitatGuestPolicy.Fight) return new HabitatGuestMix(Ore, Plant, Fight * weight);
            return this;
        }

        /// <summary>일꾼 없는 시설 하나를 더 놓은 뒤의 시설 표(배율 전).</summary>
        public HabitatGuestMix WithFacility(HabitatFacilityKind kind) =>
            kind == HabitatFacilityKind.Ore ? new HabitatGuestMix(Ore + 1, Plant, Fight) : new HabitatGuestMix(Ore, Plant + 1, Fight);

        /// <summary>
        /// 화면에 쓰는 백분율. 채굴 · 채집은 반올림하고 전투는 나머지로 채워 합이 100이 되게 한다. 표가 비면 모두 0.
        /// </summary>
        public void Percents(out int ore, out int plant, out int fight)
        {
            double total = Total;
            if (total <= 0d)
            {
                ore = plant = fight = 0;
                return;
            }
            ore = (int)System.Math.Round(Ore * 100.0 / total, System.MidpointRounding.AwayFromZero);
            plant = (int)System.Math.Round(Plant * 100.0 / total, System.MidpointRounding.AwayFromZero);
            if (ore + plant > 100) plant = 100 - ore;
            if (Fight <= 0d)
            {
                plant = 100 - ore;
                fight = 0;
                return;
            }
            fight = 100 - ore - plant;
        }
    }
}
