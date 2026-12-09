using System.Collections.Generic;
using UnityEngine;

namespace Code.UI.Habitat
{
    /// <summary>HabitatArtSO의 칸으로 실행 중 그림을 만들고, 만든 그림을 한꺼번에 정리한다.</summary>
    public sealed class HabitatArtSprites
    {
        private readonly List<Sprite> _owned = new List<Sprite>();

        /// <summary>칸 하나로 그림을 만든다. offsetX는 같은 줄의 다른 색으로 옮길 때 쓴다.</summary>
        public Sprite Make(HabitatArtPiece piece, Vector2 pivot, int offsetX = 0)
        {
            if (piece == null || piece.Sheet == null) return null;

            Texture2D sheet = piece.Sheet;
            RectInt rect = piece.Rect;
            Rect source = new Rect(rect.x + offsetX, sheet.height - rect.y - rect.height, rect.width, rect.height);
            Sprite sprite = Sprite.Create(sheet, source, pivot, HabitatArtSO.PixelsPerUnit, 0, SpriteMeshType.FullRect);
            sprite.name = sheet.name + "_" + source.x + "_" + source.y;
            sprite.hideFlags = HideFlags.DontSave;
            _owned.Add(sprite);
            return sprite;
        }

        public Sprite[] MakeAll(HabitatArtPiece[] pieces, Vector2 pivot, int offsetX = 0)
        {
            if (pieces == null) return new Sprite[0];

            Sprite[] sprites = new Sprite[pieces.Length];
            for (int i = 0; i < pieces.Length; i++) sprites[i] = Make(pieces[i], pivot, offsetX);
            return sprites;
        }

        public void Release()
        {
            for (int i = 0; i < _owned.Count; i++)
            {
                if (_owned[i] == null) continue;
                if (Application.isPlaying) Object.Destroy(_owned[i]);
                else Object.DestroyImmediate(_owned[i]);
            }

            _owned.Clear();
        }
    }
}
