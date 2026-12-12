using System.Collections.Generic;
using System.Text;
using Gacha.Core;
using Gacha.Integration;
using Gacha.UI;
using UnityEditor;
using UnityEngine;

namespace Gacha.EditorTools
{
    /// <summary>개발용 메뉴: 티켓 지급, 펫 비우기, 시작 펫 넣기, 확률 시뮬레이션.</summary>
    public static class GachaDevTools
    {
        [MenuItem("Tools/Gacha/개발: 티켓 +10")]
        public static void AddTickets()
        {
            if (!Open(out var store)) return;
            if (store.TryAddTickets(10)) Debug.Log($"[Gacha] 티켓 +10 → {store.TicketCount}장");
            else Debug.LogWarning($"[Gacha] 티켓을 넣지 못했어요: {GachaStoreFactory.LastError}");
            RefreshScreen();
        }

        [MenuItem("Tools/Gacha/개발: 보유 펫 모두 비우기")]
        public static void ClearPets()
        {
            if (!EditorUtility.DisplayDialog("보유 펫 비우기", "게임 세이브의 펫을 모두 지워요 (시작 펫 포함).", "지우기", "취소"))
                return;
            if (!Open(out var store)) return;
            if (store.TryClearPets()) Debug.Log($"[Gacha] 펫을 비웠어요. 빈 칸 {store.FreePetSlots}칸");
            else Debug.LogWarning($"[Gacha] 펫을 비우지 못했어요: {GachaStoreFactory.LastError}");
            RefreshScreen();
        }

        [MenuItem("Tools/Gacha/개발: 시작 펫 넣기 (펫이 하나도 없을 때)")]
        public static void GrantStarterPets()
        {
            if (!Open(out var store)) return;
            if (store.TryGrantStarterPets()) Debug.Log($"[Gacha] 시작 펫 3마리를 넣었어요. 빈 칸 {store.FreePetSlots}칸");
            else Debug.LogWarning("[Gacha] 넣지 않았어요 (이미 펫이 있거나 저장 실패).");
            RefreshScreen();
        }

        [MenuItem("Tools/Gacha/개발: 확률 시뮬레이션 1만 회 (저장 안 함)")]
        public static void Simulate()
        {
            var db = AssetDatabase.LoadAssetAtPath<GachaDatabase>(GachaDataGenerator.DatabasePath);
            if (db == null) db = GachaDataGenerator.Generate(false);
            var drawer = new GachaDrawer(db);
            if (drawer.DataError != null)
            {
                Debug.LogError($"[Gacha] 데이터 오류: {drawer.DataError}");
                return;
            }

            const int n = 10000;
            var rng = new SystemRandomSource();
            var byGrade = new Dictionary<PetGrade, int>();
            var byPet = new Dictionary<string, int>();
            for (int i = 0; i < n; i++)
            {
                var pet = drawer.DrawOne(rng);
                byGrade[pet.Grade] = byGrade.TryGetValue(pet.Grade, out var g) ? g + 1 : 1;
                byPet[pet.DisplayName] = byPet.TryGetValue(pet.DisplayName, out var c) ? c + 1 : 1;
            }

            var sb = new StringBuilder($"[Gacha] {n}회 시뮬레이션\n");
            foreach (PetGrade grade in new[] { PetGrade.Normal, PetGrade.Rare, PetGrade.Mythic })
            {
                byGrade.TryGetValue(grade, out var count);
                sb.AppendLine($"{PetText.Grade(grade)}: {count}회 ({count * 100f / n:0.00}%, 목표 {db.RateOf(grade) / 100f:0.##}%)");
            }
            foreach (var pet in db.Pets)
            {
                byPet.TryGetValue(pet.DisplayName, out var count);
                sb.AppendLine($"  {PetText.Grade(pet.Grade)} {pet.DisplayName}: {count}");
            }
            Debug.Log(sb.ToString());
        }

        private static bool Open(out SaveServiceGachaStore store)
        {
            if (GachaStoreFactory.TryOpen(out store)) return true;
            EditorUtility.DisplayDialog("가챠 개발 메뉴",
                "게임 세이브가 없어요. Entry 씬에서 캐릭터를 먼저 만들어 주세요.\n" + GachaStoreFactory.LastError, "확인");
            return false;
        }

        // 플레이 중이면 열린 가챠 화면의 티켓 숫자를 다시 읽는다.
        private static void RefreshScreen()
        {
            if (!Application.isPlaying) return;
            var screen = Object.FindObjectOfType<GachaScreen>();
            if (screen != null) screen.RefreshFromSave();
        }
    }
}
