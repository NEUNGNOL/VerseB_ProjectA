using UnityEngine;

namespace Farm.UI
{
    /// <summary>
    /// 레스토랑 소리 재생. 실행할 때 스스로 AudioSource를 만들어서 씬에 따로 놓을 필요가 없다.
    /// 배경음 1개(반복), 칼질 1개, 볶기 1개(반복)를 각각의 AudioSource로 재생한다.
    /// </summary>
    public class RestaurantAudio : MonoBehaviour
    {
        private RestaurantSoundSet sounds;
        private AudioSource bgmSource;
        private AudioSource chopSource;
        private AudioSource stirSource;
        private bool paused;

        /// <summary>부모 아래에 RestaurantAudio를 하나 만들고 배경음을 시작한다. 사운드 에셋이 없으면 null.</summary>
        public static RestaurantAudio Create(Transform parent)
        {
            var set = RestaurantSoundSet.Load();
            if (set == null)
            {
                Debug.LogWarning($"[RestaurantAudio] Resources/{RestaurantSoundSet.ResourcePath} 에셋이 없어 소리를 끕니다.");
                return null;
            }
            var go = new GameObject("RestaurantAudio");
            go.transform.SetParent(parent, false);
            var audio = go.AddComponent<RestaurantAudio>();
            audio.Init(set);
            return audio;
        }

        private void Init(RestaurantSoundSet set)
        {
            sounds = set;
            bgmSource = NewSource(set.bgm, set.bgmVolume, true);
            chopSource = NewSource(set.chop, set.sfxVolume, false);
            stirSource = NewSource(set.stirFry, set.sfxVolume, true);
            if (bgmSource.clip != null) bgmSource.Play();
        }

        private AudioSource NewSource(AudioClip clip, float volume, bool loop)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.clip = clip;
            s.volume = volume;
            s.loop = loop;
            s.playOnAwake = false;
            s.spatialBlend = 0f; // 2D
            return s;
        }

        /// <summary>도마 탭. 이미 칼질 소리가 나는 중이면 겹치지 않고 이어 간다.</summary>
        public void PlayChop()
        {
            if (paused || chopSource == null || chopSource.clip == null) return;
            if (!chopSource.isPlaying) chopSource.Play();
        }

        /// <summary>팬이 흔들리는 동안 true. 볶기 소리를 켜고 끈다.</summary>
        public void SetStirring(bool stirring)
        {
            if (paused || stirSource == null || stirSource.clip == null) return;
            if (stirring && !stirSource.isPlaying) stirSource.Play();
            else if (!stirring && stirSource.isPlaying) stirSource.Stop();
        }

        /// <summary>일시정지 메뉴가 열리면 모든 소리를 멈췄다가, 닫히면 이어서 재생한다.</summary>
        public void SetPaused(bool value)
        {
            if (paused == value) return;
            paused = value;
            foreach (var s in new[] { bgmSource, chopSource, stirSource })
            {
                if (s == null) continue;
                if (value) s.Pause();
                else s.UnPause();
            }
        }

        public RestaurantSoundSet Sounds => sounds;
    }
}
