using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectA.Farm
{
    /// <summary>
    /// 페이지 인디케이터 (점). Dot Template을 페이지 수만큼 복제한다.
    /// 이미지: Active / Inactive Sprite 교체, 크기·간격은 템플릿 RectTransform과 부모 Layout Group에서 수정.
    /// </summary>
    public class PageIndicator : MonoBehaviour
    {
        [SerializeField] private Image dotTemplate;
        [SerializeField] private Sprite activeSprite;
        [SerializeField] private Sprite inactiveSprite;
        [SerializeField] private Color activeColor = Color.white;
        [SerializeField] private Color inactiveColor = new Color(1f, 1f, 1f, 0.4f);
        [Tooltip("현재 페이지 점의 크기 배율")]
        [Min(0.1f)] [SerializeField] private float activeScale = 1.25f;

        private readonly List<Image> dots = new List<Image>();
        public int Count => dots.Count;
        public int Current { get; private set; }

        public void Build(int count)
        {
            if (dotTemplate == null) return;
            dotTemplate.gameObject.SetActive(false);
            foreach (var d in dots) if (d != null) Destroy(d.gameObject);
            dots.Clear();
            for (int i = 0; i < count; i++)
            {
                var d = Instantiate(dotTemplate, dotTemplate.transform.parent);
                d.name = "Dot_" + (i + 1);
                d.gameObject.SetActive(true);
                dots.Add(d);
            }
            SetCurrent(Current);
        }

        public void SetCurrent(int index)
        {
            Current = index;
            for (int i = 0; i < dots.Count; i++)
            {
                bool on = i == index;
                var s = on ? activeSprite : inactiveSprite;
                if (s != null) dots[i].sprite = s;
                dots[i].color = on ? activeColor : inactiveColor;
                dots[i].transform.localScale = Vector3.one * (on ? activeScale : 1f);
            }
        }
    }
}
