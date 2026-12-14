using System;
using UnityEngine;

namespace Code.Habitat
{
    /// <summary>단골 명부 한 사람(2026-12-14 사용자 "단골 손님", 케주얼 전환 17장). 효과는 없고 구경만 한다.</summary>
    [Serializable]
    public sealed class HabitatRegular
    {
        [field: SerializeField] public string Name { get; set; }

        /// <summary>처음 왔을 때의 목적. 다시 올 때 이어받는다(사용자 "목적 · 옷 색 모두").</summary>
        [field: SerializeField] public HabitatGuestPurpose Purpose { get; set; }

        /// <summary>옷 색을 고르는 값 + 1. 처음 왔을 때 손님 번호에서 정한다.</summary>
        [field: SerializeField] public int LookId { get; set; }

        /// <summary>지금까지 온 횟수. 처음 방문이 1이다.</summary>
        [field: SerializeField] public int Visits { get; set; }

        /// <summary>마지막으로 들어온 판 시간(초). 명부가 차면 가장 오래된 사람을 지운다.</summary>
        [field: SerializeField] public double LastVisit { get; set; }
    }
}
