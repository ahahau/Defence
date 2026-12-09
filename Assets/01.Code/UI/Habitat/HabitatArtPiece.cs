using System;
using UnityEngine;

namespace Code.UI.Habitat
{
    /// <summary>시트 한 장의 한 칸. 좌표는 시트 왼쪽 위 기준 픽셀이다.</summary>
    [Serializable]
    public sealed class HabitatArtPiece
    {
        public HabitatArtPiece(Texture2D sheet, RectInt rect)
        {
            Sheet = sheet;
            Rect = rect;
        }

        [field: SerializeField] public Texture2D Sheet { get; private set; }
        [field: SerializeField, Tooltip("시트 왼쪽 위 기준 픽셀 칸.")] public RectInt Rect { get; private set; }
    }
}
