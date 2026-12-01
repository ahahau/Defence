using System;
using TMPro;
using UnityEngine;

namespace Code.UI.Run
{
    /// <summary>
    /// 단면도 방 하나 위에 붙는 정보 띠(이름·상태·내구·마력 구슬)와 아래쪽 적 행동 예고.
    /// 값은 디렉터가 정해 넘기고, 구슬 클릭만 밖으로 알린다.
    /// </summary>
    public class RunRoomPanel : MonoBehaviour
    {
        [SerializeField] private RectTransform header;
        [SerializeField] private RectTransform footer;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text status;
        [SerializeField] private UnityEngine.UI.Image durabilityFill;
        [SerializeField] private UnityEngine.UI.Image[] manaPips = Array.Empty<UnityEngine.UI.Image>();
        [SerializeField] private UnityEngine.UI.Button[] manaButtons = Array.Empty<UnityEngine.UI.Button>();
        [SerializeField] private TMP_Text intent;

        private UnityEngine.Events.UnityAction[] _pipActions;
        private readonly Vector3[] _corners = new Vector3[4];

        /// <summary>구슬 번호(0부터). 디렉터가 마력을 바꾼다.</summary>
        public event Action<int> PipClicked;

        public RectTransform Header => header;
        public RectTransform Footer => footer;

        /// <summary>보이는 마력 구슬을 모두 감싼 화면 픽셀 사각형(첫 판 안내용). 구슬이 없으면 false.</summary>
        public bool TryGetManaScreenRect(out Rect rect)
        {
            rect = default;
            bool any = false;
            Vector3[] corners = _corners;
            for (int i = 0; i < manaButtons.Length; i++)
            {
                if (manaButtons[i] == null || !manaButtons[i].gameObject.activeInHierarchy) continue;
                ((RectTransform)manaButtons[i].transform).GetWorldCorners(corners);
                Rect pip = Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
                rect = any ? Rect.MinMaxRect(Mathf.Min(rect.xMin, pip.xMin), Mathf.Min(rect.yMin, pip.yMin),
                    Mathf.Max(rect.xMax, pip.xMax), Mathf.Max(rect.yMax, pip.yMax)) : pip;
                any = true;
            }
            return any;
        }

        private void OnEnable()
        {
            EnsureRuntimeState();
            for (int i = 0; i < manaButtons.Length; i++)
                if (manaButtons[i] != null)
                    manaButtons[i].onClick.AddListener(_pipActions[i]);
        }

        private void OnDisable()
        {
            if (_pipActions == null) return;
            for (int i = 0; i < manaButtons.Length; i++)
                if (manaButtons[i] != null)
                    manaButtons[i].onClick.RemoveListener(_pipActions[i]);
        }

        private void EnsureRuntimeState()
        {
            if (_pipActions != null && _pipActions.Length == manaButtons.Length) return;
            _pipActions = new UnityEngine.Events.UnityAction[manaButtons.Length];
            for (int i = 0; i < manaButtons.Length; i++)
            {
                int pip = i;
                _pipActions[i] = () => PipClicked?.Invoke(pip);
            }
        }

        // 방벽의 켜졌지만 아직 차지 않은 칸은 찬 칸(하늘색)과 구별되게 마력 색을 흐리게 한다(2026-12-01 사용자 승인).
        private static readonly Color UnchargedMana = new(HudPalette.Magic.r, HudPalette.Magic.g, HudPalette.Magic.b, 0.45f);

        /// <summary>
        /// 방 정보를 그린다. maxMana만큼 구슬을 보이고 mana만큼 채운다.
        /// charged가 0 이상이면 마법 방벽이다: 찬 칸은 하늘색, 나머지 켜진 칸은 흐린 마력 색이다(2026-12-01 사용자 결정 "글 + 점 색").
        /// </summary>
        public void Show(string titleText, string statusText, Color statusColor, float durability, bool showDurability,
            int mana, int maxMana, int charged = -1)
        {
            if (title != null) title.text = titleText;
            if (status != null)
            {
                status.text = statusText;
                status.color = statusColor;
            }
            if (durabilityFill != null)
            {
                durabilityFill.transform.parent.gameObject.SetActive(showDurability);
                durabilityFill.fillAmount = durability;
                durabilityFill.color = durability >= 1f ? HudPalette.Gain : durability <= 0f ? HudPalette.Danger : HudPalette.Warn;
            }
            for (int i = 0; i < manaPips.Length; i++)
            {
                if (manaPips[i] == null) continue;
                manaPips[i].gameObject.SetActive(i < maxMana);
                manaPips[i].color = i >= mana ? HudPalette.Track
                    : charged < 0 ? HudPalette.Magic
                    : i < charged ? HudPalette.Info : UnchargedMana;
            }
        }

        public void ShowIntent(string text)
        {
            if (intent != null)
                intent.text = text;
        }
    }
}
