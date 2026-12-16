using UnityEngine;

namespace ProjectA.Farm
{
    /// <summary>
    /// 밭 위 펫의 감정 말풍선과 간단한 동작 (노션 메인 시스템 5-5, 4-1).
    /// FarmPetView가 자동으로 붙이고 Apply(FarmPetMood.Decide(...))로 상태를 넘긴다. 프리팹을 고치지 않아도 동작한다.
    /// - 작업: 위아래로 통통 튀기 / 대기: 천천히 숨쉬기 (크기 변화)
    /// - 신남: 하트 말풍선 / 시무룩: 먹구름 말풍선 / 기본: 말풍선 없음
    /// - 그림(happySprite·sadSprite)을 비워 두면 코드로 그린 임시 그림을 쓴다. 아트가 오면 Inspector에 넣으면 교체된다.
    /// - 움직이는 대상은 Visual을 감싼 Body(없으면 실행 중에 만듦)라서, FarmPetView의 그림 크기 맞춤과 겹치지 않는다.
    /// </summary>
    public class FarmPetMoodView : MonoBehaviour
    {
        [Tooltip("움직일 묶음 (Visual의 부모). 비우면 실행 중에 Visual을 감싸는 Body를 만든다")]
        [SerializeField] private Transform body;
        [Tooltip("머리 위 감정 말풍선. 비우면 실행 중에 만든다")]
        [SerializeField] private SpriteRenderer emotionBubble;
        [Tooltip("신남 (하트). 비우면 코드로 그린 임시 그림")]
        [SerializeField] private Sprite happySprite;
        [Tooltip("시무룩 (먹구름). 비우면 코드로 그린 임시 그림")]
        [SerializeField] private Sprite sadSprite;
        [Tooltip("말풍선 위치 (펫 기준 로컬, 월드 단위)")]
        [SerializeField] private Vector2 bubbleOffset = new Vector2(0.5f, 1.0f);
        [Tooltip("말풍선 크기 (월드 단위 너비)")]
        [SerializeField] private float bubbleSize = 0.42f;

        [Header("작업 (통통 튀기)")]
        [SerializeField] private float workBounceHeight = 0.08f;
        [SerializeField] private float workBouncePeriod = 0.45f;

        [Header("대기 (숨쉬기)")]
        [SerializeField] private float idleBreathScale = 0.03f;
        [SerializeField] private float idleBreathPeriod = 2.2f;

        private Vector3 baseLocalPos;
        private Vector3 baseLocalScale;
        private bool ready;
        private float phase;

        public FarmPetMoodState State { get; private set; }
        public Transform Body => body;
        public SpriteRenderer EmotionBubble => emotionBubble;

        /// <summary>FarmPetView가 처음 한 번 부른다. visual을 감싸는 Body와 말풍선을 준비한다.</summary>
        public void Init(SpriteRenderer visual)
        {
            if (ready) return;
            if (body == null && visual != null)
            {
                var go = new GameObject("Body");
                body = go.transform;
                body.SetParent(visual.transform.parent, false);
                body.localPosition = Vector3.zero;
                visual.transform.SetParent(body, true);
            }
            if (body == null) body = transform;
            if (emotionBubble == null)
            {
                var go = new GameObject("EmotionBubble");
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(bubbleOffset.x, bubbleOffset.y, 0f);
                emotionBubble = go.AddComponent<SpriteRenderer>();
                if (visual != null)
                {
                    emotionBubble.sortingLayerID = visual.sortingLayerID;
                    emotionBubble.sortingOrder = visual.sortingOrder + 5;
                }
                go.SetActive(false);
            }
            baseLocalPos = body.localPosition;
            baseLocalScale = body.localScale;
            phase = Random.value * 10f; // 펫마다 박자가 겹치지 않게
            ready = true;
            Apply(State);
        }

        public void Apply(FarmPetMoodState state)
        {
            State = state;
            if (emotionBubble == null) return;
            Sprite sprite = null;
            if (state.Face == FarmPetFace.Happy) sprite = happySprite != null ? happySprite : Placeholder(FarmPetFace.Happy);
            else if (state.Face == FarmPetFace.Sad) sprite = sadSprite != null ? sadSprite : Placeholder(FarmPetFace.Sad);
            if (emotionBubble.sprite != sprite) emotionBubble.sprite = sprite;
            if (sprite != null)
            {
                float w = sprite.bounds.size.x;
                float s = w > 0.0001f ? bubbleSize / w : 1f;
                emotionBubble.transform.localScale = new Vector3(s, s, 1f);
            }
            bool on = sprite != null;
            if (emotionBubble.gameObject.activeSelf != on) emotionBubble.gameObject.SetActive(on);
        }

        private void Update()
        {
            if (!ready || body == null) return;
            float t = Time.time + phase;
            if (State.Motion == FarmPetMotion.Working)
            {
                float period = Mathf.Max(0.05f, workBouncePeriod);
                float y = Mathf.Abs(Mathf.Sin(t * Mathf.PI / period)) * workBounceHeight;
                body.localPosition = baseLocalPos + new Vector3(0f, y, 0f);
                body.localScale = baseLocalScale;
            }
            else
            {
                float period = Mathf.Max(0.05f, idleBreathPeriod);
                float s = 1f + Mathf.Sin(t * 2f * Mathf.PI / period) * idleBreathScale;
                body.localPosition = baseLocalPos;
                body.localScale = new Vector3(baseLocalScale.x, baseLocalScale.y * s, baseLocalScale.z);
            }
            // 말풍선은 살짝 위아래로
            if (emotionBubble != null && emotionBubble.gameObject.activeSelf)
            {
                float bob = Mathf.Sin(t * 3f) * 0.03f;
                emotionBubble.transform.localPosition = new Vector3(bubbleOffset.x, bubbleOffset.y + bob, 0f);
            }
        }

        private void OnDisable()
        {
            if (!ready || body == null) return;
            body.localPosition = baseLocalPos;
            body.localScale = baseLocalScale;
        }

        // ---------------------------------------------------------------- 임시 그림 (아트가 오기 전)
        private static Sprite heart, cloud;

        /// <summary>코드로 그린 임시 감정 그림 (하트·먹구름). 기본 표정은 null.</summary>
        public static Sprite Placeholder(FarmPetFace face)
        {
            switch (face)
            {
                case FarmPetFace.Happy: return heart != null ? heart : heart = Draw("mood_heart_placeholder", HeartAlpha, new Color(1f, 0.42f, 0.55f));
                case FarmPetFace.Sad: return cloud != null ? cloud : cloud = Draw("mood_cloud_placeholder", CloudAlpha, new Color(0.45f, 0.5f, 0.62f));
                default: return null;
            }
        }

        private const int Size = 64;

        private static Sprite Draw(string name, System.Func<float, float, float> alpha, Color color)
        {
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { name = name, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[Size * Size];
            var white = new Color(1f, 1f, 1f);
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                // 가운데 기준 −1~1 좌표
                float u = (x + 0.5f) / Size * 2f - 1f;
                float v = (y + 0.5f) / Size * 2f - 1f;
                float inner = alpha(u * 1.18f, v * 1.18f);    // 안쪽 색
                float outer = alpha(u, v);                     // 흰 테두리 포함
                var c = Color.Lerp(white, color, inner);
                c.a = Mathf.Max(inner, outer);
                px[y * Size + x] = c;
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            var s = Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), Size);
            s.name = name;
            return s;
        }

        private static float Smooth(float d) => Mathf.Clamp01(0.5f - d * Size * 0.5f);

        /// <summary>하트: 두 원 + 아래 삼각형.</summary>
        private static float HeartAlpha(float u, float v)
        {
            v += 0.1f;
            float c1 = Vector2.Distance(new Vector2(u, v), new Vector2(-0.38f, 0.28f)) - 0.42f;
            float c2 = Vector2.Distance(new Vector2(u, v), new Vector2(0.38f, 0.28f)) - 0.42f;
            // 아래 꼭짓점 (0,-0.85)로 모이는 역삼각형
            float tri = Mathf.Max(Mathf.Abs(u) * 1.0f - (v + 0.85f) * 0.72f, v - 0.35f);
            float d = Mathf.Min(Mathf.Min(c1, c2), tri);
            return Smooth(d);
        }

        /// <summary>먹구름: 원 세 개 + 아래 물방울.</summary>
        private static float CloudAlpha(float u, float v)
        {
            float a = Vector2.Distance(new Vector2(u, v), new Vector2(-0.42f, 0.12f)) - 0.34f;
            float b = Vector2.Distance(new Vector2(u, v), new Vector2(0.05f, 0.3f)) - 0.44f;
            float c = Vector2.Distance(new Vector2(u, v), new Vector2(0.48f, 0.08f)) - 0.32f;
            float bottom = Mathf.Max(Mathf.Abs(u) - 0.78f, Mathf.Abs(v + 0.02f) - 0.24f);
            float drop = Vector2.Distance(new Vector2(u, v), new Vector2(0.05f, -0.5f)) - 0.17f;
            float d = Mathf.Min(Mathf.Min(Mathf.Min(a, b), Mathf.Min(c, bottom)), drop);
            return Smooth(d);
        }
    }
}
