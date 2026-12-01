using System;
using System.Globalization;

namespace DigDeep
{
    /// <summary>1000 미만은 정수, 이후 1.23a / 12.3b / 123c … z 다음은 aa, ab …</summary>
    public static class NumberFormat
    {
        const string Letters = "abcdefghijklmnopqrstuvwxyz";

        public static string Short(double n)
        {
            if (double.IsNaN(n) || double.IsInfinity(n)) return "∞";
            if (n < 0) return "-" + Short(-n);
            if (n < 1000) return Math.Floor(n).ToString("0", CultureInfo.InvariantCulture);

            int e = (int)Math.Floor(Math.Log10(n) / 3);
            double v = Math.Round(n / Math.Pow(1000, e), 9);   // 1e78 / 1000^26 = 0.999… 같은 오차 제거
            if (v >= 1000) { v /= 1000; e++; }          // 로그 오차 보정
            else if (v < 1) { v *= 1000; e--; }

            // 반올림이 아니라 버림: 모자란 돈이 충분해 보이거나 999.99a가 1000a로 보이면 안 된다
            int digits = v < 10 ? 2 : v < 100 ? 1 : 0;
            double scale = Math.Pow(10, digits);
            v = Math.Floor(v * scale + 1e-9) / scale;

            return v.ToString("F" + digits, CultureInfo.InvariantCulture) + Suffix(e);
        }

        static string Suffix(int e)
        {
            if (e <= 26) return Letters[e - 1].ToString();
            int i = e - 27;   // 27 → aa
            return "" + Letters[(i / 26) % 26] + Letters[i % 26];
        }
    }
}
