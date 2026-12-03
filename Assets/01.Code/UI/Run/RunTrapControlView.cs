using System;
using System.Globalization;
using Code.Run;
using TMPro;
using UnityEngine;

namespace Code.UI.Run
{
    /// <summary>수동 함정의 준비 상태와 발동 버튼. 충전·피해 판정은 전투가 맡는다.</summary>
    public class RunTrapControlView : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        [SerializeField] private TMP_Text status;
        [SerializeField] private TMP_Text seconds;
        [SerializeField] private TMP_Text damage;
        [SerializeField] private UnityEngine.UI.Image charge;
        [SerializeField] private UiFrameButton activateButton;
        private UnityEngine.Events.UnityAction _activate;
        private RunBattle _battle;
        private int _room = -1;
        private string[] _tenths;
        private int _shownTenth = -1;
        private int _shownDamage = -1;
        private int _shownState = -1;
        public event Action Activated;

        /// <summary>함정 방 옆에 붙여 놓을 패널(전투 화면이 매 배치 때 옮긴다).</summary>
        public RectTransform Panel => root != null ? (RectTransform)root.transform : null;

        /// <summary>첫 판 안내가 가리킬 발동 버튼.</summary>
        public RectTransform ActivateRect => activateButton != null ? (RectTransform)activateButton.transform : null;

        private void OnEnable()
        {
            _activate ??= () => Activated?.Invoke();
            if (activateButton != null) activateButton.Button.onClick.AddListener(_activate);
        }

        private void OnDisable()
        {
            if (activateButton != null && _activate != null) activateButton.Button.onClick.RemoveListener(_activate);
        }

        public void Bind(RunBattle battle, int room)
        {
            _battle = battle;
            _room = room;
            int count = Mathf.CeilToInt(battle.Settings.TrapCooldownSeconds * 10f) + 1;
            _tenths = new string[count];
            for (int i = 0; i < count; i++) _tenths[i] = (i * 0.1f).ToString("0.0", CultureInfo.InvariantCulture) + "초";
            _shownState = _shownDamage = _shownTenth = -1;
        }

        public void Render(bool visible, bool queued, bool cancelled)
        {
            visible &= _battle != null && _room >= 0;
            if (root.activeSelf != visible) root.SetActive(visible);
            if (!visible) return;
            RunRoom room = _battle.Rooms[_room];
            bool ready = _battle.CanActivateTrap(_room);
            int state = queued ? 0 : cancelled ? 1 : room.IsBroken ? 2 : !_battle.IsConnected(_room) ? 3
                : room.Mana == 0 ? 4 : room.TrapCooldown > 0.0005f ? 5 : ready ? 6 : 7;
            if (_shownState != state)
            {
                _shownState = state;
                // 상태는 짧은 말 하나만 쓴다(2026-11-12 사용자 목업 승인 "전투 중 고정 글" 줄이기).
                status.SetText(state switch
                {
                    0 => "예약됨",
                    1 => "예약 취소",
                    2 => "고장",
                    3 => "연결 끊김",
                    4 => "꺼짐",
                    5 => "충전 중",
                    6 => "준비 완료",
                    _ => "준비 완료 · 적 없음",
                });
                activateButton.SetLabel(queued ? "발동 예약됨" : "함정 발동");
            }
            // 버튼만 잠그면 글자가 밝게 남아 눌릴 것처럼 보인다. 다른 버튼처럼 글자까지 흐린다.
            activateButton.SetInteractable(ready && !queued);
            // 고장·꺼짐·연결 끊김이면 충전이 멈춘 것이라 막대를 비우고 초 글도 지운다(가득 찬 막대가 준비된 것처럼 보였다, 2026-11-16 한 판 점검 6번).
            bool halted = room.IsBroken || room.Mana == 0 || !_battle.IsConnected(_room);
            int tenth = halted ? -2 : Mathf.Clamp(Mathf.CeilToInt(room.TrapCooldown * 10f), 0, _tenths.Length - 1);
            if (tenth != _shownTenth) { _shownTenth = tenth; seconds.SetText(halted ? string.Empty : _tenths[tenth]); }
            int value = _battle.TrapDamage(_room);
            int stage = _battle.TrapStage(_room);
            // 다 찬 뒤에도 모으면 단계가 올라 피해가 커진다(2026-11-10 사용자 결정). 피해만 보이면 기다려서 커지는지,
            // 다 쌓였는지 알 수 없어 단계를 함께 적는다(2026-11-25 사용자 결정 C, 2026-11-12 목업의 "피해만"을 바꿈).
            int shown = value * 10 + stage;
            if (shown != _shownDamage)
            {
                _shownDamage = shown;
                // 예고는 마지막 단계에서만 끊긴다(2026-12-01). 예고가 없을 때도 늘 적어 규칙을 미리 알린다(2026-12-03 사용자 결정).
                if (stage >= _battle.Settings.TrapMaxStages) damage.SetText("피해 {0} · {1}단계 · 예고 끊음", (float)value, (float)stage);
                else damage.SetText("피해 {0} · {1}단계", (float)value, (float)stage);
            }
            float duration = _battle.Settings.TrapCooldownSeconds;
            charge.fillAmount = halted ? 0f : duration > 0f ? Mathf.Clamp01(1f - room.TrapCooldown / duration) : 1f;
        }
    }
}
