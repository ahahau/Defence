using System;
using System.Collections.Generic;
using UnityEngine;

namespace Code.Habitat
{
    /// <summary>
    /// 고정 지형(K3 · 7-1 · R2). 바닥은 실행 중 바뀌지 않는다. 칸은 y * 너비 + x 번호로도 부른다.
    /// 바깥(None)으로 떨어진 땅 · 물 덩어리 하나가 노드 하나이고, 노드끼리는 사다리로 이어진다.
    /// 노드가 열렸는지는 판 상태라 <see cref="HabitatWorld"/>가 <see cref="SetNodeOpen"/>으로 맞춘다.
    /// </summary>
    public sealed class HabitatMap
    {
        private readonly HabitatTile[] _tiles;
        private readonly int[] _nodes;
        private readonly int[] _ladderPartner;
        private readonly bool[] _nodeOpen;
        private readonly HabitatLadderLink[] _links;
        private readonly int[] _startOpenNodes;
        private readonly int[] _starterCell;

        public HabitatMap(int width, int height, HabitatTile[] tiles, Vector2Int entry, Vector2Int exit,
            IReadOnlyList<Vector2Int> ladderPairs = null, IReadOnlyList<Vector2Int> startOpenCells = null,
            IReadOnlyList<Vector2Int> starterCells = null)
        {
            if (width <= 0 || height <= 0) throw new ArgumentOutOfRangeException(nameof(width));
            if (tiles == null || tiles.Length != width * height) throw new ArgumentException("칸 수가 너비 × 높이와 다르다.", nameof(tiles));

            Width = width;
            Height = height;
            _tiles = (HabitatTile[])tiles.Clone();
            Entry = entry;
            Exit = exit;
            if (!IsGround(entry.x, entry.y) || !IsGround(exit.x, exit.y)) throw new ArgumentException("입구 · 귀환 칸은 땅이어야 한다.");

            _nodes = new int[_tiles.Length];
            NodeCount = FindNodes(_nodes);
            _nodeOpen = new bool[NodeCount];

            _ladderPartner = new int[_tiles.Length];
            for (int i = 0; i < _ladderPartner.Length; i++) _ladderPartner[i] = -1;
            int pairCount = ladderPairs == null ? 0 : ladderPairs.Count / 2;
            _links = new HabitatLadderLink[pairCount];
            for (int i = 0; i < pairCount; i++)
            {
                Vector2Int from = ladderPairs[i * 2];
                Vector2Int to = ladderPairs[i * 2 + 1];
                if (!IsGround(from.x, from.y) || !IsGround(to.x, to.y)) throw new ArgumentException("사다리 칸은 땅이어야 한다.");
                _ladderPartner[ToIndex(from)] = ToIndex(to);
                _ladderPartner[ToIndex(to)] = ToIndex(from);
                _links[i] = new HabitatLadderLink(from, to, NodeOf(from), NodeOf(to));
            }

            // 시작 노드가 없으면 모든 노드를 연다(옛 한 굴 지도 · 시뮬레이션용).
            List<int> start = new List<int>();
            if (startOpenCells == null || startOpenCells.Count == 0)
            {
                for (int i = 0; i < NodeCount; i++) start.Add(i);
            }
            else
            {
                for (int i = 0; i < startOpenCells.Count; i++)
                {
                    int node = NodeOf(startOpenCells[i]);
                    if (node >= 0 && !start.Contains(node)) start.Add(node);
                }
            }

            _startOpenNodes = start.ToArray();
            for (int i = 0; i < _startOpenNodes.Length; i++) _nodeOpen[_startOpenNodes[i]] = true;

            _starterCell = new int[NodeCount];
            for (int i = 0; i < NodeCount; i++) _starterCell[i] = -1;
            if (starterCells != null)
            {
                for (int i = 0; i < starterCells.Count; i++)
                {
                    int node = NodeOf(starterCells[i]);
                    if (node < 0) throw new ArgumentException("시작 시설 칸은 노드 안이어야 한다.", nameof(starterCells));
                    _starterCell[node] = ToIndex(starterCells[i]);
                }
            }
        }

        public int Width { get; }
        public int Height { get; }
        public int CellCount => _tiles.Length;

        /// <summary>손님이 들어오는 칸.</summary>
        public Vector2Int Entry { get; }

        /// <summary>손님이 닿으면 떠나는 귀환 칸.</summary>
        public Vector2Int Exit { get; }

        /// <summary>노드 수. 노드 번호는 위 → 아래, 왼쪽 → 오른쪽으로 처음 만나는 칸 순서다.</summary>
        public int NodeCount { get; }

        /// <summary>노드 사이 사다리 쌍.</summary>
        public IReadOnlyList<HabitatLadderLink> Links => _links;

        /// <summary>새 판에 처음부터 열린 노드(R5).</summary>
        public IReadOnlyList<int> StartOpenNodes => _startOpenNodes;

        /// <summary>노드를 열 때 함께 놓이는 시작 시설 자리(2026-12-10 사용자 "열 때 시작 시설 하나"). 없으면 false.</summary>
        public bool TryGetStarterCell(int node, out Vector2Int cell)
        {
            cell = default;
            if (node < 0 || node >= NodeCount || _starterCell[node] < 0) return false;
            cell = ToCell(_starterCell[node]);
            return true;
        }

        public bool Contains(int x, int y) => x >= 0 && x < Width && y >= 0 && y < Height;

        public HabitatTile Get(int x, int y) => Contains(x, y) ? _tiles[y * Width + x] : HabitatTile.None;

        /// <summary>땅 칸(물 · 바깥 제외). 노드가 잠겼어도 땅이다. 걷기 판정은 <see cref="IsWalkable"/>.</summary>
        public bool IsGround(int x, int y)
        {
            HabitatTile tile = Get(x, y);
            return tile != HabitatTile.None && tile != HabitatTile.Water;
        }

        public bool IsWater(int x, int y) => Get(x, y) == HabitatTile.Water;

        /// <summary>열린 노드의 땅 칸. 손님 길 · 놓기는 이 칸만 쓴다.</summary>
        public bool IsWalkable(int x, int y) => IsGround(x, y) && _nodeOpen[_nodes[y * Width + x]];

        /// <summary>칸이 속한 노드. 바깥이면 -1.</summary>
        public int NodeOf(int x, int y) => Contains(x, y) ? _nodes[y * Width + x] : -1;

        public int NodeOf(Vector2Int cell) => NodeOf(cell.x, cell.y);

        public bool IsNodeOpen(int node) => node >= 0 && node < NodeCount && _nodeOpen[node];

        public void SetNodeOpen(int node, bool open)
        {
            if (node >= 0 && node < NodeCount) _nodeOpen[node] = open;
        }

        /// <summary>사다리 칸이면 이어진 칸 번호, 아니면 -1.</summary>
        public int LadderPartner(int index) => index >= 0 && index < _ladderPartner.Length ? _ladderPartner[index] : -1;

        public bool IsLadder(int x, int y) => Contains(x, y) && _ladderPartner[y * Width + x] >= 0;

        /// <summary>열린 노드와 사다리로 이어진 잠긴 노드면 true(R6).</summary>
        public bool CanOpenNode(int node)
        {
            if (node < 0 || node >= NodeCount || _nodeOpen[node]) return false;
            for (int i = 0; i < _links.Length; i++)
            {
                HabitatLadderLink link = _links[i];
                if (link.ToNode == node && _nodeOpen[link.FromNode]) return true;
                if (link.FromNode == node && _nodeOpen[link.ToNode]) return true;
            }

            return false;
        }

        /// <summary>노드의 칸 종류(그 노드 첫 땅 칸). 노드 하나는 구역 하나다(R1).</summary>
        public HabitatTile NodeTile(int node)
        {
            for (int i = 0; i < _tiles.Length; i++)
            {
                if (_nodes[i] == node && _tiles[i] != HabitatTile.Water) return _tiles[i];
            }

            return HabitatTile.None;
        }

        public int ToIndex(int x, int y) => y * Width + x;
        public int ToIndex(Vector2Int cell) => cell.y * Width + cell.x;
        public Vector2Int ToCell(int index) => new Vector2Int(index % Width, index / Width);

        /// <summary>
        /// 글자 줄로 지도를 만든다. g 이끼(버섯 굴) · d 흙(야영지) · s 돌(수정 동굴) · w 물, 그 밖의 글자는 바깥이다. 모든 줄의 길이가 같아야 한다.
        /// ladderPairs는 [가까운 쪽, 먼 쪽]을 차례로 둔 칸 목록이다.
        /// </summary>
        public static HabitatMap FromRows(string[] rows, Vector2Int entry, Vector2Int exit,
            IReadOnlyList<Vector2Int> ladderPairs = null, IReadOnlyList<Vector2Int> startOpenCells = null,
            IReadOnlyList<Vector2Int> starterCells = null)
        {
            if (rows == null || rows.Length == 0) throw new ArgumentException("줄이 없다.", nameof(rows));

            int width = rows[0].Length;
            int height = rows.Length;
            HabitatTile[] tiles = new HabitatTile[width * height];
            for (int y = 0; y < height; y++)
            {
                if (rows[y].Length != width) throw new ArgumentException($"{y}번째 줄 길이가 다르다.", nameof(rows));
                for (int x = 0; x < width; x++)
                {
                    tiles[y * width + x] = ParseTile(rows[y][x]);
                }
            }

            return new HabitatMap(width, height, tiles, entry, exit, ladderPairs, startOpenCells, starterCells);
        }

        // 상하좌우로 붙은 땅 · 물을 한 노드로 묶는다.
        private int FindNodes(int[] nodes)
        {
            for (int i = 0; i < nodes.Length; i++) nodes[i] = -1;
            int[] queue = new int[nodes.Length];
            int count = 0;
            for (int start = 0; start < nodes.Length; start++)
            {
                if (_tiles[start] == HabitatTile.None || nodes[start] >= 0) continue;

                int head = 0;
                int tail = 0;
                queue[tail++] = start;
                nodes[start] = count;
                while (head < tail)
                {
                    int current = queue[head++];
                    int cx = current % Width;
                    int cy = current / Width;
                    TryJoin(cx, cy - 1, count, nodes, queue, ref tail);
                    TryJoin(cx - 1, cy, count, nodes, queue, ref tail);
                    TryJoin(cx, cy + 1, count, nodes, queue, ref tail);
                    TryJoin(cx + 1, cy, count, nodes, queue, ref tail);
                }

                count++;
            }

            return count;
        }

        private void TryJoin(int x, int y, int node, int[] nodes, int[] queue, ref int tail)
        {
            if (!Contains(x, y)) return;
            int index = y * Width + x;
            if (_tiles[index] == HabitatTile.None || nodes[index] >= 0) return;
            nodes[index] = node;
            queue[tail++] = index;
        }

        private static HabitatTile ParseTile(char c)
        {
            switch (c)
            {
                case 'g':
                    return HabitatTile.Grass;
                case 'd':
                    return HabitatTile.Dirt;
                case 's':
                    return HabitatTile.Stone;
                case 'w':
                    return HabitatTile.Water;
                default:
                    return HabitatTile.None;
            }
        }
    }
}
