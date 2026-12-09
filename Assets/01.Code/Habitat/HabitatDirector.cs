using System;
using UnityEngine;

namespace Code.Habitat
{
    /// <summary>
    /// 채집 던전 씬의 시계. 규칙 모델(HabitatWorld)을 만들고 실제 시간 × 배속(1 · 2 · 3배)으로 돌린다.
    /// 일시정지는 없고 설정 창이 열린 동안만 멈춘다(K2 · K2-1). 실제 시간 30초마다 · 정상 종료 때 저장한다(구현 설계 7장).
    /// 꺼 둔 동안의 시간은 더하지 않는다(K2).
    /// </summary>
    public sealed class HabitatDirector : MonoBehaviour
    {
        public const int MinSpeed = 1;
        public const int MaxSpeed = 3;

        [SerializeField] private HabitatSettingsSO settings;
        [SerializeField, Tooltip("0이면 판마다 시각으로 시드를 정한다. 같은 판을 다시 보고 싶을 때만 넣는다.")]
        private int fixedSeed;
        [SerializeField, Tooltip("프레임이 끊겨도 한 번에 진행하는 실제 시간 상한(초).")]
        private float maxFrameSeconds = 0.25f;
        [SerializeField, Tooltip("자동 저장 간격(실제 시간 초). 배속 · 설정 창과 상관없이 돈다.")]
        private float saveIntervalSeconds = 30f;

        private HabitatWorld _world;
        private int _speed = MinSpeed;
        private bool _paused;
        private bool _saveBlocked;
        private float _sinceSave;
        private bool _saveFailed;
        private int _saveFailureVersion;

        public HabitatWorld World
        {
            get
            {
                EnsureWorld();
                return _world;
            }
        }

        public int Speed => _speed;
        public bool IsPaused => _paused;

        /// <summary>불러오기에 실패해 이 판을 저장하지 않는가(원본 보존).</summary>
        public bool SaveBlocked => _saveBlocked;
        public bool SaveFailed => _saveFailed;
        public int SaveFailureVersion => _saveFailureVersion;

        /// <summary>지금 판을 저장한다. 막힌 판이면 쓰지 않고 false.</summary>
        public bool SaveNow()
        {
            _sinceSave = 0f;
            if (_saveBlocked || _world == null) return false;
            bool success = HabitatSave.Save(_world.State);
            if (!success && !_saveFailed) _saveFailureVersion++;
            _saveFailed = !success;
            return success;
        }

        public void SetSpeed(int speed) => _speed = Mathf.Clamp(speed, MinSpeed, MaxSpeed);

        /// <summary>설정 창이 열고 닫을 때만 부른다. 다른 창은 시간을 멈추지 않는다(K2-1).</summary>
        public void SetPaused(bool paused) => _paused = paused;

        private void Awake()
        {
            EnsureWorld();
        }

        private void Update()
        {
            _sinceSave += Time.unscaledDeltaTime;
            if (_sinceSave >= saveIntervalSeconds) SaveNow();

            if (_paused || _saveBlocked) return;

            // 프로젝트 기본 timeScale에 기대지 않고 실제 시간으로 센다.
            float delta = Mathf.Min(Time.unscaledDeltaTime, maxFrameSeconds);
            World.Tick(delta * _speed);
        }

        private void OnApplicationQuit() => SaveNow();

        private void EnsureWorld()
        {
            if (_world != null) return;

            HabitatSettings values = settings != null ? settings.Settings : new HabitatSettings();
            if (settings == null) Debug.LogWarning($"[{nameof(HabitatDirector)}] 수치 에셋이 없어 기본값으로 시작한다.", this);

            HabitatMap map = HabitatDefaultMap.Create();
            HabitatSave.Load(out HabitatWorldState saved, out _saveBlocked);
            if (saved != null)
            {
                _world = new HabitatWorld(values, map, saved);
                return;
            }

            // 저장이 없거나 새 게임 표시면 새 판을 만들고 바로 저장한다. 읽을 수 없는 원본은 막힌 채 두고 덮지 않는다.
            int seed = fixedSeed != 0 ? fixedSeed : Environment.TickCount;
            _world = new HabitatWorld(values, map, HabitatWorld.CreateNewState(values, HabitatDefaultMap.CreatePresets(), seed));
            SaveNow();
        }
    }
}
