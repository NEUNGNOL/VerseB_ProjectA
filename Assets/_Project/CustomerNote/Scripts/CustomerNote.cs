using System.Collections.Generic;
using System.Text.RegularExpressions;
using Farm.Data;
using ProjectA.Knowledge;
using UnityEngine;

namespace ProjectA.CustomerNotes
{
    public enum NoteSectionState { Locked, Empty, Listed }

    /// <summary>선호 또는 금기 재료 한 묶음.</summary>
    public class NoteSection
    {
        public struct Item
        {
            public string ingredientId;
            public string text;
            public Sprite icon;
        }

        public NoteSectionState State;
        /// <summary>잠김·없음일 때 보여 줄 문구.</summary>
        public string Message;
        public readonly List<Item> Items = new List<Item>();
    }

    /// <summary>
    /// 손님 노트에 보여 줄 내용. 저장하지 않고 그때그때 Master 데이터와 지식 해금 기록으로 만든다.
    /// </summary>
    public class CustomerNote
    {
        public string RaceId { get; private set; }
        public bool RaceUnlocked { get; private set; }
        public string GuestText { get; private set; }
        public Sprite RaceIcon { get; private set; }
        public NoteSection Preferred { get; private set; }
        public NoteSection Disliked { get; private set; }

        public static CustomerNote Create(CustomerNoteSettings settings, FeatureUnlockService features, CustomerData customer)
        {
            var race = settings.knowledgeDatabase.FindRace(settings.GetRaceId(customer));
            if (race == null)
                Debug.LogWarning($"[손님 노트] '{customer.Id}' 손님의 종족을 찾을 수 없어요. CustomerNoteSettings의 종족 연결을 확인하세요.", settings);

            bool Has(FeatureType feature) => race != null && features.HasFeature(feature, race.Id);
            bool known = Has(settings.raceInfoFeature);
            return new CustomerNote
            {
                RaceId = race != null ? race.Id : null,
                RaceUnlocked = known,
                RaceIcon = known ? race.RaceIcon : null,
                GuestText = known
                    ? settings.guestFormat.Replace("{race}", race.DisplayName).Replace("{name}", customer.DisplayName)
                    : settings.lockedRaceText,
                Preferred = CreateSection(settings, Has(settings.preferredFeature), race != null ? race.PreferredIngredientIds : null,
                    settings.preferredLine, settings.lockedPreferredText, settings.emptyPreferredText),
                Disliked = CreateSection(settings, Has(settings.dislikedFeature), race != null ? race.DislikedIngredientIds : null,
                    settings.dislikedLine, settings.lockedDislikedText, settings.emptyDislikedText)
            };
        }

        private static NoteSection CreateSection(CustomerNoteSettings settings, bool unlocked, IReadOnlyList<string> ids,
            string line, string lockedText, string emptyText)
        {
            var section = new NoteSection();
            if (!unlocked)
            {
                section.State = NoteSectionState.Locked;
                section.Message = lockedText;
                return section;
            }
            foreach (string id in ids)
            {
                if (string.IsNullOrEmpty(id)) continue;
                if (!settings.TryGetIngredient(id, out string name, out Sprite icon))
                {
                    Debug.LogWarning($"[손님 노트] 재료 '{id}'를 찾을 수 없어 ID로 표시해요.", settings);
                    name = id;
                }
                section.Items.Add(new NoteSection.Item { ingredientId = id, icon = icon, text = FillLine(line, name) });
            }
            section.State = section.Items.Count > 0 ? NoteSectionState.Listed : NoteSectionState.Empty;
            section.Message = emptyText;
            return section;
        }

        /// <summary>{ingredient}를 이름으로 바꾸고, {을/를} 같은 조사를 앞 글자 받침에 맞춘다.</summary>
        public static string FillLine(string line, string ingredientName)
        {
            string text = (line ?? "").Replace("{ingredient}", ingredientName);
            return Regex.Replace(text, @"(.?)\{([^{}/]+)/([^{}/]+)\}",
                m => m.Groups[1].Value + (HasFinalConsonant(m.Groups[1].Value) ? m.Groups[2].Value : m.Groups[3].Value));
        }

        private static bool HasFinalConsonant(string s) =>
            s.Length > 0 && s[0] >= '가' && s[0] <= '힣' && (s[0] - '가') % 28 != 0;
    }
}
