using Code.Audio;
using TMPro;
using UnityEngine;

namespace Code.UI.Habitat
{
    /// <summary>
    /// 설정 창. 열려 있는 동안만 시간이 멈춘다(K2-1). 안내 다시 보기 · 전체 화면 · 효과음 · 음악 음량 · 계속하기 · 타이틀로(저장한 뒤 이동)가 있다.
    /// </summary>
    public sealed class HabitatSettingsPanelView : MonoBehaviour, IEscapeClosable
    {
        [SerializeField] private HabitatPlayController controller;
        [SerializeField] private GameObject root;
        [SerializeField] private UiFrameButton continueButton;
        [SerializeField] private UiFrameButton titleButton;
        [SerializeField] private UiFrameButton tutorialButton;
        [SerializeField] private UiFrameButton fullscreenButton;
        [SerializeField, Tooltip("0 ~ 100 정수. 효과음 음량(2026-12-15 사용자).")]
        private UnityEngine.UI.Slider sfxSlider;
        [SerializeField] private TMP_Text sfxValue;
        [SerializeField, Tooltip("0 ~ 100 정수. 음악 음량.")]
        private UnityEngine.UI.Slider musicSlider;
        [SerializeField] private TMP_Text musicValue;

        private int _shownTutorialState = -1;
        private int _shownFullscreen = -1;

        public bool IsOpen => controller != null && controller.SettingsOpen;

        public void Close() => controller.CloseSettings();

        private void OnEnable()
        {
            continueButton.Button.onClick.AddListener(controller.CloseSettings);
            if (titleButton != null) titleButton.Button.onClick.AddListener(controller.ReturnToTitle);
            if (tutorialButton != null) tutorialButton.Button.onClick.AddListener(controller.ReopenTutorial);
            if (fullscreenButton != null) fullscreenButton.Button.onClick.AddListener(ToggleFullscreen);
            if (sfxSlider != null)
            {
                sfxSlider.SetValueWithoutNotify(Mathf.Round(GameSfxPlayer.Volume * 100f));
                ShowPercent(sfxValue, sfxSlider.value);
                sfxSlider.onValueChanged.AddListener(OnSfxChanged);
            }
            if (musicSlider != null)
            {
                musicSlider.SetValueWithoutNotify(Mathf.Round(GameMusicPlayer.Volume * 100f));
                ShowPercent(musicValue, musicSlider.value);
                musicSlider.onValueChanged.AddListener(OnMusicChanged);
            }
        }

        private void OnDisable()
        {
            if (controller == null) return;
            if (continueButton != null) continueButton.Button.onClick.RemoveListener(controller.CloseSettings);
            if (titleButton != null) titleButton.Button.onClick.RemoveListener(controller.ReturnToTitle);
            if (tutorialButton != null) tutorialButton.Button.onClick.RemoveListener(controller.ReopenTutorial);
            if (fullscreenButton != null) fullscreenButton.Button.onClick.RemoveListener(ToggleFullscreen);
            if (sfxSlider != null) sfxSlider.onValueChanged.RemoveListener(OnSfxChanged);
            if (musicSlider != null) musicSlider.onValueChanged.RemoveListener(OnMusicChanged);
        }

        private void Update()
        {
            bool open = controller.SettingsOpen;
            if (root.activeSelf != open) root.SetActive(open);
            if (titleButton != null)
            {
                string label = controller.Director.SaveFailed ? "저장 재시도" : "타이틀로";
                if (titleButton.Label.text != label) titleButton.Label.SetText(label);
            }

            if (open) RefreshOptions();
        }

        private void RefreshOptions()
        {
            Code.Habitat.HabitatWorldState state = controller.World.State;
            // 0 다시 볼 수 있음 · 1 이미 켜져 있음 · 2 다 마침
            int tutorial = Code.Habitat.HabitatTutorialRules.CanReopen(state) ? 0 : state.TutorialStep >= Code.Habitat.HabitatTutorialRules.StepCount ? 2 : 1;
            if (tutorialButton != null && tutorial != _shownTutorialState)
            {
                _shownTutorialState = tutorial;
                tutorialButton.SetLabel(tutorial == 0 ? "안내 다시 보기" : tutorial == 1 ? "안내가 켜져 있습니다" : "안내를 모두 마쳤습니다");
                tutorialButton.SetInteractable(tutorial == 0);
            }

            int fullscreen = Screen.fullScreen ? 1 : 0;
            if (fullscreenButton != null && fullscreen != _shownFullscreen)
            {
                _shownFullscreen = fullscreen;
                fullscreenButton.SetLabel(fullscreen == 1 ? "전체 화면: 켬" : "전체 화면: 끔");
            }
        }

        private void ToggleFullscreen() => Screen.fullScreen = !Screen.fullScreen;

        // 끄는 동안 값이 연달아 바뀌므로 들려주기 소리는 내지 않는다(옛 설정 창과 같은 이유).
        private void OnSfxChanged(float value)
        {
            GameSfxPlayer.Volume = value / 100f;
            ShowPercent(sfxValue, value);
        }

        private void OnMusicChanged(float value)
        {
            GameMusicPlayer.Volume = value / 100f;
            ShowPercent(musicValue, value);
        }

        private static void ShowPercent(TMP_Text label, float value)
        {
            if (label != null) label.SetText("{0}%", Mathf.Round(value));
        }
    }
}
