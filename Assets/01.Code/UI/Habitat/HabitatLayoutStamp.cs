using System.Collections.Generic;
using Code.Habitat;

namespace Code.UI.Habitat
{
    /// <summary>시설 · 장식 배치가 바뀌었는지 알아보는 값. 놓기 판정 캐시를 언제 다시 계산할지 정한다.</summary>
    public static class HabitatLayoutStamp
    {
        public static int Compute(IReadOnlyList<HabitatFacility> facilities, IReadOnlyList<HabitatDecoration> decorations)
        {
            unchecked
            {
                int stamp = 17 + facilities.Count;
                for (int i = 0; i < facilities.Count; i++)
                {
                    HabitatFacility facility = facilities[i];
                    stamp = stamp * 31 + facility.Id;
                    stamp = stamp * 31 + facility.Cell.x;
                    stamp = stamp * 31 + facility.Cell.y;
                }

                stamp = stamp * 31 + decorations.Count;
                for (int i = 0; i < decorations.Count; i++)
                {
                    HabitatDecoration decoration = decorations[i];
                    stamp = stamp * 31 + decoration.Id;
                    stamp = stamp * 31 + decoration.Cell.x;
                    stamp = stamp * 31 + decoration.Cell.y;
                }

                return stamp;
            }
        }
    }
}
