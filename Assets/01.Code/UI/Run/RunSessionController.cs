using System;
using System.Collections.Generic;
using System.Text;
using Code.Run;
using Code.UI.Popup;
using UnityEngine;

namespace Code.UI.Run
{
    /// <summary>준비와 위기 화면의 중계. 상태 감지는 순수 규칙에 맡기고 바뀐 순간에만 문구를 만든다.</summary>
    public class RunSessionController : MonoBehaviour
    {
        [SerializeField] private RunPreparationView preparation;
        [SerializeField] private RunCrisisView crisisView;
        [SerializeField] private RunTrapControlView trapControl;
        [SerializeField] private RunRouteMapView routeMap;
        [SerializeField, Tooltip("상인 좌판(RunMerchantBuilder). 비어 있으면 예전 두 단계 팝업을 쓴다.")]
        private RunMerchantView merchantWindow;
        [SerializeField, Tooltip("원정 파견 판(RunRaidSelectBuilder). 비어 있으면 예전처럼 한 명씩 묻는 팝업을 쓴다.")]
        private RunRaidSelectView raidSelectWindow;
        [SerializeField, Tooltip("방 강화 창(RunRoomUpgradeBuilder, 2026-12-02 방 레벨). 비어 있으면 정비에 방 강화 버튼이 없다.")]
        private RunRoomUpgradeView roomUpgradeWindow;
        [SerializeField, Tooltip("글 사건 창(RunStoryEventBuilder, 2026-12-02 글 사건 묶음). 비어 있으면 모든 글 사건이 굴 속 거래다.")]
        private RunStoryEventView storyEventWindow;
        private RunRoomUpgradePresenter _roomUpgrade;
        private RunStoryEventPresenter _story;
        private RunRouteMapPresenter _map;
        private RunMerchantPresenter _merchant;
        private RunRaidSelectPresenter _raidSelect;
        private readonly RunExchangePresenter _exchange = new();
        private int _trapRoom = -1;
        private int _queuedTrap = -1;
        private bool _trapCancelled;
        private readonly RunDeploymentMemory _memory = new();
        private readonly StringBuilder _text = new();
        private readonly StringBuilder _notice = new();
        private RunBattleFlow _flow;
        private RunDemoCampaign _demo;
        private RunBattle _raid;
        private readonly List<int> _raiders = new(3);
        private bool _saveBlocked;
        private bool _tutorialRequested;
        private RunTutorialProgress _tutorial;
        // 끝난 방어·원정 칸에서 던전 정비 창을 이미 지나갔는가. 새 칸에 들어가면 다시 띄운다.
        private bool _upkeepDone;
        private RunCrisisMonitor _monitor;
        private bool[] _highlighted;
        private bool[] _danger;
        private string[] _dangerLabels;
        private string[] _roomNames;
        private int _selection = -1;
        private bool _bound;
        // 사람 플레이 기록(2026-11-17 사용자 결정: 항상 기록). 씬 한 번에 하나다.
        private RunPlayLog _log;

        public event Action Started;
        public event Action Prepared;
        public event Action PlacementChanged;
        public event Action<int> MinionSelected;
        public event Action<int, Vector2> MinionDropped;
        public event Action CrisisStarted;
        public RunBattle Battle => _raid ?? _flow.Battle;
        public RunDeployment Deployment => _flow.Deployment;
        public bool IsPreparing => _raid == null && _flow.Phase == RunBattlePhase.Preparation;

        /// <summary>함정 조작 패널과 그 방. 전투 화면이 패널을 함정 방 옆에 붙인다.</summary>
        public RectTransform TrapPanel => trapControl != null ? trapControl.Panel : null;

        /// <summary>멈춤 중에 함정 발동을 예약해 두었는가. 재개 직전에 판정한다.</summary>
        internal bool IsTrapQueued => _queuedTrap >= 0;

        public int TrapRoom => _trapRoom;

        /// <summary>상인에서 살린 부하인가(다음 전투가 끝나기 전까지). 준비 화면 자리 안내에 쓴다.</summary>
        public bool WasRevived(int minion) => _demo != null && _demo.WasRevived(minion);

        /// <summary>첫 판 안내가 가리킬 부하 준비 카드.</summary>
        public RectTransform PreparationCard(int minion) => preparation != null ? preparation.MinionCardRect(minion) : null;
        public bool IsResult => _raid == null ? _flow.Phase == RunBattlePhase.Result : _raid.Outcome != RunBattleOutcome.Ongoing;
        public int EncounterNumber => _flow.EncounterNumber;
        public bool CanPrepareNext => IsResult || (_raid != null && !_raid.IsRaidRetreating);
        public string NextLabel => _tutorial != null ? "결과 보기"
            : _raid != null && !IsResult ? (_raid.RaidRetreatBlocked ? RetreatBlockedLabel : "후퇴") : _demo.CanAdvanceSector ? NextSectorLabel : _demo.Route.IsFinished ? "정산" : "구역 지도";

        // 전송 방이 고장 난 채 간 원정은 후퇴 버튼을 흐린 글로 잠근다(2026-12-02 사용자 결정 "나").
        private const string RetreatBlockedLabel = "후퇴 불가 · 전송 방 고장";

        /// <summary>결과 띠 버튼을 보이되 잠근다(후퇴 불가 원정).</summary>
        public bool NextBlocked => _raid != null && !IsResult && _raid.RaidRetreatBlocked;

        // 정예전을 이기고 다음 구역이 있으면 결과 띠 버튼이 "n구역으로"가 된다(2026-12-01 사용자 결정 "결과 띠 버튼").
        // 매 프레임 읽혀서 고정 문자열을 돌려준다.
        private string NextSectorLabel => _demo.Sector switch
        {
            1 => "2구역으로",
            2 => "3구역으로",
            _ => "다음 구역으로",
        };
        public bool IsRaidNode => _demo.Route.Current == RunDemoRoute.Node.OutpostRaid;
        public RunDemoRoute.Result RaidResult => _demo.Route.RaidResult;
        public bool IsCrisis { get; private set; }
        public bool[] Highlighted => _highlighted;
        public string RoomName(int room) => _raid == null ? RunBattleText.RoomName(Battle.Rooms[room].Kind) : room switch
        {
            0 => "진지 입구",
            1 => "경비실",
            2 => "대장실",
            3 => "옆 통로",
            4 => "보급실",
            _ => "뒷 통로",
        };

        /// <summary>사람 플레이 기록. 열지 못했으면 null이다.</summary>
        public RunPlayLog PlayLog => _log;

        private void OnEnable() => Bind();
        private void OnDestroy()
        {
            _demo?.Dispose();
            _log?.Dispose();
            _log = null;
        }

        // 구간(지도·정비·준비·전투…)이 바뀐 순간에만 상태 줄을 만들어 남긴다.
        private void Update()
        {
            if (_log == null || _demo == null) return;
            string phase = PlayPhase();
            if (phase != _log.Phase) _log.SetPhase(phase, PlayState());
        }
        private void OnDisable()
        {
            if (!_bound) return;
            preparation.StartClicked -= StartBattle;
            preparation.RestoreClicked -= Restore;
            preparation.Selected -= Select;
            preparation.Dropped -= Drop;
            if (trapControl != null) trapControl.Activated -= RequestTrap;
            if (routeMap != null)
            {
                routeMap.NodeClicked -= SelectMapNode;
                routeMap.GoClicked -= EnterSelectedNode;
            }
            if (_merchant != null)
            {
                _merchant.Bought -= HandleMerchantBought;
                _merchant.Left -= HandleMerchantLeft;
            }
            if (_raidSelect != null) _raidSelect.Confirmed -= HandleRaidersConfirmed;
            if (_roomUpgrade != null)
            {
                _roomUpgrade.Upgraded -= HandleRoomUpgraded;
                _roomUpgrade.Closed -= ShowUpkeep;
            }
            _exchange.Finished -= HandleExchangeFinished;
            _exchange.Exchanged -= HandleExchanged;
            if (_story != null)
            {
                _story.Finished -= HandleExchangeFinished;
                _story.Changed -= HandleStoryChanged;
                _story.BattleRequested -= HandleStoryBattle;
            }
            _bound = false;
        }

        private void Bind()
        {
            if (_bound || preparation == null) return;
            preparation.StartClicked += StartBattle;
            preparation.RestoreClicked += Restore;
            preparation.Selected += Select;
            preparation.Dropped += Drop;
            if (trapControl != null) trapControl.Activated += RequestTrap;
            if (routeMap != null)
            {
                _map ??= new RunRouteMapPresenter(routeMap);
                routeMap.NodeClicked += SelectMapNode;
                routeMap.GoClicked += EnterSelectedNode;
            }
            if (merchantWindow != null)
            {
                _merchant ??= new RunMerchantPresenter(merchantWindow);
                _merchant.Bought += HandleMerchantBought;
                _merchant.Left += HandleMerchantLeft;
            }
            if (raidSelectWindow != null)
            {
                _raidSelect ??= new RunRaidSelectPresenter(raidSelectWindow);
                _raidSelect.Confirmed += HandleRaidersConfirmed;
            }
            if (roomUpgradeWindow != null)
            {
                _roomUpgrade ??= new RunRoomUpgradePresenter(roomUpgradeWindow);
                _roomUpgrade.Upgraded += HandleRoomUpgraded;
                _roomUpgrade.Closed += ShowUpkeep;
            }
            _exchange.Finished += HandleExchangeFinished;
            _exchange.Exchanged += HandleExchanged;
            if (storyEventWindow != null)
            {
                _story ??= new RunStoryEventPresenter(storyEventWindow);
                _story.Finished += HandleExchangeFinished;
                _story.Changed += HandleStoryChanged;
                _story.BattleRequested += HandleStoryBattle;
            }
            _bound = true;
        }

        private void SelectMapNode(int index) => _map.Select(index);

        private void EnterSelectedNode()
        {
            if (_map.SelectedArcherChoice)
            {
                ShowEliteArcherChoice();
                return;
            }
            if (_map.SelectedEnterable is not RunDemoRoute.Node node) return;
            routeMap.Hide();
            // 새 구역의 첫 칸(도적 침입)은 이미 들어와 있으므로 준비 화면만 연다.
            if (_map.SelectedSectorStart)
            {
                BeginSectorDefense();
                return;
            }
            EnterDemoNode(node);
        }

        // 정예전 궁수가 노릴 방을 고른다(2026-11-30 사용자 결정 "B map node": 샘·문 두 칸, 안 고르면 시드대로, 대가 한 줄).
        // 고르는 즉시 저장한다. 둘째 갈림길에 들어가기 전에는 다시 고를 수 있다.
        // after가 있으면 고른 뒤나 닫은 뒤 그 창으로 돌아간다(원정 뒤 정비, 2026-11-30 사용자 결정 "B: button in upkeep").
        private void ShowEliteArcherChoice(Action after = null)
        {
            // 샘이 없는 2구역에서는 첫째 칸이 굴 감옥이다(2026-12-02 사용자 결정 "굴 감옥"). 저장 값은 그대로 0이다.
            bool prison = _demo.SpringArcherSwapsToPrison;
            string first = prison ? "감옥" : "샘";
            void Choose(int target)
            {
                if (!_demo.ChooseEliteArcherTarget(target)) return;
                _log?.Event("정예 궁수 목표", target == 0 ? first : "문 제어실", 0f);
                SaveCheckpoint();
                if (after != null) after();
                else _map.Redraw();
            }
            PopupController.Show(PopupRequest.Choice("정예 궁수가 노릴 방", prison ? EliteArcherPrisonChoiceMessage : EliteArcherChoiceMessage,
                new[]
                {
                    new PopupButtonSpec(first, PopupButtonStyle.Secondary, () => Choose(0)),
                    new PopupButtonSpec("문 제어실", PopupButtonStyle.Secondary, () => Choose(1)),
                }, after ?? (() => { })));
        }

        // 원정 뒤 정비에서는 정예전 궁수가 노릴 방을 함께 보인다. 정비에서 금화를 쓰기 전에 고를 수 있다는 것을 알리려고 넣었다(2026-11-30).
        private void AppendEliteArcherLine()
        {
            if (!_demo.CanChooseEliteArcherTarget) return;
            RunCombatantSO archer = _demo.DefenseParty(3)[1].Combatant;
            _text.Append("\n정예 궁수 목표 · ").Append(RunBattleText.RoomName(archer.GoalRoomKind));
            if (_demo.EliteArcherTarget != RunDemoCampaign.NoEliteArcherTarget) _text.Append(" · 고름");
        }

        // 정비 셋째 버튼은 방 강화다(2026-12-02 사용자 결정 "궁수 목표 자리에"). 궁수 목표는 지도의 정예 칸에서 고른다.
        private PopupButtonSpec[] WithRoomUpgradeButton(PopupButtonSpec[] buttons)
        {
            if (_roomUpgrade == null) return buttons;
            var all = new PopupButtonSpec[buttons.Length + 1];
            Array.Copy(buttons, all, buttons.Length);
            all[buttons.Length] = new PopupButtonSpec("방 강화", PopupButtonStyle.Secondary, () => _roomUpgrade.Show(_demo, Deployment.Encounter));
            return all;
        }

        private void HandleRoomUpgraded()
        {
            _log?.Event("방 강화", PlayState());
            // 끝난 전투가 뒤 화면을 그리므로 레벨(이름판 숫자)·금화를 바로 보인다. 원정 화면에는 금화만 맞춘다(BuyUpkeep과 같음).
            if (_raid == null) _demo.Carryover.ApplyTo(Battle);
            else _raid.SetInitialResources(_raid.HeartHealth, _demo.Carryover.Gold);
            SaveCheckpoint();
        }

        // 본문 폭에서 낱말 중간에 줄이 바뀌어(2026-11-30 화면 확인) 문장마다 줄을 나눈다.
        private const string EliteArcherChoiceMessage = "정예전 궁수가 먼저 노릴 방을 정합니다.\n안 고르면 지도에 보인 방 그대로입니다.\n샘 · 샘·금고 나눠 지킴 / 문 제어실 · 가운데 검사 위험";
        private const string EliteArcherPrisonChoiceMessage = "정예전 궁수가 먼저 노릴 방을 정합니다.\n안 고르면 지도에 보인 방 그대로입니다.\n감옥 · 감옥 고장 나면 포획 멈춤 / 문 제어실 · 가운데 검사 위험";

        /// <summary>타이틀의 [튜토리얼]이 씬을 열 때 부른다. <see cref="Prepare"/> 전에 불려야 한다.</summary>
        internal void RequestTutorial() => _tutorialRequested = true;

        /// <summary>준비 화면의 전투 시작 버튼(튜토리얼 안내용).</summary>
        internal RectTransform PreparationStartRect => preparation != null && IsPreparing ? preparation.StartRect : null;

        /// <summary>튜토리얼 진행. 본편이면 null이다.</summary>
        internal RunTutorialProgress Tutorial => _tutorial;

        public void Prepare(RunEncounterSO encounter)
        {
            Bind();
            if (_tutorialRequested)
            {
                PrepareTutorial(encounter);
                return;
            }
            _demo?.Dispose();
            _raid = null;
            // 원정과 정예 침입 사이에도 상인/글 사건 갈래를 둔다(2026-11-11 사용자 결정). 예전 저장은 저장된 지도대로 이어진다.
            _demo = new RunDemoCampaign(encounter, postRaidBranch: true);
            _flow = new RunBattleFlow(encounter, _memory, _demo.DefenseSettings(1), _demo.DefenseParty(1));
            RestoreCheckpoint(encounter);
            // 막 시작한 런은 고른(또는 저장된) 난이도로 첫 전투를 다시 차린다(어려움은 적이 다르다).
            if (_demo.Carryover == null) _flow = new RunBattleFlow(encounter, _memory, _demo.DefenseSettings(1), _demo.DefenseParty(1));
            _log?.Dispose();
            _log = RunPlayLog.Open((_demo.Carryover == null ? "새 런" : "이어하기") + " · " + NodeLabel(_demo.Route.Current));
            ShowPreparation(encounter);
            if (_saveBlocked)
                PopupController.Show(PopupRequest.Notice("시연 저장 확인", "기존 저장을 보존했습니다. 이번 진행은 자동 저장되지 않습니다."));
            else if (IsPreparing) SaveCheckpoint();
            if (!_demo.DifficultyChosen && !_saveBlocked) ShowDifficultyChoice(encounter);
        }

        /// <summary>
        /// 새 런 첫 진입 때 난이도를 고른다(2026-11-23 사용자 결정 "B안 팝업"). 런 동안 바꾸지 않고 저장에 넣는다.
        /// FTL·Into the Breach처럼 출발 전에 고른다. 어려움은 처음부터 열려 있다(한 번 이긴 뒤 열지는 미정).
        /// </summary>
        private void ShowDifficultyChoice(RunEncounterSO encounter)
        {
            void Choose(RunDemoDifficulty difficulty)
            {
                // 새 런이 정해지는 때라 영구 강화를 여기서 확정한다(2026-11-25). 런 도중에 사면 다음 런부터다.
                _demo.ApplyMeta(RunDemoMeta.Load());
                _demo.ChooseDifficulty(difficulty);
                _flow = new RunBattleFlow(encounter, _memory, _demo.DefenseSettings(1), _demo.DefenseParty(1));
                _log?.Event("난이도", DifficultyName(difficulty), 0f);
                ShowPreparation(encounter);
                if (IsPreparing) SaveCheckpoint();
            }
            PopupController.Show(PopupRequest.Choice("난이도 고르기", DifficultyMessage,
                new[]
                {
                    new PopupButtonSpec(DifficultyName(RunDemoDifficulty.Easy), PopupButtonStyle.Secondary, () => Choose(RunDemoDifficulty.Easy)),
                    new PopupButtonSpec(DifficultyName(RunDemoDifficulty.Normal), PopupButtonStyle.Primary, () => Choose(RunDemoDifficulty.Normal)),
                    new PopupButtonSpec(DifficultyName(RunDemoDifficulty.Hard), PopupButtonStyle.Secondary, () => Choose(RunDemoDifficulty.Hard)),
                }));
        }

        private const string DifficultyMessage = "이번 런 동안 바꿀 수 없습니다.\n쉬움 · 정비 치료가 잃은 체력 1당 금화 1\n보통 · 기본\n어려움 · 모험가 체력 +10% · 함정 충전 5.5초";

        public static string DifficultyName(RunDemoDifficulty difficulty) => difficulty switch
        {
            RunDemoDifficulty.Easy => "쉬움",
            RunDemoDifficulty.Hard => "어려움",
            _ => "보통",
        };

        public void PrepareNext() => OpenNextEncounter();

        public void OpenNextEncounter()
        {
            if (PopupController.IsOpen || (routeMap != null && routeMap.IsOpen) || (_merchant != null && _merchant.IsOpen)
                || (_raidSelect != null && _raidSelect.IsOpen) || (_roomUpgrade != null && _roomUpgrade.IsOpen)
                || (_story != null && _story.IsOpen)) return;
            // 튜토리얼에는 지도·정산이 없다. 결과 띠의 버튼은 튜토리얼 결과를 다시 연다.
            if (_tutorial != null)
            {
                if (IsResult) ShowTutorialResult();
                return;
            }
            if (_raid != null && !IsResult)
            {
                if (!_raid.IsRaidRetreating && !_raid.RaidRetreatBlocked)
                    PopupController.Show(PopupRequest.Confirm("원정 후퇴", "부하가 진지 입구까지 걸어 나갑니다. 이동 중에도 공격받습니다.",
                        () =>
                        {
                            _raid.RequestRaidRetreat();
                            _log?.Event("원정 후퇴", PlayBattleState(), _raid.Elapsed);
                        }, confirmLabel: "후퇴").PauseGame().WithAccent(HudPalette.Danger, null));
                return;
            }
            if (!IsResult) return;
            RunDemoRoute route = _demo.Route;
            if (_demo.CanAdvanceSector)
            {
                // 정예전 뒤 정비를 마친 다음 구역을 넘긴다.
                if (!_upkeepDone)
                {
                    ShowUpkeep();
                    return;
                }
                AdvanceSector();
                route = _demo.Route;
            }
            else if (route.IsFinished)
            {
                ShowSettlement();
                return;
            }
            if (route.CurrentResult == RunDemoRoute.Result.Pending && !IsSectorStartPending)
            {
                if (route.Current == RunDemoRoute.Node.OutpostRaid) BeginRaidSelection();
                else ShowDemoBranch();
                return;
            }
            if (!_upkeepDone && !IsSectorStartPending && (!RunDemoRoute.IsVisitNode(route.Current) || _demo.StoryBattleFought))
            {
                ShowUpkeep();
                return;
            }
            if (routeMap == null)
            {
                Debug.LogWarning("구역 지도 창이 연결되지 않았습니다(RunRouteMapBuilder.BuildAll).", this);
                return;
            }
            _map.Show(route, _demo, _demo.Encounter);
        }

        // 구역을 넘겼지만 아직 새 구역 첫 전투(도적 침입)를 차리지 않았다. 결과 띠 뒤에는 앞 구역 정예전이 남아 있다.
        private bool IsSectorStartPending => _demo.Sector > 1 && Deployment.Encounter != _demo.Encounter
            && _demo.Route.Current == RunDemoRoute.Node.ThiefDefense && _demo.Route.CurrentResult == RunDemoRoute.Result.Pending;

        /// <summary>
        /// 다음 구역으로 넘어간다(2026-12-01 사용자 결정 "결과 띠 버튼"). 저장하고 새 구역 지도를 연다.
        /// 지도의 도적 칸에서 준비하기를 누르면 새 구역 배치로 준비 화면을 차린다(<see cref="BeginSectorDefense"/>).
        /// </summary>
        private void AdvanceSector()
        {
            if (!_demo.AdvanceSector()) return;
            _upkeepDone = false;
            _log?.Event("구역", $"{_demo.Sector}구역", 0f);
            SaveCheckpoint();
        }

        private void BeginSectorDefense()
        {
            _flow = new RunBattleFlow(_demo.Encounter, _memory, _demo.DefenseSettings(1), _demo.DefenseParty(1));
            PrepareDefense(1);
            SaveCheckpoint();
        }

        private void EnterDemoNode(RunDemoRoute.Node node)
        {
            if (!_demo.EnterNode(node)) return;
            _upkeepDone = false;
            SaveCheckpoint();
            switch (node)
            {
                case RunDemoRoute.Node.Merchant:
                case RunDemoRoute.Node.StoryEvent:
                case RunDemoRoute.Node.Rest:
                    ShowDemoBranch();
                    break;
                case RunDemoRoute.Node.SapperDefense:
                    PrepareDefense(2);
                    break;
                case RunDemoRoute.Node.EliteDefense:
                    PrepareDefense(3);
                    break;
                case RunDemoRoute.Node.Ambush:
                    PrepareAmbush();
                    break;
                case RunDemoRoute.Node.OutpostRaid:
                    BeginRaidSelection();
                    break;
            }
        }

        private void ShowDemoBranch()
        {
            // 글 사건은 네 사건 중 하나다(2026-12-02 사용자 결정 "사건 묶음에서 하나"). 굴 속 거래는 예전 팝업 그대로 쓴다.
            if (_demo.Route.Current == RunDemoRoute.Node.StoryEvent)
            {
                if (_story != null && _demo.CurrentStoryEvent != RunStoryEvent.Exchange) _story.Show(_demo, Deployment.Encounter);
                else _exchange.Show(_demo, Deployment.Encounter);
                return;
            }
            if (_demo.Route.Current == RunDemoRoute.Node.Rest)
            {
                ShowRest();
                return;
            }
            ShowMerchant();
        }

        // 휴식·수리 칸(2026-12-02 사용자 결정 "선택 팝업 두 버튼"): 부하 전원 회복과 심장·방 수리 중 하나를 고르면 칸이 끝난다.
        // 닫기 없이 둘 중 하나를 골라야 끝난다.
        private void ShowRest()
        {
            RunBattleCarryover state = _demo.Carryover;
            _text.Clear().Append("한 가지를 고릅니다.\n휴식 · 살아 있는 부하 체력 가득 (부상 ").Append(_demo.HurtMinionCount).Append("명)")
                .Append("\n수리 · 심장 ").Append(state.HeartHealth).Append('/').Append(Deployment.Encounter.Settings.HeartHealth)
                .Append(" → 가득, 방 ").Append(_demo.DamagedRoomCount).Append("곳 내구·고장 수리");
            void Choose(bool rest)
            {
                if (!(rest ? _demo.TakeRest() : _demo.TakeRepair())) return;
                _log?.Event("휴식·수리", rest ? "휴식" : "수리", 0f);
                // 끝난 전투가 지도 뒤 화면을 그리므로 채운 체력·고친 방을 바로 보인다.
                _demo.Carryover.ApplyTo(Battle);
                SaveCheckpoint();
                OpenNextEncounter();
            }
            PopupController.Show(PopupRequest.Choice("휴식·수리", _text.ToString(),
                new[]
                {
                    new PopupButtonSpec("휴식", PopupButtonStyle.Secondary, () => Choose(true)),
                    new PopupButtonSpec("수리", PopupButtonStyle.Secondary, () => Choose(false)),
                }));
        }

        // 범용 팝업 버튼이 3개까지라 상인은 두 단계로 보인다(2026-11-10 사용자 "두 단계 팝업").
        // 가격·가진 금화는 비용 줄, 살 수 없는 이유는 경고 줄에 둔다(2026-11-10 사용자 목업 승인).
        // 항목마다 한 번, 방문마다 두 개까지 산다(2026-11-11 사용자 결정). 떠나기를 눌러야 칸이 끝난다(2026-11-10 던전 정비 목업 승인).
        private void ShowMerchant()
        {
            // 좌판 창이 놓여 있으면 그것을 쓴다(2026-11-11 사용자 결정 "B 전용 좌판").
            if (_merchant != null)
            {
                _merchant.Show(_demo, Deployment.Encounter);
                return;
            }
            RunBattleCarryover state = _demo.Carryover;
            int lost = _demo.FirstLostMinion;
            bool affordable = state.Gold >= RunDemoCampaign.MerchantPrice;
            string warning = _demo.MerchantLimitReached ? "이번에는 두 개를 다 샀습니다" : affordable ? null : "금화가 모자라 살 수 없습니다";
            string hire = _demo.HasBoughtAtMerchant(2) ? "고용함" : lost >= 0 ? $"쓰러진 {_demo.Roster[lost].Combatant.DisplayName} 복귀" : "쓰러진 부하 없음";
            PopupController.Show(PopupRequest.Choice("상인",
                $"심장·함정 · 심장 수리나 함정 강화\n부하 고용 · {hire}\n한 번 들를 때 두 개까지 살 수 있습니다.",
                new[]
                {
                    new PopupButtonSpec("떠나기", PopupButtonStyle.Secondary, () => CompleteBranch(-1)),
                    new PopupButtonSpec("심장·함정", PopupButtonStyle.Primary, ShowMerchantUpkeep),
                    new PopupButtonSpec("부하 고용", PopupButtonStyle.Primary, ShowMerchantHire, _demo.CanBuyAtMerchant(2)),
                }, () => { })
                .WithLines($"가진 금화 {state.Gold} · 각 금화 {RunDemoCampaign.MerchantPrice}", warning)
                .WithAccent(HudPalette.Accent, "두 개까지 삽니다"));
        }

        private void ShowMerchantUpkeep()
        {
            RunBattleCarryover state = _demo.Carryover;
            int maxHeart = Deployment.Encounter.Settings.HeartHealth;
            bool affordable = state.Gold >= RunDemoCampaign.MerchantPrice;
            bool heartFull = state.HeartHealth >= maxHeart;
            string warning = _demo.MerchantLimitReached ? "이번에는 두 개를 다 샀습니다"
                : !affordable ? "금화가 모자라 살 수 없습니다"
                : _demo.HasBoughtAtMerchant(0) && _demo.HasBoughtAtMerchant(1) ? "둘 다 샀습니다"
                : heartFull && !_demo.HasBoughtAtMerchant(0) ? "심장이 가득 차 수리할 수 없습니다" : null;
            PopupController.Show(PopupRequest.Choice("상인 · 심장·함정",
                $"심장 수리 · 심장 +10 (지금 {state.HeartHealth}/{maxHeart}){(_demo.HasBoughtAtMerchant(0) ? " · 삼" : string.Empty)}\n함정 강화 · 이번 런 함정 기본 피해 +2{(_demo.HasBoughtAtMerchant(1) ? " · 삼" : string.Empty)}",
                new[]
                {
                    new PopupButtonSpec("뒤로", PopupButtonStyle.Secondary, ShowMerchant),
                    new PopupButtonSpec("심장 수리", PopupButtonStyle.Primary, () => CompleteBranch(0), _demo.CanBuyAtMerchant(0)),
                    new PopupButtonSpec("함정 강화", PopupButtonStyle.Primary, () => CompleteBranch(1), _demo.CanBuyAtMerchant(1)),
                }, ShowMerchant)
                .WithLines($"가진 금화 {state.Gold} · 가격 금화 {RunDemoCampaign.MerchantPrice}", warning)
                .WithAccent(HudPalette.Accent, null));
        }

        private void ShowMerchantHire()
        {
            int lost = _demo.FirstLostMinion;
            if (lost < 0 || _demo.HasBoughtAtMerchant(2))
            {
                ShowMerchant();
                return;
            }
            RunCombatantSO minion = _demo.Roster[lost].Combatant;
            int gold = _demo.Carryover.Gold;
            bool affordable = gold >= RunDemoCampaign.MerchantPrice;
            PopupController.Show(PopupRequest.Choice("상인 · 부하 고용",
                $"돌아올 부하 · {minion.DisplayName}\n체력 {minion.MaxHealth}/{minion.MaxHealth} · 원래 자리에 섭니다",
                new[]
                {
                    new PopupButtonSpec("뒤로", PopupButtonStyle.Secondary, ShowMerchant),
                    new PopupButtonSpec("고용", PopupButtonStyle.Primary, () => CompleteBranch(2), _demo.CanBuyAtMerchant(2)),
                }, ShowMerchant)
                .WithLines($"가진 금화 {gold} · 가격 금화 {RunDemoCampaign.MerchantPrice}",
                    _demo.MerchantLimitReached ? "이번에는 두 개를 다 샀습니다" : affordable ? null : "금화가 모자라 살 수 없습니다")
                .WithAccent(HudPalette.Accent, null));
        }

        // ── 던전 정비: 방어·원정이 끝날 때마다 지도보다 먼저 뜬다(2026-11-10 사용자 목업 승인) ──

        private void ShowUpkeep()
        {
            // 본문은 '이름 · 값' 대신 문장으로 쓴다(2026-11-10 사용자 목업 승인).
            RunBattleCarryover state = _demo.Carryover;
            _text.Clear();
            AppendRoomSentence(state, true, "고장 났습니다.");
            AppendRoomSentence(state, false, "내구가 깎였습니다.");
            bool hasDamagedRoom = _text.Length > 0;
            if (!hasDamagedRoom) _text.Append("고칠 방이 없습니다.");
            _text.Append('\n');
            int hurt = 0;
            string last = null;
            for (int i = 0; i < state.MinionHealth.Length; i++)
            {
                if (!_demo.IsMinionHurt(i)) continue;
                RunCombatantSO minion = _demo.Roster[i].Combatant;
                if (hurt++ > 0) _text.Append(", ");
                _text.Append(minion.DisplayName).Append('(').Append(state.MinionHealth[i]).Append('/').Append(minion.MaxHealth).Append(')');
                last = minion.DisplayName;
            }
            _text.Append(hurt == 0 ? "다친 부하가 없습니다." : Particle(last, "이", "가") + " 다쳤습니다.");
            AppendEliteArcherLine();
            // 정비 창은 수리·치료만 한다(2026-11-11 사용자 결정). 상인 안내 줄과 머리 글은 뺐다(2026-11-12 사용자 목업 승인).
            bool anyTarget = UpkeepTargetCount() > 0;
            PopupController.Show(PopupRequest.Choice("던전 정비", _text.ToString(), WithRoomUpgradeButton(
                    new[]
                    {
                        new PopupButtonSpec("지도로", PopupButtonStyle.Secondary, LeaveUpkeep),
                        new PopupButtonSpec("수리·치료", PopupButtonStyle.Primary, () => ShowUpkeepTarget(0), anyTarget),
                    }), LeaveUpkeep)
                .WithLines(UpkeepPriceLine(state.Gold, hasDamagedRoom, hurt > 0), null)
                .WithAccent(HudPalette.Gain, null));
        }

        // 할 수 있는 일의 가격만 적는다(다친 부하가 없으면 치료 가격을 빼는 식). 쉬움은 치료가 잃은 체력만큼이다.
        private string UpkeepPriceLine(int gold, bool repair, bool heal)
        {
            string line = $"금화 {gold}";
            if (repair) line += $" · 고치기 {RunDemoCampaign.RepairPrice}";
            if (heal) line += _demo.Difficulty == RunDemoDifficulty.Easy ? " · 치료 체력 1당 1" : $" · 치료 {RunDemoCampaign.HealPrice}";
            return line;
        }

        // "함정 방, 문 제어실이 고장 났습니다." 처럼 같은 상태의 방을 한 문장으로 잇는다.
        private void AppendRoomSentence(RunBattleCarryover state, bool broken, string predicate)
        {
            string last = null;
            int lineStart = _text.Length;
            for (int i = 0; i < state.RoomBroken.Length; i++)
            {
                if (!_demo.IsRoomDamaged(i) || state.RoomBroken[i] != broken) continue;
                if (last != null) _text.Append(", ");
                else if (lineStart > 0) _text.Append('\n');
                last = RunBattleText.RoomName(Deployment.Encounter.GridLayout[i].Kind);
                _text.Append(last);
            }
            if (last != null) _text.Append(broken ? Particle(last, "이", "가") : Particle(last, "은", "는")).Append(' ').Append(predicate);
        }

        // 수리·치료 대상: 고장·깎인 시스템 방, 체력이 깎인 부하 순(각각 배치 순서).
        private int UpkeepTargetCount()
        {
            int count = 0;
            for (int i = 0; i < _demo.Carryover.RoomBroken.Length; i++) if (_demo.IsRoomDamaged(i)) count++;
            for (int i = 0; i < _demo.Carryover.MinionHealth.Length; i++) if (_demo.IsMinionHurt(i)) count++;
            return count;
        }

        // n번째 대상을 돌려준다. 방이면 room, 부하면 minion이 0 이상이다.
        private void UpkeepTarget(int ordinal, out int room, out int minion)
        {
            room = minion = -1;
            for (int i = 0; i < _demo.Carryover.RoomBroken.Length; i++)
                if (_demo.IsRoomDamaged(i) && ordinal-- == 0) { room = i; return; }
            for (int i = 0; i < _demo.Carryover.MinionHealth.Length; i++)
                if (_demo.IsMinionHurt(i) && ordinal-- == 0) { minion = i; return; }
        }

        /// <summary>
        /// 공병전 뒤 정비는 다음이 원정이다. 원정 진지에는 샘이 없어 자동 후퇴가 없고, 이기면 살아 있는 부하가 모두 회복된다.
        /// 어려움 48판에서 이때 모두 치료하면 둘째 상인 금화가 모자라 47 → 28승이었다(2026-11-26 사용자 결정 "정비 화면에 한 줄 · 둘 다 고침").
        /// </summary>
        private bool BeforeRaid => _demo.Route.Current == RunDemoRoute.Node.SapperDefense;

        private const string RaidHealNotice = "원정 승리 시 모두 회복";

        private void ShowUpkeepTarget(int ordinal)
        {
            int count = UpkeepTargetCount();
            if (count == 0)
            {
                ShowUpkeep();
                return;
            }
            ordinal %= count;
            UpkeepTarget(ordinal, out int room, out int minionIndex);
            RunBattleCarryover state = _demo.Carryover;
            int price;
            string line, effect;
            System.Action buy;
            if (room >= 0)
            {
                int max = Deployment.Encounter.Settings.RoomDurability;
                string name = RunBattleText.RoomName(Deployment.Encounter.GridLayout[room].Kind);
                line = state.RoomBroken[room] ? $"{name} · 고장 → 내구 가득" : $"{name} · 내구 {Mathf.CeilToInt(state.RoomDurability[room])}/{max} → {max}/{max}";
                effect = state.RoomBroken[room] ? RepairEffect(state, room) : "지금도 작동 중 · 내구만 채움";
                price = RunDemoCampaign.RepairPrice;
                buy = () => BuyUpkeep(_demo.TryRepairRoom(room));
            }
            else
            {
                RunCombatantSO minion = _demo.Roster[minionIndex].Combatant;
                line = $"{minion.DisplayName} · 체력 {state.MinionHealth[minionIndex]}/{minion.MaxHealth} → {minion.MaxHealth}/{minion.MaxHealth}";
                // 체력이 후퇴 기준 아래면 다음 전투가 시작되자마자 샘으로 물러난다(RunBattle 자동 후퇴).
                effect = BeforeRaid ? "원정에서 이기면 치료 없이도 회복"
                    : state.MinionHealth[minionIndex] < minion.MaxHealth * Deployment.Encounter.Settings.RetreatHealthRatio
                    ? "지금 체력이면 전투 시작부터 샘으로 물러남" : "다음 전투를 체력 가득으로 시작";
                price = _demo.HealPriceOf(minionIndex);
                buy = () => BuyUpkeep(_demo.TryHealMinion(minionIndex));
            }
            bool affordable = state.Gold >= price;
            // 다음 전투에서 달라지는 것과 남는 금화를 함께 보인다(2026-11-25 사용자 목업 승인 "정비 상세에 효과").
            // 비용 줄은 폭 260에 줄바꿈이 없어 "가진 금화 · 남는 금화" 대신 짧게 쓴다(목업 글은 278로 넘쳤다).
            string cost = affordable ? $"금화 {state.Gold} · 가격 {price} · 남음 {state.Gold - price}" : $"금화 {state.Gold} · 가격 {price}";
            PopupController.Show(PopupRequest.Choice("던전 정비 · 수리·치료", $"{line} ({ordinal + 1}/{count})\n{effect}",
                    new[]
                    {
                        new PopupButtonSpec("뒤로", PopupButtonStyle.Secondary, ShowUpkeep),
                        new PopupButtonSpec("다음 대상", PopupButtonStyle.Secondary, () => ShowUpkeepTarget(ordinal + 1), count > 1),
                        new PopupButtonSpec(room >= 0 ? "고치기" : "치료", PopupButtonStyle.Primary, buy, affordable),
                    }, ShowUpkeep)
                .WithLines(cost, affordable ? null : $"{price - state.Gold}금화 모자랍니다")
                .WithAccent(HudPalette.Gain, null));
        }

        // 고장 난 방을 고치면 무엇이 돌아오나. 끊겼던 다른 방이 다시 이어지면 그 방들을 적는다.
        private string RepairEffect(RunBattleCarryover state, int room)
        {
            var reconnected = new List<int>();
            RunRepairEffects.ReconnectedBy(Battle, state.RoomBroken, room, reconnected);
            if (reconnected.Count == 0) return "고치면 · 다시 작동";
            _text.Clear();
            for (int i = 0; i < reconnected.Count; i++)
            {
                if (i > 0) _text.Append('·');
                _text.Append(RunBattleText.RoomName(Deployment.Encounter.GridLayout[reconnected[i]].Kind));
            }
            return "고치면 · " + _text + "에 다시 마력이 흐름";
        }

        private void BuyUpkeep(bool bought)
        {
            if (bought)
            {
                _log?.Event("정비", PlayState());
                // 끝난 전투가 지도 뒤 화면을 그리므로 고친 방·치료한 부하·금화를 바로 보인다.
                _demo.Carryover.ApplyTo(Battle);
                SaveCheckpoint();
            }
            ShowUpkeep();
        }

        private void LeaveUpkeep()
        {
            _upkeepDone = true;
            OpenNextEncounter();
        }

        // 유물 알림이 떠 있는 동안에도 왼쪽 부하 카드가 내준 체력을 보이게 한다(2026-11-16 한 판 점검 1번).
        /// <summary>
        /// 체력 글에 문턱 색을 입힌다. 2/3 이하는 주의, 1/3 이하는 위험이고 숫자는 그대로 둔다(2026-11-25 UI 점검,
        /// 체력 막대 문턱 강조). 심장 방 핏자국이 늘어나는 단계(2/3·1/3)와 같다.
        /// </summary>
        internal static string TintHealth(string text, int value, int max) =>
            max <= 0 || value * 3 > max * 2 ? text : HudPalette.Paint(text, value * 3 <= max ? HudPalette.Danger : HudPalette.Warn);

        // 교환이 성사되면 칸이 끝난 것이라 유물 알림을 닫기 전에 저장한다. 알림 중에 끄면 같은 거래를 다시 고를 수 있었다(2026-11-24 기획 점검).
        private void HandleExchanged()
        {
            _demo.Carryover.ApplyTo(Battle);
            SaveCheckpoint();
        }

        // 글 사건 "굴 속 거래"가 끝났다(교환 또는 떠나기). 칸은 이미 끝났으므로 이어지는 상태를 보이고 저장한 뒤 다음으로 간다.
        private void HandleExchangeFinished()
        {
            _log?.Event("사건 끝", PlayState());
            _demo.Carryover.ApplyTo(Battle);
            SaveCheckpoint();
            OpenNextEncounter();
        }

        private void HandleMerchantBought()
        {
            _log?.Event("상인 구매", PlayState());
            // 끝난 전투가 지도 뒤 화면을 그리므로 고친 심장·되살린 부하·금화를 바로 보인다.
            _demo.Carryover.ApplyTo(Battle);
            SaveCheckpoint();
        }

        private void HandleMerchantLeft() => CompleteBranch(-1);

        private void CompleteBranch(int choice)
        {
            bool merchantPurchase = _demo.Route.Current == RunDemoRoute.Node.Merchant && choice >= 0;
            if (!_demo.ResolveBranch(choice)) return;
            if (merchantPurchase) _log?.Event("상인 구매", PlayState());
            // 끝난 전투가 지도 뒤 화면을 그리므로 고용·치료한 부하 체력까지 이어지는 값으로 맞춘다.
            _demo.Carryover.ApplyTo(Battle);
            SaveCheckpoint();
            if (merchantPurchase) ShowMerchant();
            else OpenNextEncounter();
        }

        private void PrepareDefense(int number)
        {
            _raid = null;
            _flow.PrepareDemoDefense(number, _demo.DefenseSettings(number), _demo.DefenseParty(number), _demo.Carryover, _demo.Roster);
            ShowPreparation(Deployment.Encounter);
        }

        // 습격 칸(2026-12-02 사용자 결정 "수배도 칸 바꾸기"): 도적전 파티 한 무리를 그 갈래의 수배 단계로 막는다.
        // 판 번호는 갈래 자리(첫 갈래 1, 원정 뒤 갈래 2)로 둬 마력 용량·넘침 계산을 그 자리의 방어와 맞춘다.
        // 사건 전투(무너진 벽 너머 · 막고 챙기기)도 습격과 같은 한 무리다(2026-12-02 사용자 결정 "습격과 같은 한 무리").
        private void PrepareAmbush()
        {
            _raid = null;
            bool second = _demo.Route.IsSecondBranch;
            _flow.PrepareDemoDefense(second ? 2 : 1, _demo.AmbushSettings(second), _demo.AmbushParty(second), _demo.Carryover, _demo.Roster);
            ShowPreparation(Deployment.Encounter);
        }

        private void HandleStoryChanged()
        {
            _demo.Carryover.ApplyTo(Battle);
            SaveCheckpoint();
        }

        private void HandleStoryBattle()
        {
            _log?.Event("사건 전투", PlayState());
            PrepareAmbush();
        }

        private void BeginRaidSelection()
        {
            // 파견 판이 놓여 있으면 카드로 한 번에 고른다(2026-11-16 사용자 A안 승인). 살아 있는 부하가 없으면 예전 경로가 실패를 알린다.
            if (_raidSelect != null && Array.Exists(_demo.Carryover.MinionHealth, health => health > 0))
            {
                _raidSelect.Show(_demo, Deployment.Encounter.Settings.RetreatHealthRatio, _raiders);
                return;
            }
            _raiders.Clear();
            SelectRaider(0);
        }

        private void HandleRaidersConfirmed(IReadOnlyList<int> picked)
        {
            _raiders.Clear();
            _raiders.AddRange(picked);
            ShowRaidRoute();
        }

        private void SelectRaider(int index)
        {
            RunPlacement[] minions = _demo.Roster;
            while (index < minions.Length && _demo.Carryover.MinionHealth[index] <= 0) index++;
            if (index == minions.Length || _raiders.Count >= _demo.RaidCapacity)
            {
                if (_raiders.Count != 0) ShowRaidRoute();
                else if (Array.Exists(_demo.Carryover.MinionHealth, health => health > 0)) BeginRaidSelection();
                else
                {
                    _demo.Route.TryResolve(RunDemoRoute.Result.Defeat);
                    SaveCheckpoint();
                    PopupController.Show(PopupRequest.Notice("원정 실패", "파견할 부하가 없습니다.", OpenNextEncounter));
                }
                return;
            }
            RunCombatantSO minion = minions[index].Combatant;
            int health = _demo.Carryover.MinionHealth[index];
            // 보상·위험을 비용 줄·경고 줄에 둔다(2026-11-10 사용자 목업 승인).
            _text.Clear().Append(minion.DisplayName).Append(" · 체력 ").Append(health).Append('/').Append(minion.MaxHealth).Append('\n');
            if (_raiders.Count > 0) _text.Append("지금까지 · ").Append(RaiderNames());
            bool weak = health < minion.MaxHealth * Deployment.Encounter.Settings.RetreatHealthRatio;
            // 잃는다는 경고와 승리 보상 줄은 뺐다(2026-11-12 사용자 목업 승인 "전투 뒤 창" 글 줄이기).
            PopupController.Show(PopupRequest.Confirm($"원정 · 파견 ({_raiders.Count}/3)", _text.ToString(),
                    () => { _raiders.Add(index); SelectRaider(index + 1); }, () => SelectRaider(index + 1), "파견", "남기기")
                .WithLines(null, weak ? "체력이 30% 아래입니다" : null)
                .WithAccent(HudPalette.Danger, null));
        }

        private void ShowRaidRoute()
        {
            // 아래 줄은 한 줄 칸이라 세 이름이 잘렸다. 이름은 본문 끝 줄로 옮기고 아래 줄은 인원만 적는다(2026-11-16 한 판 점검 2번).
            PopupController.Show(PopupRequest.Choice("원정 · 진입 경로",
                    "정면 · 가깝지만 검사와 궁수가 지킵니다\n우회 · 경비실을 피하지만 길이 깁니다\n진입 뒤 부하를 골라 다음 방으로 보냅니다.\n파견 · " + RaiderNames(),
                    new[]
                    {
                        new PopupButtonSpec("다시 선택", PopupButtonStyle.Secondary, BeginRaidSelection),
                        new PopupButtonSpec("정면", PopupButtonStyle.Primary, () => StartRaid(false)),
                        new PopupButtonSpec("우회", PopupButtonStyle.Primary, () => StartRaid(true)),
                    }, () => { })
                .WithLines($"파견 {_raiders.Count}명", null)
                .WithAccent(HudPalette.Danger, "진지 대장을 노립니다"));
        }

        private string RaiderNames()
        {
            string names = string.Empty;
            foreach (int raider in _raiders)
                names += (names.Length > 0 ? ", " : string.Empty) + _demo.Roster[raider].Combatant.DisplayName;
            return names;
        }

        private void StartRaid(bool detour)
        {
            _raid = _demo.CreateRaid(_raiders, detour);
            _log?.BattleStarted(NodeLabel(RunDemoRoute.Node.OutpostRaid), (detour ? "우회" : "정면") + " · 파견 " + RaiderNames());
            _trapRoom = -1;
            IsCrisis = false;
            _monitor = new RunCrisisMonitor(_raid);
            _highlighted = new bool[_raid.Rooms.Count];
            _danger = new bool[_raid.Combatants.Count];
            _dangerLabels = new string[_danger.Length];
            _roomNames = new string[_raid.Rooms.Count];
            for (int i = 0; i < _roomNames.Length; i++) _roomNames[i] = RoomName(i);
            crisisView.ShowCrisis(null);
            crisisView.ClearNotice();
            // 원정은 할 일 안내가 필요해 아래 띠를 연 채로 시작한다(상성 버튼으로 닫을 수 있다).
            crisisView.SetBattleMode(true, true);
            BindTrap();
            Started?.Invoke();
        }

        private void ShowSettlement()
        {
            // 지나온 칸·남은 부하·잃은 부하를 줄마다, 심장·금화는 비용 줄, 패배 이유는 경고 줄에 둔다(2026-11-10 사용자 목업 승인).
            RunBattleCarryover state = _demo.Carryover;
            RunDemoRoute route = _demo.Route;
            bool won = route.CurrentResult == RunDemoRoute.Result.Victory;
            _text.Clear();
            // 본문이 6줄이라 구역은 첫 줄 앞에 붙인다. 지나온 칸은 지금 구역의 칸이다.
            if (_demo.Sector > 1) _text.Append(_demo.Sector).Append("구역 · ");
            AppendRouteStep(RunDemoRoute.Node.ThiefDefense, route);
            if (route.ChosenBranch is RunDemoRoute.Node branch && route.Current != RunDemoRoute.Node.ThiefDefense)
                _text.Append(" → ").Append(NodeLabel(branch));
            AppendRouteStep(RunDemoRoute.Node.SapperDefense, route);
            AppendRouteStep(RunDemoRoute.Node.OutpostRaid, route);
            if (route.SecondBranch is RunDemoRoute.Node second && route.Current == RunDemoRoute.Node.EliteDefense)
                _text.Append(" → ").Append(NodeLabel(second));
            AppendRouteStep(RunDemoRoute.Node.EliteDefense, route);
            _text.Append("\n남은 부하 · ");
            AppendMinions(state, alive: true);
            _text.Append("\n잃은 부하 · ");
            AppendMinions(state, alive: false);
            // 강화 포인트는 진행·성과 가안이다(2026-11-24 사용자 결정 "성과 가안으로").
            // 비용 줄(폭 260, 줄바꿈 없음)에는 넘쳐서 본문(폭 508)에 둔다. 남은 금화는 비용 줄에 그대로 보인다.
            // 보통은 전투 끝에서 이미 적립했다. 그때 프로필 저장에 실패했으면 여기서 다시 시도한다.
            bool paidBefore = _demo.MetaPaid;
            RunDemoMetaProfile meta = SettleMeta();
            if (!paidBefore && _demo.MetaPaid) SaveCheckpoint();
            // 본문 칸은 6줄이라 쌓인 포인트를 따로 두면 잘렸다(2026-11-25 플레이 확인). 이번 몫과 쌓인 값을 한 줄에 둔다.
            // 프로필 저장에 실패하면 포인트가 되돌아가므로 "→ 쌓인 값" 대신 적립 못 함을 적는다. 이 런을 다시 열면 다시 적립한다.
            _text.Append("\n강화 포인트 +").Append(_demo.SettlementPoints);
            if (_demo.MetaPaid) _text.Append(" → ").Append(meta.Points);
            _text.Append(" (");
            if (_demo.EarlierSectorPoints > 0) _text.Append("앞 구역 ").Append(_demo.EarlierSectorPoints).Append(" · ");
            _text.Append("방어 ").Append(_demo.DefenseWins * RunDemoCampaign.DefenseWinPoints)
                .Append(" · 처치 ").Append(_demo.KillPoints)
                .Append(" · 원정 ").Append(_demo.RaidWon ? RunDemoCampaign.RaidWinPoints : 0)
                .Append(" · 정예 ").Append(_demo.EliteWon ? RunDemoCampaign.EliteWinPoints : 0);
            // 굴 감옥 포로는 런 정산 때 포인트로 바뀐다(2026-12-02 사용자 결정). 포로가 있을 때만 적는다.
            if (_demo.Prisoners > 0) _text.Append(" · 포로 ").Append(_demo.PrisonerPoints);
            _text.Append(')');
            if (!_demo.MetaPaid) _text.Append(" · 적립 못 함");
            int maxHeart = Deployment.Encounter.Settings.HeartHealth;
            string warning = won ? null : state.HeartHealth <= 0 ? "심장이 무너졌습니다" : "방어에 실패했습니다";
            string body = _text.ToString();
            // 상태 줄이 같은 글 버퍼를 쓰므로 본문을 먼저 꺼내 둔다.
            _log?.Finish((won ? "방어 성공" : "패배") + " · " + body.Replace('\n', ' ') + " · " + PlayState());
            string title = won ? "시연 런 방어 성공" : "시연 런 패배";
            string cost = $"심장 {state.HeartHealth}/{maxHeart} · 금화 {state.Gold}";
            void Open()
            {
                PopupController.Show(PopupRequest.Choice(title, body,
                        new[]
                        {
                            new PopupButtonSpec("강화", PopupButtonStyle.Secondary, () => ShowMetaShop(Open)),
                            new PopupButtonSpec("타이틀로", PopupButtonStyle.Primary, () => UnityEngine.SceneManagement.SceneManager.LoadScene("Start")),
                        }, () => { })
                    .WithLines(cost, warning)
                    .WithAccent(HudPalette.Accent, "1구역 시연 런 결과"));
            }
            Open();
        }

        // 런마다 한 번 영구 프로필에 적립한다(2026-11-25 사용자 결정 "A 정산 창에서"). 프로필을 먼저 저장해 두 번 오르지 않는다.
        // 끝난 런을 저장하기 전에 부른다. 정산 창이 뜨기 전에 꺼도 포인트를 잃지 않는다(2026-11-29 사용자 결정 "A 전투 끝에서 적립").
        private RunDemoMetaProfile SettleMeta()
        {
            RunDemoMetaProfile meta = RunDemoMeta.Load();
            if (!_demo.MetaPaid && RunDemoMeta.Settle(meta, _demo.RunId, _demo.SettlementPoints)) _demo.MarkMetaPaid();
            return meta;
        }

        // 버튼이 흐린 이유를 경고 줄에 보인다(2026-11-25 UI 점검 "막힌 이유는 글로").
        private static string MetaShopWarning(RunDemoMetaProfile meta)
        {
            if (RunDemoMeta.CanBuyHealth(meta) || RunDemoMeta.CanBuyGold(meta)) return null;
            bool allMax = meta.HealthLevel >= RunDemoMeta.MaxHealthLevel && meta.GoldLevel >= RunDemoMeta.MaxGoldLevel;
            return allMax ? "모두 최대 단계입니다" : "포인트가 모자랍니다";
        }

        /// <summary>영구 강화 창(범용 팝업, 2026-11-25 사용자 목업 승인 "A 정산 창에서"). 산 강화는 다음 런부터 적용한다.</summary>
        private void ShowMetaShop(Action back)
        {
            RunDemoMetaProfile meta = RunDemoMeta.Load();
            static string Line(string name, int level, int max, int per, string unit) => level >= max
                ? $"{name} {level}/{max} · 최대 {unit}+{level * per}"
                : $"{name} {level}/{max} · 다음 {unit}+{(level + 1) * per} · {RunDemoMeta.PriceOf(level)}점";
            string body = Line("부하 최대 체력", meta.HealthLevel, RunDemoMeta.MaxHealthLevel, RunDemoMeta.HealthPerLevel, "")
                + "\n" + Line("시작 금화", meta.GoldLevel, RunDemoMeta.MaxGoldLevel, RunDemoMeta.GoldPerLevel, "");
            void Buy(bool health)
            {
                if (RunDemoMeta.TryBuy(RunDemoMeta.Load(), health)) ShowMetaShop(back);
                else PopupController.Show(PopupRequest.Notice("영구 강화", "포인트가 모자라거나 저장하지 못했습니다.", () => ShowMetaShop(back)));
            }
            PopupController.Show(PopupRequest.Choice("영구 강화", body,
                    new[]
                    {
                        new PopupButtonSpec("뒤로", PopupButtonStyle.Secondary, back),
                        new PopupButtonSpec("부하 체력", PopupButtonStyle.Primary, () => Buy(true), RunDemoMeta.CanBuyHealth(meta)),
                        new PopupButtonSpec("시작 금화", PopupButtonStyle.Primary, () => Buy(false), RunDemoMeta.CanBuyGold(meta)),
                    }, back)
                .WithLines($"쌓인 포인트 {meta.Points}", MetaShopWarning(meta))
                .WithAccent(HudPalette.Gain, "다음 런부터 적용"));
        }

        // 지나온 칸만 "도적 승리"처럼 짧게 붙인다. 앞 칸은 이겨야 다음으로 가므로 지금 칸만 결과를 따로 읽는다.
        private void AppendRouteStep(RunDemoRoute.Node node, RunDemoRoute route)
        {
            if (node > route.Current) return;
            string name = node switch
            {
                RunDemoRoute.Node.ThiefDefense => "도적",
                RunDemoRoute.Node.SapperDefense => "공병",
                RunDemoRoute.Node.OutpostRaid => "원정",
                _ => "정예",
            };
            string result = node == RunDemoRoute.Node.OutpostRaid
                ? route.RaidResult switch
                {
                    RunDemoRoute.Result.Victory => "승리",
                    RunDemoRoute.Result.Retreat => "후퇴",
                    _ => "실패",
                }
                : node == route.Current && route.CurrentResult != RunDemoRoute.Result.Victory ? "패배" : "승리";
            if (_text.Length > 0) _text.Append(" → ");
            _text.Append(name).Append(' ').Append(result);
        }

        private void AppendMinions(RunBattleCarryover state, bool alive)
        {
            int start = _text.Length;
            for (int i = 0; i < state.MinionHealth.Length; i++)
            {
                if (state.MinionHealth[i] > 0 != alive) continue;
                RunCombatantSO minion = _demo.Roster[i].Combatant;
                if (_text.Length > start) _text.Append(", ");
                // 줄이 넘쳐도 부하 하나는 한 줄에 둔다("해골 / 방패병"처럼 이름 가운데서 끊겼다).
                _text.Append("<nobr>").Append(minion.DisplayName);
                // 상인에서 들인 다섯째는 같은 이름의 처음 부하와 구별한다(2026-11-16 한 판 점검 7번).
                if (i >= Deployment.Encounter.Minions.Length) _text.Append("(새로 들임)");
                if (alive) _text.Append(' ').Append(state.MinionHealth[i]).Append('/').Append(minion.MaxHealth);
                _text.Append("</nobr>");
            }
            if (_text.Length == start) _text.Append("없음");
        }

        private static string NodeLabel(RunDemoRoute.Node node) => node switch
        {
            RunDemoRoute.Node.ThiefDefense => "도적 침입",
            RunDemoRoute.Node.Merchant => "상인",
            RunDemoRoute.Node.StoryEvent => "사건",
            RunDemoRoute.Node.Rest => "휴식·수리",
            RunDemoRoute.Node.Ambush => "습격",
            RunDemoRoute.Node.SapperDefense => "공병 침입",
            RunDemoRoute.Node.OutpostRaid => "모험가 진지 원정",
            _ => "정예 침입",
        };

        private void RestoreCheckpoint(RunEncounterSO encounter)
        {
            RunDemoSave.Checkpoint checkpoint = RunDemoSave.Load(out _saveBlocked);
            if (checkpoint == null) return;
            // 첫 전투 전에 끈 런: 시드(궁수 순서)와 고른 난이도만 되살린다.
            if (checkpoint.Carryover == null)
            {
                _demo.RestoreFresh(checkpoint);
                return;
            }
            RunBattleCarryover carryover = checkpoint.Carryover;
            // 저장된 구역의 전투 자산으로 방 수를 맞춘다(2026-12-01 구역 순서). 예전 저장은 1구역이다.
            RunEncounterSO sector = RunDemoCampaign.SectorEncounter(encounter, checkpoint.Sector);
            int minions = encounter.Minions.Length + (checkpoint.ExtraMinionKind >= 0 ? 1 : 0);
            if (sector == null || carryover.MinionHealth.Length != minions || carryover.RoomDurability.Length != sector.GridLayout.Length)
            {
                _saveBlocked = true;
                Debug.LogWarning("현재 던전 구성과 다른 시연 저장을 보존합니다.", this);
                return;
            }
            RunDemoRoute route = checkpoint.GetRoute();
            _demo.RestoreSector(checkpoint.Sector);
            _demo.Restore(route, checkpoint);
            if (sector != encounter) _flow = new RunBattleFlow(sector, _memory, _demo.DefenseSettings(1), _demo.DefenseParty(1));
            // 원정 뒤 갈래(2026-11-11)는 원정 칸처럼 공병전 결과 화면 뒤에서 이어진다.
            int number = route.Current switch
            {
                RunDemoRoute.Node.ThiefDefense => 1,
                RunDemoRoute.Node.Merchant or RunDemoRoute.Node.StoryEvent or RunDemoRoute.Node.Rest or RunDemoRoute.Node.Ambush => route.IsSecondBranch ? 2 : 1,
                RunDemoRoute.Node.EliteDefense => 3,
                _ => 2,
            };
            if (route.Current == RunDemoRoute.Node.Ambush)
                _flow.PrepareDemoDefense(number, _demo.AmbushSettings(route.IsSecondBranch), _demo.AmbushParty(route.IsSecondBranch), carryover, _demo.Roster);
            else
                _flow.PrepareDemoDefense(number, _demo.DefenseSettings(number), _demo.DefenseParty(number), carryover, _demo.Roster);
            bool defense = route.Current is RunDemoRoute.Node.ThiefDefense or RunDemoRoute.Node.SapperDefense or RunDemoRoute.Node.EliteDefense
                or RunDemoRoute.Node.Ambush;
            if (!defense || route.CurrentResult != RunDemoRoute.Result.Pending)
                _flow.RestoreDemoResult(route.IsFinished && route.CurrentResult == RunDemoRoute.Result.Defeat
                    ? RunBattleOutcome.Defeat : RunBattleOutcome.Victory);
        }

        // ── 튜토리얼(2026-11-25 사용자 결정: A 단계별 · 도적 2명 15초·30초 · 질 수 없음) ──

        private void PrepareTutorial(RunEncounterSO encounter)
        {
            _demo?.Dispose();
            _raid = null;
            // 시연 캠페인은 명단·설정을 만드는 데만 쓴다. 저장을 읽거나 쓰지 않고, 난이도 창·플레이 기록도 열지 않는다.
            _demo = new RunDemoCampaign(encounter, postRaidBranch: true);
            _tutorial = new RunTutorialProgress();
            RunIntruderEntry[] party = Array.FindAll(_demo.DefenseParty(1), e => e.Combatant != null && e.Combatant.IntruderRole == RunIntruderRole.Thief);
            if (party.Length > 1) party = new[] { party[0] };
            RunBattleSettings settings = _demo.DefenseSettings(1)
                .WithTutorialWaves(RunTutorialProgress.FirstThiefSeconds, RunTutorialProgress.ThiefCount, RunTutorialProgress.ThiefGapSeconds);
            _flow = new RunBattleFlow(encounter, new RunDeploymentMemory(), settings, party, defaultMana: false);
            ShowPreparation(encounter);
        }

        private void ShowTutorialResult()
        {
            static string Line(RunTutorialProgress progress, RunTutorialStep step, string name) =>
                name + " · " + (progress.IsDone(step) ? "해 봄" : HudPalette.Paint("놓침", HudPalette.Warn));
            string body = Line(_tutorial, RunTutorialStep.PowerTrap, "함정 켜기") + "   " + Line(_tutorial, RunTutorialStep.StartBattle, "전투 시작")
                + "\n" + Line(_tutorial, RunTutorialStep.Pause, "멈추기") + "   " + Line(_tutorial, RunTutorialStep.SendToVault, "금고로 보내기")
                + "\n" + Line(_tutorial, RunTutorialStep.Resume, "다시 흐르게") + "   " + Line(_tutorial, RunTutorialStep.FireTrap, "함정 발동")
                + "\n금고에서 훔친 도적을 금고 안에서 잡으면 금화를 되찾습니다.";
            string cost = $"금고 금화 {Battle.VaultGold}";
            PopupController.Show(PopupRequest.Choice("튜토리얼 끝", body,
                    new[]
                    {
                        new PopupButtonSpec("타이틀로", PopupButtonStyle.Secondary, () => UnityEngine.SceneManagement.SceneManager.LoadScene("Start")),
                        new PopupButtonSpec("다시 연습", PopupButtonStyle.Primary,
                            () => RunTutorialEntry.Load(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex)),
                    }, () => { })
                .WithLines(cost, _tutorial.Current == RunTutorialStep.Done ? null : "놓친 조작은 다시 연습에서")
                .WithAccent(HudPalette.Accent, "튜토리얼"));
        }

        private void SaveCheckpoint()
        {
            if (_tutorial != null) return;
            if (_saveBlocked || RunDemoSave.Save(_demo)) return;
            _saveBlocked = true;
            PopupController.Show(PopupRequest.Notice("시연 자동 저장 중단", "기존 저장을 보존했습니다. 이번 진행은 이어하기에 반영되지 않습니다."));
        }

        private void ShowPreparation(RunEncounterSO encounter)
        {
            _trapRoom = -1;
            for (int i = 0; i < Battle.Rooms.Count; i++)
                if (Battle.Rooms[i].Kind == RunRoomKind.Trap) { _trapRoom = i; break; }
            BindTrap();
            _selection = -1;
            _highlighted = new bool[Battle.Rooms.Count];
            _danger = new bool[Battle.Combatants.Count];
            _dangerLabels = new string[_danger.Length];
            _roomNames = new string[Battle.Rooms.Count];
            for (int i = 0; i < _roomNames.Length; i++) _roomNames[i] = RunBattleText.RoomName(Battle.Rooms[i].Kind);
            IsCrisis = false;
            crisisView.ShowCrisis(null);
            crisisView.ClearNotice();
            preparation.Show(IsPreparing);
            crisisView.SetBattleMode(!IsPreparing);
            RunIntruderEntry[] party = _flow.CurrentParty;
            for (int i = 0; i < preparation.PartyCapacity; i++)
            {
                if (i >= party.Length)
                {
                    preparation.SetParty(i, string.Empty);
                    continue;
                }
                RunIntruderEntry entry = party[i];
                RunCombatantSO data = entry.Combatant;
                RunAffinity affinity = entry.OverrideAffinity ? entry.Affinity : data.Affinity;
                // 카드는 "이름 ● → 노리는 곳" 한 줄이다. 큰 기술·상성 이름은 뺐다(2026-11-12 사용자 목업 승인 "준비 화면 양쪽 글").
                preparation.SetParty(i, data.DisplayName + " " + HudPalette.Paint("●", RunVisualPalette.Affinity(affinity)) + " → " + GoalTarget(data));
            }
            RefreshPreparation();
            Prepared?.Invoke();
        }

        /// <summary>마지막 글자에 받침이 있으면 withFinal, 없으면 withoutFinal 조사를 붙인다.</summary>
        private static string Josa(string word, string withFinal, string withoutFinal) => word + Particle(word, withFinal, withoutFinal);

        private static string Particle(string word, string withFinal, string withoutFinal)
        {
            if (string.IsNullOrEmpty(word)) return withoutFinal;
            char last = word[^1];
            bool final = last >= '가' && last <= '힣' && (last - '가') % 28 != 0;
            return final ? withFinal : withoutFinal;
        }

        // 공병이 입구 첫 방을 지나치면 "안쪽"을 붙인다(2026-11-19 사용자 결정 "공병 통과 켜서 적용").
        private string GoalTarget(RunCombatantSO data) => data.IntruderRole == RunIntruderRole.Sapper
                ? (Deployment.Encounter.Settings.SappersPassEntry ? "안쪽 켜진 방" : "켜진 방")
            : data.Goal == RunGoal.Vault ? "금고"
            : data.Goal == RunGoal.Room ? RunBattleText.RoomName(data.GoalRoomKind)
            : "심장";

        public void Select(int index)
        {
            if (!CanPlaceMinion(index)) return;
            _selection = index;
            RefreshPreparation();
            MinionSelected?.Invoke(index);
        }

        private void Drop(int index, Vector2 point) => MinionDropped?.Invoke(index, point);

        public bool Place(int index, int room)
        {
            if (!CanPlaceMinion(index)) return false;
            if (!Deployment.HasRoomFor(index, room))
            {
                Notify(RoomFullNotice(Deployment.RoomLimit));
                return false;
            }
            if (!Deployment.Place(index, room)) return false;
            RefreshPreparation();
            PlacementChanged?.Invoke();
            return true;
        }

        public const string FirstBattleNotice = "첫 판 보호 · 쓰러져도 체력 1로 돌아옴";

        /// <summary>지금 칸이 첫 판 보호(도적전에서 쓰러진 부하는 체력 1로 돌아옴, 2026-11-23)를 받는가.</summary>
        public bool FirstBattleProtected => _demo != null && _demo.ProtectsFirstBattle && _demo.Sector == 1 && _demo.Route.Current == RunDemoRoute.Node.ThiefDefense;

        /// <summary>꽉 찬 방에 놓거나 보낼 때의 한 줄 알림(방 정원, 2026-11-23).</summary>
        public static string RoomFullNotice(int limit) => $"방마다 부하는 {limit}명까지 둡니다";

        private bool CanPlaceMinion(int index) => IsPreparing && index >= 0 && index < Deployment.MinionCount
            && index < Battle.Combatants.Count && Battle.Combatants[index].Side == RunSide.Minion
            && Battle.Combatants[index].IsActive;

        public bool ChangeMana(int room, int amount)
        {
            if (!IsPreparing)
            {
                if (!Battle.SetMana(room, amount)) return false;
                _log?.Event("마력", $"{RoomName(room)} {amount}", Battle.Elapsed);
                return true;
            }
            if (!Deployment.SetMana(room, amount)) return false;
            Battle.SetMana(room, amount);
            RefreshPreparation();
            return true;
        }

        private void Restore()
        {
            if (!_flow.RestorePrevious()) return;
            for (int i = 0; i < Battle.Rooms.Count; i++) Battle.SetMana(i, 0);
            for (int i = 0; i < Battle.Rooms.Count; i++) Battle.SetMana(i, Deployment.ManaAt(i));
            RefreshPreparation();
            PlacementChanged?.Invoke();
        }

        private void RefreshPreparation()
        {
            for (int i = 0; i < Deployment.MinionCount; i++)
            {
                RunCombatantSO data = _demo.Roster[i].Combatant;
                // 쓰러진 부하도 카드를 흐리게 남겨 목록에 틈이 생기지 않고 잃은 것이 보이게 한다(2026-11-10 사용자 목업 승인).
                if (!CanPlaceMinion(i))
                {
                    preparation.SetMinion(i, HudPalette.Paint(data.DisplayName + "\n쓰러짐", HudPalette.TextMuted),
                        HudPalette.TextMuted, false);
                    continue;
                }
                // 자리는 평면도에서 보이므로 카드에는 이름과 체력만 둔다(2026-11-12 사용자 목업 승인).
                // 상인에서 살린 부하는 체력이 가득이라 체력 대신 "지난 판 쓰러짐"을 보인다(2026-11-12 사용자 결정).
                // 글 사건 "심장 → 부하 복귀"는 체력 절반으로 살리므로 체력이 가득일 때만 안내로 바꾼다(2026-11-23).
                string second = _demo.WasRevived(i) && Battle.Combatants[i].Health >= data.MaxHealth ? HudPalette.Paint("지난 판 쓰러짐", HudPalette.Warn)
                    : TintHealth($"체력 {Battle.Combatants[i].Health}/{data.MaxHealth}", Battle.Combatants[i].Health, data.MaxHealth);
                // 층이 둘 이상이면 이름 끝에 놓인 층을 붙인다(2026-12-01 사용자 결정 "이름 끝에 · n층"). 1구역 카드는 그대로다.
                string floor = Battle.FloorCount > 1 && !Battle.IsRaid
                    ? $" · {Deployment.Encounter.GridLayout[Deployment.RoomOf(i)].Floor + 1}층" : string.Empty;
                preparation.SetMinion(i, data.DisplayName + floor + "\n" + second,
                    RunVisualPalette.Affinity(data.Affinity), i == _selection);
            }
            // 카드는 5장이다(상인 새 부하, 2026-11-11). 부하가 넷이면 남는 카드를 숨긴다.
            for (int i = Deployment.MinionCount; i < preparation.MinionCapacity; i++)
                preparation.SetMinion(i, string.Empty, HudPalette.TextMuted, false, false);
            // 조작 안내는 위 제목줄 한 곳에만 둔다(2026-11-10 사용자 목업 승인).
            string detail = string.Empty;
            if (_selection >= 0)
            {
                RunCombatantSO data = _demo.Roster[_selection].Combatant;
                detail = data.DisplayName + $" · 체력 {Battle.Combatants[_selection].Health}/{data.MaxHealth} · 공격 {data.Attack}\n"
                    + (data.Skill != null ? data.Skill.DisplayName + ": " + data.Skill.Description : "큰 기술 없음");
            }
            // 칸 수 안내 줄은 뺐다(2026-11-12 사용자 목업 승인).
            // 튜토리얼은 런의 몇째 침입이 아니라 연습 내용을 적는다(2026-11-25 사용자 "본편 글 바꾸기").
            string heading = _tutorial != null
                ? $"튜토리얼 · 도적 {RunTutorialProgress.ThiefCount}명 · 금화 {Battle.VaultGold}"
                : _demo.Route.Current == RunDemoRoute.Node.Ambush ? $"습격 · 심장 {Battle.HeartHealth} · 금화 {Battle.VaultGold}"
                : _demo.Route.Current == RunDemoRoute.Node.StoryEvent ? $"사건 전투 · 심장 {Battle.HeartHealth} · 금화 {Battle.VaultGold}"
                : $"침입 {EncounterNumber}/{RunBattleFlow.EncounterLimit} · 심장 {Battle.HeartHealth} · 금화 {Battle.VaultGold}";
            preparation.SetSummary($"마력 {Deployment.Capacity - Deployment.ManaInUse} 남음",
                $"{heading}\n{detail}", _memory.HasPrevious);
        }

        public void StartBattle()
        {
            if (!_flow.StartBattle()) return;
            _log?.BattleStarted(NodeLabel(_demo.Route.Current), PlaySetup());
            _monitor = new RunCrisisMonitor(Battle);
            BindTrap();
            preparation.Show(false);
            crisisView.SetBattleMode(true);
            Started?.Invoke();
        }

        public void Advance(float seconds)
        {
            if (IsPreparing || IsResult || IsCrisis || seconds <= 0f) return;
            if (_queuedTrap >= 0)
            {
                _trapCancelled = !Battle.TryActivateTrap(_queuedTrap);
                _queuedTrap = -1;
            }
            if (_raid != null) _raid.Tick(seconds);
            else _flow.Advance(seconds);
            if (IsResult && _tutorial != null)
            {
                // 튜토리얼은 런·저장·기록을 건드리지 않고 해 본 조작만 보인다.
                crisisView.ClearNotice();
                _tutorial.ObserveFinish(Battle);
                ShowTutorialResult();
                return;
            }
            if (IsResult)
            {
                RunDemoRoute.Node finished = _demo.Route.Current;
                if (_raid != null) _demo.ResolveRaid(_raid, _raiders);
                else _demo.ResolveDefense(Battle);
                _log?.BattleEnded(NodeLabel(finished), Battle.Outcome switch
                    {
                        RunBattleOutcome.Victory => "승리",
                        RunBattleOutcome.Retreat => "후퇴",
                        _ => "패배",
                    }, Battle.Elapsed, PlayBattleState());
                // 끝난 전투의 경고(돌진 예고 등)가 결과 화면 위에 남지 않게 한다(2026-11-16 원정 중 작은 표기).
                crisisView.ClearNotice();
                if (_demo.IsRunFinished) SettleMeta();
                SaveCheckpoint();
                // 칸을 끝내면 지도(런이 끝났으면 정산)를 바로 띄운다. 닫아도 결과 띠의 버튼으로 다시 연다.
                OpenNextEncounter();
                return;
            }
            _monitor.Scan();
            bool pauses = false;
            _text.Clear();
            _notice.Clear();
            for (int i = 0; i < _monitor.Events.Count; i++)
            {
                RunCrisis item = _monitor.Events[i];
                // 심장 진입과 공병 폭파 예고만 멈춘다. 나머지는 한 줄 알림만 띄운다(2026-11-12 사용자 "큰 위기만 멈춤").
                if (!StopsBattle(item))
                {
                    if (_notice.Length > 0) _notice.Append('\n');
                    AppendNotice(item);
                    continue;
                }
                pauses = true;
                Highlight(item);
                AppendCrisis(item);
                for (int actor = 0; actor < Battle.Combatants.Count; actor++)
                    if (_monitor.IsEndangered(Battle.Combatants[actor], item))
                    {
                        _danger[actor] = true;
                        int room = Battle.RoomOf(Battle.Combatants[actor]);
                        _dangerLabels[actor] = "위험 · " + (room >= 0 ? _roomNames[room] : "복도");
                    }
            }
            if (_notice.Length > 0)
            {
                bool urgent = false;
                for (int i = 0; i < _monitor.Events.Count; i++) urgent |= IsUrgentNotice(_monitor.Events[i]);
                if (urgent) crisisView.NotifyPinned(_notice.ToString());
                else crisisView.Notify(_notice.ToString());
            }
            if (!pauses) return;
            IsCrisis = true;
            crisisView.ShowCrisis(_text.ToString());
            CrisisStarted?.Invoke();
        }

        // 자동 멈춤은 없앴다. 심장 진입·공병 폭파 예고도 알림만 띄우고, 멈춤은 플레이어가 Space로 한다
        // (2026-11-12 사용자 결정 "자동 멈춤 없애기", 그 전에는 이 둘만 멈췄다).
        private static bool StopsBattle(RunCrisis item) => false;

        // 심장 진입·침투 예고·폭파 예고는 4초 붙박아, 그동안 오는 알림은 아래 줄에 붙인다(2026-11-25 UI 점검).
        // 덮어쓰기만 하던 때 정예전 48판에서 심장·침투 알림 101번 중 35번이 덜 급한 알림에 평균 2.3초 만에 덮였다.
        // 자동 후퇴로 방이 비는 알림(C)도 4초 붙박는다. 바로 오는 예고 알림에 1초 안에 덮였다(2026-11-30 사용자 결정 "Pin alert C").
        private bool IsUrgentNotice(RunCrisis item) => item.Kind is RunCrisisKind.HeartEntered or RunCrisisKind.InfiltrationWarning or RunCrisisKind.RoomLeftEmpty
            || (item.Kind == RunCrisisKind.Telegraph && Battle.Combatants[item.Actor].Telegraph.Kind == RunTelegraphKind.PowderBlast);

        /// <summary>멈춤 카드: 누가 · 어디서 · 무엇을 한 줄(해결 방법 줄은 2026-11-12 사용자 목업 승인으로 뺐다).</summary>
        private void AppendCrisis(RunCrisis item)
        {
            if (_text.Length > 0) _text.Append('\n');
            string room = item.Room >= 0 ? _roomNames[item.Room] : "복도";
            RunCombatant actor = Battle.Combatants[item.Actor];
            _text.Append(actor.Definition.DisplayName).Append(" · ");
            if (item.Kind == RunCrisisKind.HeartEntered) _text.Append("심장 진입");
            else _text.Append(room).Append(" 폭파 ").Append(actor.Telegraph.RemainingSeconds.ToString("0.0")).Append('초');
        }

        /// <summary>멈추지 않는 위기의 한 줄 알림.</summary>
        private void AppendNotice(RunCrisis item)
        {
            string room = item.Room >= 0 ? _roomNames[item.Room] : "복도";
            if (item.Kind == RunCrisisKind.RoomBroken)
            {
                _notice.Append(room).Append(" 고장");
                AppendLostPower(item.Room);
                return;
            }
            RunCombatant actor = Battle.Combatants[item.Actor];
            if (item.Kind == RunCrisisKind.RoomLeftEmpty)
            {
                _notice.Append(actor.Definition.DisplayName).Append(" 후퇴 · ").Append(room).Append(Particle(room, "이", "가")).Append(" 빔");
                return;
            }
            _notice.Append(actor.Definition.DisplayName).Append(" · ");
            switch (item.Kind)
            {
                case RunCrisisKind.LowHealth: _notice.Append("체력 낮음"); break;
                case RunCrisisKind.HeartEntered: _notice.Append("심장 진입"); break;
                case RunCrisisKind.ThiefAtVault: _notice.Append("금고 도착"); break;
                case RunCrisisKind.RoomUnderAttack:
                    _notice.Append(room).Append(" 공격");
                    // 아무도 지키지 않는 방을 치면 덧붙인다(2026-11-30 사용자 결정 "A and B", 시드 15 빈 문 제어실 8.5초). 긴 이름에서 두 줄이 되어 "빈 방"으로 줄였다.
                    if (_raid == null && !HasMinionIn(item.Room)) _notice.Append(" · 빈 방");
                    break;
                case RunCrisisKind.DoorUnderAttack: _notice.Append(room).Append(" 문"); break;
                case RunCrisisKind.InfiltrationWarning: _notice.Append(room).Append("에 곧 침투"); break;
                default:
                    // 알림은 한 번 쓰고 바꾸지 않아 남은 초가 멈춰 보였다. 줄어드는 초는 평면도 예고 표시에 맡긴다(2026-11-19 사용자 결정).
                    _notice.Append(actor.Telegraph.Skill.DisplayName).Append(" 예고");
                    break;
            }
        }

        // 고장 때문에 심장과 끊긴 시설을 덧붙인다(2026-11-30 사용자 결정 "A and B": "문 제어실 고장 · 함정·샘 전력 끊김").
        // 마력이 들어 있던 시설만 센다. 원정 진지에는 시설이 없다.
        private void AppendLostPower(int broken)
        {
            if (_raid != null || broken < 0) return;
            bool first = true;
            for (int i = 0; i < Battle.Rooms.Count; i++)
            {
                RunRoom other = Battle.Rooms[i];
                if (i == broken || !other.HasSystem || other.IsBroken || other.Mana == 0 || Battle.IsConnected(i)) continue;
                _notice.Append(first ? " · " : "·").Append(ShortSystemName(other.Kind));
                first = false;
            }
            if (!first) _notice.Append(" 전력 끊김");
        }

        private static string ShortSystemName(RunRoomKind kind) => kind switch
        {
            RunRoomKind.Trap => "함정",
            RunRoomKind.HealingSpring => "샘",
            _ => RunBattleText.RoomName(kind),
        };

        private bool HasMinionIn(int room)
        {
            foreach (RunCombatant minion in Battle.Combatants)
                if (minion.Side == RunSide.Minion && minion.IsOnField && Battle.RoomOf(minion) == room) return true;
            return false;
        }

        /// <summary>복도의 사격 대상과 일자 돌진도 이어진 방을 강조한다.</summary>
        private void Highlight(RunCrisis item)
        {
            if (item.Room >= 0) _highlighted[item.Room] = true;
            if (item.Kind != RunCrisisKind.Telegraph) return;
            RunTelegraph warning = Battle.Combatants[item.Actor].Telegraph;
            if (warning.Scope == RunTelegraphScope.StraightLine)
                for (int i = 0; i < warning.PathCount; i++)
                {
                    HighlightPosition(warning.PathStart(i));
                    HighlightPosition(warning.PathEnd(i));
                }
            else if (item.Room < 0 && warning.Target != null) HighlightPosition(warning.Target.Position);
        }

        private void HighlightPosition(RunPosition position)
        {
            if (position.IsInRoom) _highlighted[position.Room] = true;
            else if (position.IsAtEntrance) _highlighted[Battle.EntryRoom] = true;
            else
            {
                RunLink link = Battle.Links[position.Link];
                _highlighted[link.From] = true;
                _highlighted[link.To] = true;
            }
        }

        public string DangerLabel(int actor) => IsCrisis && _danger[actor] ? _dangerLabels[actor] : null;

        public void Resume()
        {
            IsCrisis = false;
            Array.Clear(_highlighted, 0, _highlighted.Length);
            Array.Clear(_danger, 0, _danger.Length);
            crisisView.ShowCrisis(null);
        }

        private void BindTrap()
        {
            _queuedTrap = -1;
            _trapCancelled = false;
            if (trapControl != null) trapControl.Bind(Battle, _trapRoom);
        }

        /// <summary>
        /// 보는 층의 함정 방으로 함정 패널을 옮긴다(2026-12-01 사용자 결정 "보는 층 함정만").
        /// 걸어 둔 예약은 예약한 방에 그대로 남아 다음 진행 직전에 판정한다.
        /// </summary>
        public void ShowTrapOnFloor(int floor)
        {
            if (Battle == null) return;
            for (int i = 0; i < Battle.Rooms.Count; i++)
            {
                if (Battle.Rooms[i].Kind != RunRoomKind.Trap || Battle.Rooms[i].Floor != floor) continue;
                if (i == _trapRoom) return;
                _trapRoom = i;
                if (trapControl != null) trapControl.Bind(Battle, _trapRoom);
                return;
            }
        }

        public void RequestTrap()
        {
            if (IsPreparing || IsResult || !Battle.CanActivateTrap(_trapRoom)) return;
            _queuedTrap = _trapRoom;
            _log?.Event("함정", "발동", Battle.Elapsed);
            _trapCancelled = false;
        }

        // ── 플레이 기록 글 ──

        /// <summary>지금 구간 이름. 매 프레임 불리므로 고정 문자열만 돌려준다.</summary>
        private string PlayPhase()
        {
            RunDemoRoute route = _demo.Route;
            if (_raidSelect != null && _raidSelect.IsOpen) return "원정 파견";
            if (_roomUpgrade != null && _roomUpgrade.IsOpen) return "방 강화";
            if (_story != null && _story.IsOpen) return "사건";
            if (_raid != null) return IsResult ? "원정 결과" : "원정";
            if (_demo.IsRunFinished && IsResult) return "정산";
            if (IsPreparing) return route.Current switch
            {
                RunDemoRoute.Node.ThiefDefense => "준비 · 도적 침입",
                RunDemoRoute.Node.SapperDefense => "준비 · 공병 침입",
                RunDemoRoute.Node.Ambush => "준비 · 습격",
                RunDemoRoute.Node.StoryEvent => "준비 · 사건 전투",
                _ => "준비 · 정예 침입",
            };
            if (!IsResult) return route.Current switch
            {
                RunDemoRoute.Node.ThiefDefense => "전투 · 도적 침입",
                RunDemoRoute.Node.SapperDefense => "전투 · 공병 침입",
                RunDemoRoute.Node.Ambush => "전투 · 습격",
                RunDemoRoute.Node.StoryEvent => "전투 · 사건 전투",
                _ => "전투 · 정예 침입",
            };
            if (routeMap != null && routeMap.IsOpen) return "지도";
            if (route.CurrentResult == RunDemoRoute.Result.Pending)
                return route.Current switch
                {
                    RunDemoRoute.Node.Merchant => "상인",
                    RunDemoRoute.Node.StoryEvent => "사건",
                    RunDemoRoute.Node.Rest => "휴식·수리",
                    RunDemoRoute.Node.OutpostRaid => "원정 파견",
                    _ => "결과 화면",
                };
            return !_upkeepDone && PopupController.IsOpen ? "정비" : "결과 화면";
        }

        /// <summary>이어지는 상태 한 줄: 심장·금화·부하 체력·고장 난 방·산 것.</summary>
        private string PlayState()
        {
            RunBattleCarryover state = _demo.Carryover;
            if (state == null) return PlayBattleState();
            _text.Clear().Append("심장 ").Append(state.HeartHealth).Append(" · 금화 ").Append(state.Gold).Append(" · 부하");
            for (int i = 0; i < state.MinionHealth.Length && i < _demo.Roster.Length; i++)
                _text.Append(' ').Append(_demo.Roster[i].Combatant.DisplayName).Append(' ').Append(state.MinionHealth[i]);
            for (int i = 0; i < state.RoomBroken.Length; i++)
                if (state.RoomBroken[i]) _text.Append(" · 고장 ").Append(RunBattleText.RoomName(Deployment.Encounter.GridLayout[i].Kind));
            _text.Append(" · 함정 강화 ").Append(_demo.TrapBonus).Append(" · 추가 마력 ").Append(_demo.ExtraCapacity);
            return _text.ToString();
        }

        /// <summary>지금 전투 화면의 상태 한 줄(원정이면 파견 부하만).</summary>
        private string PlayBattleState()
        {
            RunBattle battle = Battle;
            _text.Clear().Append("심장 ").Append(battle.HeartHealth).Append(" · 금화 ").Append(battle.VaultGold).Append(" · 부하");
            foreach (RunCombatant actor in battle.Combatants)
                if (actor.Side == RunSide.Minion) _text.Append(' ').Append(actor.Definition.DisplayName).Append(' ').Append(Mathf.Max(0, actor.Health));
            int intruders = 0, down = 0;
            foreach (RunCombatant actor in battle.Combatants)
            {
                if (actor.Side != RunSide.Intruder) continue;
                intruders++;
                if (actor.IsDown) down++;
            }
            _text.Append(" · 적 처치 ").Append(down).Append('/').Append(intruders);
            return _text.ToString();
        }

        /// <summary>전투 시작 때의 배치와 마력.</summary>
        private string PlaySetup()
        {
            RunBattle battle = Battle;
            _text.Clear().Append("마력");
            for (int i = 0; i < battle.Rooms.Count; i++)
                if (battle.Rooms[i].Mana > 0) _text.Append(' ').Append(RoomName(i)).Append(' ').Append(battle.Rooms[i].Mana);
            _text.Append(" · 배치");
            foreach (RunCombatant actor in battle.Combatants)
                if (actor.Side == RunSide.Minion && actor.IsActive)
                    _text.Append(' ').Append(actor.Definition.DisplayName).Append('@').Append(battle.RoomOf(actor) >= 0 ? RoomName(battle.RoomOf(actor)) : "복도");
            return _text.ToString();
        }

        public void RefreshDisplay(float seconds)
        {
            crisisView.AdvanceDisplay(seconds);
            if (trapControl != null) trapControl.Render(!IsPreparing && !IsResult, _queuedTrap >= 0 && _queuedTrap == _trapRoom, _trapCancelled);
        }
        public void LayoutCrisis(Camera camera, RunGridView grid) => crisisView.LayoutLinks(camera, grid, _highlighted);

        /// <summary>전투 감시 밖에서 생긴 일을 한 줄 알림으로 띄운다(지금은 입구 첫 방을 비우는 명령).</summary>
        /// <summary>다른 위기 알림에 바로 덮이지 않는 한 줄 알림(입구 첫 방 경고).</summary>
        public void Notify(string text) => crisisView.NotifyPinned(text);
        public void Drag(Vector2 point) => preparation.MoveGhost(point);
        public void EndDrag() => preparation.HideGhost();
    }
}
