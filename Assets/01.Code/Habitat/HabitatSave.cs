using System;
using System.IO;
using UnityEngine;

namespace Code.Habitat
{
    /// <summary>
    /// 채집 던전 저장(구현 설계 7장). FTL 시연 · 함정 본편 · 메타 저장과 섞지 않는 따로 된 파일이다.
    /// 쓰기는 RunDemoSave와 같다: 임시 파일 → 원본이 없으면 옮기고, 원본이 읽힐 때만 File.Replace + .bak.
    /// </summary>
    public static class HabitatSave
    {
        public const string ScenePath = "Assets/00.Scenes/Habitat.unity";
        // 2: 노드 지도(R2 · R4). 예전 v1 파일은 지우지 않고 그대로 두고 새 판으로 시작한다.
        // 3: 노드 4개를 더한 지도(2026-12-11). v3 파일이 없으면 v2 파일을 옮겨 읽어 이어 하고, v2 파일은 그대로 둔다.
        private const int Version = 3;
        private const string FileName = "defence-habitat-v3.json";
        private const int LegacyVersion = 2;
        private const string LegacyFileName = "defence-habitat-v2.json";

        [Serializable]
        private sealed class Snapshot
        {
            public int Version;
            // 예전 새 게임 표시의 읽기 호환. 새 저장에는 초기 판 전체를 쓴다.
            public bool Fresh = false;
            public HabitatWorldState State;
        }

        /// <summary>이어 할 판이 있는가. 새 게임 표시만 있는 파일도 이어 할 수 있다(들어가면 새 판이 된다).</summary>
        public static bool CanContinue() => Read(FilePath) != null || HasBackup || (!File.Exists(FilePath) && ReadLegacy() != null);

        /// <summary>
        /// 타이틀 판 정보용으로 지금 저장을 읽기만 한다. 백업은 보지 않고 파일을 쓰지 않는다.
        /// 판이 없거나 읽을 수 없거나 새 게임 표시뿐이면 null이다.
        /// </summary>
        public static HabitatWorldState Peek()
        {
            // 이어하기와 같이 v3가 없으면 옛 v2 판을 메모리에서만 옮겨 읽는다(파일은 쓰지 않음).
            Snapshot snapshot = Read(FilePath) ?? (!File.Exists(FilePath) ? ReadLegacy() : null);
            return snapshot == null || snapshot.Fresh ? null : snapshot.State;
        }

        /// <summary>사용자가 선택해 복구할 수 있는 정상 백업이 있는가.</summary>
        public static bool HasBackup => Read(FilePath + ".bak") != null;

        /// <summary>초기 판 전체의 저장이 성공한 뒤에만 기존 진행을 교체한다.</summary>
        public static bool BeginNew()
        {
            HabitatWorldState state = HabitatWorld.CreateNewState(new HabitatSettings(),
                HabitatDefaultMap.CreatePresets(), Environment.TickCount);
            return Write(new Snapshot { Version = Version, State = state }, true);
        }

        /// <summary>사용자가 고른 백업을 복구한다. 손상 원본과 정상 백업은 보존한다.</summary>
        public static bool RestoreBackup()
        {
            Snapshot backup = Read(FilePath + ".bak");
            return backup != null && Write(backup, true, true);
        }

        /// <summary>지금 판을 쓴다. 원본을 읽을 수 없으면 덮지 않고 false.</summary>
        public static bool Save(HabitatWorldState state)
        {
            if (state == null) return false;
            return Write(new Snapshot { Version = Version, State = state }, false);
        }

        /// <summary>
        /// 원본이 없거나 읽을 수 없으면 false. 손상 원본이나 복구 가능한 백업이 있으면 blocked true이고,
        /// 백업은 자동으로 읽지 않는다. state가 null이고 true면 예전 새 게임 표시다.
        /// </summary>
        public static bool Load(out HabitatWorldState state, out bool blocked)
        {
            string path = FilePath;
            state = null;
            blocked = false;
            if (!File.Exists(path))
            {
                blocked = HasBackup;
                if (blocked) return false;

                // v3 파일이 아직 없으면 v2 판을 옮겨 v3로 쓴 뒤 이어 한다. 쓰지 못하면 v2 파일만 남고 새로 시작하지 않는다.
                Snapshot legacy = ReadLegacy();
                if (legacy == null) return false;
                if (!Write(legacy, false))
                {
                    blocked = true;
                    return false;
                }

                state = legacy.Fresh ? null : legacy.State;
                return true;
            }

            Snapshot snapshot = Read(path);
            if (snapshot == null)
            {
                blocked = true;
                Debug.LogWarning("채집 던전 저장을 읽을 수 없어 원본을 보존하고 이 판은 저장하지 않습니다.");
                return false;
            }

            state = snapshot.Fresh ? null : snapshot.State;
            return true;
        }

        private static string FilePath => Path.Combine(Application.persistentDataPath, FileName);

        private static Snapshot Read(string path)
        {
            if (!File.Exists(path)) return null;
            try
            {
                Snapshot value = JsonUtility.FromJson<Snapshot>(File.ReadAllText(path));
                if (value == null || value.Version != Version) return null;
                if (value.Fresh) return value;
                return IsValid(value.State) ? value : null;
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException)
            {
                return null;
            }
        }

        // v2 파일을 읽어 v3 지도에 맞게 옮긴다. 원본 파일은 건드리지 않는다.
        private static Snapshot ReadLegacy()
        {
            string path = Path.Combine(Application.persistentDataPath, LegacyFileName);
            if (!File.Exists(path)) return null;
            try
            {
                Snapshot value = JsonUtility.FromJson<Snapshot>(File.ReadAllText(path));
                if (value == null || value.Version != LegacyVersion) return null;
                value.Version = Version;
                if (value.Fresh) return value;
                if (value.State == null) return null;
                HabitatSaveMigration.FromV2(value.State, HabitatDefaultMap.Create());
                return IsValid(value.State) ? value : null;
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException)
            {
                return null;
            }
        }

        // 지도를 벗어난 칸 · 음수 값 · 겹친 식별자처럼 이어 하면 규칙이 깨지는 값만 거른다.
        private static bool IsValid(HabitatWorldState state)
        {
            if (state == null || state.Facilities == null || state.Guests == null || state.Workers == null) return false;
            if (!IsFinite(state.Time) || state.Time < 0 || !IsFinite(state.Mana) || state.Mana < 0 || state.CallLevel < 0 || !IsFinite(state.NextGuestAt)) return false;
            if (state.GradePoints < 0 || state.NextId < 1 || state.HiredCount < 0 || state.RerollsSinceHire < 0 || state.CandidateRound < 0) return false;

            HabitatMap map = HabitatDefaultMap.Create();
            if (state.OpenNodes == null || state.NodesOpened < 0) return false;
            foreach (int node in state.OpenNodes) if (node < 0 || node >= map.NodeCount) return false;
            foreach (HabitatFacility facility in state.Facilities)
            {
                if (facility == null || facility.Id < 1 || facility.Id >= state.NextId || !map.Contains(facility.Cell.x, facility.Cell.y)) return false;
                if (facility.Stock < 0 || facility.Upgrades < 0 || facility.Spent < 0 || facility.RegenRemaining < 0) return false;
            }
            foreach (HabitatGuest guest in state.Guests)
            {
                if (guest == null || guest.Id < 1 || guest.Id >= state.NextId || guest.Path == null || guest.FoughtFacilityIds == null) return false;
                foreach (int cell in guest.Path) if (cell < 0 || cell >= map.CellCount) return false;
                if (guest.Health < 0 || guest.MaxHealth < 0 || guest.Strength < 0) return false;
            }
            foreach (HabitatWorker worker in state.Workers)
            {
                if (worker == null || worker.Id < 1 || worker.Id >= state.NextId || worker.Level < 1 || worker.RestRemaining < 0 || worker.Experience < 0 || worker.Wins < 0) return false;
            }
            return true;
        }

        private static bool IsFinite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);

        private static bool Write(Snapshot snapshot, bool explicitNew, bool preserveBackup = false)
        {
            string path = FilePath;
            string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                Directory.CreateDirectory(Application.persistentDataPath);
                File.WriteAllText(temp, JsonUtility.ToJson(snapshot));
                if (!File.Exists(path)) File.Move(temp, path);
                else if (preserveBackup) File.Replace(temp, path, path + "." + Guid.NewGuid().ToString("N") + ".replaced");
                else if (Read(path) != null) File.Replace(temp, path, path + ".bak");
                // 새 게임은 읽을 수 없는 원본을 지우지 않고 따로 남긴 뒤 바꾼다.
                else if (explicitNew) File.Replace(temp, path, path + "." + Guid.NewGuid().ToString("N") + ".invalid");
                else return false;
                return true;
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                Debug.LogWarning($"채집 던전 저장을 쓰지 못했습니다. {error.Message}");
                return false;
            }
            finally
            {
                try { File.Delete(temp); }
                catch (Exception error) when (error is IOException or UnauthorizedAccessException)
                {
                    Debug.LogWarning($"채집 던전 임시 저장 파일을 정리하지 못했습니다. {error.Message}");
                }
            }
        }
    }
}
