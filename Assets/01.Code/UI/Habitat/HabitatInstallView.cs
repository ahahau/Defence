using Code.Habitat;
using TMPro;
using UnityEngine;

namespace Code.UI.Habitat
{
    /// <summary>
    /// 설치 패널(R9 · R10, 목업 habitat-mockup6-install-panel): 위 줄 버섯밭 · 수정 광맥, 아래 줄 슬라임 · 골렘 · 꽃눈(2026-12-10 사용자 "두 줄").
    /// 이 노드에 못 두거나 아직 열리지 않은 카드는 어둡게 잠근다.
    /// 카드를 고르면 패널을 닫고 칸 그리드 모드로 들어간다.
    /// 장식 탭(2026-12-10 사용자 "설치 창에 '장식' 탭"): 위 줄 촛불 · 항아리 · 책장, 아래 줄 모닥불 · 보물상자 · 치우기.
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
        [SerializeField, Tooltip("촛불 · 항아리 · 책장 · 모닥불 · 보물상자(HabitatDecorationKind) · 치우기 순서.")] private UiFrameButton[] decorationCards;
        [SerializeField, Tooltip("장식 카드 값 글자. decorationCards와 같은 순서.")] private TMP_Text[] decorationCosts;
        [SerializeField] private UiFrameButton closeButton;
        [SerializeField] private UiFrameButton bottomCloseButton;

        private int _shownKey = int.MinValue;
        private bool _showDecorations;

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
                return;
            }

            HabitatWorld world = controller.World;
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
            int kinds = decorationCards.Length - 1;
            for (int i = 0; i < kinds && i < decorationCosts.Length; i++) decorationCosts[i].SetText("{0}", HabitatCommands.DecorationCost(world.Settings, (HabitatDecorationKind)i));
            costs[PlantCard].SetText("{0}", facilityCost);
            costs[OreCard].SetText("{0}", facilityCost);
            costs[SlimeCard].SetText("{0}", hireCost);
            costs[GolemCard].SetText("{0}", hireCost);
            costs[FlowerCard].SetText("{0}", hireCost);
            notes[PlantCard].SetText(plant ? "이 굴에 놓기" : "버섯 굴에만");
            notes[OreCard].SetText(ore ? "이 굴에 놓기" : "수정 동굴에만");
            string seat = slime ? "시설 옆에 붙음" : "자리 남은 시설 없음";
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

        // "수정 광맥에서 힘 ×1.5". 배율은 설정에서 읽는다.
        private static string AffinityNote(HabitatSettings settings, HabitatWorkerKind kind)
        {
            HabitatFacilityKind good = HabitatWorkerRules.GoodFacility(kind);
            float multiplier = HabitatWorkerRules.Affinity(settings, kind, good);
            return $"{HabitatNodeNames.FacilityName(good)}에서 힘 ×{multiplier.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)}";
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

        // 마지막 카드는 치우기다.
        private void PickDecoration(int index)
        {
            if (index >= decorationCards.Length - 1) controller.BeginClearDecoration();
            else controller.BeginPlaceDecoration((HabitatDecorationKind)index);
        }

        private void PickPlant() => controller.BeginPlace(HabitatFacilityKind.Plant);
        private void PickOre() => controller.BeginPlace(HabitatFacilityKind.Ore);
        private void PickSlime() => controller.BeginHireSlime(HabitatWorkerKind.Slime);
        private void PickGolem() => controller.BeginHireSlime(HabitatWorkerKind.Golem);
        private void PickFlower() => controller.BeginHireSlime(HabitatWorkerKind.Flower);
    }
}
