using System.Collections.Generic;
using Code.Habitat;
using DG.Tweening;
using UnityEngine;

namespace Code.UI.Habitat
{
    /// <summary>
    /// 필드 위 작은 픽셀 조각 효과(2026-12-09 사용자 "이대로 구현", 기획 DungeonHabitatDemonicDungeonArt 3-2):
    /// 시설 놓기 · 강화, 손님 만족, 대결 승패, 일꾼 레벨 올리기, 진화, 마력 얻기.
    /// "조용하게": 흔들기 · 번쩍임 · 소리 없이 조각과 작은 튀김만. 배속과 무관하게 실제 시간으로 움직인다.
    /// 조각은 미리 만든 묶음을 돌려 쓴다. 그림 목록이 없으면 아무것도 하지 않는다.
    /// </summary>
    public sealed class HabitatFieldFxView : MonoBehaviour
    {
        private const int PoolSize = 64;
        private const int SortingOrder = 25;
        private const int Sizes = 5;
        private const int Dust = 0;
        private const int Slash = 1;
        private const int Sparkle = 2;
        private const int Ember = 3;
        private const int Leaf = 4;
        private const int Blood = 5;

        [SerializeField] private HabitatPlayController controller;
        [SerializeField] private HabitatFieldView field;
        [SerializeField] private HabitatFieldPopupView popups;
        [SerializeField] private HabitatArtSO art;
        [SerializeField, Tooltip("2D 조명 없이 색 그대로 그리는 재질(Sprite-Unlit-Default).")] private Material spriteMaterial;
        [SerializeField, Tooltip("마력을 버는 손님 머리 위 마력 조각 간격(초).")] private float manaInterval = 1.5f;
        [SerializeField, Tooltip("마력 조각 크기(칸).")] private float manaMoteScale = 0.6f;

        private readonly List<Particle> _pool = new List<Particle>(PoolSize);
        private readonly Dictionary<int, int> _facilityUpgrades = new Dictionary<int, int>();
        private readonly Dictionary<int, int> _workerLevels = new Dictionary<int, int>();
        // 이번 검사에서 레벨이 오른 시설별 가장 높은 레벨. 함께 오른 일꾼이 여럿이어도 글자는 한 줄만 띄운다.
        private readonly Dictionary<int, int> _levelUps = new Dictionary<int, int>();
        private readonly List<float> _manaTimers = new List<float>();
        private HabitatArtSprites _sprites;
        private Sprite[] _particleSprites;
        private Sprite _manaSprite;
        private int _seenVersion = -1;
        private int _next;
        private bool _baselined;

        private void Start()
        {
            if (art == null || art.Particles == null || art.Particles.Length < Sizes * (Blood + 1)) return;

            _sprites = new HabitatArtSprites();
            Vector2 center = new Vector2(0.5f, 0.5f);
            _particleSprites = _sprites.MakeAll(art.Particles, center);
            _manaSprite = _sprites.Make(art.ManaMote, center);
            for (int i = 0; i < PoolSize; i++) _pool.Add(CreateParticle(i));
        }

        private void OnDestroy()
        {
            _sprites?.Release();
        }

        private void LateUpdate()
        {
            if (_pool.Count == 0) return;

            HabitatWorld world = controller.World;
            if (!_baselined)
            {
                // 불러온 판의 시설 · 일꾼은 이미 있던 것이라 효과 없이 기준만 잡는다.
                _baselined = true;
                _seenVersion = world.EventsVersion;
                ScanFacilities(world, false);
                ScanWorkers(world, false);
            }
            else
            {
                if (world.EventsVersion != _seenVersion)
                {
                    _seenVersion = world.EventsVersion;
                    IReadOnlyList<HabitatEvent> events = world.Events;
                    for (int i = 0; i < events.Count; i++) Play(world, events[i]);
                }

                ScanFacilities(world, true);
                ScanWorkers(world, true);
            }

            float dt = Time.unscaledDeltaTime;
            EmitMana(world, dt);
            for (int i = 0; i < _pool.Count; i++) _pool[i].Advance(dt, _particleSprites);
        }

        private void Play(HabitatWorld world, HabitatEvent e)
        {
            int index = FacilityIndex(world, e.FacilityCell);
            Vector3 center = HabitatFieldMath.FacilityCenter(e.FacilityCell);
            Vector3 slime = SlimeCenter(index, center);
            switch (e.Kind)
            {
                case HabitatEventKind.Satisfied:
                    Emit(Leaf, center + new Vector3(-0.2f, 0.2f, 0f), 0f, 0f, 0.9f, 0f, 0f, 0f, 1f, 2, 4, true, true);
                    Emit(Leaf, center + new Vector3(0.25f, 0.2f, 0f), 0f, 0f, 0.9f, 0f, 0f, 0.15f, 1f, 2, 4, true, true);
                    break;
                // 도전 승패는 일반 대결과 같은 연출이다(2026-12-10 "이대로 진행").
                case HabitatEventKind.DuelWon:
                case HabitatEventKind.ChallengeWon:
                case HabitatEventKind.ChallengeStepWon:
                    Emit(Slash, slime + new Vector3(-0.1f, 0.15f, 0f), 0f, 0f, 0f, 0f, 0f, 0f, 0.25f, 0, 4, false, false);
                    for (int i = 0; i < 4; i++)
                    {
                        float angle = 90f + (i - 1.5f) * 40f;
                        Emit(Ember, slime, angle, 0.7f, 0f, 0f, 0f, 0.25f, 0.5f, 4, 1, false, false);
                    }

                    PunchSlime(index, 0.2f, 0.3f, 0.25f);
                    break;
                case HabitatEventKind.DuelLost:
                case HabitatEventKind.ChallengeLost:
                    for (int i = 0; i < 3; i++) Emit(Blood, slime, 90f + (i - 1) * 50f, 0.4f, 0f, 0f, 0f, 0f, 0.45f, 3, 1, false, false);
                    break;
                case HabitatEventKind.Evolved:
                    for (int i = 0; i < 8; i++) Emit(Sparkle, slime, i * 45f, 0.8f, 0f, 0f, 70f, 0f, 0.9f, 0, 4, true, false);
                    break;
            }
        }

        private void ScanFacilities(HabitatWorld world, bool play)
        {
            List<HabitatFacility> facilities = world.State.Facilities;
            for (int i = 0; i < facilities.Count; i++)
            {
                HabitatFacility facility = facilities[i];
                bool known = _facilityUpgrades.TryGetValue(facility.Id, out int shown);
                if (known && shown == facility.Upgrades) continue;

                _facilityUpgrades[facility.Id] = facility.Upgrades;
                if (!play) continue;
                if (!known) PlayPlaced(i);
                else if (facility.Upgrades > shown) PlayUpgraded(i);
            }
        }

        private void ScanWorkers(HabitatWorld world, bool play)
        {
            List<HabitatWorker> workers = world.State.Workers;
            for (int i = 0; i < workers.Count; i++)
            {
                HabitatWorker worker = workers[i];
                bool known = _workerLevels.TryGetValue(worker.Id, out int shown);
                if (known && shown == worker.Level) continue;

                _workerLevels[worker.Id] = worker.Level;
                if (!play || !known || worker.Level < shown) continue;

                HabitatFacility facility = world.FindFacility(worker.FacilityId);
                if (facility == null) continue;

                // 시설에 붙은 일꾼만 필드에 보인다. 붙지 않은 일꾼은 일꾼 창 줄만 밝아진다.
                Vector3 center = HabitatFieldMath.FacilityCenter(facility.Cell);
                Vector3 slime = SlimeCenter(world.State.Facilities.IndexOf(facility), center);
                Emit(Sparkle, slime + new Vector3(-0.2f, 0f, 0f), 0f, 0f, 0.7f, 0f, 0f, 0f, 0.8f, 0, 4, true, false);
                Emit(Sparkle, slime + new Vector3(0.2f, 0f, 0f), 0f, 0f, 0.7f, 0f, 0f, 0.2f, 0.8f, 0, 4, true, false);
                _levelUps.TryGetValue(facility.Id, out int best);
                if (worker.Level > best) _levelUps[facility.Id] = worker.Level;
            }

            if (_levelUps.Count == 0) return;
            if (popups != null)
            {
                foreach (KeyValuePair<int, int> levelUp in _levelUps)
                {
                    HabitatFacility facility = world.FindFacility(levelUp.Key);
                    if (facility != null) popups.ShowLevel(facility.Cell, levelUp.Value);
                }
            }

            _levelUps.Clear();
        }

        private void PlayPlaced(int index)
        {
            if (!field.TryGetFacilityParts(index, out Transform root, out Transform cluster, out _)) return;

            // 흙덩이는 이름판이 아니라 수정 · 버섯이 선 땅(무리 발밑)에서 튄다(목업 2).
            Vector3 foot = transform.InverseTransformPoint(cluster.position) + new Vector3(0f, -0.05f, 0f);
            for (int i = 0; i < 4; i++)
            {
                bool left = i < 2;
                bool near = i % 2 == 1;
                Emit(Dust, foot, left ? 180f : 0f, near ? 0.6f : 1f, 0f, near ? 0.7f : 0.5f, 0f, 0.1f, 0.5f, 4, 0, false, true);
            }

            root.DOKill(true);
            root.localScale = Vector3.one * 0.7f;
            root.DOScale(1f, 0.3f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(root.gameObject);
        }

        private void PlayUpgraded(int index)
        {
            if (!field.TryGetFacilityParts(index, out _, out Transform cluster, out _)) return;

            Vector3 top = transform.InverseTransformPoint(cluster.position) + new Vector3(0f, 0.5f, 0f);
            Emit(Sparkle, top + new Vector3(-0.4f, 0.1f, 0f), 0f, 0f, 0f, 0f, 0f, 0f, 0.7f, 0, 4, true, false);
            Emit(Sparkle, top + new Vector3(0.35f, 0.35f, 0f), 0f, 0f, 0f, 0f, 0f, 0.12f, 0.7f, 0, 4, true, false);
            Emit(Sparkle, top + new Vector3(0.05f, -0.2f, 0f), 0f, 0f, 0f, 0f, 0f, 0.24f, 0.7f, 0, 4, true, false);
            cluster.DOKill(true);
            cluster.localScale = Vector3.one;
            cluster.DOPunchScale(Vector3.one * 0.12f, 0.25f, 1, 0f).SetUpdate(true).SetLink(cluster.gameObject);
        }

        private void PunchSlime(int index, float amount, float seconds, float delay)
        {
            if (!field.TryGetFacilityParts(index, out _, out _, out SpriteRenderer slime) || slime == null) return;

            Transform target = slime.transform;
            target.DOKill(true);
            target.localScale = Vector3.one;
            target.DOPunchScale(Vector3.one * amount, seconds, 1, 0f).SetDelay(delay).SetUpdate(true).SetLink(target.gameObject);
        }

        // 손님이 머무는 동안 마력이 쌓인다(HabitatWorld 초당 마력). 멈춤 중에는 쌓이지 않으니 조각도 내지 않는다.
        private void EmitMana(HabitatWorld world, float dt)
        {
            if (_manaSprite == null || controller.Director.IsPaused) return;

            List<HabitatGuest> guests = world.State.Guests;
            while (_manaTimers.Count < guests.Count) _manaTimers.Add(0.4f + _manaTimers.Count * 0.37f % manaInterval);
            for (int i = 0; i < guests.Count; i++)
            {
                HabitatGuestPhase phase = guests[i].Phase;
                if (phase == HabitatGuestPhase.Leaving || phase == HabitatGuestPhase.Gone) continue;

                _manaTimers[i] -= dt;
                if (_manaTimers[i] > 0f) continue;

                _manaTimers[i] += manaInterval;
                if (!field.TryGetGuestPosition(i, out Vector3 foot)) continue;

                Particle particle = Take();
                particle.StartFixed(_manaSprite, foot + new Vector3(0f, 1.1f, 0f), 0.6f, 1.5f, manaMoteScale);
            }
        }

        private void Emit(int row, Vector3 origin, float angle, float radius, float lift, float arc, float spin, float delay, float life,
            int fromSize, int toSize, bool pulse, bool fade)
        {
            Particle particle = Take();
            particle.Start(row, origin, angle, radius, lift, arc, spin, delay, life, fromSize, toSize, pulse, fade);
        }

        private Particle Take()
        {
            Particle particle = _pool[_next];
            _next = (_next + 1) % _pool.Count;
            return particle;
        }

        private Vector3 SlimeCenter(int index, Vector3 facilityCenter)
        {
            if (field.TryGetFacilityParts(index, out _, out _, out SpriteRenderer slime) && slime != null)
                return transform.InverseTransformPoint(slime.transform.position) + new Vector3(0f, 0.4f, 0f);

            return facilityCenter + new Vector3(0.55f, 0.3f, 0f);
        }

        private static int FacilityIndex(HabitatWorld world, Vector2Int cell)
        {
            List<HabitatFacility> facilities = world.State.Facilities;
            for (int i = 0; i < facilities.Count; i++)
            {
                if (facilities[i].Cell == cell) return i;
            }

            return -1;
        }

        private Particle CreateParticle(int index)
        {
            GameObject go = new GameObject($"Fx_{index}");
            go.transform.SetParent(transform, false);
            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sortingOrder = SortingOrder;
            if (spriteMaterial != null) renderer.sharedMaterial = spriteMaterial;
            go.SetActive(false);
            return new Particle(renderer);
        }

        private sealed class Particle
        {
            private readonly SpriteRenderer _renderer;
            private Sprite _fixed;
            private Vector3 _origin;
            private int _row;
            private float _angle;
            private float _radius;
            private float _lift;
            private float _arc;
            private float _spin;
            private float _delay;
            private float _life;
            private float _age;
            private int _from;
            private int _to;
            private bool _pulse;
            private bool _fade;

            public Particle(SpriteRenderer renderer) => _renderer = renderer;

            public void Start(int row, Vector3 origin, float angle, float radius, float lift, float arc, float spin, float delay, float life,
                int fromSize, int toSize, bool pulse, bool fade)
            {
                _fixed = null;
                _row = row;
                _origin = origin;
                _angle = angle * Mathf.Deg2Rad;
                _radius = radius;
                _lift = lift;
                _arc = arc;
                _spin = spin * Mathf.Deg2Rad;
                _delay = delay;
                _life = Mathf.Max(0.01f, life);
                _age = 0f;
                _from = fromSize;
                _to = toSize;
                _pulse = pulse;
                _fade = fade;
                _renderer.transform.localScale = Vector3.one;
                _renderer.color = Color.white;
                _renderer.gameObject.SetActive(false);
            }

            public void StartFixed(Sprite sprite, Vector3 origin, float lift, float life, float scale)
            {
                Start(0, origin, 0f, 0f, lift, 0f, 0f, 0f, life, 0, 0, false, true);
                _fixed = sprite;
                _renderer.sprite = sprite;
                _renderer.transform.localScale = Vector3.one * scale;
            }

            public void Advance(float dt, Sprite[] sprites)
            {
                if (_life <= 0f) return;

                _age += dt;
                // 고전 게임처럼 정해진 박자에만 모양 · 자리를 바꾼다(2026-12-10 "고전게임처럼 둔탁하게").
                float stepped = HabitatFieldMath.ChunkyTick(_age) / HabitatFieldMath.ChunkyStepsPerSecond;
                float t = (stepped - _delay) / _life;
                if (_age - _delay >= _life) t = 1f;
                if (t < 0f) return;
                if (t >= 1f)
                {
                    _life = 0f;
                    _renderer.gameObject.SetActive(false);
                    return;
                }

                if (!_renderer.gameObject.activeSelf) _renderer.gameObject.SetActive(true);
                float eased = 1f - (1f - t) * (1f - t);
                float angle = _angle + _spin * t;
                Vector3 offset = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * (_radius * eased);
                _renderer.transform.localPosition = HabitatFieldMath.SnapToArtPixel(_origin + offset + new Vector3(0f, _lift * eased + _arc * Mathf.Sin(Mathf.PI * t), 0f));

                if (_fixed == null)
                {
                    // 크기 5단계 중 하나. 맥박이면 0 → 끝 → 0으로, 아니면 처음에서 끝으로.
                    float size = _pulse ? _to * Mathf.Sin(Mathf.PI * t) : Mathf.Lerp(_from, _to, t);
                    if (_pulse && _from > 0) size = Mathf.Max(_from, size);
                    int step = Mathf.Clamp(Mathf.RoundToInt(size), 0, Sizes - 1);
                    _renderer.sprite = sprites[_row * Sizes + step];
                }

                if (!_fade) return;

                Color color = Color.white;
                color.a = t < 0.6f ? 1f : 1f - (t - 0.6f) / 0.4f;
                _renderer.color = color;
            }
        }
    }
}
