using System.Collections.Generic;
using Farm.Data;
using Farm.Restaurant;
using UnityEngine;

namespace Farm.UI
{
    /// <summary>
    /// 영업 준비 화면의 창고 재고 (노션 1-1 "영업 준비: 창고 재고를 확인한다").
    /// 화면은 PrepScreenView의 '창고 재고' 칩 줄이 그린다 (디자인 목업 v1.1). 여기서는 그쪽으로 넘겨 주기만 한다.
    /// </summary>
    public static class WarehouseStockPanel
    {
        public const string RootName = "WarehouseStock"; // 예전 글자 패널 (있으면 숨긴다)

        /// <summary>
        /// 재료별 창고 개수를 보여준다.
        /// trayCount: 오늘 트레이를 받는 재료 수 (ingredients 앞에서부터), capacity: 트레이 하나의 용량.
        /// </summary>
        public static void Show(Transform screen, IReadOnlyList<IngredientData> ingredients, IIngredientStock warehouse,
            int trayCount, int capacity, bool isGameWarehouse)
        {
            var old = screen.Find(RootName);
            if (old != null) old.gameObject.SetActive(false);
            var view = screen.GetComponent<PrepScreenView>();
            if (view != null) view.ShowStock(ingredients, warehouse, trayCount, capacity, isGameWarehouse);
        }
    }
}
