using Code.Audio;
using Code.Habitat;
using TMPro;
using UnityEngine;

namespace Code.UI.Habitat
{
    /// <summary>
    /// 왼쪽 아래 안내 카드. 지금 단계의 제목 · 설명을 보이고, 닫기는 컨트롤러에 맡긴다.
    /// 시간은 멈추지 않는다(2026-12-09 사용자 "본판 안 단계 카드").
    /// </summary>
    public sealed class HabitatTutorialView : MonoBehaviour
    {
        // 2026-12-09 사용자 승인 문구(9단계 안 + 10단계 손님 부르기), 11 · 12는 2026-12-10 사용자 승인.
        private static readonly string[] Titles =
        {
            "시설 놓기", "손님 만족", "시설 강화", "슬라임 들이기", "일꾼 옮기기", "전투 모험가", "모아 붙이기", "레벨 올리기", "진화", "손님 부르기", "장식", "용사 회차"
        };

        private static readonly string[] Bodies =
        {
            "굴을 누르고 설치에서 시설을 고르세요.",
            "손님이 시설을 쓰고 만족하는 모습을 지켜보세요.",
            "시설을 누르고 강화하세요.",
            "설치에서 슬라임을 골라 굴 안에 놓으세요.",
            "일꾼의 옮기기를 누르고 다른 시설 근처를 고르세요.",
            "일꾼이 전투 모험가와 겨루는 모습을 지켜보세요.",
            "한 시설에 일꾼을 둘 이상 붙이세요.",
            "야영지에서 일꾼 레벨을 올리세요.",
            "대결에 참여해 5번 이기면 진화해요.",
            "야영지에서 손님 부르기를 올리세요.",
            "설치의 장식 탭에서 장식을 골라 놓으세요.",
            "용사를 이긴 뒤 다음 회차에 도전하세요."
        };
        [SerializeField] private HabitatPlayController controller;
        [SerializeField] private GameObject root;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text body;
        [SerializeField] private UiFrameButton closeButton;
        [SerializeField] private HabitatGoalView goals;
        [SerializeField] private GameObject goalRoot;
        [SerializeField] private TMP_Text goalSummary;
        [SerializeField] private HabitatNodeOverlayView nodes;
        [SerializeField] private HabitatInstallView install;
        [SerializeField] private HabitatFacilityPanelView facility;
        [SerializeField] private HabitatCampView camp;
        [SerializeField] private HabitatZoomView zoom;
        [SerializeField] private RectTransform highlight;
        [SerializeField] private CanvasGroup highlightGroup;
        [SerializeField] private RectTransform area;

        private int _shownStep = -1;
        private int _completedStep;
        private float _completionLeft;
        private float _expansionLeft;
        private bool _sawExpansion;
        private string _shownGoal;
        private readonly Vector3[] _corners = new Vector3[4];

        private void OnEnable()
        {
            if (closeButton != null && controller != null) closeButton.Button.onClick.AddListener(controller.CloseTutorial);
        }

        private void OnDisable()
        {
            if (closeButton != null && controller != null) closeButton.Button.onClick.RemoveListener(controller.CloseTutorial);
            if (root != null) root.transform.localScale = Vector3.one;
            if (highlight != null) highlight.gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            if (controller == null || root == null) return;
            HabitatWorldState state = controller.World.State;
            bool visible = HabitatTutorialRules.IsVisible(state);
            int step = state.TutorialStep;
            if (step != _shownStep)
            {
                if (_shownStep >= 0 && step > _shownStep && root.activeSelf && (visible || step >= HabitatTutorialRules.StepCount))
                {
                    _completedStep = _shownStep;
                    _completionLeft = 0.6f;
                    GameSfxPlayer.Play(GameSfxCue.UiReward);
                }
                _shownStep = step;
            }
            if (!visible && step < HabitatTutorialRules.StepCount) _completionLeft = 0f;
            bool showCard = (visible || _completionLeft > 0f) && !controller.SettingsOpen;
            if (root.activeSelf != showCard) root.SetActive(showCard);
            bool showGoal = !showCard && !controller.SettingsOpen;
            if (goalRoot != null && goalRoot.activeSelf != showGoal) goalRoot.SetActive(showGoal);
            if (goalSummary != null && goals != null && _shownGoal != goals.Summary)
            {
                _shownGoal = goals.Summary;
                goalSummary.SetText(_shownGoal);
            }
            if (!showCard)
            {
                if (highlight != null) highlight.gameObject.SetActive(false);
                root.transform.localScale = Vector3.one;
                return;
            }
            HabitatCameraController camera = controller.CameraController;
            if (camera != null && camera.ExpansionIntroduced && !_sawExpansion)
            {
                _sawExpansion = true;
                _expansionLeft = 5f;
            }
            _expansionLeft = Mathf.Max(0f, _expansionLeft - Time.unscaledDeltaTime);
            _completionLeft = Mathf.Max(0f, _completionLeft - Time.unscaledDeltaTime);
            int safeStep = Mathf.Clamp(step, 0, Titles.Length - 1);
            string heading = _completionLeft > 0f ? "완료 · " + Titles[_completedStep] : Titles[safeStep];
            if (title.text != heading) title.SetText(heading);
            string instruction = _expansionLeft > 0f ? "옆 굴도 열 수 있어요. 휠로 확대하고 끌어서 둘러보세요." : Bodies[safeStep];
            if (step >= HabitatTutorialRules.StepCount) instruction = "안내를 모두 마쳤어요.";
            if (controller.Mode != HabitatPlayMode.None) instruction = "굴 안의 밝은 칸을 누르세요.";
            if (body.text != instruction) body.SetText(instruction);
            float age = 0.6f - _completionLeft;
            float punch = _completionLeft > 0f && age < 0.3f ? Mathf.Sin(age / 0.3f * Mathf.PI) * 0.045f : 0f;
            root.transform.localScale = Vector3.one * (1f + punch);
            UpdateHighlight(safeStep);
        }

        private void UpdateHighlight(int step)
        {
            if (highlight == null || area == null) return;
            bool show = controller.Mode == HabitatPlayMode.None;
            RectTransform target = null;
            if (_expansionLeft > 0f && zoom != null) target = zoom.TutorialTarget;
            else if (install != null && install.IsOpen) target = install.TutorialTarget(step);
            else if (facility != null && facility.IsOpen) target = facility.TutorialTarget(step);
            else if (camp != null && camp.IsOpen) target = camp.TutorialTarget(step);
            else if (nodes != null && nodes.IsOpen && (step == 0 || step == 3 || step == 6 || step == 10)) target = nodes.TutorialTarget;
            if (target != null && target.gameObject.activeInHierarchy)
            {
                target.GetWorldCorners(_corners);
                SetHighlight(RectTransformUtility.WorldToScreenPoint(null, _corners[0]), RectTransformUtility.WorldToScreenPoint(null, _corners[2]));
            }
            else if (controller.Window != HabitatSideWindow.None || step == 1 || step == 5 || step == 8 || step == 11) show = false;
            else
            {
                HabitatWorld world = controller.World;
                int node = controller.CameraController != null ? controller.CameraController.IntroNode : -1;
                Rect bounds;
                if (step == 7 || step == 9) bounds = HabitatFieldMath.NodeBounds(world.Map, controller.CampNode);
                else if ((step == 2 || step == 4) && world.State.Facilities.Count > 0)
                {
                    HabitatFacility choice = world.State.Facilities[0];
                    if (step == 4 && world.State.Workers.Count > 0) choice = world.FindFacility(world.State.Workers[0].FacilityId) ?? choice;
                    Vector3 center = HabitatFieldMath.FacilityCenter(choice.Cell);
                    bounds = new Rect(center.x - 1f, center.y - 1f, 2f, 2f);
                }
                else
                {
                    if (node < 0)
                        for (int i = 0; i < world.Map.NodeCount; i++)
                            if (world.Map.IsNodeOpen(i) && world.Map.NodeTile(i) == HabitatTile.Grass) { node = i; break; }
                    bounds = HabitatFieldMath.NodeBounds(world.Map, node);
                }
                Camera camera = controller.FieldCamera;
                SetHighlight(camera.WorldToScreenPoint(new Vector3(bounds.xMin, bounds.yMin)), camera.WorldToScreenPoint(new Vector3(bounds.xMax, bounds.yMax)));
            }
            if (highlight.gameObject.activeSelf != show) highlight.gameObject.SetActive(show);
            if (show && highlightGroup != null) highlightGroup.alpha = 0.65f + 0.3f * Mathf.Sin(Time.unscaledTime * 3f);
        }

        private void SetHighlight(Vector2 screenMin, Vector2 screenMax)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(area, screenMin, null, out Vector2 min);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(area, screenMax, null, out Vector2 max);
            highlight.anchoredPosition = (min + max) * 0.5f;
            highlight.sizeDelta = max - min + Vector2.one * 12f;
        }
    }
}
