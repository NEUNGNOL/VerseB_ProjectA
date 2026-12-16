using System;
using System.Collections;
using Farm.Data;
using Farm.Restaurant;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Farm.UI
{
    /// <summary>
    /// 주문 화면의 손님 한 명: 머리 + 몸통 + 얼굴이 한 덩어리로 움직이는 캐릭터.
    /// 카운터 뒤에 서서 허리 아래는 카운터에 가려진다.
    /// 아트가 나오기 전까지는 도형으로 그리고, CustomerData.Portrait가 있으면 그 스프라이트를 대신 보여준다.
    /// 움직임은 Animator 없이 코루틴: 등장(걸어 들어오기) → 대기(숨쉬기) → 반응 → 퇴장.
    /// </summary>
    public class CustomerView : MonoBehaviour
    {
        [Header("구성 (씬 빌더가 채움)")]
        [SerializeField] private RectTransform figure;   // 움직이는 루트 (pivot = 발밑)
        [SerializeField] private RectTransform shapeRoot; // 도형 캐릭터 묶음
        [SerializeField] private Image body;
        [SerializeField] private Image head;
        [SerializeField] private Image[] ears = new Image[2];
        [SerializeField] private RectTransform[] eyes = new RectTransform[2];
        [SerializeField] private RectTransform mouth;
        [SerializeField] private Image portrait;
        [SerializeField] private TMP_Text emote;
        [SerializeField] private TMP_Text speciesBadge;

        [Header("움직임")]
        [SerializeField] private float enterTime = 0.9f;
        [SerializeField] private float exitTime = 0.8f;
        [SerializeField] private float walkDistance = 1700f;
        [SerializeField] private float hopHeight = 18f;
        [SerializeField] private int hopsPerWalk = 4;
        [SerializeField] private float reactionTime = 1.4f;
        [SerializeField] private float petScale = 0.72f;
        [Tooltip("펫 그림(Portrait)이 있을 때 크기와 위치 (발밑 기준)")]
        [SerializeField] private float petArtSize = 440f;
        [SerializeField] private Vector2 petArtCenter = new Vector2(0, 470);

        private static readonly Color Skin = new Color(0.96f, 0.84f, 0.72f);
        private static readonly Color[] Shirts =
        {
            new Color(0.45f, 0.62f, 0.82f), new Color(0.82f, 0.55f, 0.42f), new Color(0.58f, 0.72f, 0.48f),
            new Color(0.70f, 0.52f, 0.75f), new Color(0.88f, 0.74f, 0.40f)
        };
        private static readonly Color[] PetFurs =
        {
            new Color(0.66f, 0.50f, 0.36f), new Color(0.93f, 0.55f, 0.30f), new Color(0.80f, 0.80f, 0.82f),
            new Color(0.95f, 0.85f, 0.55f), new Color(0.55f, 0.70f, 0.90f)
        };

        private bool idle;
        private float idleTime;
        private Coroutine routine;
        private float baseScale = 1f;

        // ---------- 에디터 빌드 ----------

        /// <summary>발밑이 이 오브젝트의 위치가 되도록 캐릭터를 만든다. 크기: 폭 360, 높이 약 760.</summary>
        public void Build()
        {
            figure = UiFactory.Rect(transform, "Figure", Vector2.zero, new Vector2(360, 760));
            figure.pivot = new Vector2(0.5f, 0f);
            figure.anchoredPosition = Vector2.zero;

            shapeRoot = UiFactory.Rect(figure, "Shape", new Vector2(0, 380), new Vector2(360, 760));
            // 좌표는 shapeRoot 중심 기준 (발밑 y = -380)
            ears[0] = UiFactory.Circle(shapeRoot, "EarL", new Vector2(-85, 290), 80, Color.white, true);
            ears[1] = UiFactory.Circle(shapeRoot, "EarR", new Vector2(85, 290), 80, Color.white, true);
            body = UiFactory.Box(shapeRoot, "Body", new Vector2(0, -150), new Vector2(340, 460), Color.white, true, true);
            head = UiFactory.Circle(shapeRoot, "Head", new Vector2(0, 180), 250, Skin, true);
            eyes[0] = UiFactory.Circle(head.transform, "EyeL", new Vector2(-45, 10), 26, UiTheme.Line).rectTransform;
            eyes[1] = UiFactory.Circle(head.transform, "EyeR", new Vector2(45, 10), 26, UiTheme.Line).rectTransform;
            mouth = UiFactory.Box(head.transform, "Mouth", new Vector2(0, -45), new Vector2(50, 10), UiTheme.Line).rectTransform;
            foreach (var g in shapeRoot.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;

            portrait = UiFactory.Box(figure, "Portrait", new Vector2(0, 380), new Vector2(360, 760), Color.white, false);
            portrait.preserveAspect = true;
            portrait.raycastTarget = false;
            portrait.gameObject.SetActive(false);

            var badge = UiFactory.Box(figure, "SpeciesBadge", new Vector2(0, 740), new Vector2(120, 42), UiTheme.Cream, true, true);
            speciesBadge = UiFactory.Label(badge.transform, "Text", "인간", 20, Vector2.zero, new Vector2(120, 42), UiTheme.Text);
            emote = UiFactory.Label(figure, "Emote", "", 72, new Vector2(150, 700), new Vector2(160, 100), UiTheme.Pink);
            AnchorToFeet();
        }

        /// <summary>
        /// 캐릭터 안의 좌표를 발밑(Figure 아래 가운데) 기준으로 맞춘다.
        /// 예전 씬은 가운데 기준이라 380만큼 위로 떠 있었다 → 실행 시에도 고쳐 준다.
        /// </summary>
        private void AnchorToFeet()
        {
            var feet = new Vector2(0.5f, 0f);
            foreach (var rt in new[] { shapeRoot, portrait.rectTransform, (RectTransform)speciesBadge.transform.parent, emote.rectTransform })
            {
                rt.anchorMin = rt.anchorMax = feet;
            }
        }

        // ---------- 런타임 ----------

        private Sprite badgeHumanArt;
        private Sprite badgePetArt;

        /// <summary>
        /// 머리 위 알약 이름표를 팀 UI 아트(09_종족_배지)로 바꾼다. 그림은 디자인 4배 해상도에 사방 26px 여백
        /// (아래 여백에 꼬리 삼각형)이 있어, 본체 120x40(화면 150x50)이 지금 자리에 오도록 그림을 215x115로 둔다.
        /// 글자는 색 점 오른쪽 (본체 가운데에서 +12.5).
        /// </summary>
        public void SetBadgeArt(Sprite human, Sprite pet)
        {
            if (human == null && pet == null) return;
            badgeHumanArt = human != null ? human : pet;
            badgePetArt = pet != null ? pet : human;

            var badge = (RectTransform)speciesBadge.transform.parent;
            var img = badge.GetComponent<Image>();
            var outline = badge.GetComponent<Outline>();
            if (outline != null) outline.enabled = false;
            OrderScreenView.HideSceneSkin(badge);
            img.type = Image.Type.Simple;
            img.color = Color.white;
            img.sprite = badgeHumanArt;
            badge.sizeDelta = new Vector2(215f, 115f);

            var t = speciesBadge.rectTransform;
            t.anchoredPosition = new Vector2(12.5f, 0f);
            t.sizeDelta = new Vector2(110f, 46f);
            speciesBadge.fontSize = 22f;
            speciesBadge.fontStyle = FontStyles.Bold;
            speciesBadge.color = new Color32(0x37, 0x46, 0x58, 0xFF);
            speciesBadge.enableWordWrapping = false;
        }

        private const float BadgeY = 740f;
        private const float HumanArtHeight = 760f;
        private const float HumanBadgeGap = 45f;

        /// <summary>사람 전신 그림: 높이 760 고정, 폭은 그림 비율대로 (늘어나 보이지 않게).</summary>
        private static Vector2 HumanArtSize(Sprite sprite)
        {
            var r = sprite.rect;
            float w = r.height > 0f ? HumanArtHeight * r.width / r.height : 360f;
            return new Vector2(w, HumanArtHeight);
        }

        private void Awake() => AnchorToFeet();

        /// <summary>손님 모습을 데이터에 맞춘다 (사람: 피부 + 옷 색, 펫: 털 색 + 귀 + 작게).</summary>
        public void SetAppearance(CustomerData customer)
        {
            bool pet = customer.Species == Species.Pet;
            int hash = Mathf.Abs((customer.Id ?? customer.DisplayName ?? "").GetHashCode());

            bool hasArt = customer.Portrait != null;
            portrait.gameObject.SetActive(hasArt);
            shapeRoot.gameObject.SetActive(!hasArt);
            if (hasArt)
            {
                portrait.sprite = customer.Portrait;
                // 펫 그림은 정사각형이라 카운터 위로 머리가 보이도록 올린다. 사람 그림은 발밑 기준 전신.
                portrait.rectTransform.anchoredPosition = pet ? petArtCenter : new Vector2(0, HumanArtHeight / 2f);
                portrait.rectTransform.sizeDelta = pet ? new Vector2(petArtSize, petArtSize) : HumanArtSize(customer.Portrait);
            }

            // 이름표: 사람 전신 그림은 머리끝이 그림 맨 위까지 닿으므로 머리 위로 올린다 (도형·펫은 예전 자리)
            var badgeRt = (RectTransform)speciesBadge.transform.parent;
            badgeRt.anchoredPosition = new Vector2(0, hasArt && !pet ? HumanArtHeight + HumanBadgeGap : BadgeY);

            var fur = PetFurs[hash % PetFurs.Length];
            body.color = pet ? fur : Shirts[hash % Shirts.Length];
            head.color = pet ? fur : Skin;
            foreach (var ear in ears)
            {
                ear.gameObject.SetActive(pet);
                ear.color = fur;
            }
            // 펫은 몸통을 둥글고 낮게
            body.rectTransform.sizeDelta = pet ? new Vector2(300, 300) : new Vector2(340, 460);
            body.rectTransform.anchoredPosition = pet ? new Vector2(0, -80) : new Vector2(0, -150);

            baseScale = pet && !hasArt ? petScale : 1f;
            figure.localScale = Vector3.one * baseScale;
            figure.localRotation = Quaternion.identity;
            speciesBadge.text = pet ? "펫" : "인간";
            var badgeArt = pet ? badgePetArt : badgeHumanArt;
            if (badgeArt != null) ((RectTransform)speciesBadge.transform.parent).GetComponent<Image>().sprite = badgeArt;
            SetFace(Face.Normal);
            emote.text = string.Empty;
        }

        public void PlayEnter(CustomerData customer, Action onArrived)
        {
            gameObject.SetActive(true);
            SetAppearance(customer);
            Run(Walk(-walkDistance, 0f, enterTime, () => { idle = true; onArrived?.Invoke(); }));
        }

        /// <summary>이미 서 있는 손님으로 바로 보여준다 (반응 장면 시작용).</summary>
        public void StandAt(CustomerData customer)
        {
            gameObject.SetActive(true);
            SetAppearance(customer);
            figure.anchoredPosition = Vector2.zero;
            idle = true;
        }

        public void PlayReaction(JudgeGrade grade, Action onDone)
        {
            Run(React(grade, onDone));
        }

        public void PlayExit(Action onGone)
        {
            Run(Walk(0f, walkDistance, exitTime, onGone));
        }

        private void Update()
        {
            if (!idle) return;
            idleTime += Time.deltaTime;
            // 숨쉬기: 살짝 위아래 + 세로 늘었다 줄었다
            float s = Mathf.Sin(idleTime * 2.2f);
            figure.anchoredPosition = new Vector2(figure.anchoredPosition.x, s * 3f);
            figure.localScale = new Vector3(baseScale, baseScale * (1f + s * 0.012f), 1f);
        }

        private void Run(IEnumerator co)
        {
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(co);
        }

        private IEnumerator Walk(float fromX, float toX, float duration, Action done)
        {
            idle = false;
            figure.localScale = Vector3.one * baseScale;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float k = t / duration;
                float eased = 1f - (1f - k) * (1f - k); // 감속
                float x = Mathf.Lerp(fromX, toX, eased);
                float y = Mathf.Abs(Mathf.Sin(k * Mathf.PI * hopsPerWalk)) * hopHeight; // 통통
                figure.anchoredPosition = new Vector2(x, y);
                figure.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(k * Mathf.PI * hopsPerWalk * 2f) * 3f);
                yield return null;
            }
            figure.anchoredPosition = new Vector2(toX, 0f);
            figure.localRotation = Quaternion.identity;
            routine = null;
            done?.Invoke();
        }

        private IEnumerator React(JudgeGrade grade, Action done)
        {
            idle = false;
            switch (grade)
            {
                case JudgeGrade.Perfect:  SetFace(Face.Happy);   emote.text = "♥";  emote.color = UiTheme.Pink;   break;
                case JudgeGrade.Okay:     SetFace(Face.Curious); emote.text = "?";  emote.color = UiTheme.Orange; break;
                case JudgeGrade.Fail:     SetFace(Face.Sad);     emote.text = "...";emote.color = UiTheme.Grey;   break;
                case JudgeGrade.Disliked: SetFace(Face.Shocked); emote.text = "!!"; emote.color = UiTheme.Line;   break;
            }

            for (float t = 0f; t < reactionTime; t += Time.deltaTime)
            {
                float k = t / reactionTime;
                var pos = Vector2.zero;
                float rot = 0f;
                switch (grade)
                {
                    case JudgeGrade.Perfect:  pos.y = Mathf.Abs(Mathf.Sin(k * Mathf.PI * 2f)) * 50f; break;      // 두 번 점프
                    case JudgeGrade.Okay:     rot = Mathf.Sin(Mathf.Min(1f, k * 3f) * Mathf.PI * 0.5f) * 10f; break; // 고개 갸웃
                    case JudgeGrade.Fail:     pos.y = -Mathf.Min(1f, k * 3f) * 24f; break;                        // 시무룩
                    case JudgeGrade.Disliked: pos.x = Mathf.Sin(t * 60f) * 14f * (1f - k); break;                // 깜짝 흔들기
                }
                figure.anchoredPosition = pos;
                figure.localRotation = Quaternion.Euler(0, 0, rot);
                yield return null;
            }
            figure.localRotation = Quaternion.identity;
            emote.text = string.Empty;
            routine = null;
            done?.Invoke();
        }

        private enum Face { Normal, Happy, Curious, Sad, Shocked }

        private void SetFace(Face face)
        {
            Vector2 eye = new Vector2(26, 26), mouthSize = new Vector2(50, 10);
            switch (face)
            {
                case Face.Happy:   eye = new Vector2(30, 10); mouthSize = new Vector2(80, 30); break; // 눈웃음 + 크게 웃는 입
                case Face.Curious: eye = new Vector2(26, 30); mouthSize = new Vector2(24, 24); break;
                case Face.Sad:     eye = new Vector2(26, 12); mouthSize = new Vector2(40, 6);  break;
                case Face.Shocked: eye = new Vector2(34, 34); mouthSize = new Vector2(30, 40); break;
            }
            foreach (var e in eyes) e.sizeDelta = eye;
            mouth.sizeDelta = mouthSize;
        }
    }
}
