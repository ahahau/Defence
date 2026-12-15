using System.Collections.Generic;
using Code.Habitat;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Code.UI.Habitat
{
    /// <summary>
    /// 설치 창(2026-12-15 사용자 "아래 설명 없애고 이런식으로", 목업 habitat-install-list-20261215 안 가):
    /// 왼쪽은 한 줄짜리 목록, 오른쪽은 고른 줄의 큰 그림 · 값 · 궁합 · 차지하는 칸과 "놓기" 버튼이다.
    /// 시설 · 일꾼 탭은 버섯밭 · 수정 광맥 · 슬라임 · 골렘 · 꽃눈 다섯 줄, 장식 탭은 고른 세트의 장식과 마지막 줄 치우기다.
    /// 잠긴 줄도 눌러 상세를 볼 수 있고 흐리게만 보인다. 놓기는 "놓기" 버튼으로만 시작한다.
    /// </summary>
    public sealed class HabitatInstallView : MonoBehaviour, IEscapeClosable
    {
        private const int RowCount = 6;
        private const int ClearRow = RowCount - 1;
        private const float LockedAlpha = 0.45f;

        [SerializeField] private HabitatPlayController controller;
        [SerializeField] private GameObject root;
        [SerializeField] private TMP_Text title;
        [SerializeField] private UiFrameButton facilityTabButton;
        [SerializeField] private UiFrameButton decorationTabButton;
        [SerializeField, Tooltip("세트 버튼. 기본 · 얼음 · 용암 · 무덤 순서. 장식 탭에서만 보인다.")] private UiFrameButton[] decorationSetButtons;
        [SerializeField, Tooltip("목록 줄 6개. 위에서부터.")] private UiFrameButton[] rows;
        [SerializeField, Tooltip("고른 줄 표시. rows와 같은 순서.")] private GameObject[] rowPicked;
        [SerializeField, Tooltip("잠근 줄을 흐리게 하는 묶음. rows와 같은 순서.")] private CanvasGroup[] rowGroups;
        [SerializeField] private Image[] rowIcons;
        [SerializeField] private TMP_Text[] rowKinds;
        [SerializeField] private TMP_Text[] rowNames;
        [SerializeField] private TMP_Text[] rowCosts;
        [SerializeField] private TMP_Text[] rowNotes;
        [SerializeField] private Image detailIcon;
        [SerializeField] private TMP_Text detailName;
        [SerializeField] private TMP_Text detailCost;
        [SerializeField] private TMP_Text detailText;
        [SerializeField] private TMP_Text detailSize;
        [SerializeField] private TMP_Text detailState;
        [SerializeField] private UiFrameButton placeButton;
        [SerializeField, Tooltip("버섯밭 · 수정 광맥 · 슬라임 · 골렘 · 꽃눈 순서.")] private Sprite[] facilityIcons;
        [SerializeField, Tooltip("장식 아이콘. HabitatDecorationKind 번호 순서.")] private Sprite[] decorationIcons;
        [SerializeField] private Sprite clearIcon;
        [SerializeField] private UiFrameButton closeButton;
        [SerializeField] private UiFrameButton bottomCloseButton;

        private readonly bool[] _rowOpen = new bool[RowCount];
        private readonly List<UnityAction> _rowActions = new List<UnityAction>();
        private readonly List<UnityAction> _setActions = new List<UnityAction>();
        private bool _showDecorations;
        private int _decorationSet;
        private int _selected = -1;
        private int _shownKey = int.MinValue;
        private int _shownMixKey = int.MinValue;

        public bool IsOpen => controller != null && controller.Window == HabitatSideWindow.Install;

        public void Close() => controller.CloseWindow();

        /// <summary>안내 단계에서 고를 목록 또는 확정 버튼. 실행할 수 없는 행동은 강조하지 않는다.</summary>
        public RectTransform TutorialTarget(int step)
        {
            if (!IsOpen || (step != 0 && step != 3 && step != 6 && step != 10)) return null;
            if (step == 10 && !_showDecorations) return (RectTransform)decorationTabButton.transform;
            if (step != 10 && _showDecorations) return (RectTransform)facilityTabButton.transform;
            int row = step == 3 || step == 6 ? 2 : step == 10 ? 0 : controller.World.Map.NodeTile(controller.SelectedNode) == HabitatTile.Grass ? 0 : 1;
            if (!_rowOpen[row]) return null;
            if (_selected != row) return (RectTransform)rows[row].transform;
            return placeButton.Button.interactable ? (RectTransform)placeButton.transform : null;
        }

        private void OnEnable()
        {
            closeButton.Button.onClick.AddListener(Close);
            bottomCloseButton.Button.onClick.AddListener(Close);
            facilityTabButton.Button.onClick.AddListener(ShowFacilities);
            decorationTabButton.Button.onClick.AddListener(ShowDecorations);
            placeButton.Button.onClick.AddListener(PlaceSelected);
            _rowActions.Clear();
            for (int i = 0; i < rows.Length; i++)
            {
                int row = i;
                UnityAction action = () => Select(row);
                _rowActions.Add(action);
                rows[i].Button.onClick.AddListener(action);
            }

            _setActions.Clear();
            for (int i = 0; decorationSetButtons != null && i < decorationSetButtons.Length; i++)
            {
                int set = i;
                UnityAction action = () => PickSet(set);
                _setActions.Add(action);
                decorationSetButtons[i].Button.onClick.AddListener(action);
            }
        }

        private void OnDisable()
        {
            if (closeButton != null) closeButton.Button.onClick.RemoveListener(Close);
            if (bottomCloseButton != null) bottomCloseButton.Button.onClick.RemoveListener(Close);
            if (facilityTabButton != null) facilityTabButton.Button.onClick.RemoveListener(ShowFacilities);
            if (decorationTabButton != null) decorationTabButton.Button.onClick.RemoveListener(ShowDecorations);
            if (placeButton != null) placeButton.Button.onClick.RemoveListener(PlaceSelected);
            for (int i = 0; rows != null && i < rows.Length && i < _rowActions.Count; i++)
            {
                if (rows[i] != null) rows[i].Button.onClick.RemoveListener(_rowActions[i]);
            }

            for (int i = 0; decorationSetButtons != null && i < decorationSetButtons.Length && i < _setActions.Count; i++)
            {
                if (decorationSetButtons[i] != null) decorationSetButtons[i].Button.onClick.RemoveListener(_setActions[i]);
            }

            _rowActions.Clear();
            _setActions.Clear();
        }

        private void Update()
        {
            bool open = IsOpen && !controller.SettingsOpen && controller.SelectedNode >= 0;
            if (root.activeSelf != open) root.SetActive(open);
            if (!open)
            {
                // 다시 열면 첫 열린 줄을 고른다.
                _shownKey = int.MinValue;
                _selected = -1;
                return;
            }

            HabitatWorld world = controller.World;
            int node = controller.SelectedNode;
            int openSets = OpenSetMask(world);
            if ((openSets & (1 << _decorationSet)) == 0) _decorationSet = 0;
            int facilityCost = world.Settings.FacilityCost;
            int hireCost = HabitatWorkerRules.HireCost(world.Settings, world.State.HiredCount);
            int flags = (HasOpenFacility(world, node) ? 1 : 0) + (world.State.GolemUnlocked ? 2 : 0) + (world.State.FlowerUnlocked ? 4 : 0) + (_showDecorations ? 8 : 0);
            int key = ((((node * 16 + flags) * 16 + openSets) * 4 + _decorationSet) * 8 + _selected + 1) * 4096 + (facilityCost * 31 + hireCost) % 4096;
            // 시설 상세의 전투 비율은 시설 · 일꾼 배정이 바뀌면 다시 쓴다.
            int mixKey = HabitatGuestMix.Of(world.Settings, world.State).Key;
            if (mixKey != _shownMixKey)
            {
                _shownMixKey = mixKey;
                _shownKey = int.MinValue;
            }
            if (key == _shownKey) return;
            _shownKey = key;

            title.SetText("설치 · " + HabitatNodeNames.Name(world.Map, node));
            facilityTabButton.SetSelected(!_showDecorations);
            decorationTabButton.SetSelected(_showDecorations);
            SyncSetButtons(world, openSets);
            if (_showDecorations) SyncDecorationRows(world);
            else SyncFacilityRows(world, node, facilityCost, hireCost);

            if (_selected < 0 || !rows[_selected].gameObject.activeSelf) _selected = FirstRow();
            for (int i = 0; i < rows.Length; i++)
            {
                if (rowPicked[i].activeSelf != (i == _selected)) rowPicked[i].SetActive(i == _selected);
            }

            SyncDetail(world, node);
        }

        private void SyncFacilityRows(HabitatWorld world, int node, int facilityCost, int hireCost)
        {
            HabitatTile zone = world.Map.NodeTile(node);
            bool plant = zone == HabitatTile.Grass;
            bool ore = zone == HabitatTile.Stone;
            bool seat = HasOpenFacility(world, node);
            bool golemOpen = world.State.GolemUnlocked;
            bool flowerOpen = world.State.FlowerUnlocked;
            // 줄 끝 글은 못 놓을 때의 이유만 짧게 쓴다(2026-12-15 사용자 "시설 옆에 붙음 이런거 없애줘" → "막힐 때만 짧게").
            string seatNote = seat ? string.Empty : "빈 자리 없음";
            SetRow(0, facilityIcons[0], "시설", "버섯밭", facilityCost, plant ? string.Empty : "버섯 굴에만", plant);
            SetRow(1, facilityIcons[1], "시설", "수정 광맥", facilityCost, ore ? string.Empty : "수정 동굴에만", ore);
            SetRow(2, facilityIcons[2], "일꾼", "슬라임", hireCost, seatNote, seat);
            // 골렘 · 꽃눈은 맞는 시설이 생기면 열린다(2026-12-10 사용자).
            SetRow(3, facilityIcons[3], "일꾼", "골렘", hireCost, !golemOpen ? "수정 광맥 필요" : seatNote, seat && golemOpen);
            SetRow(4, facilityIcons[4], "일꾼", "꽃눈", hireCost, !flowerOpen ? "버섯밭 필요" : seatNote, seat && flowerOpen);
            HideRow(ClearRow);
        }

        // 고른 세트의 장식이 앞 줄부터 들고, 마지막 줄은 치우기다. 빈 줄은 자리만 남긴다.
        private void SyncDecorationRows(HabitatWorld world)
        {
            IReadOnlyList<HabitatDecorationKind> kinds = HabitatDecorationRules.Kinds(_decorationSet);
            string setName = HabitatNodeNames.DecorationSetName(_decorationSet);
            for (int row = 0; row < ClearRow; row++)
            {
                if (row >= kinds.Count)
                {
                    HideRow(row);
                    continue;
                }

                HabitatDecorationKind kind = kinds[row];
                SetRow(row, DecorationIcon(kind), setName, HabitatNodeNames.DecorationName(kind), HabitatCommands.DecorationCost(world.Settings, kind), string.Empty, true);
            }

            SetRow(ClearRow, clearIcon, string.Empty, "치우기", -1, string.Empty, true);
        }

        private void SyncDetail(HabitatWorld world, int node)
        {
            bool open = _selected >= 0 && _rowOpen[_selected];
            detailIcon.sprite = rowIcons[_selected].sprite;
            detailIcon.enabled = detailIcon.sprite != null;
            detailName.SetText(rowNames[_selected].text);
            detailState.SetText(rowNotes[_selected].text);
            detailState.color = HudPalette.HabitatPeach;
            placeButton.SetInteractable(open);
            placeButton.SetLabel(_showDecorations && _selected == ClearRow ? "치우기" : "놓기");
            if (_showDecorations)
            {
                bool clear = _selected == ClearRow;
                detailCost.SetText(clear ? "마력 0" : "마력 " + rowCosts[_selected].text);
                detailText.SetText(string.Empty);
                detailSize.SetText(clear ? "환불 없음" : "1칸");
                return;
            }

            detailCost.SetText("마력 " + rowCosts[_selected].text);
            // 상세는 이름 · 마력 · 숫자만 둔다(문장 설명 없음).
            if (_selected <= 1)
            {
                // 일꾼 없는 시설은 전투 표를 늘리지 않아 전투 손님 비율이 내려간다(개선 기획 5장).
                HabitatGuestMix table = HabitatGuestMix.Count(world.State.Facilities, world.State.Workers);
                HabitatGuestPolicy policy = world.State.GuestPolicy;
                float weight = world.Settings.GuestPolicyWeight;
                table.Weighted(policy, weight).Percents(out _, out _, out int before);
                table.WithFacility(_selected == 0 ? HabitatFacilityKind.Plant : HabitatFacilityKind.Ore).Weighted(policy, weight).Percents(out _, out _, out int after);
                detailText.SetText("전투 손님\n{0}% → {1}%", (float)before, (float)after);
                detailSize.SetText("{0} × {0}칸", HabitatGridRules.FacilitySize);
                return;
            }

            HabitatWorkerKind kind = _selected == 3 ? HabitatWorkerKind.Golem : _selected == 4 ? HabitatWorkerKind.Flower : HabitatWorkerKind.Slime;
            detailText.SetText(StrengthText(world.Settings, kind));
            detailSize.SetText("시설마다 {0}명", world.Settings.WorkersPerFacility);
        }

        private void SyncSetButtons(HabitatWorld world, int openSets)
        {
            for (int set = 0; set < decorationSetButtons.Length; set++)
            {
                UiFrameButton button = decorationSetButtons[set];
                button.SetVisible(_showDecorations);
                if (!_showDecorations) continue;

                bool setOpen = (openSets & (1 << set)) != 0;
                button.SetInteractable(setOpen);
                button.SetSelected(set == _decorationSet);
                button.SetLabel(setOpen ? HabitatNodeNames.DecorationSetName(set) : $"등급 {HabitatDecorationRules.SetGrade(world.Settings, set)}");
            }
        }

        // cost가 음수면 값 칸을 비운다.
        private void SetRow(int row, Sprite icon, string kind, string label, int cost, string note, bool open)
        {
            rows[row].SetVisible(true);
            _rowOpen[row] = open;
            rowGroups[row].alpha = open ? 1f : LockedAlpha;
            rowIcons[row].sprite = icon;
            rowIcons[row].enabled = icon != null;
            rowKinds[row].SetText(kind);
            rowNames[row].SetText(label);
            rowCosts[row].SetText(cost < 0 ? string.Empty : HabitatNumberText.Group(cost));
            rowNotes[row].SetText(note);
            rowNotes[row].color = HudPalette.HabitatPeach;
        }

        private void HideRow(int row)
        {
            _rowOpen[row] = false;
            rows[row].SetVisible(false);
        }

        private int FirstRow()
        {
            for (int i = 0; i < rows.Length; i++)
            {
                if (rows[i].gameObject.activeSelf && _rowOpen[i]) return i;
            }

            return 0;
        }

        private Sprite DecorationIcon(HabitatDecorationKind kind)
        {
            int index = (int)kind;
            return decorationIcons != null && index < decorationIcons.Length ? decorationIcons[index] : null;
        }

        private static int OpenSetMask(HabitatWorld world)
        {
            int mask = 0;
            for (int set = 0; set < HabitatDecorationRules.SetCount; set++)
            {
                if (HabitatDecorationRules.IsSetOpen(world.Settings, world.Grade, set)) mask |= 1 << set;
            }

            return mask;
        }

        // 레벨 1로 들였을 때 두 시설에서의 실제 힘. 맞는 시설을 먼저 쓰고, 같으면 한 줄로 쓴다(2026-12-15 사용자 "실제 힘").
        private static string StrengthText(HabitatSettings settings, HabitatWorkerKind kind)
        {
            HabitatWorker fresh = new HabitatWorker { Kind = kind, Level = 1 };
            HabitatFacilityKind good = HabitatWorkerRules.GoodFacility(kind);
            HabitatFacilityKind other = good == HabitatFacilityKind.Ore ? HabitatFacilityKind.Plant : HabitatFacilityKind.Ore;
            int goodPower = HabitatWorkerRules.Strength(settings, fresh, good);
            int otherPower = HabitatWorkerRules.Strength(settings, fresh, other);
            if (goodPower == otherPower) return $"어디서나 힘 {goodPower}";
            return $"{HabitatNodeNames.FacilityName(good)} 힘 {goodPower}\n{HabitatNodeNames.FacilityName(other)} 힘 {otherPower}";
        }

        // 그 노드에 일꾼 자리(3명)가 남은 시설이 하나라도 있는가(R10).
        private static bool HasOpenFacility(HabitatWorld world, int node)
        {
            foreach (HabitatFacility facility in world.State.Facilities)
            {
                if (world.Map.NodeOf(facility.Cell) != node) continue;
                if (HabitatWorkerRules.CountAssigned(world.State.Workers, facility.Id) < world.Settings.WorkersPerFacility) return true;
            }

            return false;
        }

        private void ShowFacilities() => SwitchTab(false);
        private void ShowDecorations() => SwitchTab(true);

        private void SwitchTab(bool decorations)
        {
            if (_showDecorations == decorations) return;
            _showDecorations = decorations;
            _selected = -1;
        }

        private void PickSet(int set)
        {
            _decorationSet = set;
            _selected = -1;
        }

        private void Select(int row) => _selected = row;

        private void PlaceSelected()
        {
            if (_selected < 0 || !_rowOpen[_selected]) return;
            if (_showDecorations)
            {
                if (_selected == ClearRow)
                {
                    controller.BeginClearDecoration();
                    return;
                }

                IReadOnlyList<HabitatDecorationKind> kinds = HabitatDecorationRules.Kinds(_decorationSet);
                if (_selected < kinds.Count) controller.BeginPlaceDecoration(kinds[_selected]);
                return;
            }

            switch (_selected)
            {
                case 0: controller.BeginPlace(HabitatFacilityKind.Plant); break;
                case 1: controller.BeginPlace(HabitatFacilityKind.Ore); break;
                case 2: controller.BeginHireSlime(HabitatWorkerKind.Slime); break;
                case 3: controller.BeginHireSlime(HabitatWorkerKind.Golem); break;
                case 4: controller.BeginHireSlime(HabitatWorkerKind.Flower); break;
            }
        }
    }
}
