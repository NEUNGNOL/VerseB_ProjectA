using UnityEngine;

namespace ProjectA.Farm
{
    /// <summary>
    /// 농장 카메라 맞춤. 화면 비율이 달라도 농장 영역(Fit Area)이 가로 화면 안에 다 들어오게 Orthographic Size를 정한다.
    /// - 위·아래 UI 자리(Reserved Top/Bottom)를 비워 둔다.
    /// - 전체 배경(Background)은 카메라 화면을 빈틈없이 덮도록 크기를 맞춘다 (비율 유지, 넘치는 부분은 잘림).
    /// - 겹침 순서: 아래쪽(y가 작은) 오브젝트가 앞에 그려지도록 카메라 정렬 축을 (0,1,0)으로 둔다.
    /// - 에디터(플레이 전)에서는 매 프레임 화면 크기를 비교하지 않는다. 에디터의 Screen 크기는 Scene 창·Game 창 등
    ///   지금 그리는 창마다 달라서, 비교하면 카메라·배경을 계속 다시 맞추게 되고
    ///   "GetTransformInfoExpectUpToDate ... RendererUpdateManager.UpdateAll" 경고가 난다.
    ///   플레이 전에는 켜질 때·값을 바꿀 때·'지금 맞추기' 메뉴로만 맞춘다.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Camera))]
    public class FarmCameraFit : MonoBehaviour
    {
        [Tooltip("화면 안에 꼭 들어와야 하는 영역 (월드 좌표, 보통 농장 지형 전체)")]
        [SerializeField] private Rect fitArea = new Rect(-6.5f, -3.6f, 13f, 7.6f);
        [Tooltip("위쪽 UI(농장 이름·닫기)용으로 비워 둘 화면 비율 (0~0.4)")]
        [Range(0f, 0.4f)] [SerializeField] private float reservedTop = 0.08f;
        [Tooltip("아래쪽 UI용으로 비워 둘 화면 비율 (0~0.4)")]
        [Range(0f, 0.4f)] [SerializeField] private float reservedBottom = 0.02f;
        [Tooltip("화면을 덮을 전체 배경 (비워도 됨)")]
        [SerializeField] private SpriteRenderer background;

        private Camera cam;
        private Vector2Int lastScreen;

        private void OnEnable()
        {
            cam = GetComponent<Camera>();
            cam.orthographic = true;
            cam.transparencySortMode = TransparencySortMode.CustomAxis;
            cam.transparencySortAxis = new Vector3(0f, 1f, 0f);
            Fit();
        }

        private void Update()
        {
            if (!Application.isPlaying) return;
            if (Screen.width != lastScreen.x || Screen.height != lastScreen.y) Fit();
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (Application.isPlaying) return;
            // OnValidate 안에서 Transform을 바로 바꾸지 않고 다음 에디터 틱에 맞춘다.
            UnityEditor.EditorApplication.delayCall += () => { if (this != null && isActiveAndEnabled && !Application.isPlaying) Fit(); };
        }
#endif

        [ContextMenu("지금 맞추기")]
        public void Fit()
        {
            if (cam == null) cam = GetComponent<Camera>();
            lastScreen = new Vector2Int(Screen.width, Screen.height);
            float aspect = cam.aspect > 0 ? cam.aspect : 16f / 9f;
            float usable = Mathf.Max(0.2f, 1f - reservedTop - reservedBottom);

            // 세로로 맞춘 크기와 가로로 맞춘 크기 중 큰 쪽 → 둘 다 들어온다.
            float byHeight = fitArea.height / usable * 0.5f;
            float byWidth = fitArea.width / aspect * 0.5f;
            float size = Mathf.Max(byHeight, byWidth);
            if (!Mathf.Approximately(cam.orthographicSize, size)) cam.orthographicSize = size;

            // 비워 둔 위/아래 자리만큼 카메라 중심을 옮긴다.
            float viewH = size * 2f;
            float centerShift = (reservedTop - reservedBottom) * 0.5f * viewH;
            var c = fitArea.center;
            SetPosition(transform, new Vector3(c.x, c.y + centerShift, transform.position.z));

            if (background != null && background.sprite != null)
            {
                Vector2 spriteSize = background.sprite.bounds.size;
                float viewW = viewH * aspect;
                float scale = Mathf.Max(viewW / spriteSize.x, viewH / spriteSize.y);
                var newScale = new Vector3(scale, scale, 1f);
                if ((background.transform.localScale - newScale).sqrMagnitude > 1e-10f) background.transform.localScale = newScale;
                var bp = background.transform.position;
                SetPosition(background.transform, new Vector3(transform.position.x, transform.position.y, bp.z));
            }
        }

        /// <summary>값이 같으면 Transform을 건드리지 않는다 (씬이 괜히 바뀌거나 렌더러를 다시 계산하지 않게).</summary>
        private static void SetPosition(Transform t, Vector3 p)
        {
            if ((t.position - p).sqrMagnitude > 1e-10f) t.position = p;
        }
    }
}
