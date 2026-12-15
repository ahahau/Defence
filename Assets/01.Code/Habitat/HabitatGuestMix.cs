using System.Collections.Generic;

namespace Code.Habitat
{
    /// <summary>
    /// 손님 목적 추첨표. 광맥 수 : 버섯밭 수 : 일꾼이 붙은 시설 수다.
    /// 추첨(<see cref="HabitatWorld"/>)과 화면의 비율 표시가 같은 수를 쓴다(개선 기획 5장).
    /// </summary>
    public readonly struct HabitatGuestMix
    {
        public HabitatGuestMix(int ore, int plant, int fight)
        {
            Ore = ore;
            Plant = plant;
            Fight = fight;
        }

        public int Ore { get; }
        public int Plant { get; }
        public int Fight { get; }
        public int Total => Ore + Plant + Fight;

        /// <summary>비교용 한 값(같은 판에서 바뀌었는지만 본다).</summary>
        public int Key => (Ore * 1000 + Plant) * 1000 + Fight;

        public static HabitatGuestMix Of(IReadOnlyList<HabitatFacility> facilities, IReadOnlyList<HabitatWorker> workers)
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

        /// <summary>일꾼 없는 시설 하나를 더 놓은 뒤의 표.</summary>
        public HabitatGuestMix WithFacility(HabitatFacilityKind kind) =>
            kind == HabitatFacilityKind.Ore ? new HabitatGuestMix(Ore + 1, Plant, Fight) : new HabitatGuestMix(Ore, Plant + 1, Fight);

        /// <summary>
        /// 화면에 쓰는 백분율. 채굴 · 채집은 반올림하고 전투는 나머지로 채워 합이 100이 되게 한다. 표가 비면 모두 0.
        /// </summary>
        public void Percents(out int ore, out int plant, out int fight)
        {
            if (Total == 0)
            {
                ore = plant = fight = 0;
                return;
            }
            ore = (int)System.Math.Round(Ore * 100.0 / Total, System.MidpointRounding.AwayFromZero);
            plant = (int)System.Math.Round(Plant * 100.0 / Total, System.MidpointRounding.AwayFromZero);
            if (ore + plant > 100) plant = 100 - ore;
            fight = Fight == 0 ? 0 : 100 - ore - plant;
            if (Fight == 0) plant = 100 - ore;
        }
    }
}
