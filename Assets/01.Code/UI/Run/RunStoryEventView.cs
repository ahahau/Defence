using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Code.UI.Run
{
    /// <summary>
    /// 글 사건 창(2026-12-02 사용자 결정 "가 전용 창"): 제목·본문 아래에 선택지 줄을 늘어놓는다. 줄을 누르면 그 선택지를 고른다.
    /// 닫기 버튼이 없다(떠나기도 줄 하나다). 그래서 ESC로 닫히지 않는다.
    /// 그리기와 클릭 중계만 한다. 어떤 선택지를 보일지와 문구는 <see cref="RunStoryEventPresenter"/>가 정한다.
    /// </summary>
    public class RunStoryEventView : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text resources;
        [SerializeField] private TMP_Text body;
        [SerializeField] private UiFrameButton[] rows = Array.Empty<UiFrameButton>();
        [SerializeField] private TMP_Text[] details = Array.Empty<TMP_Text>();
        [SerializeField, Tooltip("특별 선택지 줄 왼쪽의 하늘색 띠.")]
        private Image[] markers = Array.Empty<Image>();
        [SerializeField] private TMP_Text footer;

        private UnityEngine.Events.UnityAction[] _rowClicks;

        public event Action<int> RowClicked;

        public bool IsOpen => root != null && root.activeSelf;
        public int RowCount => rows.Length;

        private void OnEnable()
        {
            EnsureRuntimeState();
            for (int i = 0; i < rows.Length; i++) rows[i].Button.onClick.AddListener(_rowClicks[i]);
        }

        private void OnDisable()
        {
            if (_rowClicks == null) return;
            for (int i = 0; i < rows.Length && i < _rowClicks.Length; i++) rows[i].Button.onClick.RemoveListener(_rowClicks[i]);
        }

        private void EnsureRuntimeState()
        {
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

        public void SetHeader(string titleText, string resourceText, string bodyText)
        {
            title?.SetText(titleText);
            resources?.SetText(resourceText);
            body?.SetText(bodyText);
        }

        /// <summary>선택지 줄 하나. 이름이 비면 줄을 숨긴다. 막힌 줄은 흐리게 두고 누를 수 없다.</summary>
        public void SetRow(int index, string label, string detail, bool special, bool enabled)
        {
            if (index >= rows.Length) return;
            UiFrameButton row = rows[index];
            bool shown = !string.IsNullOrEmpty(label);
            if (row.gameObject.activeSelf != shown) row.gameObject.SetActive(shown);
            if (!shown) return;
            row.SetLabel(label);
            row.SetInteractable(enabled);
            row.SetLabelColor(enabled ? HudPalette.Text : HudPalette.TextDim);
            if (index < details.Length)
            {
                details[index].SetText(detail);
                details[index].color = !enabled ? HudPalette.TextDim : special ? HudPalette.Info : HudPalette.TextBody;
            }
            if (index < markers.Length && markers[index] != null && markers[index].gameObject.activeSelf != special)
                markers[index].gameObject.SetActive(special);
        }

        public void SetFooter(string text) => footer?.SetText(text);
    }
}
