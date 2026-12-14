using TMPro;
using UnityEngine;

namespace ProjectA.Farm
{
    /// <summary>농장 위에 서 있는 펫 (공통 프리팹 FarmPet: Shadow / Visual / NameLabel). 이미지는 펫 정보(FarmPetProfile)의 Farm Sprite.</summary>
    public class FarmPetView : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer visual;
        [SerializeField] private TMP_Text nameLabel;
        [Tooltip("이름 말풍선 (Draw Mode = Sliced). 이름 길이에 맞춰 너비가 늘어남")]
        [SerializeField] private SpriteRenderer nameBubble;
        [Tooltip("말풍선 안쪽 여백 (월드 단위, 가로·세로)")]
        [SerializeField] private Vector2 bubblePadding = new Vector2(0.28f, 0.16f);
        [Tooltip("펫 정보에 이미지가 없을 때 쓰는 이미지")]
        [SerializeField] private Sprite fallbackSprite;

        public string PetInstanceId { get; private set; }

        public void Setup(string instanceId, FarmPetProfile profile)
        {
            PetInstanceId = instanceId;
            name = "Pet_" + instanceId;
            if (visual != null)
            {
                var s = profile != null && profile.FarmSprite != null ? profile.FarmSprite : fallbackSprite;
                if (s != null) visual.sprite = s;
            }
            if (nameLabel != null) nameLabel.text = profile != null ? profile.DisplayName : instanceId;
            FitBubble();
        }

        private void FitBubble()
        {
            if (nameBubble == null || nameLabel == null || nameBubble.drawMode == SpriteDrawMode.Simple) return;
            nameLabel.ForceMeshUpdate();
            var b = nameLabel.textBounds;
            float lossy = Mathf.Max(0.0001f, nameBubble.transform.lossyScale.x);
            float scale = nameLabel.transform.lossyScale.x / lossy;
            nameBubble.size = new Vector2(b.size.x * scale + bubblePadding.x, Mathf.Max(nameBubble.size.y, b.size.y * scale + bubblePadding.y));
        }
    }
}
