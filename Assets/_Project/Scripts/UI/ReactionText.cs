using Farm.Data;
using Farm.Restaurant;

namespace Farm.UI
{
    /// <summary>판정별 손님 반응 (노션 1-4 반응 톤). 대사 데이터가 생기면 교체한다.</summary>
    public static class ReactionText
    {
        public static string Get(JudgeGrade grade, Species species)
        {
            bool pet = species == Species.Pet;
            switch (grade)
            {
                case JudgeGrade.Perfect:  return pet ? "(꼬리를 흔들며 신나 한다!)" : "와, 바로 이거예요! 감탄했어요!";
                case JudgeGrade.Okay:     return pet ? "(킁킁… 고개를 갸웃한다)" : "오, 이건 처음 보는데… 신기하네요.";
                case JudgeGrade.Fail:     return pet ? "(시무룩하게 귀를 내린다)" : "음… 제가 생각한 거랑은 좀 달라요.";
                case JudgeGrade.Disliked: return pet ? "(깜짝 놀라 뒤로 물러난다!)" : "…이걸요? 정말 몰랐어요?";
                default: return string.Empty;
            }
        }

        public static string GradeName(JudgeGrade grade)
        {
            switch (grade)
            {
                case JudgeGrade.Perfect:  return "완벽";
                case JudgeGrade.Okay:     return "괜찮음";
                case JudgeGrade.Fail:     return "실패";
                case JudgeGrade.Disliked: return "싫어함";
                default: return grade.ToString();
            }
        }
    }
}
