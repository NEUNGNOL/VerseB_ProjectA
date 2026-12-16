using System;
using System.Collections.Generic;
using System.Text;

namespace ProjectA.Farm
{
    /// <summary>
    /// 재배 효율 문구 (노션 메인 시스템 5-5). 밭 상세창과 펫 배치창이 같이 쓴다.
    /// - 배율 &lt; 1: "30분 → 25분 (17% 단축)"
    /// - 배율 = 1 (반올림해서 0%): "기본 재배 시간 (30분)"
    /// - 배율 &gt; 1: "30분 → 36분 (20% 증가)"
    /// 시간은 분 단위로 반올림해 보여 준다 (타이머는 초 단위 그대로).
    /// </summary>
    public static class FarmEfficiencyText
    {
        /// <summary>배율을 퍼센트로 바꾼 값. 양수면 단축, 음수면 증가. 예: 0.83 → 17, 1.2 → -20.</summary>
        public static int ReducePercent(float multiplier) =>
            (int)Math.Round((1.0 - multiplier) * 100.0, MidpointRounding.AwayFromZero);

        /// <summary>효율 한 줄 문구.</summary>
        public static string Describe(long baseSeconds, float multiplier)
        {
            if (baseSeconds < 0) baseSeconds = 0;
            int pct = ReducePercent(multiplier);
            if (pct == 0) return $"기본 재배 시간 ({Duration(baseSeconds)})";
            long result = (long)Math.Round(baseSeconds * (double)multiplier, MidpointRounding.AwayFromZero);
            string change = pct > 0 ? $"{pct}% 단축" : $"{-pct}% 증가";
            return $"{Duration(baseSeconds)} → {Duration(result)} ({change})";
        }

        /// <summary>
        /// 문구 아래 내역 한 줄. 값은 줄어드는 퍼센트 (단축은 양수, 싫어함 같은 증가는 음수).
        /// 예: [("특기 작물", 15), ("속성 일치", 10)] → "특기 작물 −15% · 속성 일치 −10%". 0인 항목은 뺀다.
        /// </summary>
        public static string Breakdown(IEnumerable<KeyValuePair<string, int>> parts)
        {
            if (parts == null) return "";
            var sb = new StringBuilder();
            foreach (var p in parts)
            {
                if (p.Value == 0 || string.IsNullOrEmpty(p.Key)) continue;
                if (sb.Length > 0) sb.Append(" · ");
                sb.Append(p.Key).Append(' ').Append(p.Value > 0 ? "−" : "+").Append(Math.Abs(p.Value)).Append('%');
            }
            return sb.ToString();
        }

        /// <summary>분 단위로 반올림한 시간. 1분 미만은 초, 60분 이상은 "1시간 20분" (나머지 0분이면 "1시간").</summary>
        public static string Duration(long seconds)
        {
            if (seconds < 0) seconds = 0;
            if (seconds < 60) return $"{seconds}초";
            long minutes = (long)Math.Round(seconds / 60.0, MidpointRounding.AwayFromZero);
            if (minutes < 60) return $"{minutes}분";
            long h = minutes / 60, m = minutes % 60;
            return m == 0 ? $"{h}시간" : $"{h}시간 {m}분";
        }
    }
}
