using Code.Habitat;
using TMPro;
using UnityEngine;

namespace Code.UI
{
    /// <summary>
    /// 타이틀 이어하기 아래 판 정보 한 줄. 저장 파일을 읽기만 하고 고치지 않는다.
    /// 판이 없거나 읽을 수 없으면 비워서 자리만 둔다(레이아웃이 흔들리지 않게).
    /// </summary>
    public class TitleRunInfoView : MonoBehaviour
    {
        [SerializeField, Tooltip("판 정보를 쓸 글 칸. HabitatTitleBuilder가 잇는다.")]
        private TMP_Text label;

        [SerializeField, Tooltip("등급 계산에 쓰는 채집 던전 설정.")]
        private HabitatSettingsSO settings;

        private void OnEnable()
        {
            Refresh();
        }

        /// <summary>저장을 다시 읽어 한 줄을 고친다.</summary>
        public void Refresh()
        {
            if (label == null) return;

            HabitatWorldState state = TitleMenuActions.GoesToHabitat ? HabitatSave.Peek() : null;
            label.SetText(settings != null ? HabitatTitleSummaryRules.Text(settings.Settings, state) : string.Empty);
        }
    }
}
