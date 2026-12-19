using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Shapes;
using Microsoft.Win32;

namespace NbTodo
{
    public class ProjectColorSet
    {
        public SolidColorBrush Dot { get; set; }
        public SolidColorBrush TagBg { get; set; }
        public SolidColorBrush TagFg { get; set; }
    }

    public class AccentPreset
    {
        public string Key { get; set; }
        public string Label { get; set; }
        public string LightHex { get; set; }
        public string LightHoverHex { get; set; }
        public string LightSoftHex { get; set; }
        public string LightBorderHex { get; set; }
        public string DarkHex { get; set; }
        public string DarkHoverHex { get; set; }
        public string DarkSoftHex { get; set; }
        public string DarkBorderHex { get; set; }
    }

    public class BgPresetInfo
    {
        public string Key { get; set; }
        public string Label { get; set; }
        public string LightSwatch { get; set; }
        public string DarkSwatch { get; set; }
        // Light tokens: BgWindow, BgHeader, BgSurface, BgSurface2, BgSegTrack, BgRowHover, BorderWindow, Separator
        public string LWin { get; set; }
        public string LHdr { get; set; }
        public string LSurf { get; set; }
        public string LSurf2 { get; set; }
        public string LSeg { get; set; }
        public string LRowHov { get; set; }
        public string LRem { get; set; }
        public string LSep { get; set; }
        // Dark tokens
        public string DWin { get; set; }
        public string DHdr { get; set; }
        public string DSurf { get; set; }
        public string DSurf2 { get; set; }
        public string DSeg { get; set; }
        public string DRowHov { get; set; }
        public string DRem { get; set; }
        public string DSep { get; set; }
    }

    /// <summary>
    /// Apple iOS Human Interface Guidelines (HIG) visual tokens & controls
    /// </summary>
    public static class ThemeManager
    {
        public static readonly AccentPreset[] AccentPresets = new AccentPreset[]
        {
            new AccentPreset { Key = "Blue",   Label = "系统蓝", LightHex = "#007AFF", LightHoverHex = "#0066D6", LightSoftHex = "#E5F1FF", LightBorderHex = "#B8D9FF", DarkHex = "#0A84FF", DarkHoverHex = "#409CFF", DarkSoftHex = "#162E4A", DarkBorderHex = "#244E80" },
            new AccentPreset { Key = "Indigo", Label = "靛蓝",   LightHex = "#5856D6", LightHoverHex = "#4745BA", LightSoftHex = "#EEEEFF", LightBorderHex = "#C8C7F5", DarkHex = "#5E5CE6", DarkHoverHex = "#7D7AFF", DarkSoftHex = "#232245", DarkBorderHex = "#3E3D7A" },
            new AccentPreset { Key = "Purple", Label = "系统紫", LightHex = "#AF52DE", LightHoverHex = "#973BC6", LightSoftHex = "#F7ECFC", LightBorderHex = "#E1BEF2", DarkHex = "#BF5AF2", DarkHoverHex = "#D282FA", DarkSoftHex = "#331D42", DarkBorderHex = "#5C3578" },
            new AccentPreset { Key = "Pink",   Label = "莓果粉", LightHex = "#FF2D55", LightHoverHex = "#DE1B41", LightSoftHex = "#FFE8EE", LightBorderHex = "#FFC0CF", DarkHex = "#FF375F", DarkHoverHex = "#FF6482", DarkSoftHex = "#3D1823", DarkBorderHex = "#752940" },
            new AccentPreset { Key = "Orange", Label = "暖橙",   LightHex = "#FF9500", LightHoverHex = "#DF8000", LightSoftHex = "#FFF3E0", LightBorderHex = "#FFD89E", DarkHex = "#FF9F0A", DarkHoverHex = "#FFB340", DarkSoftHex = "#3B2B14", DarkBorderHex = "#704E1D" },
            new AccentPreset { Key = "Green",  Label = "翠绿",   LightHex = "#34C759", LightHoverHex = "#28AD49", LightSoftHex = "#E6F8EB", LightBorderHex = "#B6EBC3", DarkHex = "#30D158", DarkHoverHex = "#5CE07B", DarkSoftHex = "#153420", DarkBorderHex = "#236139" },
            new AccentPreset { Key = "Teal",   Label = "青碧",   LightHex = "#00A8A8", LightHoverHex = "#008E8E", LightSoftHex = "#E4F8F8", LightBorderHex = "#B0E6E6", DarkHex = "#32D4D4", DarkHoverHex = "#63E6E6", DarkSoftHex = "#133536", DarkBorderHex = "#226163" }
        };

        public static readonly BgPresetInfo[] BgPresets = new BgPresetInfo[]
        {
            new BgPresetInfo {
                Key = "Default", Label = "经典", LightSwatch = "#F2F2F7", DarkSwatch = "#1C1C1E",
                LWin = "#F2F2F7", LHdr = "#F9F9FB", LSurf = "#FFFFFF", LSurf2 = "#E8E8ED", LSeg = "#E3E3E8", LRowHov = "#F7F7FA", LRem = "#D8D8DF", LSep = "#E5E5EA",
                DWin = "#1C1C1E", DHdr = "#242426", DSurf = "#2C2C2E", DSurf2 = "#3A3A3C", DSeg = "#2C2C2E", DRowHov = "#353538", DRem = "#38383A", DSep = "#38383A"
            },
            new BgPresetInfo {
                Key = "Pure", Label = "极简", LightSwatch = "#FFFFFF", DarkSwatch = "#101012",
                LWin = "#FFFFFF", LHdr = "#FFFFFF", LSurf = "#F7F7F9", LSurf2 = "#ECECF0", LSeg = "#E6E6EB", LRowHov = "#EFEFF4", LRem = "#DCDCE2", LSep = "#E6E6EB",
                DWin = "#101012", DHdr = "#161619", DSurf = "#1C1C20", DSurf2 = "#2A2A30", DSeg = "#1E1E23", DRowHov = "#26262C", DRem = "#2C2C32", DSep = "#2B2B30"
            },
            new BgPresetInfo {
                Key = "Warm", Label = "暖纸", LightSwatch = "#F7F1E1", DarkSwatch = "#24201A",
                LWin = "#F7F1E1", LHdr = "#FBF7EC", LSurf = "#FFFDF8", LSurf2 = "#ECE3CE", LSeg = "#E7DEC8", LRowHov = "#F9F4E8", LRem = "#DFD5BC", LSep = "#EAE1CC",
                DWin = "#211E19", DHdr = "#29251F", DSurf = "#302B24", DSurf2 = "#3F3930", DSeg = "#302B24", DRowHov = "#3A342C", DRem = "#403A30", DSep = "#3F3930"
            },
            new BgPresetInfo {
                Key = "Sky", Label = "晴空", LightSwatch = "#EBF3FF", DarkSwatch = "#151E2B",
                LWin = "#EBF3FF", LHdr = "#F4F8FF", LSurf = "#FFFFFF", LSurf2 = "#DCE8FA", LSeg = "#D6E4F8", LRowHov = "#F2F7FF", LRem = "#C9DCF5", LSep = "#DCE8F7",
                DWin = "#151E2B", DHdr = "#1B2636", DSurf = "#212E42", DSurf2 = "#2D3D54", DSeg = "#212E42", DRowHov = "#29384F", DRem = "#30415C", DSep = "#2E3F59"
            },
            new BgPresetInfo {
                Key = "Mint", Label = "薄荷", LightSwatch = "#EAF7F0", DarkSwatch = "#15231C",
                LWin = "#EAF7F0", LHdr = "#F4FBF7", LSurf = "#FFFFFF", LSurf2 = "#D7EFE2", LSeg = "#D0EBDC", LRowHov = "#F1FAF5", LRem = "#C2E3D1", LSep = "#D7ECE0",
                DWin = "#15231C", DHdr = "#1B2C24", DSurf = "#21362C", DSurf2 = "#2D463A", DSeg = "#21362C", DRowHov = "#284034", DRem = "#304B3E", DSep = "#2E473B"
            },
            new BgPresetInfo {
                Key = "Lavender", Label = "淡紫", LightSwatch = "#F3EFFC", DarkSwatch = "#1E1A2B",
                LWin = "#F3EFFC", LHdr = "#F9F7FE", LSurf = "#FFFFFF", LSurf2 = "#E5DDF7", LSeg = "#DFD6F5", LRowHov = "#F6F3FD", LRem = "#D4C8EE", LSep = "#E4DCF5",
                DWin = "#1E1A2B", DHdr = "#262136", DSurf = "#2E2842", DSurf2 = "#3D3557", DSeg = "#2E2842", DRowHov = "#38304F", DRem = "#40385C", DSep = "#3D3557"
            }
        };

        public static AccentPreset FindAccent(string key)
        {
            for (int i = 0; i < AccentPresets.Length; i++)
                if (string.Equals(AccentPresets[i].Key, key, StringComparison.OrdinalIgnoreCase))
                    return AccentPresets[i];
            return AccentPresets[0];
        }

        public static BgPresetInfo FindBgPreset(string key)
        {
            for (int i = 0; i < BgPresets.Length; i++)
                if (string.Equals(BgPresets[i].Key, key, StringComparison.OrdinalIgnoreCase))
                    return BgPresets[i];
            return BgPresets[0];
        }
        // Official iOS System Accent Colors for project categories
        // Blue, Green, Orange, Indigo, Pink, Teal
        private static readonly string[,] ProjectHex = new string[,]
        {
            // DotLight, DotDark, LightBg, LightFg, DarkBg, DarkFg
            { "#007AFF", "#0A84FF", "#E5F1FF", "#0066D6", "#162C46", "#64B5FF" },
            { "#34C759", "#30D158", "#E6F8EB", "#1F8A3D", "#153320", "#65E084" },
            { "#FF9500", "#FF9F0A", "#FFF3E0", "#C97000", "#3B2B14", "#FFB84D" },
            { "#5856D6", "#5E5CE6", "#EEEEFF", "#4644B8", "#232245", "#9B99FF" },
            { "#FF2D55", "#FF375F", "#FFE8EE", "#CC1B3E", "#3D1823", "#FF7893" },
            { "#00C7BE", "#63E6E2", "#E4FAF9", "#008B85", "#133536", "#7CECE8" }
        };

        public static bool IsSystemDarkTheme()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    if (key != null)
                    {
                        object val = key.GetValue("AppsUseLightTheme");
                        if (val is int)
                        {
                            return ((int)val) == 0;
                        }
                    }
                }
            }
            catch { }
            return false;
        }

        public static SolidColorBrush BrushFromHex(string hex)
        {
            Color c = (Color)ColorConverter.ConvertFromString(hex);
            SolidColorBrush b = new SolidColorBrush(c);
            b.Freeze();
            return b;
        }

        public static Color ColorFromHex(string hex)
        {
            return (Color)ColorConverter.ConvertFromString(hex);
        }

        public static ProjectColorSet GetProjectColors(string projectName, bool isDark)
        {
            if (string.IsNullOrEmpty(projectName)) projectName = "未分类";
            // Improved FNV-1a hash for clean color spread across short Chinese names
            uint h = 2166136261u;
            for (int i = 0; i < projectName.Length; i++)
            {
                h ^= projectName[i];
                h *= 16777619u;
            }
            int idx = (int)(h % (uint)ProjectHex.GetLength(0));
            ProjectColorSet set = new ProjectColorSet();
            set.Dot = BrushFromHex(isDark ? ProjectHex[idx, 1] : ProjectHex[idx, 0]);
            set.TagBg = BrushFromHex(isDark ? ProjectHex[idx, 4] : ProjectHex[idx, 2]);
            set.TagFg = BrushFromHex(isDark ? ProjectHex[idx, 5] : ProjectHex[idx, 3]);
            return set;
        }

        public static void ApplyTheme(ResourceDictionary resources, bool isDark, string accentKey, string bgPresetKey)
        {
            AccentPreset acc = FindAccent(accentKey);
            BgPresetInfo bg = FindBgPreset(bgPresetKey);

            if (isDark)
            {
                resources["BgWindow"]        = BrushFromHex(bg.DWin);
                resources["BgHeader"]        = BrushFromHex(bg.DHdr);
                resources["BgSurface"]        = BrushFromHex(bg.DSurf);
                resources["BgSurface2"]       = BrushFromHex(bg.DSurf2);
                resources["BgSegTrack"]       = BrushFromHex(bg.DSurf);
                resources["BgSegTrackOnCard"] = BrushFromHex(bg.DWin);
                resources["BgSegActive"]      = BrushFromHex(bg.DSurf2);
                resources["BgRowHover"]      = BrushFromHex(bg.DRowHov);
                resources["BgHover"]         = BrushFromHex(bg.DSurf2);
                resources["BorderWindow"]    = BrushFromHex(bg.DRem);
                resources["BorderColor"]     = BrushFromHex(bg.DSep);
                resources["SeparatorColor"]  = BrushFromHex(bg.DSep);
                resources["BorderStrong"]    = BrushFromHex("#58585E");
                resources["TextPrimary"]     = BrushFromHex("#FFFFFF");
                resources["TextSecondary"]   = BrushFromHex("#AEAEB2");
                resources["TextMuted"]       = BrushFromHex("#8E8E93");
                resources["AccentBrush"]     = BrushFromHex(acc.DarkHex);
                resources["AccentHover"]     = BrushFromHex(acc.DarkHoverHex);
                resources["AccentSoft"]      = BrushFromHex(acc.DarkSoftHex);
                resources["AccentBorder"]    = BrushFromHex(acc.DarkBorderHex);
                resources["PinActiveBg"]     = BrushFromHex("#3B2B14");
                resources["PinActiveFg"]     = BrushFromHex("#FF9F0A");
                resources["SuccessBrush"]    = BrushFromHex("#30D158");
                resources["SuccessSoft"]     = BrushFromHex("#153420");
                resources["DangerBrush"]     = BrushFromHex("#FF453A");
                resources["DangerSoft"]      = BrushFromHex("#3D1B1A");
                resources["ToastBg"]         = BrushFromHex("#F2F2F7");
                resources["ToastFg"]         = BrushFromHex("#1C1C1E");
                resources["OverlayMask"]     = BrushFromHex("#8A000000");
                resources["SliderTrack"]     = BrushFromHex("#48484A");
                resources["ShadowColor"]     = ColorFromHex("#000000");
                resources["ShadowOpacity"]   = 0.52;
            }
            else
            {
                resources["BgWindow"]        = BrushFromHex(bg.LWin);
                resources["BgHeader"]        = BrushFromHex(bg.LHdr);
                resources["BgSurface"]        = BrushFromHex(bg.LSurf);
                resources["BgSurface2"]       = BrushFromHex(bg.LSurf2);
                resources["BgSegTrack"]       = BrushFromHex(bg.LSeg);
                resources["BgSegTrackOnCard"] = BrushFromHex(bg.LSeg);
                resources["BgSegActive"]      = BrushFromHex("#FFFFFF");
                resources["BgRowHover"]      = BrushFromHex(bg.LRowHov);
                resources["BgHover"]         = BrushFromHex(bg.LSurf2);
                resources["BorderWindow"]    = BrushFromHex(bg.LRem);
                resources["BorderColor"]     = BrushFromHex(bg.LSep);
                resources["SeparatorColor"]  = BrushFromHex(bg.LSep);
                resources["BorderStrong"]    = BrushFromHex("#C7C7CC");
                resources["TextPrimary"]     = BrushFromHex("#1C1C1E");
                resources["TextSecondary"]   = BrushFromHex("#6C6C70");
                resources["TextMuted"]       = BrushFromHex("#8E8E93");
                resources["AccentBrush"]     = BrushFromHex(acc.LightHex);
                resources["AccentHover"]     = BrushFromHex(acc.LightHoverHex);
                resources["AccentSoft"]      = BrushFromHex(acc.LightSoftHex);
                resources["AccentBorder"]    = BrushFromHex(acc.LightBorderHex);
                resources["PinActiveBg"]     = BrushFromHex("#FFF3E0");
                resources["PinActiveFg"]     = BrushFromHex("#FF9500");
                resources["SuccessBrush"]    = BrushFromHex("#34C759");
                resources["SuccessSoft"]     = BrushFromHex("#E6F8EB");
                resources["DangerBrush"]     = BrushFromHex("#FF3B30");
                resources["DangerSoft"]      = BrushFromHex("#FFEBE9");
                resources["ToastBg"]         = BrushFromHex("#1C1C1E");
                resources["ToastFg"]         = BrushFromHex("#FFFFFF");
                resources["OverlayMask"]     = BrushFromHex("#48000000");
                resources["SliderTrack"]     = BrushFromHex("#D1D1D6");
                resources["ShadowColor"]     = ColorFromHex("#1C1C1E");
                resources["ShadowOpacity"]   = 0.18;
            }
        }

        public static ResourceDictionary CreateControlStyles()
        {
            string xaml = @"
<ResourceDictionary xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation""
                    xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml"">

    <!-- iOS Style ToolTip -->
    <Style TargetType=""ToolTip"">
        <Setter Property=""Background"" Value=""{DynamicResource BgSurface}"" />
        <Setter Property=""Foreground"" Value=""{DynamicResource TextPrimary}"" />
        <Setter Property=""BorderBrush"" Value=""{DynamicResource BorderColor}"" />
        <Setter Property=""BorderThickness"" Value=""1"" />
        <Setter Property=""Padding"" Value=""10,5"" />
        <Setter Property=""FontSize"" Value=""11.5"" />
        <Setter Property=""HasDropShadow"" Value=""True"" />
    </Style>

    <!-- iOS Circular/Rounded Toolbar Icon Button -->
    <Style x:Key=""IconBtnStyle"" TargetType=""Button"">
        <Setter Property=""Background"" Value=""Transparent"" />
        <Setter Property=""Foreground"" Value=""{DynamicResource TextSecondary}"" />
        <Setter Property=""BorderThickness"" Value=""0"" />
        <Setter Property=""Cursor"" Value=""Hand"" />
        <Setter Property=""FocusVisualStyle"" Value=""{x:Null}"" />
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""Button"">
                    <Border x:Name=""bd"" Background=""{TemplateBinding Background}""
                            BorderBrush=""{TemplateBinding BorderBrush}""
                            BorderThickness=""{TemplateBinding BorderThickness}""
                            CornerRadius=""13"" Padding=""{TemplateBinding Padding}"">
                        <ContentPresenter HorizontalAlignment=""Center"" VerticalAlignment=""Center"" />
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property=""IsMouseOver"" Value=""True"">
                            <Setter TargetName=""bd"" Property=""Background"" Value=""{DynamicResource BgHover}"" />
                            <Setter Property=""Foreground"" Value=""{DynamicResource TextPrimary}"" />
                        </Trigger>
                        <Trigger Property=""IsPressed"" Value=""True"">
                            <Setter TargetName=""bd"" Property=""Opacity"" Value=""0.72"" />
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <!-- iOS Danger Icon Button -->
    <Style x:Key=""DangerIconBtnStyle"" TargetType=""Button"" BasedOn=""{StaticResource IconBtnStyle}"">
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""Button"">
                    <Border x:Name=""bd"" Background=""{TemplateBinding Background}""
                            CornerRadius=""13"" Padding=""{TemplateBinding Padding}"">
                        <ContentPresenter HorizontalAlignment=""Center"" VerticalAlignment=""Center"" />
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property=""IsMouseOver"" Value=""True"">
                            <Setter TargetName=""bd"" Property=""Background"" Value=""{DynamicResource DangerSoft}"" />
                            <Setter Property=""Foreground"" Value=""{DynamicResource DangerBrush}"" />
                        </Trigger>
                        <Trigger Property=""IsPressed"" Value=""True"">
                            <Setter TargetName=""bd"" Property=""Opacity"" Value=""0.72"" />
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <!-- iOS Tonal Pill Button (No harsh outline) -->
    <Style x:Key=""PillBtnStyle"" TargetType=""Button"">
        <Setter Property=""Background"" Value=""{DynamicResource BgSurface2}"" />
        <Setter Property=""Foreground"" Value=""{DynamicResource TextPrimary}"" />
        <Setter Property=""BorderThickness"" Value=""0"" />
        <Setter Property=""Padding"" Value=""10,4"" />
        <Setter Property=""FontSize"" Value=""12"" />
        <Setter Property=""Cursor"" Value=""Hand"" />
        <Setter Property=""FocusVisualStyle"" Value=""{x:Null}"" />
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""Button"">
                    <Border x:Name=""bd"" Background=""{TemplateBinding Background}""
                            BorderBrush=""{TemplateBinding BorderBrush}""
                            BorderThickness=""{TemplateBinding BorderThickness}""
                            CornerRadius=""13"" Padding=""{TemplateBinding Padding}"">
                        <ContentPresenter HorizontalAlignment=""Center"" VerticalAlignment=""Center"" />
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property=""IsMouseOver"" Value=""True"">
                            <Setter TargetName=""bd"" Property=""Opacity"" Value=""0.86"" />
                        </Trigger>
                        <Trigger Property=""IsPressed"" Value=""True"">
                            <Setter TargetName=""bd"" Property=""Opacity"" Value=""0.68"" />
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <!-- Left-Aligned Stretch Group Header Button (iOS Inset Section Header) -->
    <Style x:Key=""GroupHdrBtnStyle"" TargetType=""Button"">
        <Setter Property=""Background"" Value=""Transparent"" />
        <Setter Property=""Foreground"" Value=""{DynamicResource TextSecondary}"" />
        <Setter Property=""BorderThickness"" Value=""0"" />
        <Setter Property=""HorizontalContentAlignment"" Value=""Stretch"" />
        <Setter Property=""Cursor"" Value=""Hand"" />
        <Setter Property=""FocusVisualStyle"" Value=""{x:Null}"" />
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""Button"">
                    <Border x:Name=""bd"" Background=""{TemplateBinding Background}""
                            CornerRadius=""8"" Padding=""{TemplateBinding Padding}"">
                        <ContentPresenter HorizontalAlignment=""Stretch"" VerticalAlignment=""Center"" />
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property=""IsMouseOver"" Value=""True"">
                            <Setter TargetName=""bd"" Property=""Background"" Value=""{DynamicResource BgHover}"" />
                        </Trigger>
                        <Trigger Property=""IsPressed"" Value=""True"">
                            <Setter TargetName=""bd"" Property=""Opacity"" Value=""0.75"" />
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <!-- Excel-Style Interactive Column Header Button -->
    <Style x:Key=""ColHdrBtnStyle"" TargetType=""Button"">
        <Setter Property=""Background"" Value=""Transparent"" />
        <Setter Property=""Foreground"" Value=""{DynamicResource TextMuted}"" />
        <Setter Property=""BorderThickness"" Value=""0"" />
        <Setter Property=""Padding"" Value=""6,3"" />
        <Setter Property=""FontSize"" Value=""11.5"" />
        <Setter Property=""FontWeight"" Value=""Medium"" />
        <Setter Property=""Cursor"" Value=""Hand"" />
        <Setter Property=""FocusVisualStyle"" Value=""{x:Null}"" />
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""Button"">
                    <Border x:Name=""bd"" Background=""{TemplateBinding Background}""
                            CornerRadius=""6"" Padding=""{TemplateBinding Padding}"">
                        <ContentPresenter HorizontalAlignment=""{TemplateBinding HorizontalContentAlignment}"" VerticalAlignment=""Center"" />
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property=""IsMouseOver"" Value=""True"">
                            <Setter TargetName=""bd"" Property=""Background"" Value=""{DynamicResource BgHover}"" />
                            <Setter Property=""Foreground"" Value=""{DynamicResource TextPrimary}"" />
                        </Trigger>
                        <Trigger Property=""IsPressed"" Value=""True"">
                            <Setter TargetName=""bd"" Property=""Opacity"" Value=""0.75"" />
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <!-- Popup Filter Menu Item Button -->
    <Style x:Key=""MenuRowBtnStyle"" TargetType=""Button"">
        <Setter Property=""Background"" Value=""Transparent"" />
        <Setter Property=""Foreground"" Value=""{DynamicResource TextPrimary}"" />
        <Setter Property=""BorderThickness"" Value=""0"" />
        <Setter Property=""Padding"" Value=""9,6"" />
        <Setter Property=""FontSize"" Value=""12"" />
        <Setter Property=""HorizontalContentAlignment"" Value=""Stretch"" />
        <Setter Property=""Cursor"" Value=""Hand"" />
        <Setter Property=""FocusVisualStyle"" Value=""{x:Null}"" />
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""Button"">
                    <Border x:Name=""bd"" Background=""{TemplateBinding Background}""
                            CornerRadius=""7"" Padding=""{TemplateBinding Padding}"">
                        <ContentPresenter HorizontalAlignment=""Stretch"" VerticalAlignment=""Center"" />
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property=""IsMouseOver"" Value=""True"">
                            <Setter TargetName=""bd"" Property=""Background"" Value=""{DynamicResource BgHover}"" />
                        </Trigger>
                        <Trigger Property=""IsPressed"" Value=""True"">
                            <Setter TargetName=""bd"" Property=""Opacity"" Value=""0.75"" />
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <!-- Toolbar Square-Rounded Icon Button (Unified 8px Radius) -->
    <Style x:Key=""ToolbarIconBtnStyle"" TargetType=""Button"">
        <Setter Property=""Background"" Value=""{DynamicResource BgSurface2}"" />
        <Setter Property=""Foreground"" Value=""{DynamicResource TextSecondary}"" />
        <Setter Property=""BorderThickness"" Value=""0"" />
        <Setter Property=""Cursor"" Value=""Hand"" />
        <Setter Property=""FocusVisualStyle"" Value=""{x:Null}"" />
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""Button"">
                    <Border x:Name=""bd"" Background=""{TemplateBinding Background}""
                            CornerRadius=""8"" Padding=""{TemplateBinding Padding}"">
                        <ContentPresenter HorizontalAlignment=""Center"" VerticalAlignment=""Center"" />
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property=""IsMouseOver"" Value=""True"">
                            <Setter Property=""Foreground"" Value=""{DynamicResource TextPrimary}"" />
                            <Setter TargetName=""bd"" Property=""Opacity"" Value=""0.88"" />
                        </Trigger>
                        <Trigger Property=""IsPressed"" Value=""True"">
                            <Setter TargetName=""bd"" Property=""Opacity"" Value=""0.70"" />
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <!-- iOS Segmented Tab Button -->
    <Style x:Key=""SegTabBtnStyle"" TargetType=""Button"">
        <Setter Property=""Background"" Value=""Transparent"" />
        <Setter Property=""Foreground"" Value=""{DynamicResource TextSecondary}"" />
        <Setter Property=""BorderThickness"" Value=""0"" />
        <Setter Property=""Padding"" Value=""10,3"" />
        <Setter Property=""FontSize"" Value=""12"" />
        <Setter Property=""Cursor"" Value=""Hand"" />
        <Setter Property=""FocusVisualStyle"" Value=""{x:Null}"" />
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""Button"">
                    <Border x:Name=""bd"" Background=""{TemplateBinding Background}""
                            CornerRadius=""6"" Padding=""{TemplateBinding Padding}"">
                        <ContentPresenter HorizontalAlignment=""Center"" VerticalAlignment=""Center"" />
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property=""IsPressed"" Value=""True"">
                            <Setter TargetName=""bd"" Property=""Opacity"" Value=""0.78"" />
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <!-- iOS Primary Blue Capsule Button -->
    <Style x:Key=""PrimaryBtnStyle"" TargetType=""Button"">
        <Setter Property=""Background"" Value=""{DynamicResource AccentBrush}"" />
        <Setter Property=""Foreground"" Value=""White"" />
        <Setter Property=""BorderThickness"" Value=""0"" />
        <Setter Property=""Padding"" Value=""13,5"" />
        <Setter Property=""FontSize"" Value=""12.5"" />
        <Setter Property=""FontWeight"" Value=""SemiBold"" />
        <Setter Property=""Cursor"" Value=""Hand"" />
        <Setter Property=""FocusVisualStyle"" Value=""{x:Null}"" />
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""Button"">
                    <Border x:Name=""bd"" Background=""{TemplateBinding Background}""
                            CornerRadius=""14"" Padding=""{TemplateBinding Padding}"">
                        <ContentPresenter HorizontalAlignment=""Center"" VerticalAlignment=""Center"" />
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property=""IsMouseOver"" Value=""True"">
                            <Setter TargetName=""bd"" Property=""Background"" Value=""{DynamicResource AccentHover}"" />
                        </Trigger>
                        <Trigger Property=""IsPressed"" Value=""True"">
                            <Setter TargetName=""bd"" Property=""Opacity"" Value=""0.78"" />
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <!-- iOS Date Chip (Subtle rounded highlight on hover) -->
    <Style x:Key=""DateChipBtnStyle"" TargetType=""Button"">
        <Setter Property=""Background"" Value=""Transparent"" />
        <Setter Property=""Foreground"" Value=""{DynamicResource TextSecondary}"" />
        <Setter Property=""BorderThickness"" Value=""0"" />
        <Setter Property=""Padding"" Value=""7,3"" />
        <Setter Property=""FontSize"" Value=""12"" />
        <Setter Property=""Cursor"" Value=""Hand"" />
        <Setter Property=""FocusVisualStyle"" Value=""{x:Null}"" />
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""Button"">
                    <Border x:Name=""bd"" Background=""{TemplateBinding Background}""
                            CornerRadius=""8"" Padding=""{TemplateBinding Padding}"">
                        <ContentPresenter HorizontalAlignment=""Center"" VerticalAlignment=""Center"" />
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property=""IsMouseOver"" Value=""True"">
                            <Setter TargetName=""bd"" Property=""Background"" Value=""{DynamicResource AccentSoft}"" />
                            <Setter Property=""Foreground"" Value=""{DynamicResource AccentBrush}"" />
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <!-- iOS Overlay Thin ScrollBar -->
    <Style TargetType=""ScrollBar"">
        <Setter Property=""Width"" Value=""5"" />
        <Setter Property=""MinWidth"" Value=""5"" />
        <Setter Property=""Background"" Value=""Transparent"" />
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""ScrollBar"">
                    <Grid Background=""Transparent"">
                        <Track x:Name=""PART_Track"" IsDirectionReversed=""True"">
                            <Track.Thumb>
                                <Thumb>
                                    <Thumb.Template>
                                        <ControlTemplate TargetType=""Thumb"">
                                            <Border Background=""{DynamicResource TextMuted}"" CornerRadius=""2.5"" Margin=""0.5,2"" Opacity=""0.42"" />
                                        </ControlTemplate>
                                    </Thumb.Template>
                                </Thumb>
                            </Track.Thumb>
                        </Track>
                    </Grid>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <!-- Authentic Apple iOS UISwitch (42x24 pill with white drop-shadow knob) -->
    <Style x:Key=""IosSwitchStyle"" TargetType=""CheckBox"">
        <Setter Property=""Cursor"" Value=""Hand"" />
        <Setter Property=""FocusVisualStyle"" Value=""{x:Null}"" />
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""CheckBox"">
                    <Border x:Name=""Track"" Width=""42"" Height=""24"" CornerRadius=""12""
                            Background=""{DynamicResource SliderTrack}"" Padding=""2"">
                        <Border x:Name=""Knob"" Width=""20"" Height=""20"" CornerRadius=""10""
                                Background=""White"" HorizontalAlignment=""Left"" VerticalAlignment=""Center"">
                            <Border.Effect>
                                <DropShadowEffect BlurRadius=""4"" ShadowDepth=""1"" Direction=""270"" Opacity=""0.26"" Color=""Black"" />
                            </Border.Effect>
                        </Border>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property=""IsChecked"" Value=""True"">
                            <Setter TargetName=""Track"" Property=""Background"" Value=""{DynamicResource SuccessBrush}"" />
                            <Setter TargetName=""Knob"" Property=""HorizontalAlignment"" Value=""Right"" />
                        </Trigger>
                        <Trigger Property=""IsPressed"" Value=""True"">
                            <Setter TargetName=""Track"" Property=""Opacity"" Value=""0.84"" />
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <!-- Authentic iOS UISlider (Crisp White Knob + Soft Drop Shadow on Blue Track) -->
    <Style x:Key=""SlimSliderStyle"" TargetType=""Slider"">
        <Setter Property=""FocusVisualStyle"" Value=""{x:Null}"" />
        <Setter Property=""Cursor"" Value=""Hand"" />
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""Slider"">
                    <Grid VerticalAlignment=""Center"" Height=""20"">
                        <Border Height=""4"" CornerRadius=""2"" Background=""{DynamicResource SliderTrack}"" VerticalAlignment=""Center"" />
                        <Track x:Name=""PART_Track"">
                            <Track.DecreaseRepeatButton>
                                <RepeatButton Command=""Slider.DecreaseLarge"" Focusable=""False"">
                                    <RepeatButton.Template>
                                        <ControlTemplate TargetType=""RepeatButton"">
                                            <Border Height=""4"" CornerRadius=""2"" Background=""{DynamicResource AccentBrush}"" VerticalAlignment=""Center"" />
                                        </ControlTemplate>
                                    </RepeatButton.Template>
                                </RepeatButton>
                            </Track.DecreaseRepeatButton>
                            <Track.IncreaseRepeatButton>
                                <RepeatButton Command=""Slider.IncreaseLarge"" Focusable=""False"">
                                    <RepeatButton.Template>
                                        <ControlTemplate TargetType=""RepeatButton"">
                                            <Border Height=""16"" Background=""Transparent"" />
                                        </ControlTemplate>
                                    </RepeatButton.Template>
                                </RepeatButton>
                            </Track.IncreaseRepeatButton>
                            <Track.Thumb>
                                <Thumb Width=""15"" Height=""15"">
                                    <Thumb.Template>
                                        <ControlTemplate TargetType=""Thumb"">
                                            <Ellipse Fill=""White"" Stroke=""#22000000"" StrokeThickness=""0.7"">
                                                <Ellipse.Effect>
                                                    <DropShadowEffect BlurRadius=""4"" ShadowDepth=""1"" Direction=""270"" Opacity=""0.28"" Color=""Black"" />
                                                </Ellipse.Effect>
                                            </Ellipse>
                                        </ControlTemplate>
                                    </Thumb.Template>
                                </Thumb>
                            </Track.Thumb>
                        </Track>
                    </Grid>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <!-- iOS Menu Popover ComboBoxItem -->
    <Style TargetType=""ComboBoxItem"">
        <Setter Property=""Foreground"" Value=""{DynamicResource TextPrimary}"" />
        <Setter Property=""Background"" Value=""Transparent"" />
        <Setter Property=""Padding"" Value=""10,6"" />
        <Setter Property=""FontSize"" Value=""12"" />
        <Setter Property=""Cursor"" Value=""Hand"" />
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""ComboBoxItem"">
                    <Border x:Name=""bd"" Background=""{TemplateBinding Background}"" Padding=""{TemplateBinding Padding}"" CornerRadius=""7"" Margin=""3,1"">
                        <ContentPresenter VerticalAlignment=""Center"" />
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property=""IsHighlighted"" Value=""True"">
                            <Setter TargetName=""bd"" Property=""Background"" Value=""{DynamicResource BgHover}"" />
                        </Trigger>
                        <Trigger Property=""IsSelected"" Value=""True"">
                            <Setter TargetName=""bd"" Property=""Background"" Value=""{DynamicResource AccentSoft}"" />
                            <Setter Property=""Foreground"" Value=""{DynamicResource AccentBrush}"" />
                            <Setter Property=""FontWeight"" Value=""SemiBold"" />
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <!-- iOS Tonal Borderless ComboBox -->
    <Style x:Key=""FlatComboStyle"" TargetType=""ComboBox"">
        <Setter Property=""Background"" Value=""{DynamicResource BgSurface2}"" />
        <Setter Property=""Foreground"" Value=""{DynamicResource TextPrimary}"" />
        <Setter Property=""BorderThickness"" Value=""0"" />
        <Setter Property=""Padding"" Value=""8,4"" />
        <Setter Property=""FontSize"" Value=""12"" />
        <Setter Property=""SnapsToDevicePixels"" Value=""True"" />
        <Setter Property=""FocusVisualStyle"" Value=""{x:Null}"" />
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""ComboBox"">
                    <Grid>
                        <Border x:Name=""OuterBd"" Background=""{TemplateBinding Background}""
                                CornerRadius=""8"">
                            <Grid>
                                <Grid.ColumnDefinitions>
                                    <ColumnDefinition Width=""*"" />
                                    <ColumnDefinition Width=""22"" />
                                </Grid.ColumnDefinitions>
                                <ToggleButton Grid.ColumnSpan=""2"" Focusable=""False""
                                              IsChecked=""{Binding IsDropDownOpen, Mode=TwoWay, RelativeSource={RelativeSource TemplatedParent}}""
                                              ClickMode=""Press"" Cursor=""Hand"">
                                    <ToggleButton.Template>
                                        <ControlTemplate TargetType=""ToggleButton"">
                                            <Border Background=""Transparent"">
                                                <Path Data=""M 0 0 L 3.8 3.8 L 7.6 0"" Stroke=""{DynamicResource TextMuted}""
                                                      StrokeThickness=""1.6"" StrokeStartLineCap=""Round"" StrokeEndLineCap=""Round""
                                                      HorizontalAlignment=""Right"" VerticalAlignment=""Center"" Margin=""0,0,8,0"" />
                                            </Border>
                                        </ControlTemplate>
                                    </ToggleButton.Template>
                                </ToggleButton>

                                <ContentPresenter x:Name=""ContentSite"" Grid.Column=""0"" IsHitTestVisible=""False""
                                                  Content=""{TemplateBinding SelectionBoxItem}""
                                                  ContentTemplate=""{TemplateBinding SelectionBoxItemTemplate}""
                                                  Margin=""10,0,2,0"" VerticalAlignment=""Center"" HorizontalAlignment=""Left"" />

                                <TextBox x:Name=""PART_EditableTextBox"" Grid.Column=""0"" Visibility=""Hidden""
                                         Background=""Transparent"" Foreground=""{DynamicResource TextPrimary}""
                                         CaretBrush=""{DynamicResource AccentBrush}""
                                         BorderThickness=""0"" Margin=""8,0,2,0"" VerticalContentAlignment=""Center""
                                         Focusable=""True"" IsReadOnly=""{TemplateBinding IsReadOnly}"" />
                            </Grid>
                        </Border>

                        <Popup x:Name=""PART_Popup"" Placement=""Bottom"" IsOpen=""{TemplateBinding IsDropDownOpen}""
                               AllowsTransparency=""True"" Focusable=""False"" PopupAnimation=""Fade"">
                            <Border MinWidth=""{TemplateBinding ActualWidth}"" MaxHeight=""220"" Margin=""0,4,0,0""
                                    Background=""{DynamicResource BgSurface}""
                                    BorderBrush=""{DynamicResource BorderColor}""
                                    BorderThickness=""1"" CornerRadius=""11"" Padding=""2,3"">
                                <Border.Effect>
                                    <DropShadowEffect BlurRadius=""16"" ShadowDepth=""4"" Direction=""270"" Opacity=""0.18"" Color=""Black"" />
                                </Border.Effect>
                                <ScrollViewer VerticalScrollBarVisibility=""Auto"">
                                    <ItemsPresenter />
                                </ScrollViewer>
                            </Border>
                        </Popup>
                    </Grid>
                    <ControlTemplate.Triggers>
                        <Trigger Property=""IsEditable"" Value=""True"">
                            <Setter TargetName=""PART_EditableTextBox"" Property=""Visibility"" Value=""Visible"" />
                            <Setter TargetName=""ContentSite"" Property=""Visibility"" Value=""Hidden"" />
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>
</ResourceDictionary>";
            return (ResourceDictionary)XamlReader.Parse(xaml);
        }

        public static UIElement MakeStrokeIcon(string pathData, double size, double strokeThickness)
        {
            Canvas canvas = new Canvas();
            canvas.Width = 24;
            canvas.Height = 24;

            Path p = new Path();
            p.Data = Geometry.Parse(pathData);
            p.StrokeThickness = strokeThickness;
            p.StrokeStartLineCap = PenLineCap.Round;
            p.StrokeEndLineCap = PenLineCap.Round;
            p.StrokeLineJoin = PenLineJoin.Round;
            p.SetBinding(Shape.StrokeProperty, new System.Windows.Data.Binding("Foreground")
            {
                RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.FindAncestor, typeof(Control), 1)
            });
            canvas.Children.Add(p);

            Viewbox vb = new Viewbox();
            vb.Width = size;
            vb.Height = size;
            vb.Stretch = Stretch.Uniform;
            vb.Child = canvas;
            return vb;
        }

        public static UIElement MakeFillIcon(string pathData, double size)
        {
            Canvas canvas = new Canvas();
            canvas.Width = 24;
            canvas.Height = 24;

            Path p = new Path();
            p.Data = Geometry.Parse(pathData);
            p.SetBinding(Shape.FillProperty, new System.Windows.Data.Binding("Foreground")
            {
                RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.FindAncestor, typeof(Control), 1)
            });
            canvas.Children.Add(p);

            Viewbox vb = new Viewbox();
            vb.Width = size;
            vb.Height = size;
            vb.Stretch = Stretch.Uniform;
            vb.Child = canvas;
            return vb;
        }

        public static UIElement MakeStaticCheckIcon(double size, Brush strokeBrush, double strokeThickness)
        {
            Canvas canvas = new Canvas();
            canvas.Width = 24;
            canvas.Height = 24;

            Path p = new Path();
            p.Data = Geometry.Parse("M 19.5 6.5 L 9.5 16.5 L 4.5 11.5");
            p.Stroke = strokeBrush;
            p.StrokeThickness = strokeThickness;
            p.StrokeStartLineCap = PenLineCap.Round;
            p.StrokeEndLineCap = PenLineCap.Round;
            p.StrokeLineJoin = PenLineJoin.Round;
            canvas.Children.Add(p);

            Viewbox vb = new Viewbox();
            vb.Width = size;
            vb.Height = size;
            vb.Stretch = Stretch.Uniform;
            vb.Child = canvas;
            return vb;
        }
    }
}
