using TMPro;
using UnityEngine;

namespace ProjectA.Farm
{
    /// <summary>농장 위에 서 있는 펫 (공통 프리팹 FarmPet: Shadow / Visual / NameLabel). 이미지는 펫 정보(FarmPetInfo)의 Farm Sprite (농장 프로필 그림, 없으면 가챠 대표 그림).</summary>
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
        [Tooltip("밭 위 펫 그림 높이 (월드 단위). 그림 해상도와 상관없이 이 높이로 맞춘다. 0이면 원래 크기")]
        [SerializeField] private float visualHeight = 1.06f;
        [Tooltip("그림 아래쪽(발)이 놓일 높이 (Visual 기준 로컬 y)")]
        [SerializeField] private float visualFootY = -0.04f;
        [Tooltip("감정 말풍선·동작 (비우면 실행 중에 붙임, 노션 5-5)")]
        [SerializeField] private FarmPetMoodView mood;

        public string PetInstanceId { get; private set; }
        public FarmPetMoodView Mood => mood;

        private bool bubbleDirty;

        private void Awake()
        {
            if (mood == null) mood = GetComponent<FarmPetMoodView>();
            if (mood == null) mood = gameObject.AddComponent<FarmPetMoodView>();
            mood.Init(visual);
        }

        /// <summary>밭 상태에 맞는 표정·동작 (FarmPetMood.Decide 결과).</summary>
        public void SetMood(FarmPetMoodState state)
        {
            if (mood != null) mood.Apply(state);
        }

        public void Setup(string instanceId, FarmPetInfo info)
        {
            PetInstanceId = instanceId;
            name = "Pet_" + instanceId;
            if (visual != null)
            {
                var s = info != null && info.FarmSprite != null ? info.FarmSprite : fallbackSprite;
                if (s != null) visual.sprite = s;
                FitVisual();
            }
            string label = info != null ? info.DisplayName : instanceId;
            if (nameLabel != null && nameLabel.text != label)
            {
                nameLabel.text = label;
                // 글자 크기 측정(ForceMeshUpdate·textBounds)은 입력·UI 처리 도중이 아니라 LateUpdate에서 한 번만 한다.
                bubbleDirty = true;
            }
        }

        private void LateUpdate()
        {
            if (!bubbleDirty) return;
            bubbleDirty = false;
            FitBubble();
        }

        /// <summary>
        /// 그림을 정해진 높이로 맞추고 발 위치를 맞춘다.
        /// 가챠 그림(가운데 기준, 큰 해상도)과 농장 임시 그림(아래 기준, 작은 해상도)이 같은 크기로 서게 한다.
        /// </summary>
        private void FitVisual()
        {
            if (visual == null || visual.sprite == null) return;
            var b = visual.sprite.bounds; // 스프라이트 자체 단위 (스케일 1 기준)
            float scale = visualHeight > 0f && b.size.y > 0.0001f ? visualHeight / b.size.y : 1f;
            var t = visual.transform;
            t.localScale = new Vector3(scale, scale, 1f);
            var p = t.localPosition;
            t.localPosition = new Vector3(p.x, visualFootY - b.min.y * scale, p.z);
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
