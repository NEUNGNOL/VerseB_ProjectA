using System.Diagnostics;

namespace Farm
{
    /// <summary>
    /// 레스토랑 개발용 콘솔 출력. 에디터와 Development Build에서만 남고,
    /// 배포 빌드에서는 호출 자체(문자열 만들기 포함)가 컴파일 때 빠진다.
    /// 경고·오류는 계속 Debug.LogWarning / Debug.LogError를 쓴다.
    /// </summary>
    public static class RestaurantLog
    {
        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public static void Info(string message) => UnityEngine.Debug.Log(message);
    }
}
