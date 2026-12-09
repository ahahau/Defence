using UnityEngine;

namespace Code.Habitat
{
    /// <summary>채집 던전 수치 에셋. 실행 중에는 읽기만 한다.</summary>
    [CreateAssetMenu(menuName = "Habitat/Settings", fileName = "HabitatSettings")]
    public sealed class HabitatSettingsSO : ScriptableObject
    {
        [field: SerializeField] public HabitatSettings Settings { get; private set; } = new HabitatSettings();
    }
}
