using System;
using Gacha.Ads;
using Gacha.Core;
using Gacha.Integration;
using NUnit.Framework;
using ProjectA.Data.Save;
using ProjectA.Save;

namespace Gacha.Tests
{
    /// <summary>광고 보고 티켓 받기: 하루 횟수 규칙 + 진짜 SaveService 연동 (가짜 세이브 파일).</summary>
    public class AdRewardTests
    {
        private class FakeSaveStore : ISaveStore
        {
            public string raw;
            public bool failWrite;

            public bool HasData() => raw != null;

            public bool TryRead(out string r, out string error)
            {
                r = raw;
                error = null;
                return raw != null;
            }

            public bool TryWrite(string r, out string error)
            {
                error = failWrite ? "쓰기 실패 (테스트)" : null;
                if (!failWrite) raw = r;
                return !failWrite;
            }

            public bool TryBackup(string r, out string error)
            {
                error = null;
                return true;
            }

            public void Delete() => raw = null;
        }

        private GachaTestData data;
        private FakeSaveStore file;
        private DateTime now;

        [SetUp]
        public void SetUp()
        {
            data = new GachaTestData();
            data.Database.SetupAdReward(3, 10);
            file = new FakeSaveStore();
            now = new DateTime(2026, 12, 22, 15, 0, 0);
        }

        [TearDown]
        public void TearDown() => data.Destroy();

        private SaveService LoadedSave(int tickets)
        {
            var save = SaveData.CreateNew();
            if (tickets > 0) save.inventory.items.Add(new ItemStack { itemId = GachaIds.TicketItemId, count = tickets });
            file.raw = SaveSerializer.Serialize(save);
            var service = new SaveService(file);
            Assert.AreEqual(SaveLoadStatus.Loaded, service.Load());
            return service;
        }

        private AdRewardService Service(SaveService save) =>
            new AdRewardService(data.Database, new SaveServiceGachaStore(save), () => now);

        private SaveService Reload()
        {
            var s = new SaveService(file);
            Assert.AreEqual(SaveLoadStatus.Loaded, s.Load());
            return s;
        }

        // ── 규칙 ──

        [Test]
        public void 날짜는_yyyyMMdd()
        {
            Assert.AreEqual(20261222, AdRewardRules.DayKey(new DateTime(2026, 12, 22, 23, 59, 59)));
            Assert.AreEqual(20270101, AdRewardRules.DayKey(new DateTime(2027, 1, 1, 0, 0, 0)));
        }

        [Test]
        public void 같은날은_그대로_지난날은_0_시계를_되돌리면_초기화하지_않는다()
        {
            Assert.AreEqual(4, AdRewardRules.CountToday(20261222, 4, 20261222));
            Assert.AreEqual(0, AdRewardRules.CountToday(20261221, 4, 20261222));
            Assert.AreEqual(4, AdRewardRules.CountToday(20261223, 4, 20261222));
            Assert.AreEqual(0, AdRewardRules.CountToday(20261222, -5, 20261222));
            Assert.AreEqual(20261223, AdRewardRules.NextStoredDay(20261223, 20261222));
        }

        [Test]
        public void 브리지_결과_글자를_읽는다_모르는_값은_보상없음()
        {
            Assert.AreEqual(AdShowResult.Completed, RewardedAds.Parse("completed"));
            Assert.AreEqual(AdShowResult.Completed, RewardedAds.Parse(" COMPLETED "));
            Assert.AreEqual(AdShowResult.Skipped, RewardedAds.Parse("skipped"));
            Assert.AreEqual(AdShowResult.NotReady, RewardedAds.Parse("unavailable"));
            Assert.AreEqual(AdShowResult.NotReady, RewardedAds.Parse("notready"));
            Assert.AreEqual(AdShowResult.Failed, RewardedAds.Parse("rewarded"));
            Assert.AreEqual(AdShowResult.Failed, RewardedAds.Parse(null));
        }

        // ── 세이브 연동 ──

        [Test]
        public void 받으면_티켓3장과_횟수1이_파일에_남는다()
        {
            var service = Service(LoadedSave(2));
            Assert.AreEqual(10, service.Remaining);

            Assert.AreEqual(AdClaimFail.None, service.Claim());
            Assert.AreEqual(9, service.Remaining);

            var reloaded = Reload();
            Assert.AreEqual(5, reloaded.GetItemCount(GachaIds.TicketItemId));
            Assert.AreEqual(1, reloaded.Data.adRewards.Count);
            Assert.AreEqual(AdRewardRules.GachaTicketPlacement, reloaded.Data.adRewards[0].placementId);
            Assert.AreEqual(20261222, reloaded.Data.adRewards[0].dayKey);
            Assert.AreEqual(1, reloaded.Data.adRewards[0].count);
        }

        [Test]
        public void 티켓이_없어도_받을수_있다()
        {
            var save = LoadedSave(0);
            Assert.AreEqual(AdClaimFail.None, Service(save).Claim());
            Assert.AreEqual(3, Reload().GetItemCount(GachaIds.TicketItemId));
        }

        [Test]
        public void 하루_10번까지만_받는다()
        {
            var service = Service(LoadedSave(0));
            for (int i = 0; i < 10; i++) Assert.AreEqual(AdClaimFail.None, service.Claim(), $"{i + 1}번째");

            Assert.AreEqual(0, service.Remaining);
            Assert.AreEqual(AdClaimFail.DailyLimitReached, service.Check());
            Assert.AreEqual(AdClaimFail.DailyLimitReached, service.Claim());
            Assert.AreEqual(30, Reload().GetItemCount(GachaIds.TicketItemId));
        }

        [Test]
        public void 다음날이_되면_다시_받는다()
        {
            var service = Service(LoadedSave(0));
            for (int i = 0; i < 10; i++) service.Claim();

            now = now.AddDays(1).Date; // 자정
            Assert.AreEqual(10, service.Remaining);
            Assert.AreEqual(AdClaimFail.None, service.Claim());
            Assert.AreEqual(20261223, Reload().Data.adRewards[0].dayKey);
        }

        [Test]
        public void 시계를_되돌려도_횟수가_다시_차지_않는다()
        {
            var service = Service(LoadedSave(0));
            for (int i = 0; i < 10; i++) service.Claim();

            now = now.AddDays(-1);
            Assert.AreEqual(0, service.Remaining);
            Assert.AreEqual(AdClaimFail.DailyLimitReached, service.Claim());
            Assert.AreEqual(20261222, Reload().Data.adRewards[0].dayKey); // 더 늦은 날짜가 남는다
        }

        [Test]
        public void 저장에_실패하면_티켓과_횟수가_그대로다()
        {
            var save = LoadedSave(2);
            var service = Service(save);
            Assert.AreEqual(AdClaimFail.None, service.Claim()); // 횟수 1, 티켓 5

            file.failWrite = true;
            Assert.AreEqual(AdClaimFail.SaveFailed, service.Claim());
            Assert.AreEqual(5, save.GetItemCount(GachaIds.TicketItemId));
            Assert.AreEqual(1, save.Data.adRewards[0].count);
            Assert.AreEqual(9, service.Remaining);

            file.failWrite = false;
            var reloaded = Reload();
            Assert.AreEqual(5, reloaded.GetItemCount(GachaIds.TicketItemId));
            Assert.AreEqual(1, reloaded.Data.adRewards[0].count);
        }

        [Test]
        public void 처음_받을때_저장에_실패하면_새로_만든_항목도_없어진다()
        {
            var save = LoadedSave(0);
            file.failWrite = true;
            Assert.AreEqual(AdClaimFail.SaveFailed, Service(save).Claim());
            Assert.AreEqual(0, save.GetItemCount(GachaIds.TicketItemId));
            Assert.IsFalse(save.Data.inventory.items.Exists(i => i.itemId == GachaIds.TicketItemId));
            Assert.AreEqual(0, save.Data.adRewards.Count);
        }

        [Serializable]
        private class Envelope
        {
            public int format;
            public string checksum;
            public string payload;
        }

        [Test]
        public void 광고_필드가_없는_예전_세이브도_불러온다()
        {
            string payload = UnityEngine.JsonUtility.ToJson(SaveData.CreateNew());
            Assert.IsTrue(payload.Contains(",\"adRewards\":[]"));
            payload = payload.Replace(",\"adRewards\":[]", ""); // 예전 빌드가 쓴 세이브
            file.raw = UnityEngine.JsonUtility.ToJson(new Envelope
            {
                format = SaveSerializer.EnvelopeFormat,
                checksum = SaveSerializer.Checksum(payload),
                payload = payload,
            });

            var save = new SaveService(file);
            Assert.AreEqual(SaveLoadStatus.Loaded, save.Load());
            Assert.IsNotNull(save.Data.adRewards);
            Assert.AreEqual(10, Service(save).Remaining);
            Assert.AreEqual(AdClaimFail.None, Service(save).Claim());
        }

        [Test]
        public void 보상값이_0이면_광고를_막는다()
        {
            data.Database.SetupAdReward(0, 10);
            Assert.AreEqual(AdClaimFail.InvalidData, Service(LoadedSave(0)).Claim());
            data.Database.SetupAdReward(3, 0);
            Assert.AreEqual(AdClaimFail.InvalidData, Service(LoadedSave(0)).Check());
        }

        [Test]
        public void 세이브가_손상되면_받지_못한다()
        {
            var broken = new SaveService(new FakeSaveStore { raw = "손상된 세이브" });
            Assert.AreEqual(SaveLoadStatus.Corrupted, broken.Load()); // 쓰기 막힘
            var service = new AdRewardService(data.Database, new SaveServiceGachaStore(broken), () => now);
            Assert.AreEqual(AdClaimFail.StoreUnavailable, service.Claim());
            Assert.AreEqual(0, service.Remaining);
        }

        [Test]
        public void 개발메뉴_초기화하면_다시_10번()
        {
            var save = LoadedSave(0);
            var service = Service(save);
            for (int i = 0; i < 10; i++) service.Claim();
            Assert.IsTrue(new SaveServiceGachaStore(save).TryResetAdRewards());
            Assert.AreEqual(10, service.Remaining);
        }
    }
}
