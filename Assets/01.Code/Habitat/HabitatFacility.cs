using System;
using UnityEngine;

namespace Code.Habitat
{
    /// <summary>놓인 시설 하나(광맥 · 식물, 2×2)의 진행 상태. 계산은 HabitatFacilityRules가 맡는다.</summary>
    [Serializable]
    public sealed class HabitatFacility
    {
        /// <summary>바뀌지 않는 식별자. 놓은 순서이기도 하다(동률은 먼저 놓은 시설).</summary>
        [field: SerializeField] public int Id { get; set; }

        [field: SerializeField] public HabitatFacilityKind Kind { get; set; }

        /// <summary>왼쪽 위 칸. 시설은 여기서 오른쪽 · 아래로 2칸씩 차지한다.</summary>
        [field: SerializeField] public Vector2Int Cell { get; set; }

        [field: SerializeField] public int Upgrades { get; set; }

        /// <summary>남은 회분.</summary>
        [field: SerializeField] public int Stock { get; set; }

        /// <summary>다시 차기까지 남은 기본 초(일꾼 효과 없을 때 기준). 일하는 일꾼 효과만큼 빨리 줄어든다. 0이면 재생 중이 아니다.</summary>
        [field: SerializeField] public float RegenRemaining { get; set; }

        /// <summary>이 시설에 쓴 마력(놓기 + 강화). 미리 놓인 시설은 0이다.</summary>
        [field: SerializeField] public int Spent { get; set; }

        /// <summary>오는 중이거나 쓰는 중인 손님. 없으면 -1.</summary>
        [field: SerializeField] public int HolderGuestId { get; set; } = -1;
    }
}
