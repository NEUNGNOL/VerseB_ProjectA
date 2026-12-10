using ProjectA.Core;
using UnityEngine;

namespace ProjectA.UI
{
    /// <summary>화면 공통 베이스.</summary>
    public abstract class UIScreen : MonoBehaviour
    {
        public abstract ScreenId Id { get; }
        protected GameContext Ctx { get; private set; }

        public void Initialize(GameContext context)
        {
            Ctx = context;
            OnInitialize();
        }

        protected virtual void OnInitialize() { }
        public virtual void OnShow() { }
        public virtual void OnHide() { }
    }
}
