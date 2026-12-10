using System.Linq;
using TMPro;
using UnityEditor;

namespace ProjectA.EditorTools
{
    /// <summary>
    /// 동적(Dynamic) TMP 폰트는 화면에 새 글자가 나올 때마다 아틀라스가 바뀌어 에셋 파일이 계속 수정된다.
    /// 그대로 두면 팀원마다 폰트 파일 diff/충돌이 생기므로, 저장 직전에 글자 캐시만 비운다.
    /// (폰트 설정값은 유지, 글자는 실행 시 TTF에서 다시 생성됨)
    /// </summary>
    public class DynamicFontSaveGuard : AssetModificationProcessor
    {
        // 인트로 폰트에만 적용 (다른 팀원의 폰트 에셋은 건드리지 않음)
        private const string ScopeFolder = "Assets/_Project/Intro/";

        private static string[] OnWillSaveAssets(string[] paths)
        {
            foreach (var path in paths.Where(p => p.StartsWith(ScopeFolder) && p.EndsWith(".asset")))
            {
                var font = AssetDatabase.LoadMainAssetAtPath(path) as TMP_FontAsset;
                if (font == null || font.atlasPopulationMode != AtlasPopulationMode.Dynamic) continue;
                if (font.characterTable.Count == 0 && font.glyphTable.Count == 0) continue;
                font.ClearFontAssetData(setAtlasSizeToZero: true);
            }
            return paths;
        }
    }
}
