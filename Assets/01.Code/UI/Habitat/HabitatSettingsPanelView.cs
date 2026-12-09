using UnityEngine;

namespace Code.UI.Habitat
{
    /// <summary>
    /// 설정 창. 열려 있는 동안만 시간이 멈춘다(K2-1). 계속하기와 타이틀로(저장한 뒤 이동)가 있다.
    /// </summary>
    public sealed class HabitatSettingsPanelView : MonoBehaviour, IEscapeClosable
    {
        [SerializeField] private HabitatPlayController controller;
        [SerializeField] private GameObject root;
        [SerializeField] private UiFrameButton continueButton;
        [SerializeField] private UiFrameButton titleButton;

        public bool IsOpen => controller != null && controller.SettingsOpen;

        public void Close() => controller.CloseSettings();

        private void OnEnable()
        {
            continueButton.Button.onClick.AddListener(controller.CloseSettings);
            if (titleButton != null) titleButton.Button.onClick.AddListener(controller.ReturnToTitle);
        }

        private void OnDisable()
        {
            if (controller == null) return;
            if (continueButton != null) continueButton.Button.onClick.RemoveListener(controller.CloseSettings);
            if (titleButton != null) titleButton.Button.onClick.RemoveListener(controller.ReturnToTitle);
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
        }
    }
}
