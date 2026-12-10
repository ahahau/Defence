using System.Collections.Generic;
using Code.Habitat;
using UnityEngine;

namespace Code.UI.Habitat
{
    /// <summary>
    /// 동굴 그림 배치(그림만, 규칙과 무관). 땅 · 지하수 둘레에 벽 줄을 잇고, 땅과 물 사이 틈과 벽에 갇힌 칸은 물로 메운다.
    /// 지도 바깥 Margin칸까지 다룬다. 필드를 만들 때 한 번 계산한다.
    /// </summary>
    public sealed class HabitatCaveLayout
    {
        public const int Margin = 3;
        public const int North = 1;
        public const int East = 2;
        public const int South = 4;
        public const int West = 8;

        private readonly HabitatMap _map;
        private readonly int _width;
        private readonly int _height;
        private readonly bool[] _water;
        private readonly bool[] _wall;

        public HabitatCaveLayout(HabitatMap map)
        {
            _map = map;
            _width = map.Width + Margin * 2;
            _height = map.Height + Margin * 2;
            _water = new bool[_width * _height];
            _wall = new bool[_width * _height];
            for (int y = 0; y < map.Height; y++)
            {
                for (int x = 0; x < map.Width; x++)
                {
                    if (HabitatFieldMath.IsDecorativeWater(map, x, y)) _water[Index(x, y)] = true;
                }
            }

            // 노드 지도는 방 안 벽 줄 · 기둥이 그대로 벽이어야 해서 틈 메우기를 하지 않는다(R8).
            for (int y = MinY; y < MaxY; y++)
            {
                for (int x = MinX; x < MaxX; x++)
                {
                    if (!IsOpen(x, y) && TouchesOpen(x, y)) _wall[Index(x, y)] = true;
                }
            }
        }

        public int MinX => -Margin;
        public int MinY => -Margin;
        public int MaxX => _map.Width + Margin;
        public int MaxY => _map.Height + Margin;

        public bool IsGround(int x, int y) => _map.Contains(x, y) && _map.IsGround(x, y);

        public bool IsWater(int x, int y) => Inside(x, y) && _water[Index(x, y)];

        public bool IsWall(int x, int y) => Inside(x, y) && _wall[Index(x, y)];

        public bool IsOpen(int x, int y) => IsGround(x, y) || IsWater(x, y);

        /// <summary>이웃 벽 방향(North · East · South · West 합).</summary>
        public int WallMask(int x, int y)
        {
            return (IsWall(x, y - 1) ? North : 0) | (IsWall(x + 1, y) ? East : 0) | (IsWall(x, y + 1) ? South : 0) | (IsWall(x - 1, y) ? West : 0);
        }

        /// <summary>물 9칸 판의 칸 번호(행 우선 0 ~ 8). 물이 끊긴 쪽이 가장자리가 된다.</summary>
        public int WaterSlice(int x, int y)
        {
            bool north = IsWater(x, y - 1);
            bool south = IsWater(x, y + 1);
            bool east = IsWater(x + 1, y);
            bool west = IsWater(x - 1, y);
            int column = !west && east ? 0 : west && !east ? 2 : 1;
            int row = !north && south ? 0 : north && !south ? 2 : 1;
            return row * 3 + column;
        }

        /// <summary>벽 바로 바깥의 빈 어둠 칸(장식 자리).</summary>
        public bool IsNearWall(int x, int y)
        {
            if (IsOpen(x, y) || IsWall(x, y)) return false;
            for (int dy = -1; dy <= 1; dy++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (IsWall(x + dx, y + dy)) return true;
                }
            }

            return false;
        }

        /// <summary>벽 칸이 둘러싼 노드(이웃한 땅 · 물 칸의 노드). 없으면 -1.</summary>
        public int WallNode(int x, int y)
        {
            for (int dy = -1; dy <= 1; dy++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    int node = _map.NodeOf(x + dx, y + dy);
                    if (node >= 0) return node;
                }
            }

            return -1;
        }

        private bool Inside(int x, int y) => x >= MinX && y >= MinY && x < MaxX && y < MaxY;

        private int Index(int x, int y) => (y + Margin) * _width + x + Margin;

        private bool TouchesOpen(int x, int y)
        {
            for (int dy = -1; dy <= 1; dy++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (IsOpen(x + dx, y + dy)) return true;
                }
            }

            return false;
        }

        // 땅과 물 사이에 낀 칸, 양쪽이 트인 한 칸 틈은 벽 조각이 남지 않게 물로 메운다.
        private void FillGaps()
        {
            List<int> add = new List<int>();
            for (int pass = 0; pass < 4; pass++)
            {
                add.Clear();
                for (int y = MinY; y < MaxY; y++)
                {
                    for (int x = MinX; x < MaxX; x++)
                    {
                        if (IsOpen(x, y)) continue;
                        bool north = IsOpen(x, y - 1);
                        bool south = IsOpen(x, y + 1);
                        bool east = IsOpen(x + 1, y);
                        bool west = IsOpen(x - 1, y);
                        int sides = (north ? 1 : 0) + (south ? 1 : 0) + (east ? 1 : 0) + (west ? 1 : 0);
                        bool besideWater = IsWater(x, y - 1) || IsWater(x, y + 1) || IsWater(x + 1, y) || IsWater(x - 1, y);
                        bool nearGround = false;
                        bool nearWater = false;
                        for (int dy = -1; dy <= 1; dy++)
                        {
                            for (int dx = -1; dx <= 1; dx++)
                            {
                                nearGround |= IsGround(x + dx, y + dy);
                                nearWater |= IsWater(x + dx, y + dy);
                            }
                        }

                        bool narrow = (north && south) || (east && west) || sides >= 3;
                        if ((besideWater && narrow) || (nearGround && nearWater)) add.Add(Index(x, y));
                    }
                }

                if (add.Count == 0) return;
                for (int i = 0; i < add.Count; i++) _water[add[i]] = true;
            }
        }

        // 바깥에서 닿지 않는 갇힌 칸은 물로 메운다(벽 고리가 생기지 않게).
        private void FillEnclosed()
        {
            bool[] reached = new bool[_width * _height];
            Queue<Vector2Int> queue = new Queue<Vector2Int>();
            queue.Enqueue(new Vector2Int(MinX, MinY));
            reached[Index(MinX, MinY)] = true;
            Vector2Int[] steps = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };
            while (queue.Count > 0)
            {
                Vector2Int cell = queue.Dequeue();
                for (int i = 0; i < steps.Length; i++)
                {
                    Vector2Int next = cell + steps[i];
                    if (!Inside(next.x, next.y) || reached[Index(next.x, next.y)] || IsOpen(next.x, next.y)) continue;
                    reached[Index(next.x, next.y)] = true;
                    queue.Enqueue(next);
                }
            }

            for (int y = 0; y < _map.Height; y++)
            {
                for (int x = 0; x < _map.Width; x++)
                {
                    if (!IsOpen(x, y) && !reached[Index(x, y)]) _water[Index(x, y)] = true;
                }
            }
        }
    }
}
