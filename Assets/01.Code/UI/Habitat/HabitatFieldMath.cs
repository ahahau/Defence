using Code.Habitat;
using UnityEngine;

namespace Code.UI.Habitat
{
    /// <summary>칸 ↔ 월드 좌표. 칸 하나가 1유닛이고, 지도의 y(아래로 늘어남)는 월드에서 −y다.</summary>
    public static class HabitatFieldMath
    {
        /// <summary>버섯 굴 안 웅덩이(R1). 걷지도 놓지도 못하는 장식 칸이다.</summary>
        public static bool IsDecorativeWater(HabitatMap map, int x, int y) => map.IsWater(x, y);

        /// <summary>물 장식을 포함한 월드 경계. 시설 설치/통행 경계와 분리한다.</summary>
        public static Rect VisualBounds(HabitatMap map)
        {
            int minX = map.Width;
            int minY = map.Height;
            int maxX = -1;
            int maxY = -1;
            for (int y = 0; y < map.Height; y++)
            {
                for (int x = 0; x < map.Width; x++)
                {
                    if (!map.IsGround(x, y) && !IsDecorativeWater(map, x, y)) continue;
                    minX = Mathf.Min(minX, x);
                    minY = Mathf.Min(minY, y);
                    maxX = Mathf.Max(maxX, x);
                    maxY = Mathf.Max(maxY, y);
                }
            }
            return maxX < 0 ? Rect.zero : Rect.MinMaxRect(minX, -(maxY + 1), maxX + 1, -minY);
        }

        private static bool NearSegment(Vector2 point, Vector2 start, Vector2 end)
        {
            Vector2 delta = end - start;
            float progress = Mathf.Clamp01(Vector2.Dot(point - start, delta) / delta.sqrMagnitude);
            return (point - start - delta * progress).sqrMagnitude < 1.25f * 1.25f;
        }

        /// <summary>노드 칸(벽 한 줄 포함)을 덮는 월드 사각형. 노드가 없으면 Rect.zero.</summary>
        public static Rect NodeBounds(HabitatMap map, int node)
        {
            int minX = map.Width;
            int minY = map.Height;
            int maxX = -1;
            int maxY = -1;
            for (int y = 0; y < map.Height; y++)
            {
                for (int x = 0; x < map.Width; x++)
                {
                    if (map.NodeOf(x, y) != node) continue;
                    minX = Mathf.Min(minX, x);
                    minY = Mathf.Min(minY, y);
                    maxX = Mathf.Max(maxX, x);
                    maxY = Mathf.Max(maxY, y);
                }
            }

            return maxX < 0 ? Rect.zero : Rect.MinMaxRect(minX - 1, -(maxY + 2), maxX + 2, -(minY - 1));
        }

        public static Vector3 CellCenter(int x, int y) => new Vector3(x + 0.5f, -(y + 0.5f), 0f);

        public static Vector3 CellCenter(Vector2Int cell) => CellCenter(cell.x, cell.y);

        /// <summary>2×2 시설의 가운데.</summary>
        public static Vector3 FacilityCenter(Vector2Int origin) => new Vector3(origin.x + 1f, -(origin.y + 1f), 0f);

        public static Vector2Int WorldToCell(Vector3 world) => new Vector2Int(Mathf.FloorToInt(world.x), Mathf.FloorToInt(-world.y));

        /// <summary>포인터가 2×2 가운데에 오도록 왼쪽 위 칸을 고른다.</summary>
        public static Vector2Int WorldToFacilityOrigin(Vector3 world) => new Vector2Int(Mathf.RoundToInt(world.x - 1f), Mathf.RoundToInt(-world.y - 1f));
    }
}
