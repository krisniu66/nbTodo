using System;

namespace NbTodo
{
    /// <summary>
    /// Lightweight built-in English (default) / Simplified Chinese localization
    /// </summary>
    public static class L10n
    {
        public static bool IsZh { get; set; }

        public static void SetLanguage(string lang)
        {
            IsZh = string.Equals(lang, "zh", StringComparison.OrdinalIgnoreCase);
        }

        public static string T(string en, string zh)
        {
            return IsZh ? zh : en;
        }

        public static string AccentLabel(string key)
        {
            switch (key)
            {
                case "Blue":   return T("Blue", "系统蓝");
                case "Indigo": return T("Indigo", "靛蓝");
                case "Purple": return T("Purple", "系统紫");
                case "Pink":   return T("Pink", "莓果粉");
                case "Orange": return T("Orange", "暖橙");
                case "Green":  return T("Green", "翠绿");
                case "Teal":   return T("Teal", "青碧");
                default:       return key;
            }
        }

        public static string BgLabel(string key)
        {
            switch (key)
            {
                case "Default":  return T("Default", "经典");
                case "Pure":     return T("Pure", "极简");
                case "Warm":     return T("Warm Paper", "暖纸");
                case "Sky":      return T("Sky", "晴空");
                case "Mint":     return T("Mint", "薄荷");
                case "Lavender": return T("Lavender", "淡紫");
                default:         return key;
            }
        }

        public static string MonthLabel(int year, int month)
        {
            if (IsZh) return string.Format("{0}年 {1}月", year, month);
            string[] months = new string[]
            {
                "Jan", "Feb", "Mar", "Apr", "May", "Jun",
                "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"
            };
            string m = (month >= 1 && month <= 12) ? months[month - 1] : month.ToString();
            return string.Format("{0} {1}", m, year);
        }

        public static string[] WeekdayLabels()
        {
            return IsZh
                ? new string[] { "一", "二", "三", "四", "五", "六", "日" }
                : new string[] { "Mo", "Tu", "We", "Th", "Fr", "Sa", "Su" };
        }
    }
}
