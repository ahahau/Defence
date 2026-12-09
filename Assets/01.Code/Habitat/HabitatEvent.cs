using UnityEngine;

namespace Code.Habitat
{
    /// <summary>
    /// 한 번의 <see cref="HabitatWorld.Tick"/> 동안 일어난 일 하나. 저장하지 않고 화면이 읽기만 한다.
    /// </summary>
    public readonly struct HabitatEvent
    {
        public HabitatEvent(HabitatEventKind kind, Vector2Int facilityCell, int value)
        {
            Kind = kind;
            FacilityCell = facilityCell;
            Value = value;
        }

        public HabitatEventKind Kind { get; }

        /// <summary>일이 일어난 시설의 왼쪽 아래 칸.</summary>
        public Vector2Int FacilityCell { get; }

        /// <summary>얻은 점수(만족 · 승리) 또는 진화한 일꾼 번호.</summary>
        public int Value { get; }
    }
}
