using System;
using UnityEngine;

namespace Code.Habitat
{
    /// <summary>시작할 때 미리 놓인 시설 하나의 종류와 왼쪽 위 칸(7-1).</summary>
    [Serializable]
    public struct HabitatFacilityPlacement
    {
        public HabitatFacilityPlacement(HabitatFacilityKind kind, Vector2Int cell)
        {
            Kind = kind;
            Cell = cell;
        }

        [field: SerializeField] public HabitatFacilityKind Kind { get; private set; }
        [field: SerializeField] public Vector2Int Cell { get; private set; }
    }
}
