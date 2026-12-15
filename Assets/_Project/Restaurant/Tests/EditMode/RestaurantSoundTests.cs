using Farm.UI;
using NUnit.Framework;

namespace Farm.Tests
{
    /// <summary>레스토랑 사운드 설정 에셋이 Resources에 있고 클립이 모두 연결돼 있는지.</summary>
    public class RestaurantSoundTests
    {
        [Test]
        public void SoundSet_LoadsWithAllClips()
        {
            var set = RestaurantSoundSet.Load();
            Assert.IsNotNull(set, $"Resources/{RestaurantSoundSet.ResourcePath} 에셋이 없음");
            Assert.IsNotNull(set.bgm, "배경음이 비어 있음");
            Assert.IsNotNull(set.chop, "칼질 소리가 비어 있음");
            Assert.IsNotNull(set.stirFry, "볶기 소리가 비어 있음");
            Assert.That(set.bgmVolume, Is.InRange(0f, 1f));
            Assert.That(set.sfxVolume, Is.InRange(0f, 1f));
        }
    }
}
