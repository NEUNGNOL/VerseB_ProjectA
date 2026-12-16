using UnityEngine;

namespace Farm.UI
{
    /// <summary>
    /// 레스토랑 배경음·효과음과 볼륨. Resources/Restaurant/RestaurantSounds 에셋 하나로 쓴다.
    /// 사운드 파일은 Intro/Sound에 있는 것을 참조만 한다 (옮기거나 복사하지 않음).
    /// </summary>
    [CreateAssetMenu(menuName = "Restaurant/Sound Set", fileName = "RestaurantSounds")]
    public class RestaurantSoundSet : ScriptableObject
    {
        public const string ResourcePath = "Restaurant/RestaurantSounds";

        [Header("배경음")]
        [Tooltip("레스토랑 씬에서 반복 재생하는 배경음")]
        public AudioClip bgm;
        [Range(0f, 1f)] public float bgmVolume = 0.4f;

        [Header("효과음")]
        [Tooltip("손질 단계에서 도마를 탭할 때")]
        public AudioClip chop;
        [Tooltip("불 단계에서 팬이 흔들리는 동안 반복")]
        public AudioClip stirFry;
        [Range(0f, 1f)] public float sfxVolume = 0.8f;

        public static RestaurantSoundSet Load() => Resources.Load<RestaurantSoundSet>(ResourcePath);
    }
}
