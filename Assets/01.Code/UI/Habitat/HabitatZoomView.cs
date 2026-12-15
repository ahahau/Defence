using UnityEngine;

namespace Code.UI.Habitat
{
    /// <summary>필드 오른쪽 아래 확대 버튼(−/맞춤/+). 카메라 조작만 부른다.</summary>
    public sealed class HabitatZoomView : MonoBehaviour
    {
        [SerializeField] private HabitatCameraController cameraController;
        [SerializeField] private UiFrameButton zoomOut;
        [SerializeField] private UiFrameButton fit;
        [SerializeField] private UiFrameButton zoomIn;

        /// <summary>카메라 도구 소개 때 강조할 전체 보기 버튼.</summary>
        public RectTransform TutorialTarget => (RectTransform)fit.transform;

        private void Update()
        {
            bool visible = cameraController.ShowZoomControls;
            if (zoomIn.gameObject.activeSelf != visible) zoomIn.gameObject.SetActive(visible);
            if (zoomOut.gameObject.activeSelf != visible) zoomOut.gameObject.SetActive(visible);
            if (fit.gameObject.activeSelf != visible) fit.gameObject.SetActive(visible);
        }

        private void OnEnable()
        {
            zoomOut.Button.onClick.AddListener(cameraController.ZoomOut);
            fit.Button.onClick.AddListener(cameraController.FitToLand);
            zoomIn.Button.onClick.AddListener(cameraController.ZoomIn);
        }

        private void OnDisable()
        {
            if (cameraController == null) return;
            if (zoomOut != null) zoomOut.Button.onClick.RemoveListener(cameraController.ZoomOut);
            if (fit != null) fit.Button.onClick.RemoveListener(cameraController.FitToLand);
            if (zoomIn != null) zoomIn.Button.onClick.RemoveListener(cameraController.ZoomIn);
        }
    }
}
