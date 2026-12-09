using System.Text.RegularExpressions;

namespace ProjectA.Save
{
    /// <summary>닉네임 규칙: 한글(완성형)·영문·숫자, 1~8자. 앞뒤 공백은 제거한다.</summary>
    public static class NicknameValidator
    {
        public const int MinLength = 1;
        public const int MaxLength = 8;
        public const string RuleText = "한글·영문·숫자 1~8자";

        private static readonly Regex Allowed = new Regex("^[가-힣A-Za-z0-9]+$");

        public static bool Validate(string input, out string normalized, out string error)
        {
            normalized = (input ?? "").Trim();
            error = null;
            if (normalized.Length < MinLength)
            {
                error = "닉네임을 입력해 주세요.";
                return false;
            }
            if (normalized.Length > MaxLength)
            {
                error = $"닉네임은 {MaxLength}자 이하로 입력해 주세요.";
                return false;
            }
            if (!Allowed.IsMatch(normalized))
            {
                error = "한글(완성된 글자)·영문·숫자만 사용할 수 있어요. (공백·기호 불가)";
                return false;
            }
            return true;
        }

        private static readonly string[] Adjectives = { "포근한", "반짝이는", "용감한", "느긋한", "씩씩한", "다정한", "졸린", "배고픈" };
        private static readonly string[] Nouns = { "셰프", "요리사", "농부", "주인장", "견습생" };

        public static string RandomName(System.Random rng = null)
        {
            rng ??= new System.Random();
            string name = Adjectives[rng.Next(Adjectives.Length)] + Nouns[rng.Next(Nouns.Length)];
            return name.Length <= MaxLength ? name : name.Substring(0, MaxLength);
        }
    }
}
