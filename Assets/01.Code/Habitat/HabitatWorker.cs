using System;
using UnityEngine;

namespace Code.Habitat
{
    /// <summary>
    /// 들인 일꾼 하나. 시설에 붙어 있어야 일하고(재생 효과), 쉬는 동안은 효과가 없다(K1-4).
    /// 종류 · 이름 · 모습은 새 에셋 뒤라 지금은 들인 차례 번호로만 부른다. 경험치 · 승리 · 진화는 C 단계에서 쓴다.
    /// </summary>
    [Serializable]
    public sealed class HabitatWorker
    {
        [field: SerializeField] public int Id { get; set; }

        /// <summary>들인 차례(1부터). 화면 이름에 쓴다.</summary>
        [field: SerializeField] public int Number { get; set; }

        /// <summary>종류(시설 궁합). 예전 저장에는 없어 슬라임(0)으로 읽힌다.</summary>
        [field: SerializeField] public HabitatWorkerKind Kind { get; set; }

        [field: SerializeField] public int Level { get; set; } = 1;

        /// <summary>붙은 시설. 없으면 -1.</summary>
        [field: SerializeField] public int FacilityId { get; set; } = -1;

        /// <summary>남은 쉼(초). 0이면 쉬지 않는다.</summary>
        [field: SerializeField] public float RestRemaining { get; set; }

        /// <summary>다음 레벨까지 모은 경험치(C 단계).</summary>
        [field: SerializeField] public int Experience { get; set; }

        /// <summary>센 승리 수(C 단계, 진화 조건).</summary>
        [field: SerializeField] public int Wins { get; set; }

        [field: SerializeField] public bool Evolved { get; set; }
    }
}
