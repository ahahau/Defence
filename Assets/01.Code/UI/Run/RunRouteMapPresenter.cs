using System.Text;
using Code.Run;
using UnityEngine;

namespace Code.UI.Run
{
    /// <summary>
    /// 시연 지도의 칸 상태와 설명 문구를 정해 <see cref="RunRouteMapView"/>에 넘긴다.
    /// 칸 0~5는 <see cref="RunDemoRoute.Node"/> 순서(도적·상인·글 사건·공병·원정·정예), 6·7은 원정 뒤 갈래(상인·글 사건)다
    /// (2026-11-11 사용자 결정 "원정 뒤에도 갈래"). 8·9는 두 갈래의 휴식·수리 칸이다(2026-12-02 사용자 결정 "두 갈래 모두 셋째 칸").
    /// </summary>
    internal sealed class RunRouteMapPresenter
    {
        private const int NodeCount = 10;
        private const int SecondMerchant = 6;
        private const int SecondEvent = 7;
        private const int FirstRest = 8;
        private const int SecondRest = 9;

        private readonly RunRouteMapView _view;
        private readonly StringBuilder _text = new();
        private RunDemoRoute _route;
        private RunDemoCampaign _demo;
        private RunEncounterSO _encounter;
        private int _selected = -1;

        internal RunRouteMapPresenter(RunRouteMapView view) => _view = view;

        /// <summary>고른 칸이 지금 들어갈 수 있는 칸이면 그 칸.</summary>
        internal RunDemoRoute.Node? SelectedEnterable => _route != null && _selected >= 0 && (CanEnter(_selected) || IsSectorStart(_selected)) ? NodeOf(_selected) : null;

        /// <summary>고른 칸이 새 구역의 첫 칸(이미 들어와 있는 도적 침입)이라 준비 화면만 열면 된다(2026-12-01 구역 순서).</summary>
        internal bool SelectedSectorStart => _route != null && _selected >= 0 && IsSectorStart(_selected);

        /// <summary>고른 칸이 정예 칸이고 지금 정예 궁수 목표를 고를 수 있다(2026-11-30 사용자 결정 "B map node").</summary>
        internal bool SelectedArcherChoice => _route != null && _selected >= 0 && NodeOf(_selected) == RunDemoRoute.Node.EliteDefense
            && _demo.CanChooseEliteArcherTarget;

        /// <summary>고른 칸을 그대로 두고 지도 글만 다시 그린다(정예 궁수 목표를 고른 뒤).</summary>
        internal void Redraw()
        {
            if (_route == null) return;
            _view.SetResources(Resources());
            Refresh();
        }

        internal void Show(RunDemoRoute route, RunDemoCampaign demo, RunEncounterSO encounter)
        {
            _route = route;
            _demo = demo;
            _encounter = encounter;
            _selected = SlotOfCurrent();
            for (int i = 0; i < NodeCount; i++)
                if (CanEnter(i))
                {
                    _selected = i;
                    break;
                }
            // 지도 제목에 지금 구역을 적는다(2026-12-01 사용자 결정 "지도 제목에 2구역").
            _view.SetTitle($"{_demo.Sector}구역 지도");
            _view.SetResources(Resources());
            Refresh();
            _view.Open();
        }

        internal void Select(int index)
        {
            if (_route == null || index < 0 || index >= NodeCount || (IsSecond(index) && !_route.PostRaidBranch)) return;
            _selected = index;
            Refresh();
        }

        private void Refresh()
        {
            for (int i = 0; i < NodeCount; i++)
            {
                bool shown = !IsSecond(i) || _route.PostRaidBranch;
                _view.SetNodeVisible(i, shown);
                if (!shown) continue;
                RunRouteNodeState state = StateOf(i);
                _view.SetNode(i, Name(NodeOf(i)), StateLabel(i, state), state, i == _selected);
            }
            RunDemoRoute.Node chosen = NodeOf(_selected);
            bool sectorStart = IsSectorStart(_selected);
            string go = sectorStart ? Name(chosen) + " 준비하기" : CanEnter(_selected) ? Name(chosen) + " 들어가기" : SelectedArcherChoice ? "궁수 목표 정하기" : null;
            _view.SetDetail(Name(chosen), Kind(chosen), Body(chosen), go);
        }

        // ── 칸 번호 ↔ 지도 칸 ──

        private static bool IsSecond(int slot) => slot is SecondMerchant or SecondEvent or SecondRest;

        // 자리의 본래 칸. 습격으로 바뀐 자리도 여기서는 본래 칸이다.
        private static RunDemoRoute.Node BaseNodeOf(int slot) => slot switch
        {
            SecondMerchant => RunDemoRoute.Node.Merchant,
            SecondEvent => RunDemoRoute.Node.StoryEvent,
            FirstRest or SecondRest => RunDemoRoute.Node.Rest,
            _ => (RunDemoRoute.Node)slot,
        };

        // 수배 2단계 이상 갈래에서 바뀐 자리는 습격 칸이다(2026-12-02 사용자 결정 "수배도 칸 바꾸기"). 새 자리를 만들지 않고 이름만 바꾼다.
        private RunDemoRoute.Node NodeOf(int slot)
        {
            RunDemoRoute.Node node = BaseNodeOf(slot);
            if (!RunDemoRoute.IsVisitNode(node) || _demo == null) return node;
            bool second = IsSecond(slot);
            return _demo.HasAmbush(second) && _demo.AmbushReplaces(second) == node ? RunDemoRoute.Node.Ambush : node;
        }

        private bool IsBranch(int slot) => RunDemoRoute.IsBranchNode(NodeOf(slot));

        // 같은 상인·글 사건이라도 원정 전 칸과 원정 뒤 칸을 가른다.
        private bool CanEnter(int slot) => _demo.CanEnterNode(NodeOf(slot)) && (!IsBranch(slot) || IsSecond(slot) == (_route.RaidResult != RunDemoRoute.Result.Pending));

        // 습격 칸이 놓인 자리(바뀐 본래 칸의 자리).
        private int SlotOfAmbush(bool second) => (_demo.AmbushReplaces(second), second) switch
        {
            (RunDemoRoute.Node.Merchant, false) => (int)RunDemoRoute.Node.Merchant,
            (RunDemoRoute.Node.StoryEvent, false) => (int)RunDemoRoute.Node.StoryEvent,
            (_, false) => FirstRest,
            (RunDemoRoute.Node.Merchant, true) => SecondMerchant,
            (RunDemoRoute.Node.StoryEvent, true) => SecondEvent,
            _ => SecondRest,
        };

        // 구역을 넘긴 직후: 둘째 구역부터 지도는 도적 침입 칸에 들어와 있고 아직 싸우지 않았다.
        private bool IsSectorStart(int slot) => _demo.Sector > 1 && slot == (int)RunDemoRoute.Node.ThiefDefense
            && _route.Current == RunDemoRoute.Node.ThiefDefense && _route.CurrentResult == RunDemoRoute.Result.Pending;

        private int SlotOfCurrent()
        {
            if (_route.Current == RunDemoRoute.Node.Ambush) return SlotOfAmbush(_route.IsSecondBranch);
            if (!_route.IsSecondBranch) return _route.Current == RunDemoRoute.Node.Rest ? FirstRest : (int)_route.Current;
            return _route.Current switch
            {
                RunDemoRoute.Node.Merchant => SecondMerchant,
                RunDemoRoute.Node.Rest => SecondRest,
                _ => SecondEvent,
            };
        }

        private static int Column(int slot) => slot switch
        {
            0 => 0,
            1 or 2 or FirstRest => 1,
            3 => 2,
            4 => 3,
            SecondMerchant or SecondEvent or SecondRest => 4,
            _ => 5,
        };

        private RunRouteNodeState StateOf(int slot)
        {
            if (CanEnter(slot)) return RunRouteNodeState.Open;
            int current = SlotOfCurrent();
            if (slot == current)
                return _route.CurrentResult == RunDemoRoute.Result.Pending ? RunRouteNodeState.Open : RunRouteNodeState.Done;
            int column = Column(slot);
            int currentColumn = Column(current);
            if (IsBranch(slot) && column <= currentColumn)
            {
                RunDemoRoute.Node? chosen = IsSecond(slot) ? _route.SecondBranch : _route.ChosenBranch;
                return chosen == NodeOf(slot) ? RunRouteNodeState.Done : RunRouteNodeState.Skipped;
            }
            return column < currentColumn ? RunRouteNodeState.Done : RunRouteNodeState.Locked;
        }

        private string StateLabel(int slot, RunRouteNodeState state) => state switch
        {
            RunRouteNodeState.Open => slot == SlotOfCurrent() ? "진행 중" : "고를 수 있음",
            RunRouteNodeState.Skipped => "지나침",
            RunRouteNodeState.Done => ResultLabel(slot),
            _ => NodeOf(slot) switch
            {
                RunDemoRoute.Node.Merchant or RunDemoRoute.Node.StoryEvent or RunDemoRoute.Node.Rest => "들르기",
                RunDemoRoute.Node.OutpostRaid => "원정",
                _ => "방어",
            },
        };

        private string ResultLabel(int slot)
        {
            RunDemoRoute.Node node = NodeOf(slot);
            RunDemoRoute.Result result = slot == SlotOfCurrent() ? _route.CurrentResult
                : node == RunDemoRoute.Node.OutpostRaid ? _route.RaidResult
                : IsBranch(slot) ? (node == RunDemoRoute.Node.Ambush ? RunDemoRoute.Result.Victory : RunDemoRoute.Result.Completed)
                : RunDemoRoute.Result.Victory;
            return result switch
            {
                RunDemoRoute.Result.Victory => "승리",
                RunDemoRoute.Result.Defeat => "패배",
                RunDemoRoute.Result.Retreat => "후퇴",
                _ => "다녀옴",
            };
        }

        // ── 글 ──

        internal static string Name(RunDemoRoute.Node node) => node switch
        {
            RunDemoRoute.Node.ThiefDefense => "도적 침입",
            RunDemoRoute.Node.Merchant => "상인",
            RunDemoRoute.Node.StoryEvent => "사건",
            RunDemoRoute.Node.Rest => "휴식·수리",
            RunDemoRoute.Node.Ambush => "습격",
            RunDemoRoute.Node.SapperDefense => "공병 침입",
            RunDemoRoute.Node.OutpostRaid => "진지 원정",
            _ => "정예 침입",
        };

        private static string Kind(RunDemoRoute.Node node) => node switch
        {
            RunDemoRoute.Node.Merchant or RunDemoRoute.Node.StoryEvent or RunDemoRoute.Node.Rest => "들르는 칸 · 전투 없음",
            RunDemoRoute.Node.Ambush => "방어 칸 · 습격",
            RunDemoRoute.Node.OutpostRaid => "공격 칸 · 원정",
            _ => "방어 칸 · 침입",
        };

        private string Body(RunDemoRoute.Node node)
        {
            _text.Clear();
            // 칸 설명은 오는 적과 핵심 한 줄만 둔다(2026-11-12 사용자 목업 승인 "전투 뒤 창" 글 줄이기).
            switch (node)
            {
                case RunDemoRoute.Node.ThiefDefense:
                    AppendParty(1).Append(_demo.DefenseSettings(1).ThiefGoldLostOutsideVault
                        ? "\n도적이 금고 금화를 노립니다. 금고 안에서 잡아야 되찾습니다." : "\n도적이 금고 금화를 노립니다.");
                    if (_demo.ProtectsFirstBattle && _demo.Sector == 1) _text.Append('\n').Append(RunSessionController.FirstBattleNotice);
                    break;
                case RunDemoRoute.Node.Merchant:
                    _text.Append("한 번 들를 때 ").Append(_demo.Economy.MerchantPurchaseLimit).Append("개까지 삽니다.");
                    if (_demo.Carryover != null) _text.Append(" · 지금 금화 ").Append(_demo.Carryover.Gold);
                    break;
                case RunDemoRoute.Node.StoryEvent:
                    // 글 사건 묶음(2026-12-02): 이 갈래에 나올 사건을 미리 보인다.
                    RunStoryEvent story = _demo.StoryEventFor(IsSecond(_selected));
                    if (story != RunStoryEvent.Exchange)
                    {
                        _text.Append(RunStoryEventPresenter.Title(story)).Append(" · ").Append(RunStoryEventPresenter.Summary(story));
                        if (story == RunStoryEvent.Collapse) _text.Append("\n막기를 고르면 한 무리와 싸웁니다. 지면 런이 끝납니다.");
                        break;
                    }
                    _text.Append("굴 속 거래 · 대가를 내고 강화나 유물을 얻습니다.");
                    break;
                case RunDemoRoute.Node.Ambush:
                    AppendAmbush(IsSecond(_selected));
                    break;
                case RunDemoRoute.Node.Rest:
                    _text.Append("둘 중 하나를 고릅니다.\n휴식 · 살아 있는 부하 체력 가득 / 수리 · 심장·방 내구 가득, 고장 수리");
                    if (_demo.Carryover != null)
                        _text.Append("\n지금 부상 ").Append(_demo.HurtMinionCount).Append("명 · 심장 ").Append(_demo.Carryover.HeartHealth)
                            .Append('/').Append(_encounter.Settings.HeartHealth).Append(" · 손상된 방 ").Append(_demo.DamagedRoomCount).Append("곳");
                    break;
                case RunDemoRoute.Node.SapperDefense:
                    AppendParty(2).Append(_demo.DefenseSettings(2).SappersPassEntry
                        ? "\n공병이 입구를 지나쳐 안쪽의 켜진 방을 폭파합니다." : "\n공병이 켜진 방을 폭파합니다.");
                    break;
                case RunDemoRoute.Node.OutpostRaid:
                    _text.Append("부하 최대 ").Append(_demo.RaidCapacity).Append("명 · 진지 대장 처치\n지키는 적 · ").Append(_demo.RaidDefenders);
                    break;
                default:
                    AppendParty(3).Append("\n마지막 침입 · 마력 용량 ").Append(_demo.DefenseSettings(3).StartingManaCapacity);
                    if (_demo.EliteArcherTarget != RunDemoCampaign.NoEliteArcherTarget) _text.Append(" · 궁수 목표 고름");
                    if (_demo.UseHeartInfiltration) _text.Append("\n마지막 무리의 정예 방패병은 심장 방에 파고듭니다.");
                    break;
            }
            return _text.ToString();
        }

        // 습격 칸: 오는 적(도적전 파티 한 무리, 수배 강화)과 무엇 대신인지·보상 한 줄(2026-12-02 사용자 결정 "수배도 칸 바꾸기").
        private void AppendAmbush(bool second)
        {
            RunIntruderEntry[] party = _demo.AmbushParty(second);
            _text.Append("오는 적 · ");
            for (int i = 0; i < party.Length; i++)
            {
                if (i > 0) _text.Append(" → ");
                _text.Append(party[i].Combatant.DisplayName);
                if (party[i].Combatant.Goal == RunGoal.Room)
                    _text.Append('(').Append(RunBattleText.RoomName(party[i].Combatant.GoalRoomKind)).Append(')');
            }
            int stage = _demo.BranchWantedStage(second);
            _text.Append(" · 한 무리 · 수배 체력 +").Append(Mathf.RoundToInt(stage * RunDemoCampaign.WantedHealthBonusPerStage * 100f))
                .Append("%·금화 +").Append(stage * RunDemoCampaign.WantedKillGoldPerStage);
            _text.Append("\n수배 ").Append(stage).Append("단계 · ").Append(Name(_demo.AmbushReplaces(second))).Append(" 대신 습격 · 처치 금화만");
        }

        private StringBuilder AppendParty(int number)
        {
            RunIntruderEntry[] party = _demo.DefenseParty(number);
            _text.Append("오는 적 · ");
            for (int i = 0; i < party.Length; i++)
            {
                if (i > 0) _text.Append(" → ");
                _text.Append(party[i].Combatant.DisplayName);
                // 방을 노리는 적은 노리는 방을 붙인다. 궁수 목표가 런마다 섞여 지도에서 미리 읽게 한다(2026-11-23).
                if (party[i].Combatant.Goal == RunGoal.Room)
                    _text.Append('(').Append(RunBattleText.RoomName(party[i].Combatant.GoalRoomKind)).Append(')');
            }
            int waves = _demo.DefenseWavesFor(number);
            if (waves > 1) _text.Append(" · ").Append(waves).Append("무리");
            // 수배 단계 강화는 설명칸 줄 수(3줄)를 지키려고 오는 적 줄 끝에 붙인다(2026-12-02 사용자 결정 "지도 자원 줄에 글").
            int stage = _demo.WantedStageFor(number);
            if (stage > 0)
                _text.Append(" · 수배 체력 +").Append(Mathf.RoundToInt(stage * RunDemoCampaign.WantedHealthBonusPerStage * 100f))
                    .Append("%·금화 +").Append(stage * RunDemoCampaign.WantedKillGoldPerStage);
            return _text;
        }

        // 위 줄: 심장·금화·부하, 가진 유물(2026-11-11 목업 "구역 지도 + 가진 유물", 칩 대신 글).
        private string Resources()
        {
            RunBattleCarryover state = _demo.Carryover;
            if (state == null) return string.Empty;
            int alive = 0;
            for (int i = 0; i < state.MinionHealth.Length; i++)
                if (state.MinionHealth[i] > 0) alive++;
            _text.Clear().Append(RunSessionController.DifficultyName(_demo.Difficulty)).Append(" · 심장 ").Append(state.HeartHealth).Append('/').Append(_encounter.Settings.HeartHealth)
                .Append(" · 금화 ").Append(state.Gold).Append(" · 부하 ").Append(alive).Append('/').Append(state.MinionHealth.Length)
                .Append(" · 수배 ").Append(_demo.Wanted).Append(" (").Append(_demo.WantedStage).Append("단계)")
                .Append(" · 유물 ");
            int start = _text.Length;
            foreach (RunDemoRelic relic in RunDemoCampaign.AllRelics)
            {
                if (!_demo.Has(relic)) continue;
                if (_text.Length > start) _text.Append(", ");
                _text.Append(HudPalette.Paint(RunMerchantPresenter.RelicName(relic), HudPalette.Accent));
            }
            if (_text.Length == start) _text.Append("없음");
            return _text.ToString();
        }
    }
}
