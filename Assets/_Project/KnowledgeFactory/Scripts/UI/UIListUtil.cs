using System.Collections.Generic;
using UnityEngine;

namespace ProjectA.Knowledge
{
    internal static class UIListUtil
    {
        /// <summary>
        /// container에 미리 놓아 둔 항목을 먼저 쓰고, 모자라면 프리팹으로 만들고, 남으면 끈다.
        /// 위치·간격은 container의 Layout Group이 정한다.
        /// </summary>
        public static void Resize<T>(List<T> items, Transform container, T prefab, int count) where T : Component
        {
            if (items.Count == 0)
                foreach (Transform child in container)
                    if (child.TryGetComponent(out T item)) items.Add(item);
            while (items.Count < count) items.Add(Object.Instantiate(prefab, container));
            for (int i = 0; i < items.Count; i++)
                if (items[i].gameObject.activeSelf != i < count) items[i].gameObject.SetActive(i < count);
        }
    }
}
