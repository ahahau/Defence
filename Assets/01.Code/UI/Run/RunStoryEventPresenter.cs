using System;
using System.Collections.Generic;
using Code.Run;
using Code.UI.Popup;

namespace Code.UI.Run
{
    /// <summary>
    /// 글 사건 창의 판단(2026-12-02 사용자 결정 "글 사건 특별 선택지", 초안 "초안대로", 창 "가 전용 창").
    /// 사건 셋(길 잃은 모험가·무너진 벽 너머·떠돌이 대장장이)의 본문과 선택지를 정한다. 굴 속 거래는 <see cref="RunExchangePresenter"/>가 맡는다.
    /// 특별 선택지는 조건이 맞을 때만 보이고 "[조건]"을 붙여 하늘색으로 그린다. 대가를 낼 수 없는 선택지는 흐리게 두고 이유를 적는다.
    /// 저장과 다음 화면은 세션 컨트롤러가 <see cref="Finished"/>·<see cref="BattleRequested"/>에서 한다.
    /// </summary>
    internal sealed class RunStoryEventPresenter
    {
        private readonly RunStoryEventView _view;
        private readonly List<RunStoryChoice> _shown = new(6);
        private readonly List<int> _targets = new(8);
        private RunDemoCampaign _demo;
        private RunEncounterSO _encounter;
        private RunStoryEvent _story;

        internal RunStoryEventPresenter(RunStoryEventView view)
        {
            _view = view;
            _view.RowClicked += HandleRow;
        }

        /// <summary>선택지를 골라 칸이 끝났다.</summary>
        internal event Action Finished;

        /// <summary>선택지가 끝나기 전에 상태(금화·체력·방)가 바뀌었다. 유물 알림이 뜨기 전에 화면을 맞춘다.</summary>
        internal event Action Changed;

        /// <summary>사건 전투(무너진 벽 너머 · 막고 챙기기)를 골랐다. 준비 화면은 세션 컨트롤러가 연다.</summary>
        internal event Action BattleRequested;

        internal bool IsOpen => _view.IsOpen;

        internal void Show(RunDemoCampaign demo, RunEncounterSO encounter)
        {
            _demo = demo;
            _encounter = encounter;
            _story = demo.CurrentStoryEvent;
            Refresh();
            _view.Open();
        }

        internal void Hide() => _view.Hide();

        private void Refresh()
        {
            _view.SetHeader(Title(_story), Resources(), Body(_story));
            _shown.Clear();
            _shown.AddRange(_demo.StoryChoices(_story));
            bool anySpecial = false;
            for (int i = 0; i < _view.RowCount; i++)
            {
                if (i >= _shown.Count)
                {
                    _view.SetRow(i, string.Empty, string.Empty, false, false);
                    continue;
                }
                RunStoryChoice choice = _shown[i];
                bool special = RunDemoCampaign.IsSpecialStoryChoice(choice);
                anySpecial |= special;
                bool enabled = _demo.CanTakeStory(choice, out string reason);
                string label = special ? $"[{Condition(choice)}] {Label(choice)}" : Label(choice);
                _view.SetRow(i, label, enabled ? Detail(choice) : reason, special, enabled);
            }
            _view.SetFooter(anySpecial ? "하늘색 줄은 지금 던전이라서 열린 선택지입니다." : "하나를 고르면 사건이 끝납니다.");
        }

        private void HandleRow(int index)
        {
            if (index < 0 || index >= _shown.Count) return;
            RunStoryChoice choice = _shown[index];
            if (!_demo.CanTakeStory(choice, out _)) return;
            if (RunDemoCampaign.StoryNeedsMinion(choice))
            {
                ShowTargets(choice, 0);
                return;
            }
            Take(choice, -1);
        }

        // 대장장이 부하 강화: 굴 속 거래처럼 팝업에서 부하를 하나씩 넘겨 고른다.
        private void ShowTargets(RunStoryChoice choice, int ordinal)
        {
            _targets.Clear();
            for (int i = 0; i < _demo.MinionCount; i++)
                if (_demo.IsMinionAlive(i)) _targets.Add(i);
            if (_targets.Count == 0)
            {
                Refresh();
                return;
            }
            ordinal %= _targets.Count;
            int target = _targets[ordinal];
            RunCombatantSO minion = _demo.Minion(target);
            int health = _demo.Carryover.MinionHealth[target];
            int max = minion.MaxHealth;
            int bonus = _demo.Economy.UpgradeHealth;
            string line = $"{minion.DisplayName} · 체력 {health}/{max} → {Math.Min(max + bonus, health + bonus)}/{max + bonus}"
                + $" · 공격 {minion.Attack} → {minion.Attack + _demo.Economy.UpgradeAttack} ({ordinal + 1}/{_targets.Count})";
            PopupController.Show(PopupRequest.Choice($"{Title(_story)} · 부하 강화", $"{line}\n금화 -{RunDemoCampaign.StorySmithPrice}",
                    new[]
                    {
                        new PopupButtonSpec("뒤로", PopupButtonStyle.Secondary, () => { }),
                        new PopupButtonSpec("다른 부하", PopupButtonStyle.Secondary, () => ShowTargets(choice, ordinal + 1), _targets.Count > 1),
                        new PopupButtonSpec("강화", PopupButtonStyle.Primary, () => Take(choice, target)),
                    }, () => { })
                .WithLines(Resources(), null)
                .WithAccent(HudPalette.Warn, null));
        }

        private void Take(RunStoryChoice choice, int target)
        {
            RunDemoRelic before = _demo.Relics;
            if (!_demo.TakeStory(choice, target))
            {
                Refresh();
                return;
            }
            _view.Hide();
            if (RunDemoCampaign.StoryStartsBattle(choice))
            {
                BattleRequested?.Invoke();
                return;
            }
            Changed?.Invoke();
            RunDemoRelic gained = _demo.Relics & ~before;
            if (gained == RunDemoRelic.None)
            {
                Finished?.Invoke();
                return;
            }
            PopupController.Show(PopupRequest.Notice("유물을 얻었습니다",
                    $"{RunMerchantPresenter.RelicName(gained)}\n{RunMerchantPresenter.RelicEffect(gained)}", () => Finished?.Invoke())
                .WithAccent(HudPalette.Gain, "이번 런 동안 유지"));
        }

        // ── 글(초안 2026-12-02 "초안대로") ──

        internal static string Title(RunStoryEvent story) => story switch
        {
            RunStoryEvent.LostAdventurer => "길 잃은 모험가",
            RunStoryEvent.Collapse => "무너진 벽 너머",
            RunStoryEvent.Smith => "떠돌이 대장장이",
            _ => "굴 속 거래",
        };

        /// <summary>지도 칸 설명에 쓰는 한 줄 요약.</summary>
        internal static string Summary(RunStoryEvent story) => story switch
        {
            RunStoryEvent.LostAdventurer => "붙잡힌 모험가를 어떻게 할지 고릅니다",
            RunStoryEvent.Collapse => "드러난 보물 창고 · 파내거나 막거나",
            RunStoryEvent.Smith => "대장장이에게 강화·수리를 맡깁니다",
            _ => "대가를 내고 강화·유물을 얻는 교환",
        };

        private static string Body(RunStoryEvent story) => story switch
        {
            RunStoryEvent.LostAdventurer => "굴에서 헤매던 모험가 하나가 붙잡혀 왔습니다.",
            RunStoryEvent.Collapse => "벽이 무너져 옛 보물 창고가 드러났습니다.\n냄새를 맡은 모험가들이 몰려옵니다.",
            RunStoryEvent.Smith => "망치를 든 드워프가 던전 한쪽에 화로를 차렸습니다.",
            _ => string.Empty,
        };

        private static string Label(RunStoryChoice choice) => choice switch
        {
            RunStoryChoice.Ransom => "몸값 받고 풀어 주기",
            RunStoryChoice.Feed => "부하의 먹이로 쓰기",
            RunStoryChoice.Imprison => "감옥에 가두기",
            RunStoryChoice.StealMemory => "주술로 기억을 빼앗기",
            RunStoryChoice.Dig => "서둘러 파내기",
            RunStoryChoice.Defend => "막고 챙기기",
            RunStoryChoice.Ignore => "그냥 두기",
            RunStoryChoice.TrapHoard => "함정으로 몰아넣기",
            RunStoryChoice.SmithUpgrade => "부하 강화",
            RunStoryChoice.SmithRepair => "방 수리",
            RunStoryChoice.SmithShield => "방패를 손봐 달라기",
            RunStoryChoice.SmithHammer => "망치를 빌려주기",
            _ => "떠나기",
        };

        private static string Condition(RunStoryChoice choice) => choice switch
        {
            RunStoryChoice.Imprison => "굴 감옥",
            RunStoryChoice.StealMemory => RunDemoCampaign.ShamanName,
            RunStoryChoice.TrapHoard => "함정 방 2레벨",
            RunStoryChoice.SmithShield => RunDemoCampaign.ShieldName,
            RunStoryChoice.SmithHammer => "수리 망치",
            _ => string.Empty,
        };

        private string Detail(RunStoryChoice choice) => choice switch
        {
            RunStoryChoice.Ransom => $"금화 +{RunDemoCampaign.StoryRansomGold}",
            RunStoryChoice.Feed => "가장 다친 부하 체력 가득",
            RunStoryChoice.Imprison => $"포로 +1 · 런 끝에 포인트 {RunDemoCampaign.PointsPerPrisoner}",
            RunStoryChoice.StealMemory => "유물 하나",
            RunStoryChoice.Dig => $"금화 +{RunDemoCampaign.StoryDigGold} · 방 하나 내구 절반",
            RunStoryChoice.Defend => $"한 무리와 전투 · 이기면 금화 +{RunDemoCampaign.StoryHoardGold} · 지면 런 끝",
            RunStoryChoice.TrapHoard => $"싸우지 않고 금화 +{RunDemoCampaign.StoryHoardGold}",
            RunStoryChoice.SmithUpgrade => $"금화 -{RunDemoCampaign.StorySmithPrice} · 고른 부하 체력 +{_demo.Economy.UpgradeHealth}·공격 +{_demo.Economy.UpgradeAttack}",
            RunStoryChoice.SmithRepair => $"심장 -{RunDemoCampaign.StorySmithHeartCost} · 방 {_demo.DamagedRoomCount}곳 수리",
            RunStoryChoice.SmithShield => $"{RunDemoCampaign.ShieldName} 무료 강화",
            RunStoryChoice.SmithHammer => $"금화 +{RunDemoCampaign.StoryHammerGold}",
            _ => "아무 일도 없음",
        };

        private string Resources() =>
            $"심장 {_demo.Carryover.HeartHealth}/{_encounter.Settings.HeartHealth} · 금화 {_demo.Carryover.Gold}";
    }
}
