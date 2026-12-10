using Code.Habitat;
using TMPro;
using UnityEngine;

namespace Code.UI.Habitat
{
    /// <summary>
    /// 설치 패널(R9 · R10, 목업 habitat-mockup6-install-panel): 고른 노드에 버섯밭 · 수정 광맥 · 슬라임 카드. 이 노드에 못 두는 카드는 어둡게 잠근다.
    /// 카드를 고르면 패널을 닫고 칸 그리드 모드로 들어간다.
    /// </summary>
    public sealed class HabitatInstallView : MonoBehaviour, IEscapeClosable
    {
        private const int PlantCard = 0;
        private const int OreCard = 1;
        private const int SlimeCard = 2;

        [SerializeField] private HabitatPlayController controller;
        [SerializeField] private GameObject root;
        [SerializeField] private TMP_Text title;
        [SerializeField, Tooltip("버섯밭 · 수정 광맥 · 슬라임 순서.")] private UiFrameButton[] cards;
        [SerializeField, Tooltip("카드 값 글자. cards와 같은 순서.")] private TMP_Text[] costs;
        [SerializeField, Tooltip("카드 아래 설명 글자. cards와 같은 순서.")] private TMP_Text[] notes;
        [SerializeField, Tooltip("카드를 잠글 때 흐리게 하는 묶음. cards와 같은 순서.")] private CanvasGroup[] cardGroups;
        [SerializeField] private UiFrameButton closeButton;
        [SerializeField] private UiFrameButton bottomCloseButton;

        private int _shownKey = int.MinValue;

        public bool IsOpen => controller != null && controller.Window == HabitatSideWindow.Install;

        public void Close() => controller.CloseWindow();

        private void OnEnable()
        {
            cards[PlantCard].Button.onClick.AddListener(PickPlant);
            cards[OreCard].Button.onClick.AddListener(PickOre);
            cards[SlimeCard].Button.onClick.AddListener(PickSlime);
            closeButton.Button.onClick.AddListener(Close);
            bottomCloseButton.Button.onClick.AddListener(Close);
        }

        private void OnDisable()
        {
            if (cards != null && cards.Length > SlimeCard)
            {
                if (cards[PlantCard] != null) cards[PlantCard].Button.onClick.RemoveListener(PickPlant);
                if (cards[OreCard] != null) cards[OreCard].Button.onClick.RemoveListener(PickOre);
                if (cards[SlimeCard] != null) cards[SlimeCard].Button.onClick.RemoveListener(PickSlime);
            }

            if (closeButton != null) closeButton.Button.onClick.RemoveListener(Close);
            if (bottomCloseButton != null) bottomCloseButton.Button.onClick.RemoveListener(Close);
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
            int key = ((node * 8 + (plant ? 1 : 0) + (ore ? 2 : 0) + (slime ? 4 : 0)) * 1000 + facilityCost) * 1000 + hireCost;
            if (key == _shownKey) return;
            _shownKey = key;

            title.SetText("설치 · " + HabitatNodeNames.Name(world.Map, node));
            costs[PlantCard].SetText("{0}", facilityCost);
            costs[OreCard].SetText("{0}", facilityCost);
            costs[SlimeCard].SetText("{0}", hireCost);
            notes[PlantCard].SetText(plant ? "이 굴에 놓기" : "버섯 굴에만");
            notes[OreCard].SetText(ore ? "이 굴에 놓기" : "수정 동굴에만");
            notes[SlimeCard].SetText(slime ? "시설 옆에 붙음" : "자리 남은 시설 없음");
            SetCard(PlantCard, plant);
            SetCard(OreCard, ore);
            SetCard(SlimeCard, slime);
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

        private void PickPlant() => controller.BeginPlace(HabitatFacilityKind.Plant);
        private void PickOre() => controller.BeginPlace(HabitatFacilityKind.Ore);
        private void PickSlime() => controller.BeginHireSlime();
    }
}
