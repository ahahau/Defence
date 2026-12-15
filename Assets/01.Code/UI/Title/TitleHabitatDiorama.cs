using Code.UI.Habitat;
using UnityEngine;
using UnityEngine.UI;

namespace Code.UI
{
    /// <summary>
    /// 타이틀 아래 띠의 작은 던전 방(2026-12-15 사용자 "배경 넣기" → "안 가 · 아래 던전 방").
    ///
    /// 채집 던전이 쓰는 그림 묶음으로 돌바닥 방 하나, 수정 광맥 · 버섯밭, 일꾼과 오가는 손님을 세운다.
    /// 판 규칙은 돌리지 않는다. 그림은 장면 넘김과 정해진 왕복으로만 움직인다. 새 그림은 없다.
    /// 그림은 실행 중 시트 칸에서 만들기 때문에 자식도 여기서 만들어 필드로 들고 있는다.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class TitleHabitatDiorama : MonoBehaviour
    {
        // 벽 그림 번호는 이웃 벽 방향 합(북 1 · 동 2 · 남 4 · 서 8)이다. 위 줄은 아래에 벽, 아래 줄은 위에 벽이 있다.
        private const int UpperWallMask = 2 | 4 | 8;
        private const int LowerWallMask = 1 | 2 | 8;
        private const int WallRows = 2;
        private const int FloorRows = 3;

        [SerializeField, Tooltip("채집 던전 그림 묶음.")]
        private HabitatArtSO art;

        [SerializeField, Min(1), Tooltip("그림 한 픽셀을 화면 몇 픽셀로 그릴지(16칸 × 4 = 64).")]
        private int pixelScale = 4;

        [SerializeField, Range(0f, 1f), Tooltip("바닥 · 벽을 덮는 어둠의 진하기. 글자와 인물이 바닥보다 먼저 보이게 한다.")]
        private float floorShade = 0.5f;

        [SerializeField, Min(1), Tooltip("벽 몇 칸마다 횃불을 걸지.")]
        private int torchEvery = 6;

        private struct Walker
        {
            public RectTransform Rect;
            public Image Image;
            public Sprite[] Frames;
            public float From;
            public float To;
            public float Speed;
            public float Phase;
        }

        private struct Flicker
        {
            public Image Image;
            public Sprite[] Frames;
            public float Phase;
        }

        private HabitatArtSprites _sprites;
        private Walker[] _walkers;
        private Flicker[] _flickers;
        private int _flickerCount;
        private bool _built;

        /// <summary>띠 높이(벽 2줄 + 바닥 3줄). 생성기가 띠 크기를 정할 때 쓴다.</summary>
        public static float StripHeight(int pixelScale) => (WallRows + FloorRows) * HabitatArtSO.PixelsPerUnit * Mathf.Max(1, pixelScale);

        private void Start()
        {
            Build();
        }

        private void OnDestroy()
        {
            _sprites?.Release();
        }

        private void Update()
        {
            if (!_built || art == null) return;

            float time = Time.unscaledTime;
            float fps = Mathf.Max(0.1f, art.FramesPerSecond);
            for (int i = 0; i < _flickerCount; i++)
            {
                Flicker flicker = _flickers[i];
                if (flicker.Frames.Length > 0) flicker.Image.sprite = flicker.Frames[(int)(time * fps + flicker.Phase) % flicker.Frames.Length];
            }

            for (int i = 0; i < _walkers.Length; i++)
            {
                Walker walker = _walkers[i];
                if (walker.Frames.Length > 0) walker.Image.sprite = walker.Frames[(int)(time * fps + walker.Phase) % walker.Frames.Length];
                if (walker.Speed <= 0f) continue;

                // 두 점 사이를 오가며 가는 쪽을 바라본다.
                float span = Mathf.Abs(walker.To - walker.From);
                if (span < 1f) continue;
                float travel = Mathf.PingPong(time * walker.Speed + walker.Phase * span, span);
                bool forward = Mathf.Repeat(time * walker.Speed + walker.Phase * span, span * 2f) < span;
                float sign = walker.To >= walker.From ? 1f : -1f;
                Vector2 position = walker.Rect.anchoredPosition;
                position.x = walker.From + sign * travel;
                walker.Rect.anchoredPosition = position;
                walker.Rect.localScale = new Vector3(forward == (sign > 0f) ? 1f : -1f, 1f, 1f);
            }
        }

        private void Build()
        {
            if (_built || art == null) return;
            _built = true;

            RectTransform strip = (RectTransform)transform;
            float tile = HabitatArtSO.PixelsPerUnit * pixelScale;
            float width = strip.rect.width > 1f ? strip.rect.width : 1920f;
            int columns = Mathf.CeilToInt(width / tile) + 1;
            Vector2 center = new Vector2(0.5f, 0.5f);
            Vector2 foot = new Vector2(0.5f, 0f);
            _sprites = new HabitatArtSprites();

            RectTransform floorRoot = NewRoot("Floor", strip);
            Sprite[] stone = _sprites.MakeAll(art.StoneFloor, center);
            Sprite[] debris = _sprites.MakeAll(art.FloorDebris, center);
            Sprite[] walls = _sprites.MakeAll(art.Walls, center);
            Sprite[] torch = _sprites.MakeAll(art.Torch, center);
            _flickers = new Flicker[columns / Mathf.Max(1, torchEvery) + 2];
            for (int x = 0; x < columns; x++)
            {
                for (int y = 0; y < FloorRows; y++)
                {
                    int roll = Hash(x, y);
                    NewImage("Stone", floorRoot, Pick(stone, roll), new Vector2((x + 0.5f) * tile, (y + 0.5f) * tile), tile, Vector2.one * 0.5f);
                    if (roll % 9 == 0 && debris.Length > 0)
                        NewImage("Debris", floorRoot, Pick(debris, roll / 9), new Vector2((x + 0.5f) * tile, (y + 0.5f) * tile), tile, Vector2.one * 0.5f);
                }

                if (walls.Length == 16)
                {
                    NewImage("Wall", floorRoot, walls[LowerWallMask], new Vector2((x + 0.5f) * tile, (FloorRows + 0.5f) * tile), tile, Vector2.one * 0.5f);
                    NewImage("Wall", floorRoot, walls[UpperWallMask], new Vector2((x + 0.5f) * tile, (FloorRows + 1.5f) * tile), tile, Vector2.one * 0.5f);
                }

                if (torch.Length > 0 && x % Mathf.Max(1, torchEvery) == 3 && _flickerCount < _flickers.Length)
                {
                    Image flame = NewImage("Torch", floorRoot, torch[0], new Vector2((x + 0.5f) * tile, (FloorRows + 0.5f) * tile - tile * 0.25f), tile, Vector2.one * 0.5f);
                    _flickers[_flickerCount++] = new Flicker { Image = flame, Frames = torch, Phase = x };
                }
            }

            Color shadeColor = HudPalette.HabitatInk;
            shadeColor.a = floorShade;
            Image shade = NewImage("Shade", floorRoot, null, Vector2.zero, 0f, Vector2.zero);
            shade.rectTransform.anchorMax = Vector2.one;
            shade.rectTransform.sizeDelta = Vector2.zero;
            shade.color = shadeColor;
            shade.enabled = true;
            // 횃불은 어둠 위에 다시 그린다.
            for (int i = 0; i < _flickerCount; i++) _flickers[i].Image.transform.SetAsLastSibling();

            // 뒤(위)에 있는 것부터 놓아 앞(아래)에 있는 것이 위에 그려진다.
            RectTransform actorRoot = NewRoot("Actors", strip);
            float back = tile * 2.2f;
            float front = tile * 0.6f;
            Cluster(actorRoot, _sprites.MakeAll(art.Crystals, foot), width * 0.2f, back, tile);
            Cluster(actorRoot, _sprites.MakeAll(art.Mushrooms, foot), width * 0.8f, back, tile);

            _walkers = new[]
            {
                NewWalker(actorRoot, "Golem", _sprites.MakeAll(art.Golem, foot), width * 0.2f + tile * 1.3f, width * 0.2f + tile * 1.3f, back - tile * 0.3f, 0f, 0f, tile),
                NewWalker(actorRoot, "Flower", _sprites.MakeAll(art.Flower, foot), width * 0.8f - tile * 1.3f, width * 0.8f - tile * 1.3f, back - tile * 0.3f, 0f, 1f, tile),
                NewWalker(actorRoot, "HeroMine", _sprites.MakeAll(art.HeroMine, foot), width * 0.06f, width * 0.2f - tile * 1.1f, tile * 1.2f, tile * 0.9f, 0f, tile),
                NewWalker(actorRoot, "HeroGather", _sprites.MakeAll(art.HeroGather, foot), width * 0.94f, width * 0.8f + tile * 1.1f, tile * 1.2f, tile * 0.9f, 0.4f, tile),
                NewWalker(actorRoot, "Slime", _sprites.MakeAll(art.Slime, foot), width * 0.38f, width * 0.62f, tile * 0.9f, tile * 0.6f, 0.2f, tile),
                NewWalker(actorRoot, "HeroFight", _sprites.MakeAll(art.HeroFight, foot), width * 0.3f, width * 0.7f, front, tile * 1.4f, 0.7f, tile),
            };
        }

        private void Cluster(RectTransform parent, Sprite[] sprites, float x, float y, float tile)
        {
            if (sprites.Length == 0) return;
            NewImage("Cluster", parent, sprites[0], new Vector2(x - tile * 0.4f, y + tile * 0.15f), tile, new Vector2(0.5f, 0f));
            NewImage("Cluster", parent, sprites[1 % sprites.Length], new Vector2(x + tile * 0.4f, y + tile * 0.1f), tile, new Vector2(0.5f, 0f));
            NewImage("Cluster", parent, sprites[2 % sprites.Length], new Vector2(x, y - tile * 0.2f), tile, new Vector2(0.5f, 0f));
        }

        private Walker NewWalker(RectTransform parent, string name, Sprite[] frames, float from, float to, float y, float speed, float phase, float tile)
        {
            Image image = NewImage(name, parent, frames.Length > 0 ? frames[0] : null, new Vector2(from, y), tile, new Vector2(0.5f, 0f));
            return new Walker { Rect = image.rectTransform, Image = image, Frames = frames, From = from, To = to, Speed = speed, Phase = phase };
        }

        private static RectTransform NewRoot(string name, RectTransform parent)
        {
            RectTransform root = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(parent, false);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;
            return root;
        }

        private static Image NewImage(string name, RectTransform parent, Sprite sprite, Vector2 position, float size, Vector2 pivot)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.zero;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(size, size);
            Image image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            image.enabled = sprite != null;
            return image;
        }

        private static Sprite Pick(Sprite[] sprites, int roll) => sprites.Length == 0 ? null : sprites[roll % sprites.Length];

        private static int Hash(int x, int y)
        {
            unchecked
            {
                int h = x * 73856093 ^ y * 19349663;
                return (h ^ (h >> 13)) & int.MaxValue;
            }
        }
    }
}
