using UnityEngine;

namespace DigDeep
{
    /// <summary>도구 등급 8단계: 이름과 색.</summary>
    public static class Grades
    {
        public static readonly string[] Names = { "D", "C", "B", "A", "S", "SS", "SSS", "X" };

        public static readonly Color[] Colors =
        {
            new Color32(0xA8, 0x74, 0x48, 255),   // D 갈색
            new Color32(0x9A, 0xA0, 0xA6, 255),   // C 회색
            new Color32(0x4F, 0xB0, 0x6A, 255),   // B 초록
            new Color32(0x3F, 0x8F, 0xE0, 255),   // A 파랑
            new Color32(0xF2, 0xC2, 0x3A, 255),   // S 금색
            new Color32(0xE0, 0x3C, 0x3C, 255),   // SS 빨강
            new Color32(0xE8, 0x35, 0x8F, 255),   // SSS 분홍
            new Color32(0x22, 0x22, 0x22, 255),   // X 검정
        };

        public static int Max => Names.Length - 1;

        public static string Name(int grade) => Names[Mathf.Clamp(grade, 0, Max)];
        public static Color Color(int grade) => Colors[Mathf.Clamp(grade, 0, Max)];
    }
}
