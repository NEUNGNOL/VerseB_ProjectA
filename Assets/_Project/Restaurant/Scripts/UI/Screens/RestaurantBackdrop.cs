using System.Collections.Generic;
using Farm.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Farm.UI
{
    /// <summary>
    /// 주문 화면 뒷배경 (식당 실내). 씬을 다시 만들지 않아도 되도록 런타임에 "Wall" 바로 뒤에 끼워 넣는다.
    /// 벽지 줄무늬 · 벽 몰딩 · 나무 징두리 · 창문 · 펜던트 조명 · 선반 · 화분 · 메뉴판.
    /// M2Fx/restaurant_bg 그림이 있으면 코드로 그린 배경 대신 그 그림 한 장을 깐다 (메뉴판은 그대로).
    /// 좌표: 화면 1920x1010 중심 기준. 벽은 y -270~490, 카운터 윗면은 y -170.
    /// </summary>
    public static class RestaurantBackdrop
    {
        public const string RootName = "Backdrop";
        private const string MenuName = "MenuBoard";
        private const int MaxMenuRows = 6;

        private static readonly Color WoodDark  = FxArt.Hex(0x8E6844);
        private static readonly Color WoodMid   = FxArt.Hex(0xC79E72);
        private static readonly Color WoodLine  = FxArt.Hex(0xA9825C);
        private static readonly Color Sky       = FxArt.Hex(0xBFE3F2);
        private static readonly Color Hill      = FxArt.Hex(0x9CCB7A);

        // 런타임에는 UiFactory.Font가 비어 있으므로 화면에 이미 있는 글자의 폰트(한글 SDF)를 빌려 쓴다
        private static TMP_FontAsset font;

        /// <summary>없으면 만든다. 이미 있으면 그대로 돌려준다.</summary>
        public static RectTransform Ensure(Transform screen)
        {
            var existing = screen.Find(RootName);
            if (existing != null) return (RectTransform)existing;

            var sample = screen.GetComponentInChildren<TMP_Text>(true);
            font = sample != null ? sample.font : null;

            var root = UiFactory.Rect(screen, RootName, Vector2.zero, new Vector2(1920, 1010));
            var wall = screen.Find("Wall");
            root.SetSiblingIndex(wall != null ? wall.GetSiblingIndex() + 1 : 0); // 벽 위, 손님·카운터 뒤

            var art = FxArt.RestaurantBackground;
            if (art != null)
            {
                var img = FxArt.Img(root, "Art", Vector2.zero, new Vector2(1920, 1010), Color.white, art);
                img.preserveAspect = false;
            }
            else
            {
                BuildWall(root);
                BuildWindow(root, new Vector2(835, 150), new Vector2(210, 320));
                BuildLamp(root, -250f, 120f);
                BuildLamp(root, 830f, 40f);
                BuildShelf(root);
                BuildPlant(root, new Vector2(-185, -60));
            }

            BuildMenuFrame(root);
            return root;
        }

        /// <summary>기본 요리 5종과 재고가 있는 제철 요리 1종을 표시한다.</summary>
        public static void SetMenu(Transform screen, IReadOnlyList<RecipeData> recipes)
        {
            var root = Ensure(screen);
            if (font == null)
            {
                var sample = screen.GetComponentInChildren<TMP_Text>(true);
                font = sample != null ? sample.font : null;
            }
            var paper = root.Find($"{MenuName}/Paper");
            if (paper == null) return;

            var rows = paper.Find("Rows");
            if (rows != null) UnityEngine.Object.Destroy(rows.gameObject);
            rows = UiFactory.Rect(paper, "Rows", Vector2.zero, new Vector2(270, 300));

            int count = 0;
            for (int i = 0; recipes != null && i < recipes.Count && count < MaxMenuRows; i++)
            {
                var r = recipes[i];
                if (r == null) continue;
                float y = recipes.Count >= 6 ? 106f - count * 46f : 92f - count * 58f;
                if (r.Icon != null)
                {
                    var icon = FxArt.Img(rows, $"Icon{count}", new Vector2(-104, y), new Vector2(42, 42), Color.white, r.Icon);
                    icon.preserveAspect = true;
                }
                var name = Label(rows, $"Name{count}", r.DisplayName, 22, new Vector2(-8, y),
                    new Vector2(140, 44), UiTheme.Text, TextAlignmentOptions.Left);
                Fit(name, 14, 22);
                var price = Label(rows, $"Price{count}", $"{r.Price}G", 22, new Vector2(100, y),
                    new Vector2(64, 44), UiTheme.Header, TextAlignmentOptions.Right);
                Fit(price, 14, 22);
                // 줄 사이 점선 느낌의 얇은 선
                FxArt.Img(rows, $"Rule{count}", new Vector2(0, y - (recipes.Count >= 6 ? 23 : 29)), new Vector2(250, 2), FxArt.Hex(0x3E3229, 0.12f));
                count++;
            }
        }

        // ---------- 벽 ----------

        private static void BuildWall(Transform root)
        {
            // 세로 줄무늬 벽지
            var stripeColor = FxArt.Hex(0x5B4636, 0.045f);
            for (float x = -900f; x <= 960f; x += 120f)
            {
                FxArt.Img(root, "Stripe", new Vector2(x, 215), new Vector2(54, 550), stripeColor);
            }
            // 천장 몰딩
            FxArt.Img(root, "Crown", new Vector2(0, 478), new Vector2(1920, 26), WoodDark);
            FxArt.Img(root, "CrownLine", new Vector2(0, 460), new Vector2(1920, 6), WoodLine);
            // 나무 징두리 (카운터 위로 살짝 보이는 벽 아랫부분)
            FxArt.Img(root, "Wainscot", new Vector2(0, -150), new Vector2(1920, 200), WoodMid);
            for (float x = -880f; x <= 960f; x += 160f)
            {
                FxArt.Img(root, "Plank", new Vector2(x, -150), new Vector2(5, 200), WoodLine);
            }
            FxArt.Img(root, "Rail", new Vector2(0, -50), new Vector2(1920, 20), WoodDark);
            FxArt.Img(root, "RailShine", new Vector2(0, -43), new Vector2(1920, 4), FxArt.Hex(0xB48A60));
        }

        private static void BuildWindow(Transform root, Vector2 pos, Vector2 size)
        {
            var win = UiFactory.Rect(root, "Window", pos, size + new Vector2(28, 28));
            FxArt.Img(win, "Frame", Vector2.zero, size + new Vector2(28, 28), WoodDark);
            FxArt.Img(win, "Sky", Vector2.zero, size, Sky);
            // 바깥 풍경: 언덕 + 구름
            var circle = FxArt.Circle;
            if (circle != null)
            {
                FxArt.Img(win, "Hill", new Vector2(-40, -size.y * 0.5f - 40), new Vector2(size.x * 1.4f, 200), Hill, circle);
                FxArt.Img(win, "HillBack", new Vector2(70, -size.y * 0.5f - 60), new Vector2(size.x * 1.1f, 200),
                    FxArt.Hex(0x86B866), circle);
            }
            var glow = FxArt.Glow;
            if (glow != null)
            {
                FxArt.Img(win, "Cloud", new Vector2(-30, size.y * 0.25f), new Vector2(120, 50), new Color(1, 1, 1, 0.9f), glow);
                FxArt.Img(win, "Cloud2", new Vector2(45, size.y * 0.32f), new Vector2(90, 40), new Color(1, 1, 1, 0.8f), glow);
            }
            // 언덕이 창틀 밖으로 나가지 않게 가린다
            win.gameObject.AddComponent<RectMask2D>();
            // 창살 + 반사광
            FxArt.Img(win, "BarV", Vector2.zero, new Vector2(12, size.y), WoodDark);
            FxArt.Img(win, "BarH", new Vector2(0, size.y * 0.1f), new Vector2(size.x, 12), WoodDark);
            FxArt.Img(win, "Shine", new Vector2(-size.x * 0.25f, size.y * 0.2f), new Vector2(18, size.y * 0.5f),
                new Color(1, 1, 1, 0.35f), null, -20f);
            // 창턱 (마스크 밖에 따로 둔다)
            FxArt.Img(root, "WindowSill", pos + new Vector2(0, -size.y * 0.5f - 22), new Vector2(size.x + 70, 22), WoodDark);
            // 창으로 들어오는 빛줄기
            FxArt.Img(root, "LightShaft", pos + new Vector2(-170, -150), new Vector2(160, 520), new Color(1f, 0.97f, 0.85f, 0.13f), null, -35f);
            FxArt.Img(root, "LightShaft2", pos + new Vector2(-290, -130), new Vector2(70, 460), new Color(1f, 0.97f, 0.85f, 0.10f), null, -35f);
        }

        private static void BuildLamp(Transform root, float x, float cordLength)
        {
            const float top = 465f;
            float shadeY = top - cordLength - 30f;
            var lamp = UiFactory.Rect(root, "Lamp", new Vector2(x, 0), new Vector2(10, 10));
            var glow = FxArt.Glow;
            if (glow != null)
                FxArt.Img(lamp, "LampGlow", new Vector2(0, shadeY - 70), new Vector2(360, 300), FxArt.Hex(0xFFE7A8, 0.45f), glow);
            FxArt.Img(lamp, "Cord", new Vector2(0, top - cordLength * 0.5f), new Vector2(5, cordLength), UiTheme.Line);
            FxArt.Img(lamp, "Cap", new Vector2(0, shadeY + 30), new Vector2(34, 18), UiTheme.Line);
            FxArt.Img(lamp, "Shade", new Vector2(0, shadeY), new Vector2(130, 46), FxArt.Hex(0x4E7A5A));
            FxArt.Img(lamp, "ShadeRim", new Vector2(0, shadeY - 23), new Vector2(150, 10), FxArt.Hex(0x3D6148));
            var circle = FxArt.Circle;
            if (circle != null)
                FxArt.Img(lamp, "Bulb", new Vector2(0, shadeY - 34), new Vector2(44, 44), FxArt.Hex(0xFFF3C4), circle);
        }

        private static void BuildShelf(Transform root)
        {
            // 말풍선 위쪽 벽의 선반 (그릇 · 병 · 냄비)
            const float y = 395f;
            var shelf = UiFactory.Rect(root, "Shelf", new Vector2(300, y), new Vector2(700, 20));
            FxArt.Img(shelf, "Board", Vector2.zero, new Vector2(700, 18), WoodDark);
            FxArt.Img(shelf, "BracketL", new Vector2(-280, -22), new Vector2(14, 30), WoodDark);
            FxArt.Img(shelf, "BracketR", new Vector2(280, -22), new Vector2(14, 30), WoodDark);

            var circle = FxArt.Circle;
            // 쌓인 접시
            for (int i = 0; i < 3; i++)
                FxArt.Img(shelf, "Plate", new Vector2(-250, 14 + i * 9), new Vector2(110 - i * 6, 10), FxArt.Hex(0xF4F0E8));
            // 유리병 3개
            Color[] jar = { FxArt.Hex(0xE8A13C), FxArt.Hex(0xD25B4A), FxArt.Hex(0x7FB35E) };
            for (int i = 0; i < jar.Length; i++)
            {
                float jx = -120 + i * 62;
                FxArt.Img(shelf, "Jar", new Vector2(jx, 40), new Vector2(46, 62), jar[i]);
                FxArt.Img(shelf, "JarLid", new Vector2(jx, 76), new Vector2(50, 12), WoodDark);
                FxArt.Img(shelf, "JarShine", new Vector2(jx - 12, 44), new Vector2(7, 40), new Color(1, 1, 1, 0.35f));
            }
            // 냄비
            FxArt.Img(shelf, "Pot", new Vector2(140, 38), new Vector2(120, 60), FxArt.Hex(0x7A7F87));
            FxArt.Img(shelf, "PotLid", new Vector2(140, 72), new Vector2(128, 10), FxArt.Hex(0x5E636A));
            FxArt.Img(shelf, "PotKnob", new Vector2(140, 82), new Vector2(18, 10), UiTheme.Line);
            FxArt.Img(shelf, "PotHandleL", new Vector2(72, 50), new Vector2(18, 10), FxArt.Hex(0x5E636A));
            FxArt.Img(shelf, "PotHandleR", new Vector2(208, 50), new Vector2(18, 10), FxArt.Hex(0x5E636A));
            // 작은 화분
            FxArt.Img(shelf, "SmallPot", new Vector2(280, 28), new Vector2(50, 40), FxArt.Hex(0xC8704A));
            if (circle != null)
            {
                FxArt.Img(shelf, "SmallLeaf", new Vector2(268, 66), new Vector2(46, 46), FxArt.Hex(0x5FA34A), circle);
                FxArt.Img(shelf, "SmallLeaf2", new Vector2(294, 74), new Vector2(40, 40), FxArt.Hex(0x4E8E3C), circle);
            }
        }

        private static void BuildPlant(Transform root, Vector2 potPos)
        {
            var plant = UiFactory.Rect(root, "Plant", potPos, new Vector2(10, 10));
            var circle = FxArt.Circle;
            if (circle != null)
            {
                Color leaf = FxArt.Hex(0x5FA34A), leafDark = FxArt.Hex(0x4A8A38);
                FxArt.Img(plant, "Leaf", new Vector2(-28, 95), new Vector2(80, 80), leafDark, circle);
                FxArt.Img(plant, "Leaf", new Vector2(30, 105), new Vector2(76, 76), leafDark, circle);
                FxArt.Img(plant, "Leaf", new Vector2(0, 140), new Vector2(84, 84), leaf, circle);
                FxArt.Img(plant, "Leaf", new Vector2(-6, 80), new Vector2(70, 70), leaf, circle);
            }
            FxArt.Img(plant, "Pot", new Vector2(0, 20), new Vector2(90, 80), FxArt.Hex(0xC8704A));
            FxArt.Img(plant, "PotRim", new Vector2(0, 64), new Vector2(104, 18), FxArt.Hex(0xA95A38));
        }

        // ---------- 메뉴판 ----------

        private static void BuildMenuFrame(Transform root)
        {
            var board = UiFactory.Rect(root, MenuName, new Vector2(-795, 215), new Vector2(310, 420));
            FxArt.Img(board, "Shadow", new Vector2(8, -8), new Vector2(310, 420), new Color(0, 0, 0, 0.12f));
            FxArt.Img(board, "Frame", Vector2.zero, new Vector2(310, 420), FxArt.Hex(0x6B4A30));
            // 걸이 끈
            FxArt.Img(board, "StringL", new Vector2(-60, 236), new Vector2(5, 70), UiTheme.Line, null, -30f);
            FxArt.Img(board, "StringR", new Vector2(60, 236), new Vector2(5, 70), UiTheme.Line, null, 30f);
            FxArt.Img(board, "Nail", new Vector2(0, 266), new Vector2(14, 14), UiTheme.Line);

            var paper = FxArt.Img(board, "Paper", Vector2.zero, new Vector2(282, 392), UiTheme.Cream).transform;
            Label(paper, "Title", "메뉴판", 36, new Vector2(0, 160), new Vector2(260, 50), UiTheme.Header);
            FxArt.Img(paper, "TitleLine", new Vector2(0, 130), new Vector2(200, 3), UiTheme.Header);
        }

        private static TMP_Text Label(Transform parent, string name, string value, float size, Vector2 pos, Vector2 box,
            Color color, TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var t = UiFactory.Label(parent, name, value, size, pos, box, color, align);
            if (font != null) t.font = font;
            return t;
        }

        private static void Fit(TMP_Text text, float min, float max)
        {
            text.enableWordWrapping = false;
            text.enableAutoSizing = true;
            text.fontSizeMin = min;
            text.fontSizeMax = max;
        }
    }
}
