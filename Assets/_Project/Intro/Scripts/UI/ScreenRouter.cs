using System.Collections.Generic;
using ProjectA.Core;
using UnityEngine;

namespace ProjectA.UI
{
    // 값은 프리팹·씬에 숫자로 저장되므로 새 화면은 항상 맨 뒤에 추가한다.
    public enum ScreenId { Title, Prologue, CharacterCreate, Lobby, SeedShop }

    /// <summary>한 번에 하나의 화면만 활성화한다. 비활성 화면은 렌더/레이캐스트 비용이 없다.</summary>
    public class ScreenRouter : MonoBehaviour
    {
        [SerializeField] private List<UIScreen> screens = new List<UIScreen>();

        private UIScreen current;
        public ScreenId? CurrentId => current != null ? current.Id : (ScreenId?)null;

        public void Initialize(GameContext context)
        {
            foreach (var s in screens)
            {
                s.Initialize(context);
                s.gameObject.SetActive(false);
            }
        }

        public void Show(ScreenId id)
        {
            UIScreen next = screens.Find(s => s.Id == id);
            if (next == null)
            {
                Debug.LogError($"[ScreenRouter] 화면을 찾을 수 없습니다: {id}");
                return;
            }
            if (current != null && current != next)
            {
                current.OnHide();
                current.gameObject.SetActive(false);
            }
            current = next;
            current.gameObject.SetActive(true);
            current.OnShow();
        }
    }
}
