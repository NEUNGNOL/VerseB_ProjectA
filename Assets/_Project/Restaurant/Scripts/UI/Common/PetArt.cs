using System.Collections.Generic;
using Farm.Data;
using UnityEngine;

namespace Farm.UI
{
    /// <summary>
    /// 속성별 펫 그림 (Assets/_Project/Restaurant/Art/Resources/M2Pets/{normal|hero}_{속성}.png).
    /// 팀 디자인 브랜치 그림을 배경만 투명하게 바꿔 넣은 임시본이다. 없으면 null (도형으로 표시).
    /// </summary>
    public static class PetArt
    {
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        public static Sprite Get(Element element, bool hero = false)
        {
            if (element == Element.None) return null;
            string key = $"M2Pets/{(hero ? "hero" : "normal")}_{element.ToString().ToLowerInvariant()}";
            if (!Cache.TryGetValue(key, out var sprite))
            {
                sprite = Resources.Load<Sprite>(key);
                Cache[key] = sprite;
            }
            return sprite;
        }
    }
}
