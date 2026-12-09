using System.Collections.Generic;
using Code.Habitat;
using TMPro;
using UnityEngine;

namespace Code.UI.Habitat
{
    /// <summary>
    /// 일꾼 창: 들인 일꾼 목록(상한 없음, 스크롤). 줄은 생성기가 만든 틀을 복제해 늘리고 지우지 않는다.
    /// 붙이기를 누르면 필드에서 시설을 고른다. 창이 열려 있어도 시간은 흐른다(K2-1).
    /// </summary>
    public sealed class HabitatWorkerListView : MonoBehaviour, IEscapeClosable
    {
        [SerializeField] private HabitatPlayController controller;
        [SerializeField] private GameObject root;
        [SerializeField] private RectTransform content;
        [SerializeField] private HabitatWorkerRowView rowTemplate;
        [SerializeField] private TMP_Text empty;
        [SerializeField] private TMP_Text count;
        [SerializeField] private UiFrameButton closeButton;

        private readonly List<HabitatWorkerRowView> _rows = new List<HabitatWorkerRowView>();
        private int _shownCount = int.MinValue;

        public bool IsOpen => controller != null && controller.Window == HabitatSideWindow.Workers;

        public void Close() => controller.CloseWindow();

        private void OnEnable()
        {
            closeButton.Button.onClick.AddListener(controller.CloseWindow);
        }

        private void OnDisable()
        {
            if (closeButton != null && controller != null) closeButton.Button.onClick.RemoveListener(controller.CloseWindow);
        }

        private void Update()
        {
            bool open = IsOpen && !controller.SettingsOpen;
            if (root.activeSelf != open) root.SetActive(open);
            if (!open) return;

            HabitatWorld world = controller.World;
            List<HabitatWorker> workers = world.State.Workers;
            while (_rows.Count < workers.Count) _rows.Add(CreateRow());

            for (int i = 0; i < _rows.Count; i++)
            {
                bool active = i < workers.Count;
                if (_rows[i].gameObject.activeSelf != active) _rows[i].gameObject.SetActive(active);
                if (active) _rows[i].Bind(world, workers[i]);
            }

            if (workers.Count == _shownCount) return;

            _shownCount = workers.Count;
            count.SetText("{0}명", workers.Count);
            bool none = workers.Count == 0;
            if (empty.gameObject.activeSelf != none) empty.gameObject.SetActive(none);
        }

        private HabitatWorkerRowView CreateRow()
        {
            HabitatWorkerRowView row = Instantiate(rowTemplate, content);
            row.name = $"Worker_{_rows.Count}";
            row.Initialize(controller);
            return row;
        }
    }
}
