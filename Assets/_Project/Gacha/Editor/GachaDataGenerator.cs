using System.Collections.Generic;
using System.IO;
using Gacha.Core;
using UnityEditor;
using UnityEngine;
using E = Gacha.Core.PetElement;
using W = Gacha.Core.PetWork;

namespace Gacha.EditorTools
{
    /// <summary>
    /// 노션 '컨텐츠 리스트 - 펫' 표대로 펫 25종 에셋과 GachaDatabase.asset을 만든다.
    /// 기본은 없는 파일만 만든다 (에디터에서 고친 값은 그대로). 강제 재생성은 표 값으로 덮어쓴다.
    /// 그림은 Art/Pets/{id}.png가 있으면 연결한다 (신화 5종은 아직 그림 없음).
    /// </summary>
    public static class GachaDataGenerator
    {
        public const string DataRoot = "Assets/_Project/Gacha/Data";
        public const string PetRoot = DataRoot + "/Pets";
        public const string DatabasePath = DataRoot + "/GachaDatabase.asset";
        private const string ArtRoot = "Assets/_Project/Gacha/Art/Pets";

        private struct Row
        {
            public string id, name, desc;
            public PetGrade grade;
            public E[] elements;
            public W[] goodAt;
            public W likes, dislikes;
        }

        private static Row R(string id, string name, PetGrade grade, E[] el, W[] good, W like, W dislike, string desc) =>
            new Row { id = id, name = name, grade = grade, elements = el, goodAt = good, likes = like, dislikes = dislike, desc = desc };

        private static E[] El(params E[] e) => e;
        private static W[] Do(params W[] w) => w;

        /// <summary>펫 25종 (이름은 모두 가칭, 노션 표 순서).</summary>
        private static readonly Row[] Rows =
        {
            // 노멀 10
            R("pet_hwarong", "화롱", PetGrade.Normal, El(E.Fire), Do(W.Cooking), W.TomatoFarming, W.MushroomFarming, "꼬리에 작은 불이 붙은 도롱뇽"),
            R("pet_popo", "포포", PetGrade.Normal, El(E.Wind), Do(W.Refilling), W.WheatFarming, W.Cooking, "앞치마를 두른 바람 참새"),
            R("pet_mochi", "모찌", PetGrade.Normal, El(E.Earth), Do(W.PotatoFarming), W.CarrotFarming, W.Cooking, "말랑한 흙빛 대지 슬라임"),
            R("pet_ruru", "루루", PetGrade.Normal, El(E.Water), Do(W.CabbageFarming), W.Refilling, W.Cooking, "머리에 물방울을 얹은 개구리"),
            R("pet_ppyo", "뾰", PetGrade.Normal, El(E.Light), Do(W.TomatoFarming), W.HoneyAppleFarming, W.PotatoFarming, "꼬리가 빛나는 반딧불 햄스터"),
            R("pet_bas", "바스", PetGrade.Normal, El(E.Earth), Do(W.CarrotFarming), W.PotatoFarming, W.Cooking, "낙엽 갈기에 잎사귀 스카프를 두른 고슴도치"),
            R("pet_mongsil", "몽실", PetGrade.Normal, El(E.Water), Do(W.MushroomFarming), W.CabbageFarming, W.Cooking, "파란 물결무늬가 있는 하얀 아기 물범"),
            R("pet_tato", "타토", PetGrade.Normal, El(E.Fire), Do(W.Cooking), W.TomatoFarming, W.CabbageFarming, "꼬리 끝에 불꽃이 붙은 스라소니"),
            R("pet_doro", "도로", PetGrade.Normal, El(E.Wind), Do(W.WheatFarming), W.Refilling, W.MushroomFarming, "바람 소용돌이 망토를 두른 하늘다람쥐"),
            R("pet_kkokko", "꼬꼬", PetGrade.Normal, El(E.Light), Do(W.Refilling), W.HoneyAppleFarming, W.MushroomFarming, "머리에 노란 꽃이 핀 병아리"),
            // 희귀 10
            R("pet_tor", "토르", PetGrade.Rare, El(E.Fire, E.Earth), Do(W.FireChiliFarming), W.Cooking, W.CabbageFarming, "등껍질에 작은 화산이 있는 거북"),
            R("pet_mir", "미르", PetGrade.Rare, El(E.Water), Do(W.MushroomFarming), W.CabbageFarming, W.Cooking, "안개를 두른 수달"),
            R("pet_hwii", "휘이", PetGrade.Rare, El(E.Wind), Do(W.HoneyAppleFarming), W.Refilling, W.PotatoFarming, "꼬리가 바람개비인 다람쥐"),
            R("pet_rumi", "루미", PetGrade.Rare, El(E.Light), Do(W.Cooking), W.Refilling, W.MushroomFarming, "이마에 초승달 무늬가 있는 고양이"),
            // 쑤 = 팀 에셋 pet_mole(새싹 두더지)과 같은 펫이라 ID를 그대로 쓴다.
            R("pet_mole", "쑤", PetGrade.Rare, El(E.Earth, E.Water), Do(W.CarrotFarming), W.PotatoFarming, W.Refilling, "머리에 새싹이 난 두더지"),
            R("pet_bori", "보리", PetGrade.Rare, El(E.Earth, E.Wind), Do(W.WheatFarming), W.PotatoFarming, W.Cooking, "뿔과 꼬리에 밀 이삭이 달린 황금 송아지"),
            R("pet_myo", "묘", PetGrade.Rare, El(E.Water, E.Light), Do(W.Refilling), W.MushroomFarming, W.Cooking, "진주 목걸이와 무지갯빛 지느러미의 물고기 꼬리 고양이"),
            R("pet_rong", "롱", PetGrade.Rare, El(E.Fire, E.Light), Do(W.Cooking), W.FireChiliFarming, W.CabbageFarming, "불꽃 귀와 불꽃 꼬리를 가진 등불 정령"),
            R("pet_iri", "이리", PetGrade.Rare, El(E.Wind, E.Light), Do(W.HoneyAppleFarming), W.Refilling, W.PotatoFarming, "무지갯빛 날개의 솜털 나비"),
            R("pet_yunseul", "윤슬", PetGrade.Rare, El(E.Light), Do(W.TomatoFarming), W.Cooking, W.MushroomFarming, "수정 꼬리와 금빛 장식의 사슴"),
            // 신화 5
            R("pet_hongyeom", "홍염", PetGrade.Mythic, El(E.Fire, E.Light), Do(W.Cooking, W.TomatoFarming), W.FireChiliFarming, W.MushroomFarming, "불꽃 깃털의 불사조 병아리"),
            R("pet_haerang", "해랑", PetGrade.Mythic, El(E.Water, E.Wind), Do(W.CabbageFarming, W.MushroomFarming), W.Refilling, W.Cooking, "물결 갈기를 가진 아기 해룡"),
            R("pet_gomsol", "곰솔", PetGrade.Mythic, El(E.Earth, E.Wind), Do(W.PotatoFarming, W.WheatFarming), W.HoneyAppleFarming, W.Cooking, "등에 작은 숲이 자라는 곰"),
            R("pet_byeolnyang", "별냥", PetGrade.Mythic, El(E.Light, E.Wind), Do(W.Refilling, W.HoneyAppleFarming), W.Cooking, W.PotatoFarming, "별가루를 흘리는 여우"),
            R("pet_momo", "모모", PetGrade.Mythic, El(E.Earth, E.Water), Do(W.CarrotFarming, W.CabbageFarming), W.PotatoFarming, W.FireChiliFarming, "복숭아 꽃잎을 두른 사슴 정령"),
        };

        [MenuItem("Tools/Gacha/펫 데이터 생성 (없는 것만)")]
        public static void GenerateMissing() => Generate(false);

        [MenuItem("Tools/Gacha/펫 데이터 강제 재생성 (노션 표 값으로 덮어쓰기)")]
        public static void GenerateForce()
        {
            if (!EditorUtility.DisplayDialog("펫 데이터 강제 재생성",
                    "펫 25종과 가챠 확률을 노션 표 값으로 덮어써요. 에디터에서 고친 값은 사라져요.", "덮어쓰기", "취소"))
                return;
            Generate(true);
        }

        /// <summary>데이터를 만들고 GachaDatabase를 돌려준다.</summary>
        public static GachaDatabase Generate(bool force)
        {
            EnsureFolder(PetRoot);
            var pets = new List<GachaPetData>();
            int created = 0;
            foreach (var row in Rows)
            {
                string path = $"{PetRoot}/{row.id}.asset";
                var pet = AssetDatabase.LoadAssetAtPath<GachaPetData>(path);
                bool isNew = pet == null;
                if (isNew)
                {
                    pet = ScriptableObject.CreateInstance<GachaPetData>();
                    AssetDatabase.CreateAsset(pet, path);
                    created++;
                }
                if (isNew || force)
                {
                    pet.Setup(row.id, row.name, row.grade, row.elements, row.goodAt, row.likes, row.dislikes, row.desc);
                    pet.SetIcon(LoadIcon(row.id));
                    EditorUtility.SetDirty(pet);
                }
                else if (pet.Icon == null)
                {
                    var icon = LoadIcon(row.id);
                    if (icon != null)
                    {
                        pet.SetIcon(icon);
                        EditorUtility.SetDirty(pet);
                    }
                }
                pets.Add(pet);
            }

            var db = AssetDatabase.LoadAssetAtPath<GachaDatabase>(DatabasePath);
            bool dbNew = db == null;
            if (dbNew)
            {
                db = ScriptableObject.CreateInstance<GachaDatabase>();
                AssetDatabase.CreateAsset(db, DatabasePath);
            }
            if (dbNew || force) db.Setup(pets);
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();

            string error = db.Validate();
            if (error != null) Debug.LogWarning($"[GachaDataGenerator] {error}", db);
            Debug.Log($"[GachaDataGenerator] 펫 {pets.Count}종 준비 완료 (새로 만듦 {created}개). {DatabasePath}");
            return db;
        }

        private static Sprite LoadIcon(string petId)
        {
            string path = $"{ArtRoot}/{petId}.png";
            if (!File.Exists(path)) return null;
            AssetDatabase.ImportAsset(path);
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
