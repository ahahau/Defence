using UnityEngine;

namespace Code.Habitat
{
    /// <summary>
    /// v2 저장(노드 7개 지도)을 v3 지도(위에 15줄 · 노드 4개를 더함, 2026-12-11 사용자 "이어서 읽기")에 맞게 옮긴다.
    /// 칸 좌표는 아래로 TopRowsAdded만큼, 손님 길의 칸 번호는 그 줄 수 × 지도 너비만큼 민다. 노드 번호는 위에서부터
    /// 매기므로 위쪽에 더한 노드 수만큼 밀린다. 지도 너비는 그대로다.
    /// </summary>
    internal static class HabitatSaveMigration
    {
        public static void FromV2(HabitatWorldState state, HabitatMap map)
        {
            int rows = HabitatDefaultMap.TopRowsAdded;
            Vector2Int down = new Vector2Int(0, rows);
            foreach (HabitatFacility facility in state.Facilities) facility.Cell += down;
            if (state.Decorations != null)
            {
                foreach (HabitatDecoration decoration in state.Decorations) decoration.Cell += down;
            }

            int cellShift = rows * map.Width;
            foreach (HabitatGuest guest in state.Guests) ShiftPath(guest, cellShift);
            if (state.Challenge != null) ShiftPath(state.Challenge.Guest, cellShift);

            int nodeShift = CountTopNodes(map, rows);
            if (state.OpenNodes == null) return;
            for (int i = 0; i < state.OpenNodes.Count; i++) state.OpenNodes[i] += nodeShift;
        }

        private static void ShiftPath(HabitatGuest guest, int cellShift)
        {
            if (guest?.Path == null) return;
            for (int i = 0; i < guest.Path.Count; i++) guest.Path[i] += cellShift;
        }

        // 더한 줄 안에만 있는 노드 수. 노드 번호는 위 → 아래로 매기므로 예전 노드는 모두 그 뒤로 밀린다.
        private static int CountTopNodes(HabitatMap map, int rows)
        {
            int highest = -1;
            for (int y = 0; y < rows; y++)
            {
                for (int x = 0; x < map.Width; x++) highest = Mathf.Max(highest, map.NodeOf(x, y));
            }

            return highest + 1;
        }
    }
}
