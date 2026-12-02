using System;
using System.Collections.Generic;
using System.Text;
using Code.Run;

namespace Code.UI.Run
{
    /// <summary>
    /// 방 강화 창의 판단(2026-12-02 사용자 결정 "방 레벨"): 올릴 수 있는 방 목록, 고른 줄, 효과·값 문구.
    /// 올리면 <see cref="Upgraded"/>, 닫으면 <see cref="Closed"/>를 알린다. 저장과 정비 창으로 돌아가기는 세션 컨트롤러가 한다.
    /// </summary>
    internal sealed class RunRoomUpgradePresenter
    {
        private readonly RunRoomUpgradeView _view;
        private readonly List<int> _rooms = new();
        private readonly StringBuilder _text = new();
        private RunDemoCampaign _demo;
        private RunEncounterSO _encounter;
        private int _selected;

        internal RunRoomUpgradePresenter(RunRoomUpgradeView view)
        {
            _view = view;
            _view.RowClicked += HandleRow;
            _view.CloseClicked += HandleClose;
            _view.UpgradeClicked += HandleUpgrade;
        }

        /// <summary>방 하나를 올렸다(금화를 냈다).</summary>
        internal event Action Upgraded;

        internal event Action Closed;

        internal bool IsOpen => _view.IsOpen;

        internal void Show(RunDemoCampaign demo, RunEncounterSO encounter)
        {
            _demo = demo;
            _encounter = encounter;
            _rooms.Clear();
            for (int i = 0; i < encounter.GridLayout.Length; i++)
                if (demo.IsUpgradableRoom(i)) _rooms.Add(i);
            _selected = 0;
            // 처음에는 올릴 수 있는 첫 방을 고른다.
            for (int i = 0; i < _rooms.Count; i++)
                if (CanUpgrade(_rooms[i])) { _selected = i; break; }
            Refresh();
            _view.Open();
        }

        internal void Hide() => _view.Hide();

        private bool CanUpgrade(int room) => _demo.RoomLevel(room) < RunRoom.MaxLevel && _demo.Carryover.Gold >= _demo.UpgradePriceOf(room);

        private void Refresh()
        {
            _view.SetGold($"금화 {_demo.Carryover.Gold}");
            for (int i = 0; i < _view.RowCount; i++)
            {
                if (i >= _rooms.Count)
                {
                    _view.SetRow(i, string.Empty, string.Empty, false, false);
                    continue;
                }
                int room = _rooms[i];
                int level = _demo.RoomLevel(room);
                bool max = level >= RunRoom.MaxLevel;
                _text.Clear().Append(RoomName(room)).Append(" Lv").Append(level);
                if (!max) _text.Append(" → ").Append(level + 1);
                string title = _text.ToString();
                _text.Clear();
                if (max) _text.Append("최대 레벨");
                else _text.Append(EffectName(_encounter.GridLayout[room].Kind)).Append(" · 금화 ").Append(_demo.UpgradePriceOf(room));
                _view.SetRow(i, title, _text.ToString(), i == _selected, max);
            }
            if (_rooms.Count == 0)
            {
                _view.SetFooter("올릴 수 있는 방이 없습니다.", "올리기", false);
                return;
            }
            int chosen = _rooms[_selected];
            string name = RoomName(chosen);
            if (_demo.RoomLevel(chosen) >= RunRoom.MaxLevel)
                _view.SetFooter($"{name} · 최대 레벨", $"{name} 올리기", false);
            else if (_demo.Carryover.Gold < _demo.UpgradePriceOf(chosen))
                _view.SetFooter(HudPalette.Paint($"금화가 {_demo.UpgradePriceOf(chosen) - _demo.Carryover.Gold} 모자랍니다.", HudPalette.Loss), $"{name} 올리기", false);
            else
                _view.SetFooter($"{EffectName(_encounter.GridLayout[chosen].Kind)} · 다음 전투부터", $"{name} 올리기", true);
        }

        // 2구역처럼 같은 방이 층마다 있으면 층을 붙인다.
        private string RoomName(int room)
        {
            RunRoomLayout layout = _encounter.GridLayout[room];
            string name = RunBattleText.RoomName(layout.Kind);
            bool twoFloors = Array.Exists(_encounter.GridLayout, other => other.Floor != layout.Floor);
            return twoFloors ? $"{name} · {layout.Floor + 1}층" : name;
        }

        /// <summary>레벨 하나당 효과(<see cref="RunBattle"/>의 방 레벨 상수와 같은 값).</summary>
        internal static string EffectName(RunRoomKind kind) => kind switch
        {
            RunRoomKind.Trap => $"함정 피해 +{RunBattle.TrapDamagePerLevel}",
            RunRoomKind.HealingSpring => $"샘 회복 +{RunBattle.SpringHealPerLevel}",
            RunRoomKind.DoorControl => $"문 내구 +{(int)(RunBattle.DoorDurabilityPerLevel * 100f)}%",
            RunRoomKind.MagicBarrier => $"재충전 -{RunBattle.BarrierRechargePerLevel:0}초",
            RunRoomKind.Prison => "감옥 정원 +1",
            RunRoomKind.Teleporter => "원정 인원 +1",
            _ => "효과 없음",
        };

        private void HandleRow(int index)
        {
            if (index < 0 || index >= _rooms.Count) return;
            _selected = index;
            Refresh();
        }

        private void HandleUpgrade()
        {
            if (_rooms.Count == 0 || !_demo.TryUpgradeRoom(_rooms[_selected])) return;
            Upgraded?.Invoke();
            Refresh();
        }

        private void HandleClose()
        {
            _view.Hide();
            Closed?.Invoke();
        }
    }
}
