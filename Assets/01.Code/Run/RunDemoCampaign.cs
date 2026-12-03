using System;
using System.Collections.Generic;
using UnityEngine;

namespace Code.Run
{
    /// <summary>시연의 던전 상태와 콘텐츠를 지도 규칙에 연결한다.</summary>
    internal sealed class RunDemoCampaign : IDisposable
    {
        private static readonly RunRoomLayout[] RaidLayout =
        {
            new(RunRoomKind.Entrance, 0, 0),
            new(RunRoomKind.Watch, 0, 1),
            new(RunRoomKind.Heart, 0, 2),
            new(RunRoomKind.Entrance, 1, 0),
            new(RunRoomKind.Entrance, 1, 1),
            new(RunRoomKind.Entrance, 1, 2),
        };

        private static readonly RunDemoRelic[] RelicOrder =
        {
            RunDemoRelic.QuickTrap, RunDemoRelic.ThickBones, RunDemoRelic.ManaCrystal, RunDemoRelic.DutyRoster,
            RunDemoRelic.WideSnare, RunDemoRelic.MendingHammer,
        };

        /// <summary>글 사건 교환 후보(2026-11-22 "금화 → 샘 강화"·"심장 → 부하 복귀"를 더함). 방문마다 이 중 두 개를 보인다.</summary>
        private static readonly int[] ExchangeOrder = { 0, 1, 2, 3, 4, 5 };

        /// <summary>유물을 화면에 보이는 순서.</summary>
        internal static IReadOnlyList<RunDemoRelic> AllRelics => RelicOrder;

        // 지금 구역의 전투 자산. 구역을 넘으면 다음 구역 자산으로 바뀐다(AdvanceSector).
        private RunEncounterSO _encounter;
        private readonly RunIntruderEntry _sword;
        private readonly RunIntruderEntry _archer;
        private readonly RunIntruderEntry _thief;
        private readonly RunIntruderEntry _sapper;
        private readonly RunIntruderEntry _mage;
        private readonly RunCombatantSO _elite;
        // 정예전 공병의 체력 +50% 변형(2026-11-22 사용자 "적 종류·위기 추가").
        private readonly RunCombatantSO _eliteSapper;
        private readonly RunCombatantSO _archerDoor;
        private readonly RunCombatantSO _archerTrap;
        // 샘이 없는 구역(2구역)에서 샘 궁수 대신 굴 감옥을 노리는 궁수(2026-12-02 사용자 결정 "굴 감옥").
        private readonly RunCombatantSO _archerPrison;
        private readonly RunCombatantSO _commander;
        private readonly RunCombatantSO _raidArcher;
        // 강화한 부하의 실행 중 사본. 런이 끝날 때 지운다.
        private readonly List<RunCombatantSO> _variants = new();
        private RunPlacement[] _roster;
        private int[] _minionUpgrades;

        internal RunDemoCampaign(RunEncounterSO encounter, bool postRaidBranch = false, int seed = 0)
        {
            _encounter = encounter;
            _sword = Find("RunIntruder_Sword");
            _archer = Find("RunIntruder_Archer");
            _thief = Find("RunIntruder_Thief");
            _sapper = Find("RunIntruder_Sapper");
            _mage = Find("RunIntruder_ApprenticeMage");
            _elite = _sword.Combatant.CreateDemoVariant("정예 방패병", encounter.DemoEliteAppearance);
            _eliteSapper = _sapper.Combatant.CreateDemoVariant("정예 공병");
            _elite.MarkDemoElite();
            _eliteSapper.MarkDemoElite();
            // 궁수는 전투마다 노리는 방이 다르다(2026-11-23 사용자 결정 "A안", 같은 날 런마다 순서를 섞음: ArcherFor).
            // 한 배치(방패병을 샘에)가 세 방어를 모두 막던 것을 깨려고 바꿨다(FTL·Into the Breach처럼 위협하는 방을 섞음).
            _archerDoor = _archer.Combatant.CreateDemoVariant(_archer.Combatant.DisplayName, healthBonus: 0f);
            _archerDoor.SetDemoGoalRoom(RunRoomKind.DoorControl);
            _archerTrap = _archer.Combatant.CreateDemoVariant(_archer.Combatant.DisplayName, healthBonus: 0f);
            _archerTrap.SetDemoGoalRoom(RunRoomKind.Trap);
            _archerPrison = _archer.Combatant.CreateDemoVariant(_archer.Combatant.DisplayName, healthBonus: 0f);
            _archerPrison.SetDemoGoalRoom(RunRoomKind.Prison);
            _commander = _sword.Combatant.CreateDemoVariant("진지 대장");
            // 대장 한 명만 잡으면 피해 없이 끝나던 원정을 다친 부하를 데려갈지 고민하게 만든다(2026-11-10 사용자 결정).
            _commander.ScaleDemoHealth(1.5f);
            // 침입 궁수는 부하를 지나쳐 치유 샘으로 가도록 체력·속도를 2배로 올렸다. 진지 경비실 궁수는 그 전 값을 쓴다(2026-11-11 사용자 결정).
            _raidArcher = _archer.Combatant.CreateDemoVariant(_archer.Combatant.DisplayName, healthBonus: 0f);
            _raidArcher.ScaleDemoHealth(0.5f);
            _raidArcher.ScaleDemoMoveSpeed(0.5f);
            Route = new RunDemoRoute(postRaidBranch);
            Seed = seed != 0 ? seed : NewSeed();
            _minionUpgrades = new int[encounter.Minions.Length + MaxExtraMinions];
            RunId = Guid.NewGuid().ToString("N");
        }

        // ── 영구 강화(2026-11-25 사용자 결정 "부하 체력 + 시작 금화", "A 정산 창에서") ──

        /// <summary>런 식별자. 정산 포인트를 런마다 한 번만 적립하는 데 쓴다.</summary>
        internal string RunId { get; private set; }

        /// <summary>새 런을 고를 때 확정한 영구 강화. 런 도중에 사도 다음 런부터 적용한다.</summary>
        internal int MetaMinionHealth { get; private set; }
        internal int MetaStartGold { get; private set; }

        /// <summary>이 런의 정산 포인트를 영구 프로필에 적립했는가.</summary>
        internal bool MetaPaid { get; private set; }

        internal void ApplyMeta(RunDemoMetaProfile profile)
        {
            MetaMinionHealth = RunDemoMeta.MinionHealthBonus(profile);
            MetaStartGold = RunDemoMeta.StartGoldBonus(profile);
            InvalidateRoster();
        }

        internal void MarkMetaPaid() => MetaPaid = true;

        private void RestoreMeta(RunDemoSave.Checkpoint checkpoint)
        {
            if (!string.IsNullOrEmpty(checkpoint.RunId)) RunId = checkpoint.RunId;
            MetaMinionHealth = Math.Clamp(checkpoint.MetaMinionHealth, 0, RunDemoMeta.MaxHealthLevel * RunDemoMeta.HealthPerLevel);
            MetaStartGold = Math.Clamp(checkpoint.MetaStartGold, 0, RunDemoMeta.MaxGoldLevel * RunDemoMeta.GoldPerLevel);
            MetaPaid = checkpoint.MetaPaid;
            InvalidateRoster();
        }

        // ── 구역 순서(2026-12-01 사용자 "이대로 고치기": 결과 띠 버튼 · 1구역과 같은 칸 · 방은 1층 그대로) ──

        /// <summary>지금 구역 번호(1부터). 구역을 넘을 때마다 하나 는다.</summary>
        internal int Sector { get; private set; } = 1;

        /// <summary>지금 구역의 전투 자산.</summary>
        internal RunEncounterSO Encounter => _encounter;

        /// <summary>끝낸 앞 구역들의 정산 포인트 합. 지금 구역 포인트는 지도에서 센다(<see cref="SettlementPoints"/>).</summary>
        internal int EarlierSectorPoints { get; private set; }

        /// <summary>이 구역 정예전을 이겼고 다음 구역이 있어 아직 런이 끝나지 않았다.</summary>
        internal bool CanAdvanceSector => EliteWon && _encounter.NextSector != null;

        /// <summary>런이 끝났다: 어느 구역에서든 졌거나, 마지막 구역 정예전이 끝났다.</summary>
        internal bool IsRunFinished => Route.IsFinished && !CanAdvanceSector;

        /// <summary>
        /// 다음 구역으로 넘어간다. 지도·정예 궁수 목표·이번 칸 제안을 새로 시작하고, 앞 구역 포인트를 쌓는다.
        /// 부하·금화·심장·마력 용량·유물은 그대로 가져간다(2026-12-01 사용자 결정 "이월은 모두").
        /// 방 상태는 새 배치의 같은 번호·같은 종류 방에만 옮기고 새 방은 성한 상태다(2026-12-01 사용자 결정 "1층 그대로").
        /// </summary>
        internal bool AdvanceSector()
        {
            if (!CanAdvanceSector || Carryover == null) return false;
            EarlierSectorPoints += SectorPoints;
            SectorStartKills = DefenseKills;
            RunEncounterSO previous = _encounter;
            _encounter = _encounter.NextSector;
            Sector++;
            Route = new RunDemoRoute(Route.PostRaidBranch);
            EliteArcherTarget = NoEliteArcherTarget;
            Offer0 = Offer1 = -1;
            MerchantBought = 0;
            RevivedMinions = 0;
            Carryover.RemapRooms(previous.GridLayout, _encounter.GridLayout, _encounter.Settings.RoomDurability);
            return true;
        }

        internal RunDemoRoute Route { get; private set; }
        internal RunBattleCarryover Carryover { get; private set; }
        internal int TrapBonus { get; private set; }

        /// <summary>글 사건 "금화 → 샘 강화"를 받았으면 1. 방어 승리 뒤 샘 회복(<see cref="ApplySpringRecovery"/>)을 켠다.</summary>
        internal int SpringBonus { get; private set; }

        /// <summary>상인에서 금화로 산 마력 용량(런 동안 유지).</summary>
        internal int ExtraCapacity { get; private set; }

        /// <summary>이번 상인 칸에서 산 항목(비트 = <see cref="MerchantItem"/>). 항목마다 한 번, 방문마다 두 개까지 산다.</summary>
        internal int MerchantBought { get; private set; }

        /// <summary>
        /// 상인에서 살린 부하(부하 번호 비트). 다음 준비 화면에서 "지난 판 쓰러짐"과 자리 안내를 보이고,
        /// 다음 전투·원정이 끝나면 지운다(2026-11-12 사용자 결정 "준비 화면에서 자리 안내").
        /// </summary>
        internal int RevivedMinions { get; private set; }

        internal bool WasRevived(int index) => index is >= 0 and < 31 && (RevivedMinions & (1 << index)) != 0;

        /// <summary>상인 물건·글 사건을 뽑는 런 시드. 저장해 다시 불러도 같은 제안이 나온다.</summary>
        internal int Seed { get; private set; }

        internal RunDemoRelic Relics { get; private set; }

        /// <summary>상인에서 들인 5번째 부하의 종류(에셋 부하 목록 번호). 없으면 -1.</summary>
        internal int ExtraMinionKind { get; private set; } = -1;

        /// <summary>지금 상인·글 사건 칸의 제안 두 개(상인은 유물 값, 글 사건은 <see cref="RunDemoExchange"/> 값). 없으면 -1.</summary>
        internal int Offer0 { get; private set; } = -1;
        internal int Offer1 { get; private set; } = -1;

        // ── 값(2026-11-11 사용자 "이 표로 시뮬레이션", 시연 런 기획 "지도와 경제") ──

        // 정비 20 → 30(처치 금화 10 → 5와 함께, 2026-11-17 사용자 결정 "G3"). 금화가 남아돌아 정비에서 고를 일이 없었다.
        internal const int RepairPrice = 30;
        internal const int HealPrice = 30;
        internal const int MaxExtraCapacity = 2;
        internal const int MaxExtraMinions = 1;
        // 3 → 3.5초(2026-11-23: 새 규칙 48판에서 3초는 함정만 8 → 36으로 유물 하나가 판을 정했다. 3.5초는 23).
        internal const float QuickTrapCooldownSeconds = 3.5f;
        internal const int ThickBonesHealth = 4;

        // 마력 결정은 용량 +1에 함정 피해 +2를 더한다(2026-11-23). 처음 잰 때는 넷째 마력이 문에만 들어가 효과가 없었다(48판 8/30 → 28/37). 심장 침투 뒤로는 문 제어실 넷째 마력이 어려움 40 → 45로 쓸모가 있다(2026-11-23).
        // 함정 3마력으로 하려면 방 판의 마력 칸(2개)을 늘려야 해서 화면을 바꾸지 않는 피해 보너스로 했다.
        internal const int ManaCrystalTrapBonus = 2;

        /// <summary>상인 새 항목·교환 값. 기본값이 게임 값이다.</summary>
        internal RunDemoEconomy Economy { get; } = new();

        /// <summary>상인 항목 번호. <see cref="MerchantBought"/>의 비트 자리이므로 바꾸지 않는다.</summary>
        internal enum MerchantItem
        {
            HeartRepair = 0,
            TrapUpgrade = 1,
            Revive = 2,
            Capacity = 3,
            NewMinion = 4,
            Relic0 = 5,
            Relic1 = 6,
        }

        internal const int MerchantItemMask = 0b111_1111;

        // 세 침입 모두 같은 파티가 20초 간격으로 두 무리 들어온다(2026-11-10 사용자 결정).
        // 정예 침입은 한 무리였으나 약 17초 만에 끝나 공병 침입보다 쉬워서 두 무리로 늘렸다(2026-11-16 사용자 결정 "S4 + E1").
        internal const float WaveGapSeconds = 20f;

        // 세 침입 모두 세 무리다(2026-11-18 사용자 결정 "3/3/3 + 0.75배"). 런 길이를 늘리려고 도적·정예도 셋으로 맞췄다.
        internal static int DefenseWaves(int number) => 3;

        // 2구역 도적·공병전은 두 무리다(2026-12-02 사용자 결정 "넷 다 + 수배 +3%", 두 구역 시뮬레이션 보통 0 → 45승). 정예전은 세 무리 그대로.
        internal const int LaterSectorEarlyWaves = 2;

        /// <summary>지금 구역의 침입 한 판 무리 수.</summary>
        internal int DefenseWavesFor(int number) => Sector >= 2 && number < 3 ? LaterSectorEarlyWaves : DefenseWaves(number);

        internal bool Has(RunDemoRelic relic) => (Relics & relic) != 0;

        // ── 정산 강화 포인트: 진행·성과 가안(2026-11-24 사용자 결정 "성과 가안으로", 지급량은 기획 가안 값) ──
        // 남은 금화 1:1은 아무것도 안 사고 지는 플레이가 가장 많이 받았다(48판 보통 22승 183 · 48승 75).
        // 성과 가안은 가장 잘 이기는 플레이가 가장 많이 받는다(48.0, 아무것도 안 씀 37.0).

        internal const int DefenseWinPoints = 10;
        internal const int KillsPerPoint = 3;
        internal const int MaxKillPoints = 8;
        internal const int RaidWinPoints = 8;
        internal const int EliteWinPoints = 12;

        /// <summary>방어 전투에서 쓰러뜨린 적의 누계(원정 제외). 결과를 확정할 때 한 번만 더한다.</summary>
        internal int DefenseKills { get; private set; }

        /// <summary>이긴 도적전·공병전 수. 앞 칸을 이겨야 다음으로 가므로 지금 칸으로 센다.</summary>
        internal int DefenseWins
        {
            get
            {
                bool thief = Route.Current != RunDemoRoute.Node.ThiefDefense || Route.CurrentResult == RunDemoRoute.Result.Victory;
                bool sapper = Route.RaidResult != RunDemoRoute.Result.Pending || Route.Current == RunDemoRoute.Node.OutpostRaid
                    || (Route.Current == RunDemoRoute.Node.SapperDefense && Route.CurrentResult == RunDemoRoute.Result.Victory);
                return (thief ? 1 : 0) + (sapper ? 1 : 0);
            }
        }

        /// <summary>지금 구역의 처치 포인트.</summary>
        internal int KillPoints => Math.Min(MaxKillPoints, Math.Max(0, DefenseKills - SectorStartKills) / KillsPerPoint);
        internal bool RaidWon => Route.RaidResult == RunDemoRoute.Result.Victory;
        internal bool EliteWon => Route.Current == RunDemoRoute.Node.EliteDefense && Route.CurrentResult == RunDemoRoute.Result.Victory;

        /// <summary>정산의 강화 포인트. 끝낸 앞 구역 포인트에 지금 구역 포인트와 감옥 포로 포인트를 더한다.</summary>
        internal int SettlementPoints => EarlierSectorPoints + SectorPoints + PrisonerPoints;

        /// <summary>포로 1명당 강화 포인트(2026-12-02 사용자 결정 "포로당 포인트 2", 다음 구역이 없어 런 정산에서 바뀐다).</summary>
        internal const int PointsPerPrisoner = 2;

        /// <summary>지금 가진 포로 수. 런을 지든 이기든 정산 때 포인트로 바뀐다.</summary>
        internal int Prisoners => Carryover?.Prisoners ?? 0;

        internal int PrisonerPoints => Prisoners * PointsPerPrisoner;

        /// <summary>지금 구역이 시작될 때의 방어 처치 누계. 처치 포인트 한도(<see cref="MaxKillPoints"/>)를 구역마다 센다.</summary>
        internal int SectorStartKills { get; private set; }

        // 지금 구역 포인트. 2구역도 1구역과 같은 값·한도다(2026-12-01 사용자 결정 "1구역과 같게").
        private int SectorPoints => DefenseWins * DefenseWinPoints + KillPoints + (RaidWon ? RaidWinPoints : 0) + (EliteWon ? EliteWinPoints : 0);

        // 방에 넣을 칸보다 큰 용량은 함정 충전 빠르게로 바뀐다(2026-11-23 사용자 결정 "D 적용").
        // 원정 승리 +1과 상인 용량이 4칸(함정 2·샘 1·문 1)을 두고 겹쳐, 어려움 48판에서 정예전 용량이 43판 넘쳤다.
        internal RunBattleSettings DefenseSettings(int number) => DefenseSettingsFor(number, DefenseWavesFor(number), WantedStageFor(number));

        private RunBattleSettings DefenseSettingsFor(int number, int waves, int wantedStage) => _encounter.Settings.ForDemo(
                Math.Min(DefenseCapacity(number), ManaSlots),
                TrapBonus + (Has(RunDemoRelic.ManaCrystal) ? ManaCrystalTrapBonus : 0),
                number != 3, waves, WaveGapSeconds)
            .WithStartingGoldBonus(number == 1 && Sector == 1 ? MetaStartGold : 0)
            .WithKillGoldBonus(wantedStage * WantedKillGoldPerStage)
            .WithTrapCooldownAtLeast(Difficulty == RunDemoDifficulty.Hard ? HardTrapCooldownSeconds : null)
            .WithDemoRelics(Has(RunDemoRelic.QuickTrap) || ManaOverflows(number) ? QuickTrapCooldownSeconds : null)
            .WithDemoUpgrades(Has(RunDemoRelic.WideSnare), Has(RunDemoRelic.DutyRoster));

        /// <summary>침입 한 판의 마력 용량(방 칸으로 자르기 전).</summary>
        internal int DefenseCapacity(int number) =>
            (number == 3 && Route.RaidResult == RunDemoRoute.Result.Victory ? 4 : 3) + ExtraCapacity
            + (Has(RunDemoRelic.ManaCrystal) ? 1 : 0);

        /// <summary>이 침입에서 용량이 방 마력 칸을 넘어 함정 충전이 빨라지는가.</summary>
        internal bool ManaOverflows(int number) => DefenseCapacity(number) > ManaSlots;

        /// <summary>방에 넣을 수 있는 마력의 합(함정·치유 샘·문 제어실의 최대 마력).</summary>
        internal int ManaSlots
        {
            get
            {
                int slots = 0;
                foreach (RunRoomLayout room in _encounter.GridLayout)
                    slots += room.Kind switch
                    {
                        RunRoomKind.Trap => _encounter.Settings.TrapMaxMana,
                        RunRoomKind.HealingSpring or RunRoomKind.DoorControl => 1,
                        RunRoomKind.MagicBarrier => RunBattleSettings.BarrierMaxMana,
                        _ => 0,
                    };
                return slots;
            }
        }

        internal RunIntruderEntry[] DefenseParty(int number) => Toughen(number switch
        {
            1 => new[] { _sword, _archer.WithCombatant(ArcherFor(1)), _thief },
            // 1구역 두 번째 무리는 궁수가 치유 샘에, 정예전은 도적이 금고에 굴을 파고 나타난다(2026-12-03 사용자 결정 "굴 파기", 두 방 동시 위협).
            2 => new[] { _sword, _sapper, _mage, SecondWaveInfiltration(_archer.WithCombatant(ArcherFor(2)), RunRoomKind.HealingSpring) },
            // 정예 방패병의 심장 침투는 1구역에만 건다(2026-12-02 사용자 결정 "넷 다 + 수배 +3%": 2구역 심장은 2층이라 막을 수 없었다).
            _ => new[] { _sword.WithCombatant(_elite).WithHeartInfiltration(UseHeartInfiltration && Sector == 1),_archer.WithCombatant(ArcherFor(3)), UseEliteSapper ? _sapper.WithCombatant(_eliteSapper) : _sapper, SecondWaveInfiltration(_thief, RunRoomKind.Vault) },
        }, WantedStageFor(number));

        private RunIntruderEntry SecondWaveInfiltration(RunIntruderEntry entry, RunRoomKind roomKind) =>
            UseSecondWaveInfiltration && Sector == 1 ? entry.WithInfiltration(2, roomKind) : entry;

        /// <summary>1구역 공병전·정예전 두 번째 무리의 굴 파기를 쓴다. 시뮬레이션 비교용으로 끌 수 있다.</summary>
        internal bool UseSecondWaveInfiltration { get; set; } = true;

        // ── 수배도(2026-12-02 사용자 결정: 칸마다 +1, 3점마다 한 단계, 단계마다 침입자 체력 +3%·처치 금화 +1) ──
        // 체력은 처음 +10%였다가 같은 날 "넷 다 + 수배 +3%"로 낮췄다(WantedHealthBonusPerStage).
        // 저장하지 않고 구역과 지도 위치로 센다: 한 구역 6칸(도적 0·갈래 1·공병 2·원정 3·갈래 4·정예 5), 2구역은 6부터.
        // 칸이 침입 칸으로 바뀌는 효과는 미정이라 넣지 않았다.

        internal const int WantedPerStage = 3;
        // 단계당 +10%에서 +3%로 낮췄다(2026-12-02 사용자 결정 "넷 다 + 수배 +3%").
        internal const float WantedHealthBonusPerStage = 0.03f;
        internal const int WantedKillGoldPerStage = 1;
        private const int WantedNodesPerSector = 6;

        /// <summary>지금 칸까지 쌓인 수배도.</summary>
        internal int Wanted => (Sector - 1) * WantedNodesPerSector + Route.Current switch
        {
            RunDemoRoute.Node.ThiefDefense => 0,
            RunDemoRoute.Node.SapperDefense => 2,
            RunDemoRoute.Node.OutpostRaid => 3,
            RunDemoRoute.Node.EliteDefense => 5,
            _ => Route.IsSecondBranch ? 4 : 1,
        };

        internal int WantedStage => Wanted / WantedPerStage;

        // ── 습격 칸(2026-12-02 사용자 결정 "수배도 칸 바꾸기"): 수배 2단계부터 갈래 셋 중 한 칸이 습격으로 바뀐다 ──
        // 바뀌는 칸은 시드·구역·갈래로 정해 다시 불러도 같다. 도적전 파티 한 무리, 처치 금화만(승리 포인트·처치 포인트 없음).

        internal const int AmbushWantedStage = 2;

        private static readonly RunDemoRoute.Node[] VisitNodes = { RunDemoRoute.Node.Merchant, RunDemoRoute.Node.StoryEvent, RunDemoRoute.Node.Rest };

        // 갈래 칸의 수배도(첫 갈래 1, 원정 뒤 갈래 4, 구역마다 6씩).
        private int BranchWanted(bool second) => (Sector - 1) * WantedNodesPerSector + (second ? 4 : 1);

        internal int BranchWantedStage(bool second) => BranchWanted(second) / WantedPerStage;

        /// <summary>이 갈래에 습격 칸이 있는가.</summary>
        internal bool HasAmbush(bool second) => BranchWantedStage(second) >= AmbushWantedStage;

        /// <summary>습격 칸이 대신하는 들르는 칸.</summary>
        internal RunDemoRoute.Node AmbushReplaces(bool second) =>
            VisitNodes[(int)((uint)unchecked(Seed * 131 + Sector * 17 + (second ? 7 : 3)) % (uint)VisitNodes.Length)];

        // 지금 고를 갈래가 원정 뒤 갈래인가(원정을 끝냈으면 뒤 갈래다).
        private bool NextBranchIsSecond => Route.RaidResult != RunDemoRoute.Result.Pending;

        /// <summary>
        /// 지도에서 이 칸에 들어갈 수 있는가. 순서 규칙(<see cref="RunDemoRoute.CanEnter"/>) 위에 습격 칸을 얹는다:
        /// 습격이 있는 갈래는 바뀐 칸 대신 습격에, 없는 갈래는 습격에 들어갈 수 없다.
        /// </summary>
        internal bool CanEnterNode(RunDemoRoute.Node node)
        {
            if (!Route.CanEnter(node)) return false;
            if (!RunDemoRoute.IsBranchNode(node)) return true;
            bool second = NextBranchIsSecond;
            if (!HasAmbush(second)) return node != RunDemoRoute.Node.Ambush;
            return node != AmbushReplaces(second);
        }

        internal RunBattleSettings AmbushSettings(bool second) => DefenseSettingsFor(second ? 2 : 1, 1, BranchWantedStage(second));

        internal RunIntruderEntry[] AmbushParty(bool second) =>
            Toughen(new[] { _sword, _archer.WithCombatant(ArcherFor(1)), _thief }, BranchWantedStage(second));

        /// <summary>침입 방어 한 판(1 도적·2 공병·3 정예)이 열릴 때의 수배 단계.</summary>
        internal int WantedStageFor(int number) =>
            ((Sector - 1) * WantedNodesPerSector + (number switch { 1 => 0, 2 => 2, _ => 5 })) / WantedPerStage;

        // ── 난이도(2026-11-23 사용자 결정 "B안 팝업") ──

        /// <summary>이번 런 난이도. 새 런 첫 진입 때 <see cref="ChooseDifficulty"/>로 한 번 정한다.</summary>
        internal RunDemoDifficulty Difficulty { get; private set; } = RunDemoDifficulty.Normal;

        /// <summary>이번 런에서 난이도를 골랐는가. 고르기 전에 저장하면 -1로 남아 이어할 때 다시 묻는다.</summary>
        internal bool DifficultyChosen { get; private set; }

        /// <summary>어려움에서 모험가(침입·원정 적) 최대 체력에 더하는 비율(제안 값). 48판 25승은 모두 치료하고 넷째 마력을 안 쓰는 정책 값이고, 아껴 쓰는 정책은 46승이다.</summary>
        internal const float HardHealthBonus = 0.1f;

        // 어려움 함정 충전 4 → 5초(2026-11-26 사용자 결정 "어려움은 빠듯하게 이김", "그래도 다시 넣기"). 승수는 거의 그대로이고
        // (아껴 쓰는 정책 런 48판 46 → 47승) 런 끝 금화가 48 → 34로 준다. "차단은 방, 대피는 부하" 차이가 남는다.
        // 2026-11-25에 한 번 넣었다가 되돌린 값이다. 심장 위험 상태의 둘째 갈림길이 상인 42 · 글 사건 41에서 47 · 25로
        // 기울지만, 어려움에서는 상인 쪽이 나아도 된다고 사용자가 정했다. 빠른 태엽·넘친 마력의 3.5초가 이 값보다 우선한다.
        // 5 → 5.5초(2026-11-29 사용자 결정 "Charge 5.5s"). 함정을 기다렸다 쏘는 정책에서 5초는 48판 모두 이겨,
        // 11-26의 "빠듯하게 이김"에 가장 가까운 46승으로 맞췄다. 체력을 더 올리면 함정 처치 문턱 때문에 31승 이하로 꺾인다.
        // 5.5 → 5초(2026-12-03 사용자 결정 "5초로 바꾸기"). 예고 피해 두 배·굴 파기 뒤 1구역 48판 8승을 목표 15승 안팎(14승)으로 맞췄다.
        internal const float HardTrapCooldownSeconds = 5f;

        internal void ChooseDifficulty(RunDemoDifficulty difficulty)
        {
            Difficulty = difficulty;
            DifficultyChosen = true;
            DestroyToughVariants();
        }

        /// <summary>정비 치료 값. 쉬움은 잃은 체력 1당 금화 1, 나머지는 한 번 <see cref="HealPrice"/>.</summary>
        internal int HealPriceOf(int index)
        {
            if (Difficulty != RunDemoDifficulty.Easy || Carryover == null || index < 0 || index >= Carryover.MinionHealth.Length) return HealPrice;
            return Math.Max(1, Minion(index).MaxHealth - Carryover.MinionHealth[index]);
        }

        private readonly Dictionary<(RunCombatantSO, int), RunCombatantSO> _toughVariants = new();

        private RunIntruderEntry[] Toughen(RunIntruderEntry[] party, int wantedStage)
        {
            for (int i = 0; i < party.Length; i++) party[i] = party[i].WithCombatant(Tough(party[i].Combatant, wantedStage));
            return party;
        }

        // 어려움(+10%)과 수배 단계(단계마다 +3%)를 더한 체력 사본을 돌려준다. 에셋은 바꾸지 않고, 사본은 조합마다 한 번만 만든다.
        // 원정 진지 적은 수배 단계 없이(0) 부른다.
        private RunCombatantSO Tough(RunCombatantSO combatant, int wantedStage = 0)
        {
            if (combatant == null) return combatant;
            int stage = Math.Max(0, wantedStage);
            bool hard = Difficulty == RunDemoDifficulty.Hard;
            if (!hard && stage == 0) return combatant;
            if (!_toughVariants.TryGetValue((combatant, stage), out RunCombatantSO variant))
            {
                float bonus = (hard ? HardHealthBonus : 0f) + stage * WantedHealthBonusPerStage;
                variant = combatant.CreateDemoVariant(combatant.DisplayName, healthBonus: bonus);
                _toughVariants[(combatant, stage)] = variant;
            }
            return variant;
        }

        private void DestroyToughVariants()
        {
            foreach (RunCombatantSO variant in _toughVariants.Values) Destroy(variant);
            _toughVariants.Clear();
        }

        // 궁수가 노리는 방 순서(도적전·공병전·정예전). 0 = 샘(에셋 값), 1 = 문 제어실, 2 = 함정 방.
        private static readonly int[][] ArcherOrders =
        {
            new[] { 0, 1, 2 }, new[] { 0, 2, 1 }, new[] { 1, 0, 2 }, new[] { 1, 2, 0 }, new[] { 2, 0, 1 }, new[] { 2, 1, 0 },
        };

        /// <summary>
        /// 궁수가 노리는 방을 런마다 세 방어에 섞어 배정한다(2026-11-23 사용자 결정 "둘 다 넣기": 방 정원 + 궁수 목표 섞기).
        /// Slay the Spire 정예 풀, FTL 구역마다 다른 적처럼 한 배치가 늘 통하지 않게 한다. 시드에서 정해 다시 불러도 같다.
        /// 끄면 2026-11-23 "A안" 순서(샘 → 문 제어실 → 함정 방)다.
        /// </summary>
        internal bool ShuffleArcherTargets { get; set; } = true;

        private int ArcherOrder => ShuffleArcherTargets ? (int)((uint)unchecked(Seed * 31 + 104729) % (uint)ArcherOrders.Length) : 0;

        private RunCombatantSO ArcherFor(int number)
        {
            int target = number == 3 && EliteArcherTarget is 0 or 1 ? EliteArcherTarget : ArcherOrders[ArcherOrder][Math.Clamp(number, 1, 3) - 1];
            return target switch
            {
                0 => SpringArcherSwapsToPrison ? _archerPrison : _archer.Combatant,
                1 => _archerDoor,
                _ => _archerTrap,
            };
        }

        /// <summary>
        /// 지금 구역에 치유 샘이 없고 굴 감옥이 있으면 샘 궁수(목표 0번) 대신 감옥 궁수를 쓴다(2026-12-02 사용자 결정 "굴 감옥").
        /// 정예 궁수 목표 선택의 첫째 칸도 이때 "감옥"이다. 저장 값(0)은 그대로다.
        /// </summary>
        internal bool SpringArcherSwapsToPrison =>
            !Array.Exists(_encounter.GridLayout, room => room.Kind == RunRoomKind.HealingSpring)
            && Array.Exists(_encounter.GridLayout, room => room.Kind == RunRoomKind.Prison);

        internal const int NoEliteArcherTarget = -1;

        /// <summary>
        /// 둘째 갈림길 지도의 정예 칸에서 고른 정예전 궁수 목표(2026-11-30 사용자 결정 "B map node").
        /// -1은 안 고름(시드대로), 0은 샘, 1은 문 제어실. 함정 방은 고를 수 없다(시드가 함정 방이어도 두 칸만 준다).
        /// 48판 어려움: 샘이면 정예전 쓰러짐 19·끝 금화 23, 문이면 43·60(샘을 지키느라 금고가 엷어지거나 가운데 검사를 잃는다).
        /// </summary>
        internal int EliteArcherTarget { get; private set; } = NoEliteArcherTarget;

        /// <summary>원정이 끝나고 둘째 갈림길에 들어가기 전에만 고를 수 있다. 갈림길에 들어가면 고정된다.</summary>
        internal bool CanChooseEliteArcherTarget => Route != null && Route.PostRaidBranch
            && Route.Current == RunDemoRoute.Node.OutpostRaid && Route.CurrentResult != RunDemoRoute.Result.Pending;

        internal bool ChooseEliteArcherTarget(int target)
        {
            if (!CanChooseEliteArcherTarget || target is not (0 or 1)) return false;
            EliteArcherTarget = target;
            return true;
        }

        /// <summary>
        /// 정예전 마지막(셋째) 무리의 정예 방패병이 심장 방에 파고 든다(2026-11-23 사용자 "구현", 5초 전 알림).
        /// 48판 비교: 명령 없이 함정만 쓰는 플레이는 모든 배치 0(지금 기본 15·가운데 35·함정 방 25), 명령을 내리면 기본 40 → 40(예고 대응 42),
        /// 배치 625가지 판도는 그대로였다. 첫째·둘째 무리 침투는 각각 예고할 틈이 없거나 본대와 겹쳐(기본 24) 뺐다. 시뮬레이션에서 끌 수 있다.
        /// </summary>
        internal bool UseHeartInfiltration { get; set; } = true;

        /// <summary>
        /// 정예전 공병을 정예 공병(체력 +50%)으로 바꾼다(2026-11-22 사용자 "추가 기획해서 적용").
        /// 48판에서 켬/끔 차이는 흔들림 범위였고(함정만 21/23, 지키기 45/46) 적 다양성으로 켜 둔다. 시뮬레이션에서 끌 수 있다.
        /// </summary>
        internal bool UseEliteSapper { get; set; } = true;

        /// <summary>원정 진지를 지키는 적 이름(지도 미리보기용).</summary>
        internal string RaidDefenders => $"{_sword.Combatant.DisplayName}, {_archer.Combatant.DisplayName}, {_commander.DisplayName}";

        // ── 부하 목록: 에셋 부하 + 새 부하, 유물·강화를 얹은 사본 ──

        /// <summary>이번 런의 부하 목록. 배치·전투·이월이 같은 번호를 쓴다.</summary>
        internal RunPlacement[] Roster => _roster ??= BuildRoster();

        internal int MinionCount => Roster.Length;

        internal RunCombatantSO Minion(int index) => Roster[index].Combatant;

        /// <summary>교환 "금화 → 부하 강화"를 받은 횟수.</summary>
        internal int UpgradesOf(int index) => index >= 0 && index < _minionUpgrades.Length ? _minionUpgrades[index] : 0;

        internal void ResolveDefense(RunBattle battle)
        {
            // 첫 판 보호는 런의 첫 전투(1구역 도적전)에만 건다(2026-12-01 사용자 승인).
            bool firstBattle = Sector == 1 && Route.Current == RunDemoRoute.Node.ThiefDefense;
            bool story = Route.Current == RunDemoRoute.Node.StoryEvent;
            RunDemoRoute.Result result = battle.Outcome == RunBattleOutcome.Victory
                ? story ? RunDemoRoute.Result.Completed : RunDemoRoute.Result.Victory
                : RunDemoRoute.Result.Defeat;
            if (!Route.TryResolve(result)) return;
            // 도망친 도적은 쓰러지지 않아 세지 않는다. 결과 확정은 한 번뿐이라 다시 열어도 두 번 더하지 않는다.
            // 습격·사건 전투는 처치 금화만 준다(처치 포인트에 세지 않음, 2026-12-02 사용자 결정).
            if (Route.Current != RunDemoRoute.Node.Ambush && !story)
                foreach (RunCombatant combatant in battle.Combatants)
                    if (combatant.Side == RunSide.Intruder && combatant.IsDown) DefenseKills++;
            Carryover = new RunBattleCarryover(battle);
            RevivedMinions = 0;
            if (battle.Outcome != RunBattleOutcome.Victory) return;
            // "무너진 벽 너머 · 막고 챙기기"를 이기면 벽 너머 금화를 얻는다(초안 승인).
            if (story) Carryover.Gold += StoryHoardGold;
            if (firstBattle && ProtectsFirstBattle) RestoreDownedMinions();
            ApplySpringRecovery();
            if (Has(RunDemoRelic.MendingHammer)) RepairSystemRooms();
        }

        /// <summary>
        /// 첫 판 보호: 도적전(입문 전투)에서 쓰러진 부하는 잃지 않고 체력 1로 돌아온다(2026-11-23 사용자 결정 "첫 판 보호").
        /// 기본 배치로는 도적전 48판 중 42판에서 부하를 잃어 첫 상인의 부하 복귀가 필수였다. 보호하면 런 전체 난이도는 거의 그대로다
        /// (48판 보통 41 → 42, 어려움 16 → 13). 시뮬레이션에서 끌 수 있다.
        /// </summary>
        internal bool ProtectsFirstBattle { get; set; } = true;

        private void RestoreDownedMinions()
        {
            int[] health = Carryover.MinionHealth;
            for (int i = 0; i < health.Length; i++)
                if (health[i] <= 0) health[i] = 1;
        }

        // 수리 망치: 이긴 뒤 시스템 방을 모두 고친다. 정비의 방 수리(30)를 아끼게 한다(FTL 수리 팔과 비교).
        private void RepairSystemRooms()
        {
            for (int room = 0; room < Carryover.RoomBroken.Length; room++)
            {
                if (!IsRepairableRoom(room)) continue;
                Carryover.RoomBroken[room] = false;
                Carryover.RoomDurability[room] = _encounter.Settings.RoomDurability;
            }
        }

        /// <summary>
        /// 샘 강화: 방어에 이기면 살아 있는 부하가 최대 체력의 일부를 되찾는다.
        /// 초당 회복 +1(2026-11-22)과 "샘이 멀쩡할 때만"(2026-11-23까지)은 시뮬레이션에서 거의 터지지 않아 조건을 뺐다.
        /// </summary>
        private void ApplySpringRecovery()
        {
            if (SpringBonus <= 0) return;
            int spring = Array.FindIndex(_encounter.GridLayout, room => room.Kind == RunRoomKind.HealingSpring);
            if (spring < 0) return;
            for (int i = 0; i < Carryover.MinionHealth.Length; i++)
            {
                if (Carryover.MinionHealth[i] <= 0) continue;
                int max = Minion(i).MaxHealth;
                Carryover.MinionHealth[i] = Math.Min(max, Carryover.MinionHealth[i] + (int)Math.Ceiling(max * Economy.SpringRecoveryRatio));
            }
        }

        /// <summary>지도에서 칸에 들어간다. 상인·글 사건이면 이번 방문의 제안 두 개를 뽑는다.</summary>
        internal bool EnterNode(RunDemoRoute.Node node)
        {
            if (!CanEnterNode(node) || !Route.TryEnter(node)) return false;
            Offer0 = Offer1 = -1;
            MerchantBought = 0;
            StoryBattleFought = false;
            if (node == RunDemoRoute.Node.Merchant) DrawRelicOffer();
            else if (node == RunDemoRoute.Node.StoryEvent && CurrentStoryEvent == RunStoryEvent.Exchange) DrawExchangeOffer();
            return true;
        }

        // ── 글 사건 묶음(2026-12-02 사용자 결정 "사건 묶음에서 하나", 초안 "초안대로") ──
        // 한 런의 글 사건 칸은 최대 넷(두 구역 × 두 갈래)이라, 네 사건을 시드로 섞어 들르는 차례(구역·갈래)대로 쓴다.
        // 같은 사건은 한 런에 두 번 나오지 않고, 저장할 값이 늘지 않는다(시드·지도 위치로 다시 계산).

        internal const int StoryRansomGold = 25;
        internal const int StoryDigGold = 20;
        internal const int StoryHoardGold = 45;
        internal const int StorySmithPrice = 30;
        internal const int StorySmithHeartCost = 5;
        internal const int StoryHammerGold = 30;
        internal const string ShamanName = "오크 주술사";
        internal const string ShieldName = "해골 방패병";

        private static readonly RunStoryEvent[] StoryEvents = { RunStoryEvent.Exchange, RunStoryEvent.LostAdventurer, RunStoryEvent.Collapse, RunStoryEvent.Smith };

        /// <summary>이 갈래(원정 뒤면 second)의 글 사건.</summary>
        internal RunStoryEvent StoryEventFor(bool second)
        {
            var order = (RunStoryEvent[])StoryEvents.Clone();
            var random = new System.Random(unchecked(Seed * 7919 + 211));
            for (int i = order.Length - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (order[i], order[j]) = (order[j], order[i]);
            }
            int visit = Math.Clamp((Sector - 1) * 2 + (second ? 1 : 0), 0, order.Length - 1);
            return order[visit];
        }

        /// <summary>지금 들어와 있는 글 사건(칸이 글 사건이 아니면 다음 갈래 기준).</summary>
        internal RunStoryEvent CurrentStoryEvent => StoryEventFor(Route.Current == RunDemoRoute.Node.StoryEvent ? Route.IsSecondBranch : NextBranchIsSecond);

        /// <summary>이번 글 사건에서 사건 전투(무너진 벽 너머 → 막고 챙기기)를 치렀다. 정비 창을 띄우는 데 쓴다.</summary>
        internal bool StoryBattleFought { get; private set; }

        private readonly List<RunStoryChoice> _storyChoices = new(6);

        /// <summary>지금 보이는 선택지(특별 선택지는 조건이 맞을 때만). 마지막은 떠나기(무너진 벽 너머는 "그냥 두기"가 대신한다).</summary>
        internal IReadOnlyList<RunStoryChoice> StoryChoices(RunStoryEvent story)
        {
            _storyChoices.Clear();
            switch (story)
            {
                case RunStoryEvent.LostAdventurer:
                    _storyChoices.Add(RunStoryChoice.Ransom);
                    _storyChoices.Add(RunStoryChoice.Feed);
                    if (HasPrisonRoom) _storyChoices.Add(RunStoryChoice.Imprison);
                    if (MinionAliveByName(ShamanName) >= 0) _storyChoices.Add(RunStoryChoice.StealMemory);
                    _storyChoices.Add(RunStoryChoice.Leave);
                    break;
                case RunStoryEvent.Collapse:
                    _storyChoices.Add(RunStoryChoice.Dig);
                    _storyChoices.Add(RunStoryChoice.Defend);
                    if (HasTrapLevel(2)) _storyChoices.Add(RunStoryChoice.TrapHoard);
                    _storyChoices.Add(RunStoryChoice.Ignore);
                    break;
                case RunStoryEvent.Smith:
                    _storyChoices.Add(RunStoryChoice.SmithUpgrade);
                    _storyChoices.Add(RunStoryChoice.SmithRepair);
                    if (MinionAliveByName(ShieldName) >= 0) _storyChoices.Add(RunStoryChoice.SmithShield);
                    if (Has(RunDemoRelic.MendingHammer)) _storyChoices.Add(RunStoryChoice.SmithHammer);
                    _storyChoices.Add(RunStoryChoice.Leave);
                    break;
            }
            return _storyChoices;
        }

        // StoryChoices와 같은 규칙. 목록을 다시 채우지 않아 StoryChoices를 도는 중에도 부를 수 있다.
        private bool IsStoryChoiceShown(RunStoryEvent story, RunStoryChoice choice) => story switch
        {
            RunStoryEvent.LostAdventurer => choice switch
            {
                RunStoryChoice.Ransom or RunStoryChoice.Feed or RunStoryChoice.Leave => true,
                RunStoryChoice.Imprison => HasPrisonRoom,
                RunStoryChoice.StealMemory => MinionAliveByName(ShamanName) >= 0,
                _ => false,
            },
            RunStoryEvent.Collapse => choice switch
            {
                RunStoryChoice.Dig or RunStoryChoice.Defend or RunStoryChoice.Ignore => true,
                RunStoryChoice.TrapHoard => HasTrapLevel(2),
                _ => false,
            },
            RunStoryEvent.Smith => choice switch
            {
                RunStoryChoice.SmithUpgrade or RunStoryChoice.SmithRepair or RunStoryChoice.Leave => true,
                RunStoryChoice.SmithShield => MinionAliveByName(ShieldName) >= 0,
                RunStoryChoice.SmithHammer => Has(RunDemoRelic.MendingHammer),
                _ => false,
            },
            _ => false,
        };

        /// <summary>조건이 맞아야 보이는 특별 선택지인가.</summary>
        internal static bool IsSpecialStoryChoice(RunStoryChoice choice) => choice is RunStoryChoice.Imprison or RunStoryChoice.StealMemory
            or RunStoryChoice.TrapHoard or RunStoryChoice.SmithShield or RunStoryChoice.SmithHammer;

        /// <summary>지금 고를 수 있는가. 못 고르면 이유를 돌려준다(화면에 흐리게 적는다).</summary>
        internal bool CanTakeStory(RunStoryChoice choice, out string reason)
        {
            reason = null;
            if (Carryover == null) { reason = "지금은 고를 수 없음"; return false; }
            // 조건이 맞지 않아 보이지 않는 선택지(예: 감옥이 없는데 가두기)는 고를 수 없다.
            if (!IsStoryChoiceShown(CurrentStoryEvent, choice)) { reason = "지금은 고를 수 없음"; return false; }
            switch (choice)
            {
                case RunStoryChoice.Feed:
                    if (MostHurtMinion() < 0) reason = "다친 부하가 없음";
                    break;
                case RunStoryChoice.Imprison:
                    if (Carryover.Prisoners >= PrisonCapacityNow) reason = "감옥이 가득 참";
                    break;
                case RunStoryChoice.StealMemory:
                    if (!HasRelicToGain) reason = "얻을 유물이 없음";
                    break;
                case RunStoryChoice.SmithUpgrade:
                    if (Carryover.Gold < StorySmithPrice) reason = $"금화 {StorySmithPrice} 필요";
                    break;
                case RunStoryChoice.SmithRepair:
                    if (Carryover.HeartHealth <= StorySmithHeartCost) reason = "심장 체력이 모자람";
                    else if (DamagedRoomCount == 0) reason = "고칠 방이 없음";
                    break;
            }
            return reason == null;
        }

        /// <summary>부하 하나를 골라야 하는 선택지인가(대장장이의 부하 강화).</summary>
        internal static bool StoryNeedsMinion(RunStoryChoice choice) => choice == RunStoryChoice.SmithUpgrade;

        /// <summary>사건 전투를 여는 선택지인가(막고 챙기기). 결과는 <see cref="ResolveDefense"/>가 정한다.</summary>
        internal static bool StoryStartsBattle(RunStoryChoice choice) => choice == RunStoryChoice.Defend;

        /// <summary>선택지를 고른다. 전투 선택지는 칸을 끝내지 않고 전투 표시만 남긴다. target은 부하 번호(필요할 때).</summary>
        internal bool TakeStory(RunStoryChoice choice, int target = -1)
        {
            if (Route.Current != RunDemoRoute.Node.StoryEvent || Route.CurrentResult != RunDemoRoute.Result.Pending) return false;
            if (!CanTakeStory(choice, out _)) return false;
            switch (choice)
            {
                case RunStoryChoice.Ransom:
                    Carryover.Gold += StoryRansomGold;
                    break;
                case RunStoryChoice.Feed:
                    int hurt = MostHurtMinion();
                    Carryover.MinionHealth[hurt] = Minion(hurt).MaxHealth;
                    break;
                case RunStoryChoice.Imprison:
                    // 이름 없는 포로는 우리 안에 도적 그림으로 앉는다.
                    Carryover.Prisoners++;
                    break;
                case RunStoryChoice.StealMemory:
                    GainRelic(DrawMissingRelic(37));
                    break;
                case RunStoryChoice.Dig:
                    Carryover.Gold += StoryDigGold;
                    DamageRandomRoomByHalf();
                    break;
                case RunStoryChoice.Defend:
                    StoryBattleFought = true;
                    return true;
                case RunStoryChoice.TrapHoard:
                case RunStoryChoice.SmithHammer:
                    Carryover.Gold += choice == RunStoryChoice.TrapHoard ? StoryHoardGold : StoryHammerGold;
                    break;
                case RunStoryChoice.SmithUpgrade:
                    if (!IsMinionAlive(target)) return false;
                    Carryover.Gold -= StorySmithPrice;
                    UpgradeMinion(target);
                    break;
                case RunStoryChoice.SmithRepair:
                    Carryover.HeartHealth -= StorySmithHeartCost;
                    for (int room = 0; room < Carryover.RoomBroken.Length; room++)
                    {
                        if (!IsRoomDamaged(room)) continue;
                        Carryover.RoomBroken[room] = false;
                        Carryover.RoomDurability[room] = _encounter.Settings.RoomDurability;
                    }
                    break;
                case RunStoryChoice.SmithShield:
                    UpgradeMinion(MinionAliveByName(ShieldName));
                    break;
            }
            return Route.TryResolve(RunDemoRoute.Result.Completed);
        }

        private bool HasPrisonRoom => Array.Exists(_encounter.GridLayout, room => room.Kind == RunRoomKind.Prison);

        // 감옥 정원: 기본 2에 감옥 레벨 하나당 +1(RunBattle.PrisonCapacity와 같은 규칙).
        private int PrisonCapacityNow
        {
            get
            {
                int bonus = 0;
                for (int i = 0; i < _encounter.GridLayout.Length; i++)
                    if (_encounter.GridLayout[i].Kind == RunRoomKind.Prison) bonus = Math.Max(bonus, RoomLevel(i) - 1);
                return RunBattleSettings.PrisonCapacity + bonus;
            }
        }

        private bool HasTrapLevel(int level)
        {
            for (int i = 0; i < _encounter.GridLayout.Length; i++)
                if (_encounter.GridLayout[i].Kind == RunRoomKind.Trap && RoomLevel(i) >= level) return true;
            return false;
        }

        private int MinionAliveByName(string displayName)
        {
            for (int i = 0; i < MinionCount; i++)
                if (IsMinionAlive(i) && Minion(i).DisplayName == displayName) return i;
            return -1;
        }

        // 체력 비율이 가장 낮은 다친 부하. 없으면 -1.
        private int MostHurtMinion()
        {
            int pick = -1;
            float worst = 1f;
            for (int i = 0; i < MinionCount; i++)
            {
                if (!IsMinionHurt(i)) continue;
                float ratio = Carryover.MinionHealth[i] / (float)Minion(i).MaxHealth;
                if (ratio < worst) { worst = ratio; pick = i; }
            }
            return pick;
        }

        // 서둘러 파내기: 고칠 수 있는 방 하나(시드로 고름)의 내구가 절반이 된다. 이미 고장 난 방은 고르지 않는다.
        private void DamageRandomRoomByHalf()
        {
            var rooms = new List<int>();
            for (int i = 0; i < Carryover.RoomBroken.Length; i++)
                if (IsRepairableRoom(i) && !Carryover.RoomBroken[i]) rooms.Add(i);
            if (rooms.Count == 0) return;
            int room = rooms[(int)((uint)unchecked(Seed * 31 + Sector * 13 + 5) % (uint)rooms.Count)];
            Carryover.RoomDurability[room] = Math.Max(1f, Carryover.RoomDurability[room] * 0.5f);
        }

        // ── 상인 ──

        /// <summary>상인 항목 하나의 기본 금화 가격(심장 수리·함정 강화·부하 고용).</summary>
        internal const int MerchantPrice = 30;

        internal int PriceOf(MerchantItem item) => item switch
        {
            MerchantItem.Capacity => Economy.MerchantCapacityPrice,
            MerchantItem.NewMinion => Economy.NewMinionPrice,
            MerchantItem.Relic0 => RelicPrice(OfferedRelic(0)),
            MerchantItem.Relic1 => RelicPrice(OfferedRelic(1)),
            _ => MerchantPrice,
        };

        /// <summary>
        /// 유물 값. 48판에서 승률을 크게 올린 유물은 비싸다(Slay the Spire 희귀도별 값과 비교).
        /// 보통에서는 유물 하나면 승률이 천장에 붙어, 단계는 어려움에서 잰 값으로 나눈다(아래 주석).
        /// </summary>
        internal int RelicPrice(RunDemoRelic relic) =>
            // 값 단계는 어려움(적 체력 +10%) 48판에서 기본 배치를 얼마나 올리나로 정했다(2026-11-23, 없음 16).
            // 60: 당번표 39·마력 결정 36·넓은 덫 32·두꺼운 뼈 31. 40: 수리 망치 29·빠른 태엽 26.
            relic is RunDemoRelic.DutyRoster or RunDemoRelic.ManaCrystal or RunDemoRelic.WideSnare or RunDemoRelic.ThickBones
                ? Economy.StrongRelicPrice : Economy.RelicPrice;

        /// <summary>이번 상인 방문에서 살 수 있는 만큼 다 샀는가.</summary>
        internal bool MerchantLimitReached => Economy.MerchantPurchaseLimit > 0 && MerchantBoughtCount >= Economy.MerchantPurchaseLimit;

        /// <summary>이번 상인 방문에서 산 항목 수.</summary>
        internal int MerchantBoughtCount
        {
            get
            {
                int count = 0;
                for (int bits = MerchantBought; bits != 0; bits &= bits - 1) count++;
                return count;
            }
        }

        /// <summary>상인이 고용으로 채울 쓰러진 부하(배치 순서상 첫 번째). 없으면 -1.</summary>
        internal int FirstLostMinion => Carryover == null ? -1 : Array.FindIndex(Carryover.MinionHealth, health => health <= 0);

        /// <summary>상인 유물 칸(0·1)의 유물. 없으면 None.</summary>
        internal RunDemoRelic OfferedRelic(int slot)
        {
            if (Route.Current != RunDemoRoute.Node.Merchant) return RunDemoRelic.None;
            int value = slot == 0 ? Offer0 : slot == 1 ? Offer1 : -1;
            return value > 0 ? (RunDemoRelic)value : RunDemoRelic.None;
        }

        internal bool CanBuyAtMerchant(int option) => CanBuyAtMerchant((MerchantItem)option);

        /// <summary>상인 항목을 지금 살 수 있는가(금화, 이미 샀는지, 항목 조건).</summary>
        internal bool CanBuyAtMerchant(MerchantItem item)
        {
            if (Carryover == null || Route.Current != RunDemoRoute.Node.Merchant || Route.CurrentResult != RunDemoRoute.Result.Pending) return false;
            if (item < MerchantItem.HeartRepair || item > MerchantItem.Relic1 || HasBoughtAtMerchant(item) || Carryover.Gold < PriceOf(item)) return false;
            if (MerchantLimitReached) return false;
            return item switch
            {
                MerchantItem.HeartRepair => Carryover.HeartHealth < _encounter.Settings.HeartHealth,
                MerchantItem.TrapUpgrade => TrapBonus == 0,
                MerchantItem.Revive => FirstLostMinion >= 0,
                // 원정 뒤 정예전 용량이 이미 방 칸을 넘었으면 더 사도 바뀌는 것이 없다(2026-11-24 기획 점검).
                MerchantItem.Capacity => ExtraCapacity < MaxExtraCapacity && !CapacityUseless,
                MerchantItem.NewMinion => ExtraMinionKind < 0,
                MerchantItem.Relic0 => OfferedRelic(0) != RunDemoRelic.None && !Has(OfferedRelic(0)),
                _ => OfferedRelic(1) != RunDemoRelic.None && !Has(OfferedRelic(1)),
            };
        }

        /// <summary>남은 전투가 정예전뿐이고 그 용량이 이미 방 칸을 넘어 용량 구매가 효과 없는가.</summary>
        internal bool CapacityUseless => Route.IsSecondBranch && ManaOverflows(3);

        internal bool HasBoughtAtMerchant(int option) => (MerchantBought & (1 << option)) != 0;
        internal bool HasBoughtAtMerchant(MerchantItem item) => HasBoughtAtMerchant((int)item);

        /// <summary>상인 항목 하나를 산다. 새 부하는 <paramref name="kind"/>(에셋 부하 목록 번호)를 고른다.</summary>
        internal bool TryBuyAtMerchant(MerchantItem item, int kind = -1)
        {
            if (!CanBuyAtMerchant(item)) return false;
            switch (item)
            {
                case MerchantItem.HeartRepair:
                    Carryover.HeartHealth = Math.Min(_encounter.Settings.HeartHealth, Carryover.HeartHealth + 10);
                    break;
                case MerchantItem.TrapUpgrade:
                    TrapBonus = 2;
                    break;
                // 고용: 쓰러진 부하 한 명을 같은 종류로 체력 가득 채운다(2026-11-10 사용자 결정, 금화 30).
                case MerchantItem.Revive:
                    int lost = FirstLostMinion;
                    Carryover.MinionHealth[lost] = Minion(lost).MaxHealth;
                    RevivedMinions |= 1 << lost;
                    break;
                case MerchantItem.Capacity:
                    ExtraCapacity++;
                    break;
                // 새 부하: 4종 중 고른 하나가 5번째로 체력 가득 들어온다. 자리는 다음 준비 화면에서 정한다(2026-11-11 사용자 결정).
                case MerchantItem.NewMinion:
                    if (kind < 0 || kind >= _encounter.Minions.Length || _encounter.Minions[kind].Combatant == null) return false;
                    ExtraMinionKind = kind;
                    InvalidateRoster();
                    int[] health = Carryover.MinionHealth;
                    Array.Resize(ref health, MinionCount);
                    health[^1] = Minion(MinionCount - 1).MaxHealth;
                    Carryover.MinionHealth = health;
                    break;
                default:
                    GainRelic(OfferedRelic(item == MerchantItem.Relic0 ? 0 : 1));
                    break;
            }
            Carryover.Gold -= PriceOf(item);
            MerchantBought |= 1 << (int)item;
            return true;
        }

        // ── 던전 정비(전투·원정 사이) ──

        /// <summary>고칠 수 있는 방인가: 내구가 있는 방(함정·치유 샘·문 제어실·마법 방벽·굴 감옥)이 고장 났거나 내구가 깎였다.</summary>
        internal bool IsRoomDamaged(int room)
        {
            if (Carryover == null || !IsRepairableRoom(room)) return false;
            return Carryover.RoomBroken[room] || Carryover.RoomDurability[room] < _encounter.Settings.RoomDurability;
        }

        /// <summary>치료할 수 있는 부하인가: 살아 있고 체력이 깎였다.</summary>
        internal bool IsMinionHurt(int index)
        {
            if (!IsMinionAlive(index)) return false;
            return Carryover.MinionHealth[index] < Minion(index).MaxHealth;
        }

        internal bool IsMinionAlive(int index) =>
            Carryover != null && index >= 0 && index < Carryover.MinionHealth.Length && Carryover.MinionHealth[index] > 0;

        internal bool TryRepairRoom(int room)
        {
            if (!IsRoomDamaged(room) || Carryover.Gold < RepairPrice) return false;
            Carryover.RoomBroken[room] = false;
            Carryover.RoomDurability[room] = _encounter.Settings.RoomDurability;
            Carryover.Gold -= RepairPrice;
            return true;
        }

        internal bool TryHealMinion(int index)
        {
            if (!IsMinionHurt(index)) return false;
            int price = HealPriceOf(index);
            if (Carryover.Gold < price) return false;
            Carryover.MinionHealth[index] = Minion(index).MaxHealth;
            Carryover.Gold -= price;
            return true;
        }

        // 정비 창의 잃은 부하 고용(60)과 마력 용량(60)은 상인으로 옮겨 지웠다(2026-11-11 사용자 결정 "매번 뜨되 일부만").

        // ── 휴식·수리 칸(2026-12-02 사용자 결정): 부하 전원 회복과 심장·방 수리 중 하나를 고른다 ──

        private bool AtRest => Carryover != null && Route.Current == RunDemoRoute.Node.Rest && Route.CurrentResult == RunDemoRoute.Result.Pending;

        /// <summary>휴식: 살아 있는 부하의 체력을 (강화된) 최대 체력까지 채운다. 쓰러진 부하는 돌아오지 않는다.</summary>
        internal bool TakeRest()
        {
            if (!AtRest) return false;
            for (int i = 0; i < Carryover.MinionHealth.Length; i++)
                if (Carryover.MinionHealth[i] > 0) Carryover.MinionHealth[i] = Minion(i).MaxHealth;
            return Route.TryResolve(RunDemoRoute.Result.Completed);
        }

        /// <summary>수리: 심장 체력을 가득 채우고, 내구가 있는 모든 방(방벽·감옥 포함)의 내구를 채우고 고장을 고친다.</summary>
        internal bool TakeRepair()
        {
            if (!AtRest) return false;
            Carryover.HeartHealth = _encounter.Settings.HeartHealth;
            for (int room = 0; room < Carryover.RoomDurability.Length && room < _encounter.GridLayout.Length; room++)
            {
                if (!RunRoom.HasSystemFor(_encounter.GridLayout[room].Kind)) continue;
                Carryover.RoomBroken[room] = false;
                Carryover.RoomDurability[room] = _encounter.Settings.RoomDurability;
            }
            return Route.TryResolve(RunDemoRoute.Result.Completed);
        }

        // ── 방 레벨(2026-12-02 사용자 결정: 정비에서 올림, 최대 3, 1→2 금화 40 · 2→3 금화 60) ──

        internal const int UpgradePriceToLevel2 = 40;
        internal const int UpgradePriceToLevel3 = 60;

        /// <summary>올릴 수 있는 방인가: 내구가 있는 방(함정·샘·문·방벽·감옥). 금고·심장·입구·계단방은 아니다.</summary>
        internal bool IsUpgradableRoom(int room) =>
            IsRepairableRoom(room) && _encounter.GridLayout[room].Kind != RunRoomKind.Watch;

        internal int RoomLevel(int room)
        {
            int[] levels = Carryover?.RoomLevels;
            return levels != null && room >= 0 && room < levels.Length ? Math.Max(1, levels[room]) : 1;
        }

        /// <summary>다음 레벨 값. 최대 레벨이면 0.</summary>
        internal int UpgradePriceOf(int room) => RoomLevel(room) switch
        {
            1 => UpgradePriceToLevel2,
            2 => UpgradePriceToLevel3,
            _ => 0,
        };

        internal bool TryUpgradeRoom(int room)
        {
            if (Carryover == null || !IsUpgradableRoom(room) || RoomLevel(room) >= RunRoom.MaxLevel) return false;
            int price = UpgradePriceOf(room);
            if (Carryover.Gold < price) return false;
            // 예전 저장은 레벨 칸이 없어 방 수만큼 1레벨로 만든다.
            if (Carryover.RoomLevels == null || Carryover.RoomLevels.Length != Carryover.RoomDurability.Length)
            {
                int[] levels = new int[Carryover.RoomDurability.Length];
                for (int i = 0; i < levels.Length; i++) levels[i] = RoomLevel(i);
                Carryover.RoomLevels = levels;
            }
            Carryover.RoomLevels[room] = RoomLevel(room) + 1;
            Carryover.Gold -= price;
            return true;
        }

        /// <summary>휴식으로 체력이 차는 부하 수(살아 있고 다친 부하).</summary>
        internal int HurtMinionCount
        {
            get
            {
                int count = 0;
                for (int i = 0; Carryover != null && i < Carryover.MinionHealth.Length; i++) if (IsMinionHurt(i)) count++;
                return count;
            }
        }

        /// <summary>수리로 고쳐지는 방 수(내구가 깎였거나 고장 난, 내구가 있는 방).</summary>
        internal int DamagedRoomCount
        {
            get
            {
                int count = 0;
                for (int room = 0; Carryover != null && room < Carryover.RoomDurability.Length && room < _encounter.GridLayout.Length; room++)
                    if (RunRoom.HasSystemFor(_encounter.GridLayout[room].Kind)
                        && (Carryover.RoomBroken[room] || Carryover.RoomDurability[room] < _encounter.Settings.RoomDurability)) count++;
                return count;
            }
        }

        // ── 글 사건: 대가 있는 교환 ──

        /// <summary>글 사건 칸(0·1)의 교환. 없으면 null.</summary>
        internal RunDemoExchange? OfferedExchange(int slot)
        {
            if (Route.Current != RunDemoRoute.Node.StoryEvent) return null;
            int value = slot == 0 ? Offer0 : slot == 1 ? Offer1 : -1;
            return value >= 0 ? (RunDemoExchange)value : null;
        }

        /// <summary>이 교환을 이 대상으로 할 수 있는가. 부하 교환은 부하 번호, 방 교환은 방 번호다.</summary>
        internal bool CanExchange(RunDemoExchange exchange, int target = -1)
        {
            if (Carryover == null || Route.Current != RunDemoRoute.Node.StoryEvent || Route.CurrentResult != RunDemoRoute.Result.Pending) return false;
            if (OfferedExchange(0) != exchange && OfferedExchange(1) != exchange) return false;
            return exchange switch
            {
                RunDemoExchange.HeartForUpgrade => Carryover.HeartHealth > Economy.HeartUpgradeCost && IsMinionAlive(target),
                RunDemoExchange.GoldForUpgrade => Carryover.Gold >= Economy.UpgradePrice && IsMinionAlive(target),
                RunDemoExchange.HealthForRelic => IsMinionAlive(target) && HasRelicToGain,
                RunDemoExchange.GoldForSpring => SpringBonus == 0 && Carryover.Gold >= Economy.SpringUpgradePrice && IsSpringRoom(target),
                RunDemoExchange.HeartForRevive => Carryover.HeartHealth > Economy.ReviveHeartCost
                    && target >= 0 && target < Carryover.MinionHealth.Length && Carryover.MinionHealth[target] <= 0,
                // 체력 1인 부하는 잃을 것이 없어 고를 수 없다.
                RunDemoExchange.HealthForHeart => Carryover.HeartHealth < _encounter.Settings.HeartHealth
                    && IsMinionAlive(target) && Carryover.MinionHealth[target] > 1,
                // 내구가 이미 남길 값 이하인 방은 대가가 없으므로 고를 수 없다.
                _ => IsSystemRoom(target) && !Carryover.RoomBroken[target] && HasRelicToGain
                    && (Economy.RoomForRelicDurability <= 0f || Carryover.RoomDurability[target] > Economy.RoomForRelicDurability),
            };
        }

        /// <summary>교환을 하고 칸을 끝낸다. 떠나기는 <see cref="ResolveBranch"/>(-1).</summary>
        internal bool TryExchange(RunDemoExchange exchange, int target = -1)
        {
            if (!CanExchange(exchange, target)) return false;
            switch (exchange)
            {
                // 금화 대신 심장으로 내는 강화(2026-11-11 사용자 결정, "심장 → 금화"는 글 사건 길에서 금화 쓸 곳이 없어 손해만 났다).
                case RunDemoExchange.HeartForUpgrade:
                    Carryover.HeartHealth -= Economy.HeartUpgradeCost;
                    UpgradeMinion(target);
                    break;
                case RunDemoExchange.GoldForUpgrade:
                    Carryover.Gold -= Economy.UpgradePrice;
                    UpgradeMinion(target);
                    break;
                // 최대 체력의 일부를 잃되 쓰러지지는 않는다(시뮬레이션용 임시 해석).
                case RunDemoExchange.HealthForRelic:
                    Carryover.MinionHealth[target] = Math.Max(1, Carryover.MinionHealth[target] - HealthForRelicLoss(target));
                    GainRelic(DrawMissingRelic(17));
                    break;
                // 방 강화: 런 동안 방어에 이길 때마다 부하가 회복한다(ApplySpringRecovery). 한 런에 한 번(2026-11-23 제안 값).
                case RunDemoExchange.GoldForSpring:
                    Carryover.Gold -= Economy.SpringUpgradePrice;
                    SpringBonus = 1;
                    break;
                case RunDemoExchange.HeartForRevive:
                    Carryover.HeartHealth -= Economy.ReviveHeartCost;
                    Carryover.MinionHealth[target] = Math.Max(1, (int)Math.Ceiling(Minion(target).MaxHealth * Economy.ExchangeReviveRatio));
                    RevivedMinions |= 1 << target;
                    break;
                case RunDemoExchange.HealthForHeart:
                    Carryover.MinionHealth[target] = Math.Max(1, Carryover.MinionHealth[target] - HealthForHeartLoss(target));
                    Carryover.HeartHealth = Math.Min(_encounter.Settings.HeartHealth, Carryover.HeartHealth + Economy.HeartFromHealth);
                    break;
                // 마력 칸이 거의 차 있어 용량 +1이 쓸모없었다. 방을 고장 낸 대가로 유물을 준다(2026-11-11 사용자 결정).
                default:
                    Carryover.RoomBroken[target] = Economy.RoomForRelicDurability <= 0f;
                    // 2026-11-22: 고장 대신 내구를 깎은 채 넘긴다. 이미 더 낮으면 그대로 둔다.
                    Carryover.RoomDurability[target] = Math.Min(Carryover.RoomDurability[target], Math.Max(0f, Economy.RoomForRelicDurability));
                    GainRelic(DrawMissingRelic(23));
                    break;
            }
            return Route.TryResolve(RunDemoRoute.Result.Completed);
        }

        // 최대 체력이 오른 만큼 지금 체력도 오른다(시뮬레이션용 임시 해석, 시연 런 기획에 적음).
        private void UpgradeMinion(int target)
        {
            _minionUpgrades[target]++;
            InvalidateRoster();
            Carryover.MinionHealth[target] = Math.Min(Minion(target).MaxHealth, Carryover.MinionHealth[target] + Economy.UpgradeHealth);
        }

        /// <summary>
        /// 상인·글 사건 칸의 선택. -1은 떠나기(칸을 끝냄), 상인의 0~2는 예전 항목이다.
        /// 글 사건은 떠나기만 받는다(교환은 <see cref="TryExchange"/>). 약초꾼 치료는 교환으로 바꿨다(2026-11-11 사용자 결정).
        /// </summary>
        internal bool ResolveBranch(int option)
        {
            if (Route.CurrentResult != RunDemoRoute.Result.Pending || Carryover == null) return false;
            if (Route.Current == RunDemoRoute.Node.Merchant)
            {
                // 떠나기(-1)만 칸을 끝낸다. 항목은 하나씩 사고, 같은 항목은 한 번만 산다(2026-11-10 사용자 승인).
                // 한 방문에서는 두 개까지다(2026-11-11 사용자 결정 "두 개로 제한").
                if (option == -1)
                {
                    MerchantBought = 0;
                    return Route.TryResolve(RunDemoRoute.Result.Completed);
                }
                return option is >= 0 and <= 2 && TryBuyAtMerchant((MerchantItem)option);
            }
            if (Route.Current != RunDemoRoute.Node.StoryEvent || option != -1) return false;
            return Route.TryResolve(RunDemoRoute.Result.Completed);
        }

        /// <summary>
        /// 지금 상인·글 사건 칸에 제안이 없으면 뽑는다. 제안을 저장하기 전의 저장으로 칸 안에서 이어 할 때를 위한 것이다.
        /// </summary>
        internal void EnsureBranchOffers()
        {
            if (Route.CurrentResult != RunDemoRoute.Result.Pending || Offer0 >= 0 || Offer1 >= 0) return;
            if (Route.Current == RunDemoRoute.Node.Merchant) DrawRelicOffer();
            else if (Route.Current == RunDemoRoute.Node.StoryEvent && CurrentStoryEvent == RunStoryEvent.Exchange) DrawExchangeOffer();
        }

        /// <summary>교환 대상 부하가 잃는 체력("부하 체력 → 유물").</summary>
        internal int HealthForRelicLoss(int target) => (int)Math.Round(Minion(target).MaxHealth * Economy.HealthForRelicRatio);

        /// <summary>교환 대상 부하가 잃는 체력("부하 체력 → 심장").</summary>
        internal int HealthForHeartLoss(int target) => (int)Math.Round(Minion(target).MaxHealth * Economy.HealthForHeartRatio);

        // ── 원정 ──

        internal RunBattle CreateRaid(IReadOnlyList<int> party, bool detour)
        {
            RunBattle raid = new(_encounter.Settings.ForDemo(0, 0, false), RaidLayout, 0, true);
            raid.SetInitialResources(Carryover.HeartHealth, Carryover.Gold);
            foreach (int index in party)
            {
                RunCombatant minion = raid.AddCombatant(Minion(index), 0);
                minion.SetInitialHealth(Carryover.MinionHealth[index]);
                minion.MoveTo(raid.EntrancePosition);
                raid.OrderMove(minion, detour ? 3 : 1);
            }
            raid.AddCombatant(Tough(_sword.Combatant), 1, _sword.OverrideAffinity ? _sword.Affinity : null);
            raid.AddCombatant(Tough(_raidArcher), 1, _archer.OverrideAffinity ? _archer.Affinity : null);
            raid.RaidCommander = raid.AddCombatant(Tough(_commander), 2);
            raid.RaidRetreatBlocked = RaidRetreatBlocked;
            raid.RaidFogged = RaidFogged;
            return raid;
        }

        // ── 감시실·전송 방(2026-12-02 사용자 결정): 마력 없이 작동하고, 원정을 시작할 때 고장 나 있으면 효과가 막힌다 ──

        /// <summary>전송 방이 없는 구역의 원정 인원(지금 1구역).</summary>
        internal const int RaidPartyWithoutTeleporter = 3;

        private int RoomOfKind(RunRoomKind kind) => Array.FindIndex(_encounter.GridLayout, room => room.Kind == kind);

        /// <summary>원정 인원: 전송 방이 있으면 1·2·3레벨에 3·4·5명, 없으면 3명.</summary>
        internal int RaidCapacity
        {
            get
            {
                int teleporter = RoomOfKind(RunRoomKind.Teleporter);
                return teleporter < 0 ? RaidPartyWithoutTeleporter : RaidPartyWithoutTeleporter - 1 + RoomLevel(teleporter);
            }
        }

        /// <summary>전송 방이 고장 나 있어 이번 원정은 후퇴할 수 없다.</summary>
        internal bool RaidRetreatBlocked => IsRoomBroken(RoomOfKind(RunRoomKind.Teleporter));

        /// <summary>감시실이 고장 나 있어 이번 원정 진지가 가려진다. 감시실이 없는 구역(1구역)은 가리지 않는다.</summary>
        internal bool RaidFogged => IsRoomBroken(RoomOfKind(RunRoomKind.Watch));

        private bool IsRoomBroken(int room) => Carryover != null && room >= 0 && room < Carryover.RoomBroken.Length && Carryover.RoomBroken[room];

        internal void ResolveRaid(RunBattle raid, IReadOnlyList<int> party)
        {
            RunDemoRoute.Result result = raid.Outcome switch
            {
                RunBattleOutcome.Victory => RunDemoRoute.Result.Victory,
                RunBattleOutcome.Retreat => RunDemoRoute.Result.Retreat,
                _ => RunDemoRoute.Result.Defeat,
            };
            if (!Route.TryResolve(result)) return;
            for (int i = 0; i < party.Count; i++) Carryover.MinionHealth[party[i]] = raid.Combatants[i].Health;
            if (result == RunDemoRoute.Result.Victory) HealSurvivors();
            RevivedMinions = 0;
        }

        // 원정에 이기면 살아 있는 부하가 모두 최대 체력이 된다(2026-11-23, 제안 값). 정예전 마력 +1(2026-11-06 결정)은 그대로다.
        // 처음 더한 "정예전 함정 피해 +2"는 방패병을 함정 방에 두고 명령 없이 함정만 쏘는 배치를 48판 19 → 46으로 만들어 뺐다.
        // 회복은 기본 배치 지키기 30 → 40, 그 배치 25(함정 피해 +1도 44, 금화 +30은 기본 31, 심장 +6은 효과 없음).
        private void HealSurvivors()
        {
            int[] health = Carryover.MinionHealth;
            for (int i = 0; i < health.Length && i < MinionCount; i++)
                if (health[i] > 0) health[i] = Minion(i).MaxHealth;
        }

        // ── 저장 ──

        /// <summary>
        /// 저장된 구역으로 전투 자산을 옮긴다. 다른 복원보다 먼저 부른다(방 수·부하 목록이 구역 자산을 따른다).
        /// 예전 저장은 0으로 읽혀 1구역이다. 자산 순서에 없는 구역이면 거짓이다.
        /// </summary>
        internal bool RestoreSector(int saved)
        {
            RunEncounterSO encounter = SectorEncounter(_encounter, saved);
            if (encounter == null) return false;
            _encounter = encounter;
            Sector = Math.Max(1, saved);
            return true;
        }

        /// <summary>첫 구역 자산에서 다음 구역을 따라가 저장된 구역(0·1은 1구역)의 자산을 찾는다. 없으면 null.</summary>
        internal static RunEncounterSO SectorEncounter(RunEncounterSO first, int saved)
        {
            RunEncounterSO encounter = first;
            for (int i = 1; i < saved && encounter != null; i++) encounter = encounter.NextSector;
            return encounter;
        }

        internal void Restore(RunDemoRoute route, RunDemoSave.Checkpoint checkpoint)
        {
            Route = route;
            EarlierSectorPoints = Math.Max(0, checkpoint.EarlierSectorPoints);
            SectorStartKills = Math.Clamp(checkpoint.SectorStartKills, 0, Math.Max(0, checkpoint.DefenseKills));
            Carryover = checkpoint.Carryover;
            TrapBonus = checkpoint.TrapBonus;
            SpringBonus = Math.Max(0, checkpoint.SpringBonus);
            ExtraCapacity = Math.Clamp(checkpoint.ExtraCapacity, 0, MaxExtraCapacity);
            MerchantBought = checkpoint.MerchantBought & MerchantItemMask;
            RevivedMinions = Math.Max(0, checkpoint.RevivedMinions);
            if (checkpoint.Seed != 0) Seed = checkpoint.Seed;
            Relics = (RunDemoRelic)checkpoint.Relics & RunDemoRelic.All;
            ExtraMinionKind = checkpoint.ExtraMinionKind is >= 0 && checkpoint.ExtraMinionKind < _encounter.Minions.Length ? checkpoint.ExtraMinionKind : -1;
            Offer0 = checkpoint.Offer0;
            Offer1 = checkpoint.Offer1;
            Array.Clear(_minionUpgrades, 0, _minionUpgrades.Length);
            if (checkpoint.MinionUpgrades != null)
                Array.Copy(checkpoint.MinionUpgrades, _minionUpgrades, Math.Min(_minionUpgrades.Length, checkpoint.MinionUpgrades.Length));
            RestoreDifficulty(checkpoint.Difficulty, alreadyStarted: true);
            // 처치 누계가 없던 예전 저장은 0으로 읽힌다(그 런의 앞 처치는 정산에 들어가지 않는다).
            DefenseKills = Math.Max(0, checkpoint.DefenseKills);
            // 값이 없던 예전 저장은 -1(안 고름)로 읽혀 시드대로다.
            EliteArcherTarget = checkpoint.EliteArcherTarget is 0 or 1 ? checkpoint.EliteArcherTarget : NoEliteArcherTarget;
            RestoreMeta(checkpoint);
        }

        /// <summary>첫 전투 전에 저장한 런을 되살린다. 시드(궁수 순서)와 고른 난이도만 있다.</summary>
        internal void RestoreFresh(RunDemoSave.Checkpoint checkpoint)
        {
            if (checkpoint.Seed != 0) Seed = checkpoint.Seed;
            RestoreDifficulty(checkpoint.Difficulty, alreadyStarted: false);
            RestoreMeta(checkpoint);
        }

        /// <summary>
        /// 저장된 난이도를 되살린다. -1은 아직 고르지 않음이다. 난이도 칸이 없던 예전 저장도 -1로 읽히므로,
        /// 이미 진행한 런(<paramref name="alreadyStarted"/>)은 보통으로 고른 것으로 본다.
        /// </summary>
        internal void RestoreDifficulty(int saved, bool alreadyStarted)
        {
            if (saved is >= 0 and <= (int)RunDemoDifficulty.Hard) ChooseDifficulty((RunDemoDifficulty)saved);
            else if (alreadyStarted) ChooseDifficulty(RunDemoDifficulty.Normal);
        }

        internal int[] CopyUpgrades() => (int[])_minionUpgrades.Clone();

        public void Dispose()
        {
            DestroyVariants();
            DestroyToughVariants();
            Destroy(_elite);
            Destroy(_eliteSapper);
            Destroy(_archerDoor);
            Destroy(_archerTrap);
            Destroy(_archerPrison);
            Destroy(_commander);
            Destroy(_raidArcher);
        }

        // ── 보조 ──

        private bool IsSystemRoom(int room)
        {
            if (Carryover == null || room < 0 || room >= Carryover.RoomBroken.Length) return false;
            return _encounter.GridLayout[room].Kind is RunRoomKind.Trap or RunRoomKind.HealingSpring or RunRoomKind.DoorControl;
        }

        // 고칠 수 있는 방: 내구가 있는 모든 방(함정·샘·문·방벽·감옥). 정비 수리·수리 망치·휴식 칸 수리가 같은 기준을 쓴다(2026-12-02 사용자 "정비 빈틈 고치기").
        // 글 사건의 방 내구 거래는 지금처럼 IsSystemRoom(함정·샘·문)만 고른다.
        private bool IsRepairableRoom(int room)
        {
            if (Carryover == null || room < 0 || room >= Carryover.RoomBroken.Length || room >= _encounter.GridLayout.Length) return false;
            return RunRoom.HasSystemFor(_encounter.GridLayout[room].Kind);
        }

        private bool IsSpringRoom(int room) =>
            room >= 0 && room < _encounter.GridLayout.Length && _encounter.GridLayout[room].Kind == RunRoomKind.HealingSpring;

        private void GainRelic(RunDemoRelic relic)
        {
            if (relic == RunDemoRelic.None || Has(relic)) return;
            Relics |= relic;
            if (relic != RunDemoRelic.ThickBones) return;
            InvalidateRoster();
            // 최대 체력이 오른 만큼 살아 있는 부하의 지금 체력도 오른다(시뮬레이션용 임시 해석).
            for (int i = 0; i < Carryover.MinionHealth.Length; i++)
                if (Carryover.MinionHealth[i] > 0)
                    Carryover.MinionHealth[i] = Math.Min(Minion(i).MaxHealth, Carryover.MinionHealth[i] + ThickBonesHealth);
        }

        // 방문(첫 갈래 0, 원정 뒤 1)마다 정해지는 순서. 저장한 시드라 다시 불러도 같다.
        private System.Random VisitRandom(int salt) => new(unchecked(Seed * 31 + (Route.IsSecondBranch ? 1 : 0) * 7919 + salt));

        private void DrawRelicOffer()
        {
            List<RunDemoRelic> pool = new(RelicOrder.Length);
            foreach (RunDemoRelic relic in RelicOrder) if (CanGain(relic)) pool.Add(relic);
            Shuffle(pool, VisitRandom(1));
            Offer0 = pool.Count > 0 ? (int)pool[0] : -1;
            Offer1 = pool.Count > 1 ? (int)pool[1] : -1;
        }

        private void DrawExchangeOffer()
        {
            List<int> pool = new(ExchangeOrder);
            // 샘 강화는 "방어에 이길 때마다" 회복이라 원정 뒤(정예전 하나만 남음)에는 닿을 곳이 없다(2026-11-24 기획 점검).
            if (Route.IsSecondBranch) pool.Remove((int)RunDemoExchange.GoldForSpring);
            Shuffle(pool, VisitRandom(2));
            Offer0 = pool[0];
            Offer1 = pool[1];
            // 심장이 깎였으면 "부하 체력 → 심장"을 첫째 칸에 늘 보인다(2026-11-23 사용자 결정 "B 넣기"). 무작위 목록에는 없다.
            int heart = (int)RunDemoExchange.HealthForHeart;
            if (Carryover != null && Carryover.HeartHealth <= _encounter.Settings.HeartHealth - Economy.HeartFromHealth) Offer0 = heart;
            // 잃은 부하가 있으면 "심장 → 부하 복귀"를 늘 하나로 보인다(2026-11-23 제안 값). 무작위 제안이면 글 사건으로 시작한 갈래가
            // 공병전을 부하 하나 모자란 채 치러 48판 28(상인·상인 41)이었고, 늘 보이면 35~38이 됐다(FTL 사건도 승무원을 들인다).
            int revive = (int)RunDemoExchange.HeartForRevive;
            if (FirstLostMinion >= 0 && Offer0 != revive && Offer1 != revive) Offer1 = revive;
        }

        private RunDemoRelic DrawMissingRelic(int salt)
        {
            List<RunDemoRelic> pool = new(RelicOrder.Length);
            foreach (RunDemoRelic relic in RelicOrder) if (CanGain(relic)) pool.Add(relic);
            return pool.Count == 0 ? RunDemoRelic.None : pool[VisitRandom(salt).Next(pool.Count)];
        }

        /// <summary>아직 없고 지금 얻으면 남은 전투에 효과가 있는 유물인가.</summary>
        private bool CanGain(RunDemoRelic relic) => !Has(relic) && !IsUselessNow(relic);

        // 원정 뒤에는 정예전 하나만 남는다. "이긴 뒤" 효과(수리 망치)는 닿을 곳이 없고, 넘친 용량이 이미 충전을 3.5초로
        // 만들면 빠른 태엽도 효과가 없다. 그런 유물은 내놓지 않는다(2026-11-24 기획 점검 "구매가 열려 있어도 효과가 없는 경우").
        private bool IsUselessNow(RunDemoRelic relic) => relic switch
        {
            RunDemoRelic.MendingHammer => Route.IsSecondBranch,
            RunDemoRelic.QuickTrap => Route.IsSecondBranch && ManaOverflows(3),
            _ => false,
        };

        /// <summary>교환으로 얻을 유물이 남아 있는가.</summary>
        private bool HasRelicToGain
        {
            get
            {
                foreach (RunDemoRelic relic in RelicOrder) if (CanGain(relic)) return true;
                return false;
            }
        }

        private static void Shuffle<T>(List<T> list, System.Random random)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        private RunPlacement[] BuildRoster()
        {
            RunPlacement[] assets = _encounter.Minions;
            int count = assets.Length + (ExtraMinionKind >= 0 ? 1 : 0);
            RunPlacement[] roster = new RunPlacement[count];
            for (int i = 0; i < count; i++)
            {
                RunPlacement source = i < assets.Length ? assets[i] : new RunPlacement(assets[ExtraMinionKind].Combatant, HeartRoom());
                int health = (Has(RunDemoRelic.ThickBones) ? ThickBonesHealth : 0) + _minionUpgrades[i] * Economy.UpgradeHealth + MetaMinionHealth;
                int attack = _minionUpgrades[i] * Economy.UpgradeAttack;
                if (source.Combatant == null || (health == 0 && attack == 0))
                {
                    roster[i] = source;
                    continue;
                }
                RunCombatantSO variant = source.Combatant.CreateDemoVariant(source.Combatant.DisplayName, healthBonus: 0f);
                variant.AddDemoStats(health, attack);
                _variants.Add(variant);
                roster[i] = new RunPlacement(variant, source.Room);
            }
            return roster;
        }

        private int HeartRoom()
        {
            for (int i = 0; i < _encounter.GridLayout.Length; i++)
                if (_encounter.GridLayout[i].Kind == RunRoomKind.Heart) return i;
            return 0;
        }

        // 끝난 전투 화면이 예전 사본을 아직 그릴 수 있어 사본은 런이 끝날 때(Dispose) 한꺼번에 지운다.
        private void InvalidateRoster() => _roster = null;

        private void DestroyVariants()
        {
            foreach (RunCombatantSO variant in _variants) Destroy(variant);
            _variants.Clear();
        }

        private static void Destroy(UnityEngine.Object target)
        {
            if (target == null) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(target);
            else UnityEngine.Object.DestroyImmediate(target);
        }

        private static int NewSeed()
        {
            int seed = Environment.TickCount ^ Guid.NewGuid().GetHashCode();
            return seed != 0 ? seed : 1;
        }

        private RunIntruderEntry Find(string assetName)
        {
            foreach (RunIntruderEntry entry in _encounter.Party)
                if (entry.Combatant != null && entry.Combatant.name == assetName) return entry;
            throw new InvalidOperationException($"시연 전투 데이터가 없습니다 ({assetName}).");
        }
    }
}
