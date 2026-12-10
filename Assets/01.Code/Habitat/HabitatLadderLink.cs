using UnityEngine;

namespace Code.Habitat
{
    /// <summary>두 노드를 잇는 사다리 한 쌍(R2 · R7). 손님은 한쪽 사다리 칸에서 다른 쪽 사다리 칸으로 순간 이동한다.</summary>
    public readonly struct HabitatLadderLink
    {
        public HabitatLadderLink(Vector2Int from, Vector2Int to, int fromNode, int toNode)
        {
            From = from;
            To = to;
            FromNode = fromNode;
            ToNode = toNode;
        }

        /// <summary>야영지에 가까운 쪽 사다리 칸.</summary>
        public Vector2Int From { get; }

        /// <summary>먼 쪽 사다리 칸.</summary>
        public Vector2Int To { get; }

        public int FromNode { get; }
        public int ToNode { get; }
    }
}
