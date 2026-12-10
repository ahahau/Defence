using System;
using UnityEngine;

namespace Code.Habitat
{
    /// <summary>놓인 장식 하나. 열린 노드의 빈 바닥 한 칸을 차지하고 손님은 지나가지 못한다(2026-12-10 사용자).</summary>
    [Serializable]
    public sealed class HabitatDecoration
    {
        [field: SerializeField] public int Id { get; set; }

        [field: SerializeField] public HabitatDecorationKind Kind { get; set; }

        [field: SerializeField] public Vector2Int Cell { get; set; }
    }
}
