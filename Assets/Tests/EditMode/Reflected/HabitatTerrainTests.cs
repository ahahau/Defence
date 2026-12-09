using Code.Habitat;
using Code.UI.Habitat;
using NUnit.Framework;
using UnityEngine;

/// <summary>물 그림을 통행 바닥으로 취급하거나 화면 맞춤에서 잘라 내는 회귀를 막는다.</summary>
public sealed class HabitatTerrainTests
{
    [Test]
    public void HabitatTerrain_WaterStaysOutsidePlayableLand()
    {
        HabitatMap map = HabitatDefaultMap.Create();
        int ground = 0;
        int water = 0;
        for (int y = 0; y < map.Height; y++)
        {
            for (int x = 0; x < map.Width; x++)
            {
                if (map.IsGround(x, y)) ground++;
                if (!HabitatFieldMath.IsDecorativeWater(map, x, y)) continue;
                water++;
                Assert.That(map.Get(x, y), Is.EqualTo(HabitatTile.None));
            }
        }
        Assert.That(ground, Is.EqualTo(300));
        Assert.That(water, Is.EqualTo(130));
    }

    [Test]
    public void HabitatTerrain_FitContainsCompleteWaterCells()
    {
        HabitatMap map = HabitatDefaultMap.Create();
        Rect bounds = HabitatFieldMath.VisualBounds(map);
        for (int y = 0; y < map.Height; y++)
        {
            for (int x = 0; x < map.Width; x++)
            {
                if (!HabitatFieldMath.IsDecorativeWater(map, x, y)) continue;
                Vector3 center = HabitatFieldMath.CellCenter(x, y);
                Assert.That(center.x - 0.5f, Is.GreaterThanOrEqualTo(bounds.xMin));
                Assert.That(center.x + 0.5f, Is.LessThanOrEqualTo(bounds.xMax));
                Assert.That(center.y - 0.5f, Is.GreaterThanOrEqualTo(bounds.yMin));
                Assert.That(center.y + 0.5f, Is.LessThanOrEqualTo(bounds.yMax));
            }
        }
    }

    [Test]
    public void HabitatTerrain_RuntimeTextureUsesPointFilteringAndNoCpuCopy()
    {
        HabitatMap map = HabitatDefaultMap.Create();
        Texture2D texture = HabitatTerrainPainter.Create(map);
        try
        {
            Assert.That(texture.width, Is.EqualTo(map.Width * HabitatTerrainPainter.PixelsPerCell));
            Assert.That(texture.height, Is.EqualTo(map.Height * HabitatTerrainPainter.PixelsPerCell));
            Assert.That(texture.filterMode, Is.EqualTo(FilterMode.Point));
            Assert.That(texture.isReadable, Is.False);
            Assert.That(texture.hideFlags, Is.EqualTo(HideFlags.DontSave));
        }
        finally
        {
            Object.DestroyImmediate(texture);
        }
    }
}
