using UnityEngine;

namespace ProjectA.Farm
{
    /// <summary>
    /// 밭 위 펫의 감정 말풍선과 간단한 동작 (그림·애니메이션이 나오기 전 임시 연출).
    /// FarmPet 프리팹에 붙이고, 밭을 그릴 때 Apply(FarmPetMood.Decide(...))를 부르면 된다.
    /// - 작업: 위아래로 통통 튀기 / 대기: 천천히 숨쉬기(크기 변화)
    /// - 신남: 하트 말풍선 / 시무룩: 먹구름 말풍선 / 기본: 말풍선 없음
    /// </summary>
    public class FarmPetMoodView : MonoBehaviour
    {
        [Tooltip("움직일 그림 (FarmPet의 Visual). 비우면 이 오브젝트")]
        [SerializeField] private Transform body;
        [Tooltip("머리 위 감정 말풍선. 비우면 말풍선 없이 동작만")]
        [SerializeField] private SpriteRenderer emotionBubble;
        [SerializeField] private Sprite happySprite;
        [SerializeField] private Sprite sadSprite;

        [Header("작업 (통통 튀기)")]
        [SerializeField] private float workBounceHeight = 0.08f;
        [SerializeField] private float workBouncePeriod = 0.45f;

        [Header("대기 (숨쉬기)")]
        [SerializeField] private float idleBreathScale = 0.03f;
        [SerializeField] private float idleBreathPeriod = 2.2f;

        private Vector3 baseLocalPos;
        private Vector3 baseLocalScale;
        private bool captured;
        private float phase;

        public FarmPetMoodState State { get; private set; }

        private Transform Body => body != null ? body : transform;

        private void Awake()
        {
            Capture();
            phase = Random.value * 10f; // 펫마다 박자가 겹치지 않게
            Apply(State);
        }

        private void Capture()
        {
            if (captured) return;
            baseLocalPos = Body.localPosition;
            baseLocalScale = Body.localScale;
            captured = true;
        }

        public void Apply(FarmPetMoodState state)
        {
            State = state;
            if (emotionBubble == null) return;
            var sprite = state.Face == FarmPetFace.Happy ? happySprite : state.Face == FarmPetFace.Sad ? sadSprite : null;
            emotionBubble.sprite = sprite;
            if (emotionBubble.gameObject.activeSelf != (sprite != null)) emotionBubble.gameObject.SetActive(sprite != null);
        }

        private void Update()
        {
            Capture();
            float t = Time.time + phase;
            var b = Body;
            if (State.Motion == FarmPetMotion.Working)
            {
                float period = Mathf.Max(0.05f, workBouncePeriod);
                float y = Mathf.Abs(Mathf.Sin(t * Mathf.PI / period)) * workBounceHeight;
                b.localPosition = baseLocalPos + new Vector3(0f, y, 0f);
                b.localScale = baseLocalScale;
            }
            else
            {
                float period = Mathf.Max(0.05f, idleBreathPeriod);
                float s = 1f + Mathf.Sin(t * 2f * Mathf.PI / period) * idleBreathScale;
                b.localPosition = baseLocalPos;
                b.localScale = new Vector3(baseLocalScale.x, baseLocalScale.y * s, baseLocalScale.z);
            }
        }

        private void OnDisable()
        {
            if (!captured) return;
            Body.localPosition = baseLocalPos;
            Body.localScale = baseLocalScale;
        }
    }
}
