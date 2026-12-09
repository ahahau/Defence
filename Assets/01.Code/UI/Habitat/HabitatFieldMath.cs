using UnityEngine;

namespace Code.UI.Habitat
{
    /// <summary>칸 ↔ 월드 좌표. 칸 하나가 1유닛이고, 지도의 y(아래로 늘어남)는 월드에서 −y다.</summary>
    public static class HabitatFieldMath
    {
        public static Vector3 CellCenter(int x, int y) => new Vector3(x + 0.5f, -(y + 0.5f), 0f);

        public static Vector3 CellCenter(Vector2Int cell) => CellCenter(cell.x, cell.y);

        /// <summary>2×2 시설의 가운데.</summary>
        public static Vector3 FacilityCenter(Vector2Int origin) => new Vector3(origin.x + 1f, -(origin.y + 1f), 0f);

        public static Vector2Int WorldToCell(Vector3 world) => new Vector2Int(Mathf.FloorToInt(world.x), Mathf.FloorToInt(-world.y));

        /// <summary>포인터가 2×2 가운데에 오도록 왼쪽 위 칸을 고른다.</summary>
        public static Vector2Int WorldToFacilityOrigin(Vector3 world) => new Vector2Int(Mathf.RoundToInt(world.x - 1f), Mathf.RoundToInt(-world.y - 1f));
    }
}
