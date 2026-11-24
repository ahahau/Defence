namespace Code.Run
{
    /// <summary>
    /// 상인 새 항목·글 사건 교환 값(2026-11-11 사용자 "이 표로 시뮬레이션"). 기본값이 게임 값이다.
    /// 후보 비교 시뮬레이션에서만 사본의 값을 메모리에서 바꾼다.
    /// </summary>
    internal sealed class RunDemoEconomy
    {
        internal int MerchantCapacityPrice { get; set; } = 60;
        internal int NewMinionPrice { get; set; } = 50;
        internal int RelicPrice { get; set; } = 40;

        /// <summary>한 상인 방문에서 살 수 있는 항목 수(2026-11-11 사용자 결정 "두 개로 제한"). 0이면 제한 없음.</summary>
        internal int MerchantPurchaseLimit { get; set; } = 2;

        /// <summary>"심장 → 부하 강화"에서 내는 심장 체력.</summary>
        // 10 → 5, 비율 0.5 → 0.25, 방은 고장 대신 내구 4(2026-11-22 비교: 글 사건이 그냥 떠나기보다 나빴다).
        internal int HeartUpgradeCost { get; set; } = 5;
        internal int UpgradePrice { get; set; } = 40;
        // +4 → +8(2026-11-23 비교: +4는 부하 체력의 약 20%라 약했다. 48판 지키기 10 → 19, Slay the Spire 카드 강화 폭과 비교).
        internal int UpgradeHealth { get; set; } = 8;
        internal int UpgradeAttack { get; set; } = 1;

        /// <summary>"부하 체력 → 유물"에서 잃는 최대 체력 비율.</summary>
        internal float HealthForRelicRatio { get; set; } = 0.25f;

        /// <summary>"방 → 유물"에서 방에 남기는 내구. 0이면 고장 난 채 다음 전투를 시작한다(2026-11-11 값).</summary>
        internal float RoomForRelicDurability { get; set; } = 4f;

        /// <summary>
        /// "금화 → 샘 강화"의 값과 방어 승리 뒤 부하가 되찾는 최대 체력 비율(2026-11-23 제안 값).
        /// 처음의 "샘이 멀쩡할 때만 20%, 금화 40"은 공병이 샘을 자주 부숴 거의 터지지 않았다. 조건을 빼면 강한 유물만큼 세서 값을 60으로 올렸다.
        /// 새 규칙(금고 밖 도적 금화 잃음)에서는 금화가 줄고 효과도 보통 유물만큼(48판 8/30 → 16/32)이라 40으로 내렸다(2026-11-23).
        /// </summary>
        internal int SpringUpgradePrice { get; set; } = 40;
        internal float SpringRecoveryRatio { get; set; } = 0.15f;

        /// <summary>"심장 → 부하 복귀"의 심장 값과 돌아오는 체력 비율(2026-11-22 제안 값).</summary>
        // 8 → 5(2026-11-23: 정예전 심장 침투 뒤로 심장이 귀해졌다. "글 사건 → 상인" 48판 심장 8은 35, 4는 38).
        internal int ReviveHeartCost { get; set; } = 5;
        internal float ExchangeReviveRatio { get; set; } = 0.5f;

        /// <summary>"부하 체력 → 심장"에서 부하가 잃는 최대 체력 비율과 심장 회복량(2026-11-23 사용자 결정 "B 넣기", 제안 값).</summary>
        // 비율은 "부하 체력 → 유물", 회복량은 상인 심장 수리와 같다. 심장이 이 값 이상 깎였을 때 늘 제안한다.
        internal float HealthForHeartRatio { get; set; } = 0.25f;
        internal int HeartFromHealth { get; set; } = 10;

        /// <summary>강한 유물(당번표·마력 결정·넓은 덫·두꺼운 뼈, 2026-11-23 어려움 측정으로 다시 나눔)의 값(제안 값).</summary>
        internal int StrongRelicPrice { get; set; } = 60;
    }
}
