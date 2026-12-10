using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectA.UI
{
    /// <summary>
    /// 교체 가능한 이미지 칸.
    /// - Inspector에서 Image.sprite를 직접 넣으면 그 이미지를 그대로 쓴다.
    /// - 데이터 에셋(CharacterAppearance, PrologueData 등)에 이미지가 있으면 그것이 우선한다.
    /// - 둘 다 없으면 회색 사각형 + 라벨(플레이스홀더)을 보여 준다.
    /// 원본 비율은 Preserve Aspect / AspectRatioFitter로 유지한다.
    /// </summary>
    [RequireComponent(typeof(Image))]
    public class ImagePlaceholder : MonoBehaviour
    {
        [SerializeField] private Image image;
        [SerializeField] private TMP_Text label;
        [SerializeField] private Color placeholderColor = new Color(0.62f, 0.62f, 0.62f, 1f);
        [SerializeField] private AspectRatioFitter aspectFitter;
        [Tooltip("이미지가 있을 때 AspectRatioFitter 비율을 이미지 원본 비율로 맞춘다")]
        [SerializeField] private bool matchSpriteAspect = true;
        [Tooltip("이미지가 없을 때 회색 자리에 안내 글자를 표시할지")]
        [SerializeField] private bool showLabel = true;

        private Sprite inspectorSprite;
        private bool captured;

        private void Awake()
        {
            Capture();
            Apply(inspectorSprite, null);
        }

        /// <summary>데이터 이미지로 바꾼다. null이면 Inspector에서 넣은 이미지(없으면 플레이스홀더)를 쓴다.</summary>
        public void SetSprite(Sprite dataSprite, string placeholderText = null)
        {
            Capture();
            Apply(dataSprite != null ? dataSprite : inspectorSprite, placeholderText);
        }

        private void Capture()
        {
            if (captured) return;
            captured = true;
            if (image == null) image = GetComponent<Image>();
            inspectorSprite = image.sprite;
        }

        private void Apply(Sprite sprite, string placeholderText)
        {
            if (image == null) image = GetComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.color = sprite != null ? Color.white : placeholderColor;
            if (matchSpriteAspect && aspectFitter != null && sprite != null && sprite.rect.height > 0)
                aspectFitter.aspectRatio = sprite.rect.width / sprite.rect.height;
            if (label != null)
            {
                bool visible = sprite == null && showLabel;
                if (label.gameObject.activeSelf != visible) label.gameObject.SetActive(visible);
                if (sprite == null && placeholderText != null) label.text = placeholderText;
            }
        }

#if UNITY_EDITOR
        // Inspector에서 Sprite를 넣으면 에디터에서도 바로 원본 색/라벨 숨김이 반영되도록
        private void OnValidate()
        {
            if (image == null) image = GetComponent<Image>();
            if (image == null) return;
            bool has = image.sprite != null;
            if (has && image.color == placeholderColor) image.color = Color.white;
            bool visible = !has && showLabel;
            if (label != null && label.gameObject.activeSelf != visible)
                UnityEditor.EditorApplication.delayCall += () => { if (label != null && image != null) label.gameObject.SetActive(image.sprite == null && showLabel); };
        }
#endif
    }
}
