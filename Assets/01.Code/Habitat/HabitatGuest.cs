using System;
using System.Collections.Generic;
using UnityEngine;

namespace Code.Habitat
{
    /// <summary>던전에 들어온 손님 한 명의 진행 상태(T1: 한 명씩 온다). 계산은 HabitatWorld가 맡는다.</summary>
    [Serializable]
    public sealed class HabitatGuest
    {
        [field: SerializeField] public int Id { get; set; }

        [field: SerializeField] public HabitatGuestPurpose Purpose { get; set; }

        [field: SerializeField] public HabitatGuestPhase Phase { get; set; }

        /// <summary>가려는 시설. 없으면 -1.</summary>
        [field: SerializeField] public int TargetFacilityId { get; set; } = -1;

        /// <summary>걸어갈 칸 번호들. 첫 칸은 출발 칸이다.</summary>
        [field: SerializeField] public List<int> Path { get; set; } = new List<int>();

        /// <summary>지금 서 있는 칸의 경로 순번.</summary>
        [field: SerializeField] public int PathStep { get; set; }

        /// <summary>다음 칸까지 간 몫(0 ~ 1).</summary>
        [field: SerializeField] public float StepProgress { get; set; }

        /// <summary>한 번 기다린 손님은 나중에 써도 만족하지 않는다(K7-1).</summary>
        [field: SerializeField] public bool HasWaited { get; set; }

        /// <summary>남은 기다림 초. 기다리기 시작한 뒤 걷는 중에도 줄어든다.</summary>
        [field: SerializeField] public float WaitRemaining { get; set; }

        /// <summary>기다리기 시작한 게임 시각. 같은 시설을 기다리는 손님의 차례다.</summary>
        [field: SerializeField] public double WaitStartedAt { get; set; }

        [field: SerializeField] public bool Satisfied { get; set; }

        [field: SerializeField] public int UsesDone { get; set; }

        /// <summary>지금 한 번 쓰는 데 지난 초.</summary>
        [field: SerializeField] public float UseProgress { get; set; }

        /// <summary>만족 뒤 더 머무는 남은 초.</summary>
        [field: SerializeField] public float StayRemaining { get; set; }

        /// <summary>전투 모험가의 힘. 들어올 때 등급으로 정해진다(K8-7).</summary>
        [field: SerializeField] public int Strength { get; set; }

        [field: SerializeField] public int MaxHealth { get; set; }

        [field: SerializeField] public int Health { get; set; }

        /// <summary>이미 대결한 시설. 같은 시설과는 한 번만 싸운다(E11).</summary>
        [field: SerializeField] public List<int> FoughtFacilityIds { get; set; } = new List<int>();

        /// <summary>마지막 대결의 일꾼 힘 합(화면 표시용).</summary>
        [field: SerializeField] public int LastDuelPower { get; set; }

        /// <summary>마지막 대결에서 일꾼이 이겼는가.</summary>
        [field: SerializeField] public bool LastDuelWorkersWon { get; set; }

        /// <summary>대결을 보인 뒤 떠나는가(아니면 다음 시설로 간다).</summary>
        [field: SerializeField] public bool LeaveAfterDuel { get; set; }

        /// <summary>들어온 판 시간(초). 단골 인사 글자를 띄우는 시간을 센다.</summary>
        [field: SerializeField] public double ArrivedAt { get; set; }

        /// <summary>단골이면 이름, 아니면 비어 있다(2026-12-14 사용자 "단골 손님").</summary>
        [field: SerializeField] public string RegularName { get; set; }

        /// <summary>단골이면 이번이 몇 번째 방문인지.</summary>
        [field: SerializeField] public int RegularVisits { get; set; }

        /// <summary>옷 색을 고르는 값 + 1. 0이면 손님 번호로 고른다. 단골은 처음 왔을 때 색을 이어받는다.</summary>
        [field: SerializeField] public int LookId { get; set; }

        public bool IsAtPathEnd => Path.Count == 0 || PathStep >= Path.Count - 1;

        /// <summary>지금 서 있는 칸 번호. 경로가 없으면 -1.</summary>
        public int CurrentCellIndex => Path.Count == 0 ? -1 : Path[Mathf.Clamp(PathStep, 0, Path.Count - 1)];
    }
}
