using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Code.UI
{
    /// <summary>
    /// 타이틀 버튼 하나의 모양(2026-12-15 사용자 "타이틀만 버튼 바꿔" → "안 가 · 둥근 석판").
    /// 둥근 어두운 석판에 얇은 테두리를 두고, 마우스가 오르거나 고르면 바탕이 밝아지고 테두리가 금색이 되며 왼쪽에 ▶가 뜬다.
    /// 첫 버튼(새로하기)은 늘 금 테두리다. 잠긴 버튼은 바뀌지 않는다. 글자 색은 건드리지 않는다(이어하기 잠김 표시는 TitleMenuActions).
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class TitleMenuButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        [SerializeField, Tooltip("석판 바탕.")]
        private Image fill;

        [SerializeField, Tooltip("테두리.")]
        private Image line;

        [SerializeField, Tooltip("고른 버튼 왼쪽에 뜨는 ▶.")]
        private Image arrow;

        [SerializeField, Tooltip("늘 금 테두리로 두는 첫 버튼인가.")]
        private bool primary;

        private Button _button;
        private bool _hovered;
        private bool _selected;

        private void Awake()
        {
            _button = GetComponent<Button>();
        }

        private void OnEnable()
        {
            if (_button == null) _button = GetComponent<Button>();
            _hovered = false;
            _selected = false;
            Apply();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _hovered = true;
            Apply();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _hovered = false;
            Apply();
        }

        public void OnSelect(BaseEventData eventData)
        {
            _selected = true;
            Apply();
        }

        public void OnDeselect(BaseEventData eventData)
        {
            _selected = false;
            Apply();
        }

        private void Apply()
        {
            bool live = _button == null || _button.IsInteractable();
            bool lit = live && (_hovered || _selected);
            if (fill != null) fill.color = lit ? HudPalette.Chip : HudPalette.Surface;
            if (line != null) line.color = lit || (primary && live) ? HudPalette.BorderAccent : HudPalette.BorderQuiet;
            if (arrow != null) arrow.enabled = lit;
        }
    }
}
