using UnityEngine;
using UnityEngine.Serialization;

namespace Code.Run
{
    /// <summary>
    /// 침입 방어 한 판의 구성: 층별 격자 배치, 부하 시작 자리,
    /// 입구로 들어오는 적, 수치.
    /// </summary>
    [CreateAssetMenu(menuName = "SO/Run/Encounter", fileName = "RunEncounter")]
    public class RunEncounterSO : ScriptableObject
    {
        [SerializeField, HideInInspector, FormerlySerializedAs("<Layout>k__BackingField")]
        private RunRoomKind[] legacyLayout;

        [field: SerializeField] public RunRoomLayout[] GridLayout { get; private set; } = System.Array.Empty<RunRoomLayout>();
        [field: SerializeField, Min(0)] public int EntryRoom { get; private set; }

        /// <summary>두 층 이상일 때 층과 층을 잇는 복도. 1구역(한 층)은 비어 있다.</summary>
        [field: SerializeField] public RunFloorLink[] FloorLinks { get; private set; } = System.Array.Empty<RunFloorLink>();
        [field: SerializeField] public RunPlacement[] Minions { get; private set; } = System.Array.Empty<RunPlacement>();

        [SerializeField, HideInInspector, FormerlySerializedAs("<Intruders>k__BackingField")]
        private RunCombatantSO[] legacyIntruders;

        [field: SerializeField, Tooltip("입구에서 이 순서로 입장하며 파티별 상성을 덮어쓸 수 있다.")]
        public RunIntruderEntry[] Party { get; private set; } = System.Array.Empty<RunIntruderEntry>();

        [field: SerializeField] public RunBattleSettings Settings { get; private set; } = new();
        [field: SerializeField] internal Code.Enemies.EnemyDataSO DemoEliteAppearance { get; private set; }

        /// <summary>
        /// 시연 런에서 이 구역 정예전을 이긴 뒤 이어지는 다음 구역 전투 자산(2026-12-01 사용자 "이대로 고치기", 구역 순서).
        /// 비어 있으면 이 구역이 마지막이고 정예전 뒤 정산한다.
        /// </summary>
        [field: SerializeField] internal RunEncounterSO NextSector { get; private set; }

        /// <summary>이 구성으로 새 전투를 만든다.</summary>
        public RunBattle CreateBattle() => CreateBattle(null);

        /// <summary>배치 화면에서 정한 자리와 마력을 새 전투에 복사한다. 원본 SO는 바꾸지 않는다.</summary>
        public RunBattle CreateBattle(RunDeployment deployment) => CreateBattle(deployment, Settings, Party);

        internal RunBattle CreateBattle(RunDeployment deployment, RunBattleSettings settings, RunIntruderEntry[] party)
        {
            RunBattle battle = new(settings, GridLayout, EntryRoom, FloorLinks);
            // 시연 런은 배치가 가진 부하 목록(새 부하·강화 변형)을 쓴다.
            RunPlacement[] minions = deployment != null ? deployment.Roster : Minions;
            for (int i = 0; i < minions.Length; i++)
            {
                RunPlacement placement = minions[i];
                if (placement.Combatant != null)
                    battle.AddCombatant(placement.Combatant, deployment != null ? deployment.RoomOf(i) : placement.Room);
            }
            if (deployment != null)
                for (int i = 0; i < GridLayout.Length; i++) battle.SetMana(i, deployment.ManaAt(i));
            // 준비에서 넣은 방벽 칸은 찬 채로 시작한다(2026-12-01 사용자 결정 "준비에서만 가득").
            battle.FillBarriers();
            // 무리마다 같은 파티가 입장 줄에 다시 선다. 다음 무리는 정한 간격에 맞춰 입장을 시작한다(2026-11-10 사용자 결정).
            int waves = System.Math.Max(1, settings.WaveCount);
            for (int wave = 0; wave < waves; wave++)
            {
                float start = settings.FirstWaveSeconds + wave * settings.WaveGapSeconds;
                if (start > 0f) battle.DelayNextEntryUntil(start);
                foreach (RunIntruderEntry intruder in party)
                {
                    if (intruder.Combatant == null) continue;
                    RunAffinity? affinity = intruder.OverrideAffinity ? intruder.Affinity : null;
                    // 정예전 마지막 무리의 정예는 굴을 파고 심장 방에 나타난다. 입구 줄의 차례(입장 시각)는 그대로 쓴다.
                    if (intruder.InfiltratesHeartOnLastWave && wave == waves - 1)
                        battle.AddInfiltrator(intruder.Combatant, battle.HeartRoom, affinity);
                    // 두 번째 무리의 한 명은 옆 방에 굴을 파고 나타난다(2026-12-03 사용자 결정 "굴 파기"). 그 방이 없으면 입구로 온다.
                    else if (intruder.InfiltrationWave == wave + 1 && FirstRoomOfKind(battle, intruder.InfiltrationRoomKind) is int room and >= 0)
                        battle.AddInfiltrator(intruder.Combatant, room, affinity);
                    else
                        battle.AddIntruderAtEntrance(intruder.Combatant, affinity);
                }
            }
            return battle;
        }

        private static int FirstRoomOfKind(RunBattle battle, RunRoomKind kind)
        {
            for (int i = 0; i < battle.Rooms.Count; i++)
                if (battle.Rooms[i].Kind == kind) return i;
            return -1;
        }
    }
}
