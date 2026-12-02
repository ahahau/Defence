using System;
using TMPro;
using UnityEngine;

namespace Code.UI.Run
{
    /// <summary>
    /// 방 강화 창(2026-12-02 사용자 목업 "다 · 가"): 올릴 수 있는 방을 한 줄씩 늘어놓고, 줄을 골라 [올리기]로 레벨을 올린다.
    /// 그리기와 클릭 중계만 한다. 어떤 방을 고를 수 있는지와 문구는 <see cref="RunRoomUpgradePresenter"/>가 정한다.
    /// </summary>
    public class RunRoomUpgradeView : MonoBehaviour, IEscapeClosable
    {
        [SerializeField] private GameObject root;
        [SerializeField] private TMP_Text gold;
        [SerializeField] private UiFrameButton[] rows = Array.Empty<UiFrameButton>();
        [SerializeField] private TMP_Text[] details = Array.Empty<TMP_Text>();
        [SerializeField] private TMP_Text footer;
        [SerializeField] private UiFrameButton closeButton;
        [SerializeField] private UiFrameButton upgradeButton;

        private UnityEngine.Events.UnityAction[] _rowClicks;
        private UnityEngine.Events.UnityAction _close;
        private UnityEngine.Events.UnityAction _upgrade;

        public event Action<int> RowClicked;
        public event Action CloseClicked;
        public event Action UpgradeClicked;

        public bool IsOpen => root != null && root.activeSelf;
        public int RowCount => rows.Length;

        // 창만 닫고 정비로 돌아간다.
        bool IEscapeClosable.IsOpen => IsOpen;
        void IEscapeClosable.Close() => CloseClicked?.Invoke();

        private void OnEnable()
        {
            EnsureRuntimeState();
            for (int i = 0; i < rows.Length; i++) rows[i].Button.onClick.AddListener(_rowClicks[i]);
            closeButton?.Button.onClick.AddListener(_close);
            upgradeButton?.Button.onClick.AddListener(_upgrade);
        }

        private void OnDisable()
        {
            if (_rowClicks == null) return;
            for (int i = 0; i < rows.Length && i < _rowClicks.Length; i++) rows[i].Button.onClick.RemoveListener(_rowClicks[i]);
            closeButton?.Button.onClick.RemoveListener(_close);
            upgradeButton?.Button.onClick.RemoveListener(_upgrade);
        }

        private void EnsureRuntimeState()
        {
            _close ??= () => CloseClicked?.Invoke();
            _upgrade ??= () => UpgradeClicked?.Invoke();
            if (_rowClicks != null && _rowClicks.Length == rows.Length) return;
            _rowClicks = new UnityEngine.Events.UnityAction[rows.Length];
            for (int i = 0; i < rows.Length; i++)
            {
                int index = i;
                _rowClicks[i] = () => RowClicked?.Invoke(index);
            }
        }

        public void Open()
        {
            if (root != null) root.SetActive(true);
        }

        public void Hide()
        {
            if (root != null) root.SetActive(false);
        }

        public void SetGold(string text) => gold?.SetText(text);

        /// <summary>줄 하나. 이름이 비면 줄을 숨긴다. 최대 레벨 줄은 고를 수 있지만 흐리게 둔다.</summary>
        public void SetRow(int index, string title, string detail, bool selected, bool dimmed)
        {
            if (index >= rows.Length) return;
            UiFrameButton row = rows[index];
            bool shown = !string.IsNullOrEmpty(title);
            if (row.gameObject.activeSelf != shown) row.gameObject.SetActive(shown);
            if (!shown) return;
            row.SetLabel(title);
            row.SetSelected(selected);
            row.SetLabelColor(dimmed ? HudPalette.TextDim : HudPalette.Text);
            if (index < details.Length)
            {
                details[index].SetText(detail);
                details[index].color = dimmed ? HudPalette.TextDim : HudPalette.TextBody;
            }
        }

        public void SetFooter(string text, string upgradeLabel, bool canUpgrade)
        {
            footer?.SetText(text);
            if (upgradeButton == null) return;
            upgradeButton.SetLabel(upgradeLabel);
            upgradeButton.SetInteractable(canUpgrade);
        }
    }
}
