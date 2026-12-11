using System.Collections.Generic;
using UnityEngine;

namespace Code.Habitat
{
    /// <summary>
    /// 칸 점유 · 놓기 판정 · 경로(기술 기본값, 구현 설계 9장). 상하좌우 4방향이고 동률은 위 → 왼쪽 → 아래 → 오른쪽이다.
    /// 경로는 시설 놓기 · 손님 목표가 바뀔 때만 계산하므로 매 프레임 부르지 않는다.
    /// </summary>
    public static class HabitatGridRules
    {
        public const int FacilitySize = 2;
        private const int DirectionCount = 4;
        private const int WorkCellCount = 8;

        public static bool Covers(Vector2Int origin, int x, int y) =>
            x >= origin.x && x < origin.x + FacilitySize && y >= origin.y && y < origin.y + FacilitySize;

        /// <summary>시설 · 장식이 차지한 칸을 true로 둔 칸 배열. ignoreId 시설은 빼고 센다(옮기기 판정용).</summary>
        public static bool[] BuildBlocked(HabitatMap map, IReadOnlyList<HabitatFacility> facilities, IReadOnlyList<HabitatDecoration> decorations, int ignoreId = -1)
        {
            bool[] blocked = new bool[map.CellCount];
            FillBlocked(map, facilities, decorations, blocked, ignoreId);
            return blocked;
        }

        /// <summary>BuildBlocked와 같지만 받은 칸 배열(길이 map.CellCount)을 비우고 채운다. 판 진행이 길을 정할 때마다 새 배열을 만들지 않게 한다.</summary>
        public static void FillBlocked(HabitatMap map, IReadOnlyList<HabitatFacility> facilities, IReadOnlyList<HabitatDecoration> decorations, bool[] blocked, int ignoreId = -1)
        {
            System.Array.Clear(blocked, 0, blocked.Length);
            for (int i = 0; i < facilities.Count; i++)
            {
                HabitatFacility facility = facilities[i];
                if (facility.Id == ignoreId) continue;
                MarkFacility(map, blocked, facility.Cell);
            }

            if (decorations == null) return;
            for (int i = 0; i < decorations.Count; i++)
            {
                Vector2Int cell = decorations[i].Cell;
                if (map.Contains(cell.x, cell.y)) blocked[map.ToIndex(cell)] = true;
            }
        }

        /// <summary>
        /// 장식을 cell에 놓을 수 있는가(2026-12-10 사용자 "빈 바닥 칸 하나"). 열린 노드의 걷는 칸이고 사다리 · 입구 · 귀환 칸 · 시설 · 다른 장식과 겹치지 않으며,
        /// 놓은 뒤에도 시설 놓기와 같은 길(입구에서 귀환 칸 · 열린 사다리 · 모든 시설의 작업 자리)이 남아야 한다.
        /// </summary>
        public static bool CanPlaceDecoration(HabitatMap map, IReadOnlyList<HabitatFacility> facilities, IReadOnlyList<HabitatDecoration> decorations, Vector2Int cell)
        {
            if (!map.IsWalkable(cell.x, cell.y) || map.IsLadder(cell.x, cell.y)) return false;
            if (cell == map.Entry || cell == map.Exit) return false;

            bool[] blocked = BuildBlocked(map, facilities, decorations);
            int index = map.ToIndex(cell);
            if (blocked[index]) return false;

            blocked[index] = true;
            int[] distances = Distances(map, blocked, map.ToIndex(map.Entry));
            if (distances[map.ToIndex(map.Exit)] < 0) return false;
            if (!LaddersReachable(map, distances)) return false;
            for (int i = 0; i < facilities.Count; i++)
            {
                if (FindWorkCell(map, distances, facilities[i].Cell) < 0) return false;
            }

            return true;
        }

        /// <summary>
        /// start에서 걸어서 닿는 칸까지의 걸음 수. 닿지 않으면 -1. 출발 칸은 막혀 있어도 된다(시설 위에 선 손님이 빠져나간다).
        /// parents를 주면 경로를 되짚을 이전 칸을 채운다.
        /// </summary>
        public static int[] Distances(HabitatMap map, bool[] blocked, int startIndex, int[] parents = null)
        {
            int[] distances = new int[map.CellCount];
            FillDistances(map, blocked, startIndex, distances, new int[map.CellCount], parents);
            return distances;
        }

        /// <summary>Distances와 같지만 받은 거리 · 큐 배열(길이 map.CellCount)에 채운다. 판 진행이 길을 정할 때마다 새 배열을 만들지 않게 한다.</summary>
        public static void FillDistances(HabitatMap map, bool[] blocked, int startIndex, int[] distances, int[] queue, int[] parents = null)
        {
            for (int i = 0; i < distances.Length; i++) distances[i] = -1;
            if (parents != null)
            {
                for (int i = 0; i < parents.Length; i++) parents[i] = -1;
            }

            if (startIndex < 0 || startIndex >= distances.Length) return;

            int head = 0;
            int tail = 0;
            queue[tail++] = startIndex;
            distances[startIndex] = 0;
            while (head < tail)
            {
                int current = queue[head++];
                Vector2Int cell = map.ToCell(current);
                for (int direction = 0; direction < DirectionCount; direction++)
                {
                    Vector2Int step = Step(direction);
                    int x = cell.x + step.x;
                    int y = cell.y + step.y;
                    if (!map.IsWalkable(x, y)) continue;

                    Visit(blocked, distances, parents, queue, ref tail, current, map.ToIndex(x, y));
                }

                // 사다리는 이어진 사다리 칸으로 한 걸음(R7). 잠긴 노드 쪽으로는 가지 못한다.
                int partner = map.LadderPartner(current);
                if (partner >= 0)
                {
                    Vector2Int other = map.ToCell(partner);
                    if (map.IsWalkable(other.x, other.y)) Visit(blocked, distances, parents, queue, ref tail, current, partner);
                }
            }
        }

        private static void Visit(bool[] blocked, int[] distances, int[] parents, int[] queue, ref int tail, int current, int next)
        {
            if (blocked[next] || distances[next] >= 0) return;

            distances[next] = distances[current] + 1;
            if (parents != null) parents[next] = current;
            queue[tail++] = next;
        }

        /// <summary>start에서 goal까지 칸 번호 목록(양 끝 포함). 닿지 않으면 빈 목록.</summary>
        public static List<int> BuildPath(int[] parents, int startIndex, int goalIndex)
        {
            List<int> path = new List<int>();
            if (goalIndex < 0) return path;

            int current = goalIndex;
            while (current >= 0)
            {
                path.Add(current);
                if (current == startIndex) break;
                current = parents[current];
            }

            if (path[path.Count - 1] != startIndex) return new List<int>();
            path.Reverse();
            return path;
        }

        /// <summary>
        /// 시설 둘레 8칸 중 가장 가까운 작업 자리. 동률은 위쪽 · 왼쪽 칸(앞 기획 작업 자리 동률). 닿는 칸이 없으면 -1.
        /// </summary>
        public static int FindWorkCell(HabitatMap map, int[] distances, Vector2Int origin)
        {
            int best = -1;
            int bestDistance = int.MaxValue;
            for (int i = 0; i < WorkCellCount; i++)
            {
                Vector2Int cell = WorkCell(origin, i);
                if (!map.IsWalkable(cell.x, cell.y)) continue;

                int index = map.ToIndex(cell);
                int distance = distances[index];
                if (distance < 0) continue;

                bool closer = distance < bestDistance;
                bool tieWins = distance == bestDistance && IsUpperLeft(map, index, best);
                if (closer || tieWins)
                {
                    best = index;
                    bestDistance = distance;
                }
            }

            return best;
        }

        /// <summary>
        /// 시설을 origin에 놓을 수 있는가. 네 칸이 열린 노드의 땅이고 종류에 맞는 구역(버섯밭 = 이끼 · 수정 광맥 = 돌, R1)이며,
        /// 다른 시설 · 장식 · 사다리 · 입구 · 귀환 칸과 겹치지 않음. 놓은 뒤에도 입구에서 귀환 칸 · 열린 사다리 · 모든 시설의 작업 자리로 걸어갈 수 있어야 한다. ignoreId는 옮기는 시설이다.
        /// </summary>
        public static bool CanPlace(HabitatMap map, IReadOnlyList<HabitatFacility> facilities, IReadOnlyList<HabitatDecoration> decorations, HabitatFacilityKind kind, Vector2Int origin, int ignoreId = -1)
        {
            for (int dy = 0; dy < FacilitySize; dy++)
            {
                for (int dx = 0; dx < FacilitySize; dx++)
                {
                    int x = origin.x + dx;
                    int y = origin.y + dy;
                    if (!map.IsWalkable(x, y) || map.Get(x, y) != ZoneTile(kind) || map.IsLadder(x, y)) return false;
                    if (x == map.Entry.x && y == map.Entry.y) return false;
                    if (x == map.Exit.x && y == map.Exit.y) return false;
                }
            }

            bool[] blocked = BuildBlocked(map, facilities, decorations, ignoreId);
            for (int dy = 0; dy < FacilitySize; dy++)
            {
                for (int dx = 0; dx < FacilitySize; dx++)
                {
                    if (blocked[map.ToIndex(origin.x + dx, origin.y + dy)]) return false;
                }
            }

            MarkFacility(map, blocked, origin);
            int[] distances = Distances(map, blocked, map.ToIndex(map.Entry));
            if (distances[map.ToIndex(map.Exit)] < 0) return false;
            if (!LaddersReachable(map, distances)) return false;
            if (FindWorkCell(map, distances, origin) < 0) return false;

            for (int i = 0; i < facilities.Count; i++)
            {
                HabitatFacility facility = facilities[i];
                if (facility.Id == ignoreId) continue;
                if (FindWorkCell(map, distances, facility.Cell) < 0) return false;
            }

            return true;
        }

        /// <summary>시설 종류가 놓이는 구역 바닥(R1).</summary>
        public static HabitatTile ZoneTile(HabitatFacilityKind kind) => kind == HabitatFacilityKind.Plant ? HabitatTile.Grass : HabitatTile.Stone;

        // 열린 노드끼리 잇는 사다리는 시설로 막지 않는다.
        private static bool LaddersReachable(HabitatMap map, int[] distances)
        {
            IReadOnlyList<HabitatLadderLink> links = map.Links;
            for (int i = 0; i < links.Count; i++)
            {
                HabitatLadderLink link = links[i];
                if (!map.IsNodeOpen(link.FromNode) || !map.IsNodeOpen(link.ToNode)) continue;
                if (distances[map.ToIndex(link.From)] < 0 || distances[map.ToIndex(link.To)] < 0) return false;
            }

            return true;
        }

        private static void MarkFacility(HabitatMap map, bool[] blocked, Vector2Int origin)
        {
            for (int dy = 0; dy < FacilitySize; dy++)
            {
                for (int dx = 0; dx < FacilitySize; dx++)
                {
                    int x = origin.x + dx;
                    int y = origin.y + dy;
                    if (map.Contains(x, y)) blocked[map.ToIndex(x, y)] = true;
                }
            }
        }

        private static Vector2Int Step(int direction)
        {
            switch (direction)
            {
                case 0:
                    return new Vector2Int(0, -1);
                case 1:
                    return new Vector2Int(-1, 0);
                case 2:
                    return new Vector2Int(0, 1);
                default:
                    return new Vector2Int(1, 0);
            }
        }

        private static Vector2Int WorkCell(Vector2Int origin, int i)
        {
            switch (i)
            {
                case 0:
                    return new Vector2Int(origin.x, origin.y - 1);
                case 1:
                    return new Vector2Int(origin.x + 1, origin.y - 1);
                case 2:
                    return new Vector2Int(origin.x - 1, origin.y);
                case 3:
                    return new Vector2Int(origin.x - 1, origin.y + 1);
                case 4:
                    return new Vector2Int(origin.x + 2, origin.y);
                case 5:
                    return new Vector2Int(origin.x + 2, origin.y + 1);
                case 6:
                    return new Vector2Int(origin.x, origin.y + 2);
                default:
                    return new Vector2Int(origin.x + 1, origin.y + 2);
            }
        }

        private static bool IsUpperLeft(HabitatMap map, int candidate, int current)
        {
            if (current < 0) return true;
            Vector2Int a = map.ToCell(candidate);
            Vector2Int b = map.ToCell(current);
            return a.y < b.y || (a.y == b.y && a.x < b.x);
        }
    }
}
