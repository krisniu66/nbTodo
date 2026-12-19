using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace NbTodo
{
    public class TaskItem
    {
        public int Id { get; set; }
        public long CreatedSeq { get; set; }
        public string Project { get; set; }
        public string Title { get; set; }
        public bool IsCompleted { get; set; }
        public string CreatedDate { get; set; }
        public string CompletedDate { get; set; }

        public TaskItem()
        {
            Project = "General";
            Title = "";
            CreatedDate = DateTime.Today.ToString("yyyy-MM-dd");
            CompletedDate = "";
        }
    }

    public class AppSettings
    {
        public string Language { get; set; }        // "en" (default) or "zh"
        public string Theme { get; set; }           // "Light", "Dark", or "System"
        public string AccentColor { get; set; }     // "Blue"|"Indigo"|"Purple"|"Pink"|"Orange"|"Green"|"Teal"
        public string BgPreset { get; set; }        // "Default"|"Pure"|"Warm"|"Sky"|"Mint"|"Lavender"
        public string CloseBehavior { get; set; }   // "MinimizeToTaskbar"|"MinimizeToTray"|"Exit"
        public string Mode { get; set; }            // "Compact" or "Full"
        public bool Topmost { get; set; }
        public bool CompactLocked { get; set; }
        public double Opacity { get; set; }         // 0.45 .. 1.0
        public bool GroupByProject { get; set; }
        public string SortField { get; set; }       // "CreatedDate" or "CompletedDate"
        public bool SortAscending { get; set; }     // true = 早期在上 (default)
        public string LastProject { get; set; }

        public double CompactLeft { get; set; }
        public double CompactTop { get; set; }
        public double CompactWidth { get; set; }
        public double CompactHeight { get; set; }

        public double FullLeft { get; set; }
        public double FullTop { get; set; }
        public double FullWidth { get; set; }
        public double FullHeight { get; set; }

        public AppSettings()
        {
            Language = "en";
            Theme = "System";
            AccentColor = "Blue";
            BgPreset = "Default";
            CloseBehavior = "MinimizeToTaskbar";
            Mode = "Full"; // First run starts in Full mode so user can add tasks right away; subsequent runs restore last mode
            Topmost = true;
            CompactLocked = false;
            Opacity = 0.96;
            GroupByProject = true;
            SortField = "CreatedDate";
            SortAscending = true; // 早期在上
            LastProject = "";

            CompactLeft = -1;
            CompactTop = -1;
            CompactWidth = 370;
            CompactHeight = 430;

            FullLeft = -1;
            FullTop = -1;
            FullWidth = 720;
            FullHeight = 560;
        }
    }

    public class AppData
    {
        public int NextId { get; set; }
        public long NextSeq { get; set; }
        public AppSettings Settings { get; set; }
        public List<TaskItem> Tasks { get; set; }

        public AppData()
        {
            NextId = 1;
            NextSeq = 1;
            Settings = new AppSettings();
            Tasks = new List<TaskItem>();
        }
    }

    public static class DataStore
    {
        public static string GetDataFilePath()
        {
            string exeDir = Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location);
            if (string.IsNullOrEmpty(exeDir)) exeDir = AppDomain.CurrentDomain.BaseDirectory;
            return Path.Combine(exeDir, "todos.json");
        }

        public static bool IsValidDate(string s)
        {
            if (string.IsNullOrWhiteSpace(s) || s.Length != 10) return false;
            DateTime dt;
            return DateTime.TryParseExact(s, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out dt);
        }

        public static AppData Load()
        {
            string path = GetDataFilePath();
            if (!File.Exists(path))
            {
                return new AppData();
            }

            try
            {
                string json = File.ReadAllText(path, Encoding.UTF8);
                JavaScriptSerializer ser = new JavaScriptSerializer();
                ser.MaxJsonLength = int.MaxValue;
                AppData data = ser.Deserialize<AppData>(json);
                if (data == null) data = new AppData();
                if (data.Settings == null) data.Settings = new AppSettings();
                if (data.Tasks == null) data.Tasks = new List<TaskItem>();

                // Sanitize loaded values
                if (string.IsNullOrWhiteSpace(data.Settings.Language)) data.Settings.Language = "en";
                if (string.IsNullOrWhiteSpace(data.Settings.AccentColor)) data.Settings.AccentColor = "Blue";
                if (string.IsNullOrWhiteSpace(data.Settings.BgPreset)) data.Settings.BgPreset = "Default";
                if (string.IsNullOrWhiteSpace(data.Settings.CloseBehavior)) data.Settings.CloseBehavior = "MinimizeToTaskbar";
                if (string.IsNullOrWhiteSpace(data.Settings.SortField)) data.Settings.SortField = "CreatedDate";
                if (data.Settings.Opacity < 0.45 || data.Settings.Opacity > 1.0)
                    data.Settings.Opacity = 0.96;
                if (data.Settings.CompactWidth < 240) data.Settings.CompactWidth = 350;
                if (data.Settings.CompactHeight < 220) data.Settings.CompactHeight = 420;
                if (data.Settings.FullWidth < 560) data.Settings.FullWidth = 700;
                if (data.Settings.FullHeight < 380) data.Settings.FullHeight = 560;

                int maxId = 0;
                long maxSeq = 0;
                string defaultProj = string.Equals(data.Settings.Language, "zh", StringComparison.OrdinalIgnoreCase) ? "未分类" : "General";
                for (int i = 0; i < data.Tasks.Count; i++)
                {
                    TaskItem t = data.Tasks[i];
                    if (string.IsNullOrWhiteSpace(t.Project)) t.Project = defaultProj;
                    if (t.Title == null) t.Title = "";
                    if (!IsValidDate(t.CreatedDate)) t.CreatedDate = DateTime.Today.ToString("yyyy-MM-dd");
                    if (t.CompletedDate == null) t.CompletedDate = "";
                    if (t.Id > maxId) maxId = t.Id;
                    if (t.CreatedSeq <= 0) t.CreatedSeq = t.Id;
                    if (t.CreatedSeq > maxSeq) maxSeq = t.CreatedSeq;
                }
                if (data.NextId <= maxId) data.NextId = maxId + 1;
                if (data.NextSeq <= maxSeq) data.NextSeq = maxSeq + 1;

                return data;
            }
            catch
            {
                // Fallback to backup if main file was damaged
                string bak = path + ".bak";
                if (File.Exists(bak))
                {
                    try
                    {
                        string json = File.ReadAllText(bak, Encoding.UTF8);
                        JavaScriptSerializer ser = new JavaScriptSerializer();
                        ser.MaxJsonLength = int.MaxValue;
                        AppData data = ser.Deserialize<AppData>(json);
                        if (data != null)
                        {
                            if (data.Settings == null) data.Settings = new AppSettings();
                            if (string.IsNullOrWhiteSpace(data.Settings.Language)) data.Settings.Language = "en";
                            if (data.Tasks == null) data.Tasks = new List<TaskItem>();
                            return data;
                        }
                    }
                    catch { }
                }
                return new AppData();
            }
        }

        public static void Save(AppData data)
        {
            string path = GetDataFilePath();
            string tmp = path + ".tmp";
            string bak = path + ".bak";

            string content = SerializePretty(data);
            File.WriteAllText(tmp, content, new UTF8Encoding(false));

            if (File.Exists(path))
            {
                try
                {
                    File.Copy(path, bak, true);
                }
                catch { }
                try
                {
                    File.Replace(tmp, path, null);
                    return;
                }
                catch
                {
                    File.Delete(path);
                }
            }
            File.Move(tmp, path);
        }

        private static string EscapeJson(string s)
        {
            if (s == null) return "";
            StringBuilder sb = new StringBuilder(s.Length + 8);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                switch (c)
                {
                    case '\\': sb.Append("\\\\"); break;
                    case '"': sb.Append("\\\""); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\t': sb.Append("\\t"); break;
                    case '\b': sb.Append("\\b"); break;
                    case '\f': sb.Append("\\f"); break;
                    default:
                        if (c < 0x20)
                            sb.AppendFormat("\\u{0:X4}", (int)c);
                        else
                            sb.Append(c); // Keep UTF-8 Chinese characters human-readable!
                        break;
                }
            }
            return sb.ToString();
        }

        private static string Num(double d)
        {
            return d.ToString("0.##", CultureInfo.InvariantCulture);
        }

        private static string SerializePretty(AppData data)
        {
            AppSettings s = data.Settings ?? new AppSettings();
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("{");
            sb.AppendFormat("  \"NextId\": {0},\r\n", data.NextId);
            sb.AppendFormat("  \"NextSeq\": {0},\r\n", data.NextSeq);
            sb.AppendLine("  \"Settings\": {");
            sb.AppendFormat("    \"Language\": \"{0}\",\r\n", EscapeJson(s.Language));
            sb.AppendFormat("    \"Theme\": \"{0}\",\r\n", EscapeJson(s.Theme));
            sb.AppendFormat("    \"AccentColor\": \"{0}\",\r\n", EscapeJson(s.AccentColor));
            sb.AppendFormat("    \"BgPreset\": \"{0}\",\r\n", EscapeJson(s.BgPreset));
            sb.AppendFormat("    \"CloseBehavior\": \"{0}\",\r\n", EscapeJson(s.CloseBehavior));
            sb.AppendFormat("    \"Mode\": \"{0}\",\r\n", EscapeJson(s.Mode));
            sb.AppendFormat("    \"Topmost\": {0},\r\n", s.Topmost ? "true" : "false");
            sb.AppendFormat("    \"CompactLocked\": {0},\r\n", s.CompactLocked ? "true" : "false");
            sb.AppendFormat("    \"Opacity\": {0},\r\n", Num(s.Opacity));
            sb.AppendFormat("    \"GroupByProject\": {0},\r\n", s.GroupByProject ? "true" : "false");
            sb.AppendFormat("    \"SortField\": \"{0}\",\r\n", EscapeJson(s.SortField));
            sb.AppendFormat("    \"SortAscending\": {0},\r\n", s.SortAscending ? "true" : "false");
            sb.AppendFormat("    \"LastProject\": \"{0}\",\r\n", EscapeJson(s.LastProject));
            sb.AppendFormat("    \"CompactLeft\": {0},\r\n", Num(s.CompactLeft));
            sb.AppendFormat("    \"CompactTop\": {0},\r\n", Num(s.CompactTop));
            sb.AppendFormat("    \"CompactWidth\": {0},\r\n", Num(s.CompactWidth));
            sb.AppendFormat("    \"CompactHeight\": {0},\r\n", Num(s.CompactHeight));
            sb.AppendFormat("    \"FullLeft\": {0},\r\n", Num(s.FullLeft));
            sb.AppendFormat("    \"FullTop\": {0},\r\n", Num(s.FullTop));
            sb.AppendFormat("    \"FullWidth\": {0},\r\n", Num(s.FullWidth));
            sb.AppendFormat("    \"FullHeight\": {0}\r\n", Num(s.FullHeight));
            sb.AppendLine("  },");
            sb.AppendLine("  \"Tasks\": [");

            for (int i = 0; i < data.Tasks.Count; i++)
            {
                TaskItem t = data.Tasks[i];
                sb.AppendLine("    {");
                sb.AppendFormat("      \"Id\": {0},\r\n", t.Id);
                sb.AppendFormat("      \"CreatedSeq\": {0},\r\n", t.CreatedSeq);
                sb.AppendFormat("      \"Project\": \"{0}\",\r\n", EscapeJson(t.Project));
                sb.AppendFormat("      \"Title\": \"{0}\",\r\n", EscapeJson(t.Title));
                sb.AppendFormat("      \"IsCompleted\": {0},\r\n", t.IsCompleted ? "true" : "false");
                sb.AppendFormat("      \"CreatedDate\": \"{0}\",\r\n", EscapeJson(t.CreatedDate));
                sb.AppendFormat("      \"CompletedDate\": \"{0}\"\r\n", EscapeJson(t.CompletedDate));
                sb.Append(i < data.Tasks.Count - 1 ? "    },\r\n" : "    }\r\n");
            }

            sb.AppendLine("  ]");
            sb.AppendLine("}");
            return sb.ToString();
        }

        private static string CsvEscape(string s)
        {
            if (s == null) return "";
            if (s.IndexOfAny(new char[] { ',', '"', '\r', '\n' }) >= 0)
            {
                return "\"" + s.Replace("\"", "\"\"") + "\"";
            }
            return s;
        }

        public static void ExportCsv(string filePath, List<TaskItem> tasks)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine(L10n.T("Project,Task,Status,Created Date,Completed Date", "项目名称,任务内容,状态,添加日期,完成日期"));
            for (int i = 0; i < tasks.Count; i++)
            {
                TaskItem t = tasks[i];
                sb.AppendFormat("{0},{1},{2},{3},{4}\r\n",
                    CsvEscape(t.Project),
                    CsvEscape(t.Title),
                    t.IsCompleted ? L10n.T("Completed", "已完成") : L10n.T("Active", "未完成"),
                    CsvEscape(t.CreatedDate),
                    CsvEscape(t.CompletedDate));
            }
            // UTF-8 with BOM so Microsoft Excel & WPS open Chinese characters cleanly
            File.WriteAllText(filePath, sb.ToString(), new UTF8Encoding(true));
        }
    }

    /// <summary>
    /// Standard HKCU Run registry helper for "Start with Windows" (zero admin required)
    /// </summary>
    public static class AutoStartManager
    {
        private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string ValueName = "nbTodo";

        public static string GetExecutablePath()
        {
            return Assembly.GetExecutingAssembly().Location;
        }

        public static bool IsEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, false))
                {
                    if (key == null) return false;
                    string val = key.GetValue(ValueName) as string;
                    if (string.IsNullOrWhiteSpace(val)) return false;
                    string cleaned = val.Trim().Trim('"');
                    return string.Equals(cleaned, GetExecutablePath(), StringComparison.OrdinalIgnoreCase);
                }
            }
            catch
            {
                return false;
            }
        }

        public static bool SetEnabled(bool enable)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, true))
                {
                    if (key == null) return false;
                    if (enable)
                    {
                        key.SetValue(ValueName, "\"" + GetExecutablePath() + "\"", RegistryValueKind.String);
                    }
                    else
                    {
                        key.DeleteValue(ValueName, false);
                    }
                    return true;
                }
            }
            catch
            {
                return false;
            }
        }
    }
}
