using System.Collections.Generic;
using System.Linq;
using Gacha.Core;
using Gacha.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Gacha.EditorTools
{
    /// <summary>
    /// 가챠 씬(메인 화면 + 결과 팝업 + 안내 팝업)을 코드로 만들고 Build Settings에 등록한다.
    /// 만든 뒤에는 씬에서 위치·색을 고쳐도 된다 (다시 실행하면 덮어쓰니 주의).
    /// </summary>
    public static class GachaSceneBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/Gacha.unity";
        // 로비와 같은 폰트 (다이내믹 폰트라 한글이 모두 나온다)
        private const string FontPath = "Assets/_Project/Intro/Fonts/NanumGothic SDF.asset";

        [MenuItem("Tools/Gacha/가챠 씬 만들기 (데이터 포함)")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var db = GachaDataGenerator.Generate(false);

            GachaUi.Font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            if (GachaUi.Font == null)
            {
                Debug.LogWarning($"[GachaSceneBuilder] {FontPath} 이(가) 없어 TMP 기본 폰트를 씁니다.");
                GachaUi.Font = TMP_Settings.defaultFontAsset;
            }
            // 둥근 사각형 · 빛 · 배경 그라데이션은 코드로 만든 그림 (Art/UI)
            GachaUi.RoundSprite = GachaUiArtGenerator.Round;
            if (GachaUi.RoundSprite == null)
                GachaUi.RoundSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            GachaUi.GlowSprite = GachaUiArtGenerator.Glow;
            GachaUi.GradientSprite = GachaUiArtGenerator.Gradient;

            try
            {
                BuildScene(db);
            }
            finally
            {
                GachaUi.Font = null;
                GachaUi.RoundSprite = null;
                GachaUi.GlowSprite = null;
                GachaUi.GradientSprite = null;
            }
            AddToBuildSettings();
        }

        private static void BuildScene(GachaDatabase db)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            var screenRt = GachaUi.Stretch(canvasGo.transform, "GachaScreen");
            var screen = screenRt.gameObject.AddComponent<GachaScreen>();
            screen.Build(db);

            GachaDataGenerator.EnsureFolder("Assets/_Project/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"[GachaSceneBuilder] {ScenePath} 생성 완료. Entry 씬에서 Play → 로비 → 가챠로 확인하세요.");
        }

        /// <summary>Build Settings에 가챠 씬이 없으면 맨 뒤에 추가한다.</summary>
        private static void AddToBuildSettings()
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            if (scenes.Any(s => s.path == ScenePath)) return;
            scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            Debug.Log($"[GachaSceneBuilder] Build Settings에 {ScenePath} 추가");
        }
    }
}
