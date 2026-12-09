using System;
using UnityEngine;

namespace Code.Habitat
{
    /// <summary>고정 지형(K3 · 7-1). 바닥은 실행 중 바뀌지 않는다. 칸은 y * 너비 + x 번호로도 부른다.</summary>
    public sealed class HabitatMap
    {
        private readonly HabitatTile[] _tiles;

        public HabitatMap(int width, int height, HabitatTile[] tiles, Vector2Int entry, Vector2Int exit)
        {
            if (width <= 0 || height <= 0) throw new ArgumentOutOfRangeException(nameof(width));
            if (tiles == null || tiles.Length != width * height) throw new ArgumentException("칸 수가 너비 × 높이와 다르다.", nameof(tiles));

            Width = width;
            Height = height;
            _tiles = (HabitatTile[])tiles.Clone();
            Entry = entry;
            Exit = exit;
            if (!IsGround(entry.x, entry.y) || !IsGround(exit.x, exit.y)) throw new ArgumentException("입구 · 귀환 칸은 땅이어야 한다.");
        }

        public int Width { get; }
        public int Height { get; }
        public int CellCount => _tiles.Length;

        /// <summary>손님이 들어오는 칸.</summary>
        public Vector2Int Entry { get; }

        /// <summary>손님이 닿으면 떠나는 귀환 칸.</summary>
        public Vector2Int Exit { get; }

        public bool Contains(int x, int y) => x >= 0 && x < Width && y >= 0 && y < Height;

        public HabitatTile Get(int x, int y) => Contains(x, y) ? _tiles[y * Width + x] : HabitatTile.None;

        public bool IsGround(int x, int y) => Get(x, y) != HabitatTile.None;

        public int ToIndex(int x, int y) => y * Width + x;

        public int ToIndex(Vector2Int cell) => cell.y * Width + cell.x;

        public Vector2Int ToCell(int index) => new Vector2Int(index % Width, index / Width);

        /// <summary>
        /// 글자 줄로 지도를 만든다. g 풀밭 · d 흙 · s 돌, 그 밖의 글자는 바깥이다. 모든 줄의 길이가 같아야 한다.
        /// </summary>
        public static HabitatMap FromRows(string[] rows, Vector2Int entry, Vector2Int exit)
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

            return new HabitatMap(width, height, tiles, entry, exit);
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
                default:
                    return HabitatTile.None;
            }
        }
    }
}
