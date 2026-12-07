using System;
using UnityEngine;

namespace Farm.Data
{
    /// <summary>재료 한 종류와 수량. 레시피와 플레이어가 담은 재료 모두 이 형태로 표현한다.</summary>
    [Serializable]
    public struct IngredientAmount
    {
        [SerializeField] private IngredientData ingredient;
        [SerializeField, Min(1)] private int count;

        public IngredientData Ingredient => ingredient;
        public int Count => count;

        public IngredientAmount(IngredientData ingredient, int count)
        {
            this.ingredient = ingredient;
            this.count = count;
        }
    }
}
