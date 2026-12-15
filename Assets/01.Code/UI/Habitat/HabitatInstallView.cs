using System.Collections.Generic;
using Code.Habitat;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Code.UI.Habitat
{
    /// <summary>
    /// 설치 패널(R9 · R10, 목업 habitat-mockup6-install-panel): 위 줄 버섯밭 · 수정 광맥, 아래 줄 슬라임 · 골렘 · 꽃눈(2026-12-10 사용자 "두 줄").
    /// 이 노드에 못 두거나 아직 열리지 않은 카드는 어둡게 잠근다.
    /// 카드를 고르면 패널을 닫고 칸 그리드 모드로 들어간다.
    /// 장식 탭(2026-12-10 사용자 "설치 창에 '장식' 탭"): 세트 줄(기본 · 얼음 · 용암 · 무덤, 2026-12-14 "가: 세트 줄") 아래 2줄 × 3칸.
    /// 고른 세트의 장식이 앞 칸부터 들고 마지막 칸은 치우기다. 등급 문턱에 못 닿은 세트 버튼은 "등급 n"으로 잠근다.
    /// </summary>
    public sealed class HabitatInstallView : MonoBehaviour, IEscapeClosable
    {
        private const int PlantCard = 0;
        private const int OreCard = 1;
        private const int SlimeCard = 2;
        private const int GolemCard = 3;
        private const int FlowerCard = 4;

        [SerializeField] private HabitatPlayController controller;
        [SerializeField] private GameObject root;
        [SerializeField] private TMP_Text title;
        [SerializeField, Tooltip("버섯밭 · 수정 광맥 · 슬라임 · 골렘 · 꽃눈 순서.")] private UiFrameButton[] cards;
        [SerializeField, Tooltip("카드 값 글자. cards와 같은 순서.")] private TMP_Text[] costs;
        [SerializeField, Tooltip("카드 아래 설명 글자. cards와 같은 순서.")] private TMP_Text[] notes;
        [SerializeField, Tooltip("카드를 잠글 때 흐리게 하는 묶음. cards와 같은 순서.")] private CanvasGroup[] cardGroups;
        [SerializeField] private GameObject facilityTab;
        [SerializeField] private GameObject decorationTab;
        [SerializeField] private UiFrameButton facilityTabButton;
        [SerializeField] private UiFrameButton decorationTabButton;
        [SerializeField, Tooltip("장식 카드 칸 6개. 고른 세트의 장식이 앞부터 들고 마지막은 치우기.")] private UiFrameButton[] decorationCards;
        [SerializeField, Tooltip("장식 카드 값 글자. decorationCards와 같은 순서.")] private TMP_Text[] decorationCosts;
        [SerializeField, Tooltip("장식 카드 이름 글자. decorationCards와 같은 순서.")] private TMP_Text[] decorationLabels;
        [SerializeField, Tooltip("장식 카드 아이콘. decorationCards와 같은 순서.")] private Image[] decorationCardIcons;
        [SerializeField, Tooltip("세트 버튼. 기본 · 얼음 · 용암 · 무덤 순서.")] private UiFrameButton[] decorationSetButtons;
        [SerializeField, Tooltip("장식 아이콘. HabitatDecorationKind 번호 순서.")] private Sprite[] decorationIcons;
        [SerializeField] private UiFrameButton closeButton;
        [SerializeField] private UiFrameButton bottomCloseButton;

        private int _shownKey = int.MinValue;
        private bool _showDecorations;
        private int _decorationSet;
        private int _shownDecorationKey = int.MinValue;
        private readonly List<UnityEngine.Events.UnityAction> _setActions = new List<UnityEngine.Events.UnityAction>();

        public bool IsOpen => controller != null && controller.Window == HabitatSideWindow.Install;

        public void Close() => controller.CloseWindow();

        private void OnEnable()
        {
            cards[PlantCard].Button.onClick.AddListener(PickPlant);
            cards[OreCard].Button.onClick.AddListener(PickOre);
            cards[SlimeCard].Button.onClick.AddListener(PickSlime);
            cards[GolemCard].Button.onClick.AddListener(PickGolem);
            cards[FlowerCard].Button.onClick.AddListener(PickFlower);
            closeButton.Button.onClick.AddListener(Close);
            bottomCloseButton.Button.onClick.AddListener(Close);
            facilityTabButton.Button.onClick.AddListener(ShowFacilities);
            decorationTabButton.Button.onClick.AddListener(ShowDecorations);
            for (int i = 0; i < decorationCards.Length; i++)
            {
                int index = i;
                decorationCards[i].Button.onClick.AddListener(() => PickDecoration(index));
            }

            _setActions.Clear();
            for (int i = 0; decorationSetButtons != null && i < decorationSetButtons.Length; i++)
            {
                int set = i;
                UnityEngine.Events.UnityAction action = () => _decorationSet = set;
                _setActions.Add(action);
                decorationSetButtons[i].Button.onClick.AddListener(action);
            }
        }

        private void OnDisable()
        {
            if (cards != null && cards.Length > FlowerCard)
            {
                if (cards[PlantCard] != null) cards[PlantCard].Button.onClick.RemoveListener(PickPlant);
                if (cards[OreCard] != null) cards[OreCard].Button.onClick.RemoveListener(PickOre);
                if (cards[SlimeCard] != null) cards[SlimeCard].Button.onClick.RemoveListener(PickSlime);
                if (cards[GolemCard] != null) cards[GolemCard].Button.onClick.RemoveListener(PickGolem);
                if (cards[FlowerCard] != null) cards[FlowerCard].Button.onClick.RemoveListener(PickFlower);
            }

            if (closeButton != null) closeButton.Button.onClick.RemoveListener(Close);
            if (bottomCloseButton != null) bottomCloseButton.Button.onClick.RemoveListener(Close);
            if (facilityTabButton != null) facilityTabButton.Button.onClick.RemoveListener(ShowFacilities);
            if (decorationTabButton != null) decorationTabButton.Button.onClick.RemoveListener(ShowDecorations);
            for (int i = 0; decorationSetButtons != null && i < decorationSetButtons.Length && i < _setActions.Count; i++)
            {
                if (decorationSetButtons[i] != null) decorationSetButtons[i].Button.onClick.RemoveListener(_setActions[i]);
            }

            _setActions.Clear();
            if (decorationCards == null) return;
            for (int i = 0; i < decorationCards.Length; i++)
            {
                if (decorationCards[i] != null) decorationCards[i].Button.onClick.RemoveAllListeners();
            }
        }

        private void Update()
        {
            bool open = IsOpen && !controller.SettingsOpen && controller.SelectedNode >= 0;
            if (root.activeSelf != open) root.SetActive(open);
            if (!open)
            {
                _shownKey = int.MinValue;
                _shownDecorationKey = int.MinValue;
                return;
            }

            HabitatWorld world = controller.World;
            if (_showDecorations) SyncDecorationTab(world);
            int node = controller.SelectedNode;
            HabitatTile zone = world.Map.NodeTile(node);
            int facilityCost = world.Settings.FacilityCost;
            int hireCost = HabitatWorkerRules.HireCost(world.Settings, world.State.HiredCount);
            bool plant = zone == HabitatTile.Grass;
            bool ore = zone == HabitatTile.Stone;
            bool slime = HasOpenFacility(world, node);
            bool golemOpen = world.State.GolemUnlocked;
            bool flowerOpen = world.State.FlowerUnlocked;
            int flags = (plant ? 1 : 0) + (ore ? 2 : 0) + (slime ? 4 : 0) + (golemOpen ? 8 : 0) + (flowerOpen ? 16 : 0);
            int key = (((node * 32 + flags) * 1000 + facilityCost) * 1000 + hireCost) * 2 + (_showDecorations ? 1 : 0);
            if (key == _shownKey) return;
            _shownKey = key;

            title.SetText("설치 · " + HabitatNodeNames.Name(world.Map, node));
            facilityTab.SetActive(!_showDecorations);
            decorationTab.SetActive(_showDecorations);
            facilityTabButton.SetSelected(!_showDecorations);
            decorationTabButton.SetSelected(_showDecorations);
            costs[PlantCard].SetText(HabitatNumberText.Group(facilityCost));
            costs[OreCard].SetText(HabitatNumberText.Group(facilityCost));
            costs[SlimeCard].SetText(HabitatNumberText.Group(hireCost));
            costs[GolemCard].SetText(HabitatNumberText.Group(hireCost));
            costs[FlowerCard].SetText(HabitatNumberText.Group(hireCost));
            notes[PlantCard].SetText(plant ? "이 굴에 놓기" : "버섯 굴에만");
            notes[OreCard].SetText(ore ? "이 굴에 놓기" : "수정 동굴에만");
            // 카드 글 칸(176)에 들게 짧게 쓴다(2026-12-14 사용자 "수정 광맥 힘 ×1.5", 목업 habitat-affinity-note-fit-20261214).
            string seat = slime ? "시설 옆에 붙음" : "빈 자리 없음";
            notes[SlimeCard].SetText(seat);
            // 골렘 · 꽃눈은 맞는 시설이 생기면 열린다(2026-12-10 사용자). 열리기 전에는 여는 법을 적는다.
            // 자리가 있으면 궁합을 적는다(2026-12-14 사용자 "궁합 알리기"). 궁합 배율을 알리는 곳이 여기 말고는 없다.
            notes[GolemCard].SetText(!golemOpen ? "수정 광맥을 놓으면" : slime ? AffinityNote(world.Settings, HabitatWorkerKind.Golem) : seat);
            notes[FlowerCard].SetText(!flowerOpen ? "버섯밭을 놓으면" : slime ? AffinityNote(world.Settings, HabitatWorkerKind.Flower) : seat);
            SetCard(PlantCard, plant);
            SetCard(OreCard, ore);
            SetCard(SlimeCard, slime);
            SetCard(GolemCard, slime && golemOpen);
            SetCard(FlowerCard, slime && flowerOpen);
        }

        // 세트 버튼 잠금과 고른 세트의 카드. 열린 세트 · 고른 세트가 바뀔 때만 다시 쓴다.
        private void SyncDecorationTab(HabitatWorld world)
        {
            int grade = world.Grade;
            int openMask = 0;
            for (int set = 0; set < HabitatDecorationRules.SetCount; set++)
            {
                if (HabitatDecorationRules.IsSetOpen(world.Settings, grade, set)) openMask |= 1 << set;
            }

            if ((openMask & (1 << _decorationSet)) == 0) _decorationSet = 0;
            int key = openMask * HabitatDecorationRules.SetCount + _decorationSet;
            if (key == _shownDecorationKey) return;
            _shownDecorationKey = key;

            for (int set = 0; set < decorationSetButtons.Length; set++)
            {
                bool setOpen = (openMask & (1 << set)) != 0;
                UiFrameButton button = decorationSetButtons[set];
                button.SetInteractable(setOpen);
                button.SetSelected(set == _decorationSet);
                button.SetLabel(setOpen ? HabitatNodeNames.DecorationSetName(set) : $"등급 {HabitatDecorationRules.SetGrade(world.Settings, set)}");
            }

            IReadOnlyList<HabitatDecorationKind> kinds = HabitatDecorationRules.Kinds(_decorationSet);
            int clearSlot = decorationCards.Length - 1;
            for (int slot = 0; slot < clearSlot; slot++)
            {
                bool filled = slot < kinds.Count;
                GameObject card = decorationCards[slot].gameObject;
                if (card.activeSelf != filled) card.SetActive(filled);
                if (!filled) continue;

                HabitatDecorationKind kind = kinds[slot];
                int index = (int)kind;
                decorationLabels[slot].SetText(HabitatNodeNames.DecorationName(kind));
                decorationCosts[slot].SetText(HabitatNumberText.Group(HabitatCommands.DecorationCost(world.Settings, kind)));
                if (decorationIcons != null && index < decorationIcons.Length) decorationCardIcons[slot].sprite = decorationIcons[index];
            }
        }

        // "수정 광맥 힘 ×1.5". 배율은 설정에서 읽는다.
        private static string AffinityNote(HabitatSettings settings, HabitatWorkerKind kind)
        {
            HabitatFacilityKind good = HabitatWorkerRules.GoodFacility(kind);
            float multiplier = HabitatWorkerRules.Affinity(settings, kind, good);
            return $"{HabitatNodeNames.FacilityName(good)} 힘 ×{multiplier.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)}";
        }

        private void SetCard(int index, bool enabled)
        {
            cards[index].SetInteractable(enabled);
            cardGroups[index].alpha = enabled ? 1f : 0.45f;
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

        private void ShowFacilities() => _showDecorations = false;
        private void ShowDecorations() => _showDecorations = true;

        // 마지막 카드는 치우기다. 나머지는 고른 세트의 같은 칸 장식이다.
        private void PickDecoration(int slot)
        {
            if (slot >= decorationCards.Length - 1)
            {
                controller.BeginClearDecoration();
                return;
            }

            IReadOnlyList<HabitatDecorationKind> kinds = HabitatDecorationRules.Kinds(_decorationSet);
            if (slot < kinds.Count) controller.BeginPlaceDecoration(kinds[slot]);
        }

        private void PickPlant() => controller.BeginPlace(HabitatFacilityKind.Plant);
        private void PickOre() => controller.BeginPlace(HabitatFacilityKind.Ore);
        private void PickSlime() => controller.BeginHireSlime(HabitatWorkerKind.Slime);
        private void PickGolem() => controller.BeginHireSlime(HabitatWorkerKind.Golem);
        private void PickFlower() => controller.BeginHireSlime(HabitatWorkerKind.Flower);
    }
}
