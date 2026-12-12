using System.Linq;
using Gacha.Core;
using Gacha.EditorTools;
using Gacha.Integration;
using Gacha.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PetManage.EditorTools
{
    /// <summary>
    /// 펫 관리 씬(Scenes/PetManage.unity)을 코드로 만들고 Build Settings에 등록한다.
    /// 가챠와 같은 색 · 둥근 그림 · 폰트를 쓴다. 다시 실행하면 씬을 덮어쓴다.
    /// </summary>
    public static class PetManageSceneBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/" + PetScreenRoute.SceneName + ".unity";
        private const string FontPath = "Assets/_Project/Intro/Fonts/NanumGothic SDF.asset";

        [MenuItem("Tools/Pet Manage/펫 관리 씬 만들기")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var db = GachaDataGenerator.Generate(false);
            GachaUi.Font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            if (GachaUi.Font == null) GachaUi.Font = TMP_Settings.defaultFontAsset;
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

            var screenRt = GachaUi.Stretch(canvasGo.transform, "PetManageScreen");
            screenRt.gameObject.AddComponent<PetManageScreen>().Build(db);

            GachaDataGenerator.EnsureFolder("Assets/_Project/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"[PetManageSceneBuilder] {ScenePath} 생성 완료. 로비 '펫 관리' 또는 가챠 '내 펫'으로 확인하세요.");
        }

        private static void AddToBuildSettings()
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            if (scenes.Any(s => s.path == ScenePath)) return;
            scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            Debug.Log($"[PetManageSceneBuilder] Build Settings에 {ScenePath} 추가");
        }
    }
}
