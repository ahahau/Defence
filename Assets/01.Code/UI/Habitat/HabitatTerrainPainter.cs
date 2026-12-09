using Code.Habitat;
using UnityEngine;

namespace Code.UI.Habitat
{
    /// <summary>외부 에셋 없이 지형 무늬/물/가장자리를 한 장에 그린다. 바닥/충돌 데이터는 읽기만 한다.</summary>
    public sealed class HabitatTerrainPainter
    {
        public const int PixelsPerCell = 32;

        private readonly int _width;
        private readonly int _height;
        private readonly Color32[] _pixels;

        private HabitatTerrainPainter(HabitatMap map)
        {
            _width = map.Width * PixelsPerCell;
            _height = map.Height * PixelsPerCell;
            _pixels = new Color32[_width * _height];
        }

        /// <summary>필드 시작 때 한 번 생성한다. 반환한 텍스처는 호출한 뷰가 정리한다.</summary>
        public static Texture2D Create(HabitatMap map)
        {
            HabitatTerrainPainter painter = new HabitatTerrainPainter(map);
            painter.Paint(map);
            Texture2D texture = new Texture2D(painter._width, painter._height, TextureFormat.RGBA32, false);
            texture.name = "HabitatTerrainDecoration";
            texture.hideFlags = HideFlags.DontSave;
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.SetPixels32(painter._pixels);
            texture.Apply(false, true);
            return texture;
        }

        private void Paint(HabitatMap map)
        {
            // 물가를 먼저 합쳐 그려 인접한 물 칸 사이에 흙 선이 생기지 않게 한다.
            for (int y = 0; y < map.Height; y++)
            {
                for (int x = 0; x < map.Width; x++)
                {
                    if (Water(map, x, y)) Fill(x * 32 - 2, y * 32 - 2, 36, 36, HudPalette.HabitatBank);
                }
            }
            for (int y = 0; y < map.Height; y++)
            {
                for (int x = 0; x < map.Width; x++)
                {
                    int px = x * 32;
                    int py = y * 32;
                    if (Water(map, x, y)) PaintWater(map, x, y, px, py);
                    else if (map.IsGround(x, y))
                    {
                        // 물가가 바닥에 겹친 부분을 지운 뒤 통행 가능한 바닥의 무늬만 놓는다.
                        Fill(px, py, 32, 32, Color.clear);
                        PaintFloor(map.Get(x, y), px, py, x, y);
                    }
                    else PaintEdge(map, x, y, px, py);
                }
            }
        }

        private void PaintWater(HabitatMap map, int x, int y, int px, int py)
        {
            bool top = !Water(map, x, y - 1);
            bool left = !Water(map, x - 1, y);
            bool bottom = !Water(map, x, y + 1);
            bool right = !Water(map, x + 1, y);
            Fill(px, py, 32, 32, top || left || bottom || right ? HudPalette.HabitatWaterShallow : HudPalette.HabitatWaterDeep);
            if (top) Fill(px, py + 1, 32, 2, HudPalette.HabitatWaterEdge);
            if (left) Fill(px + 1, py, 2, 32, HudPalette.HabitatWaterEdge);
            if (bottom) Fill(px, py + 29, 32, 2, HudPalette.HabitatWaterEdge);
            if (right) Fill(px + 29, py, 2, 32, HudPalette.HabitatWaterEdge);
            if (Variant(x, y) % 3 != 0)
            {
                Fill(px + 5, py + 12, 17, 2, HudPalette.HabitatWaterRipple);
                Fill(px + 12, py + 19, 13, 2, HudPalette.HabitatWaterRipple);
            }
        }

        private void PaintFloor(HabitatTile tile, int px, int py, int x, int y)
        {
            int shift = Variant(x, y) % 5;
            switch (tile)
            {
                case HabitatTile.Grass:
                    Line(px + 4, py + 23, px + 7, py + 18, HudPalette.HabitatGrassDetail);
                    Line(px + 7, py + 18, px + 10, py + 23, HudPalette.HabitatGrassDetail);
                    Line(px + 21, py + 11 + shift, px + 24, py + 7 + shift, HudPalette.HabitatGrassDetail);
                    break;
                case HabitatTile.Stone:
                    Line(px, py + 20, px + 12, py + 7 + shift, HudPalette.HabitatStoneCrack);
                    Line(px + 12, py + 7 + shift, px + 31, py + 17, HudPalette.HabitatStoneCrack);
                    Line(px + 12, py + 7 + shift, px + 19, py, HudPalette.HabitatStoneCrack);
                    Line(px + 5, py + 22, px + 12, py + 15, HudPalette.HabitatStoneEdge);
                    break;
                default:
                    Fill(px + 5, py + 7 + shift, 3, 2, HudPalette.HabitatDirtEdge);
                    Fill(px + 21, py + 23, 4, 2, HudPalette.HabitatDirtEdge);
                    break;
            }
        }

        private void PaintEdge(HabitatMap map, int x, int y, int px, int py)
        {
            HabitatTile kind = map.Get(x, y - 1);
            if (kind == HabitatTile.None) kind = map.Get(x - 1, y);
            if (kind == HabitatTile.None) kind = map.Get(x, y + 1);
            if (kind == HabitatTile.None) kind = map.Get(x + 1, y);
            if (kind == HabitatTile.None) return;

            Color top = kind == HabitatTile.Grass ? HudPalette.HabitatGrassEdge
                : kind == HabitatTile.Stone ? HudPalette.HabitatStoneEdge : HudPalette.HabitatDirtEdge;
            Fill(px + 1, py + 1, 30, 30, top);
            if (map.IsGround(x, y - 1)) Fill(px + 1, py + 19, 30, 12, HudPalette.HabitatDirtShadow);
            if (kind == HabitatTile.Stone)
            {
                Line(px + 5, py + 12, px + 14, py + 7, HudPalette.TextBody);
                Line(px + 14, py + 7, px + 26, py + 13, HudPalette.TextBody);
            }
            else if (kind == HabitatTile.Grass && Variant(x, y) % 3 == 0)
            {
                Fill(px + 3, py + 13, 25, 13, HudPalette.HabitatBush);
                Fill(px + 8, py + 6, 15, 16, HudPalette.HabitatGrass);
                Fill(px + 10, py + 10, 9, 3, HudPalette.HabitatGrassDetail);
            }
        }

        private static bool Water(HabitatMap map, int x, int y) => HabitatFieldMath.IsDecorativeWater(map, x, y);

        private static int Variant(int x, int y) => (int)(((uint)x * 73856093u ^ (uint)y * 19349663u) % 17u);

        private void Line(int x0, int y0, int x1, int y1, Color color)
        {
            int steps = Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0));
            for (int i = 0; i <= steps; i++)
            {
                float progress = steps == 0 ? 0f : (float)i / steps;
                Fill(Mathf.RoundToInt(Mathf.Lerp(x0, x1, progress)), Mathf.RoundToInt(Mathf.Lerp(y0, y1, progress)), 2, 2, color);
            }
        }

        private void Fill(int x, int y, int width, int height, Color color)
        {
            Color32 value = color;
            int maxX = Mathf.Min(_width, x + width);
            int maxY = Mathf.Min(_height, y + height);
            for (int py = Mathf.Max(0, y); py < maxY; py++)
            {
                for (int px = Mathf.Max(0, x); px < maxX; px++) _pixels[(_height - 1 - py) * _width + px] = value;
            }
        }
    }
}
