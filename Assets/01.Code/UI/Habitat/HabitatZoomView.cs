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
