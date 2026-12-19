using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Threading;
using Microsoft.Win32;
using WinForms = System.Windows.Forms;
using Drawing = System.Drawing;

namespace NbTodo
{
    public class MainWindow : Window
    {
        private AppData _data;
        private bool _isCollapsed;
        private double _expandedHeight;
        private bool _isInternalUpdating;
        private bool _isForceClosing;

        // Filter & view runtime state
        private string _statusFilter = "all"; // "all" | "active" | "done"
        private string _projectFilter = "__ALL__";
        private string _searchQuery = "";
        private Dictionary<string, bool> _collapsedGroups = new Dictionary<string, bool>();

        // Undo runtime state
        private string _undoType = null; // "complete" | "delete"
        private TaskItem _undoTask = null;
        private int _undoIndex = -1;
        private DispatcherTimer _undoTimer;
        private DispatcherTimer _noticeTimer;

        // Date popup runtime state
        private TaskItem _dateTargetTask = null;
        private string _dateTargetField = null; // "CreatedDate" | "CompletedDate"
        private int _calYear = DateTime.Today.Year;
        private int _calMonth = DateTime.Today.Month;

        // Edit overlay runtime state
        private TaskItem _editingTask = null;

        // Core outer chrome
        private Border _outerBorder;
        private DropShadowEffect _shadowEffect;
        private Border _headerBorder;
        private RowDefinition _headerRowDef;
        private TextBlock _titleText;
        private StackPanel _headerFullTools;
        private TextBox _searchBox;
        private TextBlock _searchPlaceholder;
        private Button _btnClearSearch;
        private Button _btnAddHeader;
        private Button _btnSwitchMode;
        private Button _btnLock;
        private Button _btnPin;
        private Button _btnTheme;
        private Button _btnSettings;
        private Button _btnCollapse;
        private Button _btnTray;
        private Button _btnClose;
        private UIElement _bodyContainer;
        private List<Thumb> _resizeThumbs = new List<Thumb>();

        // Compact view controls
        private Grid _compactView;
        private StackPanel _compactListPanel;
        private Border _compactUndoBar;
        private TextBlock _compactUndoMsg;
        private Button _compactUndoBtn;

        // Full view controls (Excel-style column headers + grouped list)
        private Grid _fullView;
        private Button _colStatusBtn;
        private Button _colProjectBtn;
        private Button _colCreatedSortBtn;
        private Button _colCompletedSortBtn;
        private TextBlock _colActionsHeader;
        private Popup _statusFilterPopup;
        private StackPanel _statusFilterList;
        private Popup _projectFilterPopup;
        private StackPanel _projectFilterList;
        private StackPanel _fullListPanel;
        private Border _fullUndoBar;
        private TextBlock _fullUndoMsg;
        private Button _fullUndoBtn;
        private TextBlock _fullStatsText;
        private Button _btnResetFilter;
        private Button _btnExport;
        private Slider _fullOpacitySlider;

        // Date Picker Popup controls
        private Popup _datePopup;
        private TextBlock _datePopTitle;
        private Button _datePopTodayBtn;
        private Button _datePopYestBtn;
        private Button _datePopClearBtn;
        private Button _datePopApplyBtn;
        private TextBlock _calMonthLabel;
        private UniformGrid _calWeekdaysGrid;
        private UniformGrid _calDaysGrid;
        private TextBox _dateManualBox;

        // Add / Edit Modal controls
        private Border _editOverlay;
        private TextBlock _editModalTitle;
        private TextBlock _editTitleLbl;
        private TextBlock _editProjectLbl;
        private TextBlock _editCreatedLbl;
        private TextBlock _editCompletedLbl;
        private Button _editCancelBtn;
        private Button _editSaveBtn;
        private TextBox _editTitleBox;
        private ComboBox _editProjectCombo;
        private TextBox _editCreatedBox;
        private TextBox _editCompletedBox;
        private TextBlock _editErrorText;

        // Settings Modal controls (Apple iOS Settings HIG)
        private Border _settingsOverlay;
        private Button _setResetBtn;
        private TextBlock _setNavTitle;
        private Button _setDoneBtn;
        private TextBlock _setSecAppear;
        private TextBlock _setLblTheme;
        private Button _setThemeLightBtn;
        private Button _setThemeDarkBtn;
        private Button _setThemeSystemBtn;
        private TextBlock _setLblAccent;
        private StackPanel _accentSwatchesPanel;
        private TextBlock _setLblBg;
        private Button _setBgPickerBtn;
        private Popup _setBgPopup;
        private StackPanel _setBgPopupList;
        private TextBlock _setSecGeneral;
        private TextBlock _setLblLang;
        private Button _setLangEnBtn;
        private Button _setLangZhBtn;
        private TextBlock _setLblAutoStart;
        private CheckBox _setAutoStartSwitch;
        private TextBlock _setLblClose;
        private Button _setClosePickerBtn;
        private Popup _setClosePopup;
        private StackPanel _setClosePopupList;
        private TextBlock _setQuitTxt;

        // Notice Pill
        private Border _noticeBorder;
        private TextBlock _noticeText;

        // System Tray
        private WinForms.NotifyIcon _trayIcon;
        private WinForms.ToolStripMenuItem _trayShowHideMenu;
        private WinForms.ToolStripMenuItem _trayModeMenu;
        private WinForms.ToolStripMenuItem _trayTopmostMenu;
        private WinForms.ToolStripMenuItem _trayThemeMenu;
        private WinForms.ToolStripMenuItem _traySettingsMenu;
        private WinForms.ToolStripMenuItem _trayQuitMenu;

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        private const uint SWP_NOZORDER = 0x0004;
        private const uint SWP_NOACTIVATE = 0x0010;

        private const double ShadowMargin = 14.0;
        private const double CompactHeaderHeight = 36.0;
        private const double FullHeaderHeight = 44.0;
        private const double WindowRadius = 16.0;

        public MainWindow()
        {
            _data = DataStore.Load();
            L10n.SetLanguage(_data.Settings.Language);

            Title = "nbTodo";
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = true;
            UseLayoutRounding = true;
            SnapsToDevicePixels = true;
            FontFamily = new FontFamily("Segoe UI, PingFang SC, Microsoft YaHei UI");
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);

            ThemeManager.ApplyTheme(Application.Current.Resources, IsDark(), _data.Settings.AccentColor, _data.Settings.BgPreset);

            _undoTimer = new DispatcherTimer();
            _undoTimer.Interval = TimeSpan.FromSeconds(4.2);
            _undoTimer.Tick += delegate
            {
                _undoTimer.Stop();
                HideUndoBars();
            };

            _noticeTimer = new DispatcherTimer();
            _noticeTimer.Interval = TimeSpan.FromSeconds(2.5);
            _noticeTimer.Tick += delegate
            {
                _noticeTimer.Stop();
                if (_noticeBorder != null) _noticeBorder.Visibility = Visibility.Collapsed;
            };

            BuildUI();
            InitTrayIcon();

            // Restore topmost BEFORE applying pin visual tint
            Topmost = _data.Settings.Topmost;
            ApplyOpacity(_data.Settings.Opacity, false);
            ApplyModeLayout(IsCompactMode(), false);
            ApplyLanguageUI();

            PreviewKeyDown += MainWindow_PreviewKeyDown;
            Closing += MainWindow_Closing;
            Closed += MainWindow_Closed;
            StateChanged += delegate
            {
                if (WindowState == WindowState.Normal && IsVisible)
                {
                    ShowInTaskbar = !IsCompactMode();
                }
            };
            LocationChanged += delegate { CaptureCurrentBounds(); };
            SystemEvents.UserPreferenceChanged += OnSystemUserPreferenceChanged;
        }

        private bool IsFollowSystemTheme()
        {
            return string.Equals(_data.Settings.Theme, "System", StringComparison.OrdinalIgnoreCase);
        }

        private bool IsDark()
        {
            if (IsFollowSystemTheme())
                return ThemeManager.IsSystemDarkTheme();
            return string.Equals(_data.Settings.Theme, "Dark", StringComparison.OrdinalIgnoreCase);
        }

        private void OnSystemUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
        {
            if (e.Category == UserPreferenceCategory.General && IsFollowSystemTheme())
            {
                try
                {
                    Dispatcher.BeginInvoke(new Action(delegate
                    {
                        ApplyCurrentColorTheme();
                    }));
                }
                catch { }
            }
        }

        private bool IsCompactMode()
        {
            return string.Equals(_data.Settings.Mode, "Compact", StringComparison.OrdinalIgnoreCase);
        }

        private Style ResStyle(string key)
        {
            return (Style)Application.Current.Resources[key];
        }

        // ==================== UI CONSTRUCTION (Apple iOS HIG) ====================

        private void BuildUI()
        {
            Grid rootGrid = new Grid();

            _shadowEffect = new DropShadowEffect();
            _shadowEffect.BlurRadius = 26;
            _shadowEffect.ShadowDepth = 6;
            _shadowEffect.Direction = 270;
            _shadowEffect.Opacity = 0.18;

            _outerBorder = new Border();
            _outerBorder.Margin = new Thickness(ShadowMargin);
            _outerBorder.CornerRadius = new CornerRadius(WindowRadius);
            _outerBorder.BorderThickness = new Thickness(1);
            _outerBorder.SetResourceReference(Border.BackgroundProperty, "BgWindow");
            _outerBorder.SetResourceReference(Border.BorderBrushProperty, "BorderWindow");
            _outerBorder.Effect = _shadowEffect;

            Grid innerHost = new Grid();

            Grid mainLayout = new Grid();
            _headerRowDef = new RowDefinition { Height = new GridLength(FullHeaderHeight) };
            mainLayout.RowDefinitions.Add(_headerRowDef);
            mainLayout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            // 1. iOS Translucent-feel Navigation Header
            _headerBorder = BuildHeader();
            Grid.SetRow(_headerBorder, 0);
            mainLayout.Children.Add(_headerBorder);

            // 2. Dual-mode Body
            Grid bodyGrid = new Grid();
            _compactView = BuildCompactView();
            _fullView = BuildFullView();
            bodyGrid.Children.Add(_compactView);
            bodyGrid.Children.Add(_fullView);
            _bodyContainer = bodyGrid;
            Grid.SetRow(bodyGrid, 1);
            mainLayout.Children.Add(bodyGrid);

            innerHost.Children.Add(mainLayout);

            // 3. iOS Sheet Edit Overlay
            _editOverlay = BuildEditOverlay();
            innerHost.Children.Add(_editOverlay);

            // 3b. iOS Settings Sheet Overlay
            _settingsOverlay = BuildSettingsOverlay();
            innerHost.Children.Add(_settingsOverlay);

            // 4. iOS Floating Capsule Notice
            _noticeBorder = new Border();
            _noticeBorder.CornerRadius = new CornerRadius(16);
            _noticeBorder.Padding = new Thickness(16, 7, 16, 7);
            _noticeBorder.HorizontalAlignment = HorizontalAlignment.Center;
            _noticeBorder.VerticalAlignment = VerticalAlignment.Bottom;
            _noticeBorder.Margin = new Thickness(14, 0, 14, 44);
            _noticeBorder.SetResourceReference(Border.BackgroundProperty, "ToastBg");
            _noticeBorder.Visibility = Visibility.Collapsed;
            _noticeBorder.IsHitTestVisible = false;
            _noticeBorder.Effect = new DropShadowEffect { BlurRadius = 12, ShadowDepth = 2, Opacity = 0.20, Direction = 270 };
            _noticeText = new TextBlock();
            _noticeText.FontSize = 12;
            _noticeText.FontWeight = FontWeights.Medium;
            _noticeText.SetResourceReference(TextBlock.ForegroundProperty, "ToastFg");
            _noticeBorder.Child = _noticeText;
            innerHost.Children.Add(_noticeBorder);

            // 5. iOS Circular Calendar Popup & Excel Column Filter Popups
            _datePopup = BuildDatePopup();
            innerHost.Children.Add(_datePopup);

            _statusFilterPopup = BuildColumnFilterPopup(out _statusFilterList, 146);
            innerHost.Children.Add(_statusFilterPopup);

            _projectFilterPopup = BuildColumnFilterPopup(out _projectFilterList, 178);
            innerHost.Children.Add(_projectFilterPopup);

            _setBgPopup = BuildColumnFilterPopup(out _setBgPopupList, 152);
            innerHost.Children.Add(_setBgPopup);

            _setClosePopup = BuildColumnFilterPopup(out _setClosePopupList, 184);
            innerHost.Children.Add(_setClosePopup);

            _outerBorder.Child = innerHost;
            rootGrid.Children.Add(_outerBorder);

            // 6. Smooth Edge/Corner Resize Handles
            AddResizeThumbs(rootGrid);

            Content = rootGrid;
        }

        private Border BuildHeader()
        {
            Border header = new Border();
            header.Padding = new Thickness(12, 0, 8, 0);
            header.CornerRadius = new CornerRadius(WindowRadius - 1, WindowRadius - 1, 0, 0);
            header.BorderThickness = new Thickness(0, 0, 0, 1);
            header.SetResourceReference(Border.BackgroundProperty, "BgHeader");
            header.SetResourceReference(Border.BorderBrushProperty, "SeparatorColor");

            header.MouseLeftButtonDown += Header_MouseLeftButtonDown;

            DockPanel dock = new DockPanel();
            dock.LastChildFill = true;

            // Right Pure Icon Controls (Zero Text) + Full-mode Search & Add (+)
            StackPanel rightPanel = new StackPanel();
            rightPanel.Orientation = Orientation.Horizontal;
            rightPanel.VerticalAlignment = VerticalAlignment.Center;
            DockPanel.SetDock(rightPanel, Dock.Right);

            // Full-mode Header Tools: Slim Search + Circular Blue Add (+) + Hairline Divider
            _headerFullTools = new StackPanel();
            _headerFullTools.Orientation = Orientation.Horizontal;
            _headerFullTools.VerticalAlignment = VerticalAlignment.Center;

            Border searchBorder = new Border();
            searchBorder.Width = 142;
            searchBorder.Height = 26;
            searchBorder.CornerRadius = new CornerRadius(8);
            searchBorder.Padding = new Thickness(8, 0, 5, 0);
            searchBorder.SetResourceReference(Border.BackgroundProperty, "BgSurface2");

            Grid searchGrid = new Grid();
            searchGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            searchGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            searchGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            ContentControl searchIcon = new ContentControl();
            searchIcon.SetResourceReference(Control.ForegroundProperty, "TextMuted");
            searchIcon.VerticalAlignment = VerticalAlignment.Center;
            searchIcon.Margin = new Thickness(0, 0, 5, 0);
            searchIcon.Content = ThemeManager.MakeStrokeIcon("M 11 4 A 7 7 0 1 0 11 18 A 7 7 0 1 0 11 4 Z M 21 21 L 16.65 16.65", 12, 2.0);
            Grid.SetColumn(searchIcon, 0);
            searchGrid.Children.Add(searchIcon);

            Grid sbHost = new Grid();
            _searchBox = new TextBox();
            _searchBox.Background = Brushes.Transparent;
            _searchBox.BorderThickness = new Thickness(0);
            _searchBox.FontSize = 11.5;
            _searchBox.VerticalContentAlignment = VerticalAlignment.Center;
            _searchBox.SetResourceReference(TextBox.ForegroundProperty, "TextPrimary");
            _searchBox.SetResourceReference(TextBox.CaretBrushProperty, "AccentBrush");
            _searchBox.TextChanged += delegate
            {
                _searchQuery = _searchBox.Text;
                bool empty = string.IsNullOrEmpty(_searchQuery);
                _searchPlaceholder.Visibility = empty ? Visibility.Visible : Visibility.Collapsed;
                _btnClearSearch.Visibility = empty ? Visibility.Collapsed : Visibility.Visible;
                RenderTasks();
            };
            sbHost.Children.Add(_searchBox);

            _searchPlaceholder = new TextBlock();
            _searchPlaceholder.Text = L10n.T("Search", "搜索");
            _searchPlaceholder.FontSize = 11.5;
            _searchPlaceholder.VerticalAlignment = VerticalAlignment.Center;
            _searchPlaceholder.IsHitTestVisible = false;
            _searchPlaceholder.SetResourceReference(TextBlock.ForegroundProperty, "TextMuted");
            sbHost.Children.Add(_searchPlaceholder);

            Grid.SetColumn(sbHost, 1);
            searchGrid.Children.Add(sbHost);

            _btnClearSearch = new Button();
            _btnClearSearch.Style = ResStyle("IconBtnStyle");
            _btnClearSearch.Width = 17;
            _btnClearSearch.Height = 17;
            _btnClearSearch.Content = "×";
            _btnClearSearch.FontSize = 11.5;
            _btnClearSearch.Visibility = Visibility.Collapsed;
            _btnClearSearch.Click += delegate { _searchBox.Text = ""; };
            Grid.SetColumn(_btnClearSearch, 2);
            searchGrid.Children.Add(_btnClearSearch);

            searchBorder.Child = searchGrid;
            _headerFullTools.Children.Add(searchBorder);

            _btnAddHeader = new Button();
            _btnAddHeader.Style = ResStyle("PrimaryBtnStyle");
            _btnAddHeader.Width = 26;
            _btnAddHeader.Height = 26;
            _btnAddHeader.Padding = new Thickness(0);
            _btnAddHeader.Margin = new Thickness(7, 0, 0, 0);
            _btnAddHeader.ToolTip = L10n.T("Add task (Ctrl+N)", "添加新待办 (Ctrl+N)");
            _btnAddHeader.Content = ThemeManager.MakeStrokeIcon("M 12 5 L 12 19 M 5 12 L 19 12", 13.5, 2.5);
            _btnAddHeader.Click += delegate { OpenAddOverlay(); };
            _headerFullTools.Children.Add(_btnAddHeader);

            Border vDiv = new Border();
            vDiv.Width = 1;
            vDiv.Height = 14;
            vDiv.Margin = new Thickness(9, 0, 7, 0);
            vDiv.VerticalAlignment = VerticalAlignment.Center;
            vDiv.SetResourceReference(Border.BackgroundProperty, "SeparatorColor");
            _headerFullTools.Children.Add(vDiv);

            rightPanel.Children.Add(_headerFullTools);

            // Pure Icon Mode Switch
            _btnSwitchMode = MakeHeaderIconBtn(L10n.T("Switch Compact / Full Mode", "切换精简浮窗 / 完整模式"), "IconBtnStyle");
            _btnSwitchMode.Click += delegate { ToggleMode(); };
            rightPanel.Children.Add(_btnSwitchMode);

            // Compact-only Lock Button (Prevents accidental drag, resize, click)
            _btnLock = MakeHeaderIconBtn(L10n.T("Lock widget (anti-misclick)", "锁定浮窗（防误触）"), "IconBtnStyle");
            _btnLock.Click += delegate { ToggleCompactLock(); };
            rightPanel.Children.Add(_btnLock);

            // Pin Button (iOS Notes Orange when active)
            _btnPin = MakeHeaderIconBtn(L10n.T("Always on top", "始终置顶（悬浮窗）"), "IconBtnStyle");
            _btnPin.Content = ThemeManager.MakeFillIcon("M16 3l5 5-2 2-2-1-4 4 1 4-2 2-4-4-5 5-1-1 5-5-4-4 2-2 4 1 4-4-1-2 2-2z", 12.5);
            _btnPin.Click += delegate { ToggleTopmost(); };
            rightPanel.Children.Add(_btnPin);

            // Theme Toggle
            _btnTheme = MakeHeaderIconBtn(L10n.T("Cycle Light / Dark / Auto theme", "切换浅色 / 深色外观"), "IconBtnStyle");
            _btnTheme.Click += delegate { ToggleTheme(); };
            rightPanel.Children.Add(_btnTheme);

            // Settings Gear Icon
            _btnSettings = MakeHeaderIconBtn(L10n.T("Settings", "设置（外观、语言与常规）"), "IconBtnStyle");
            _btnSettings.Content = ThemeManager.MakeStrokeIcon(
                "M 12 8.8 A 3.2 3.2 0 1 0 12 15.2 A 3.2 3.2 0 1 0 12 8.8 Z M 19.4 15 A 1.65 1.65 0 0 0 19.73 16.82 L 19.79 16.88 A 2 2 0 1 1 16.96 19.71 L 16.9 19.65 A 1.65 1.65 0 0 0 15.08 19.32 A 1.65 1.65 0 0 0 14.08 20.83 L 14.08 21 A 2 2 0 1 1 10.08 21 L 10.08 20.91 A 1.65 1.65 0 0 0 9 19.4 A 1.65 1.65 0 0 0 7.18 19.73 L 7.12 19.79 A 2 2 0 1 1 4.29 16.96 L 4.35 16.9 A 1.65 1.65 0 0 0 4.68 15.08 A 1.65 1.65 0 0 0 3.17 14.08 L 3 14.08 A 2 2 0 1 1 3 10.08 L 3.09 10.08 A 1.65 1.65 0 0 0 4.6 9 A 1.65 1.65 0 0 0 4.27 7.18 L 4.21 7.12 A 2 2 0 1 1 7.04 4.29 L 7.1 4.35 A 1.65 1.65 0 0 0 8.92 4.68 L 9 4.68 A 1.65 1.65 0 0 0 10 3.17 L 10 3 A 2 2 0 1 1 14 3 L 14 3.09 A 1.65 1.65 0 0 0 15 4.6 A 1.65 1.65 0 0 0 16.82 4.27 L 16.88 4.21 A 2 2 0 1 1 19.71 7.04 L 19.65 7.1 A 1.65 1.65 0 0 0 19.32 8.92 L 19.32 9 A 1.65 1.65 0 0 0 20.83 10 L 21 10 A 2 2 0 1 1 21 14 L 20.91 14 A 1.65 1.65 0 0 0 19.4 15 Z",
                13.5, 1.85);
            _btnSettings.Click += delegate { OpenSettingsOverlay(); };
            rightPanel.Children.Add(_btnSettings);

            // Collapse Toggle
            _btnCollapse = MakeHeaderIconBtn(L10n.T("Collapse / Expand (or double-click header)", "折叠为标题栏 / 展开（也可双击标题栏）"), "IconBtnStyle");
            _btnCollapse.Click += delegate { ToggleCollapse(); };
            rightPanel.Children.Add(_btnCollapse);

            // Hide to Tray (Full mode only)
            _btnTray = MakeHeaderIconBtn(L10n.T("Hide to system tray", "隐藏到右下角系统托盘"), "IconBtnStyle");
            _btnTray.Content = ThemeManager.MakeStrokeIcon("M 5 12 L 19 12", 12.5, 2.1);
            _btnTray.Click += delegate { HideToTray(); };
            rightPanel.Children.Add(_btnTray);

            // Close (respects CloseBehavior setting)
            _btnClose = MakeHeaderIconBtn(L10n.T("Close", "关闭"), "DangerIconBtnStyle");
            _btnClose.Content = ThemeManager.MakeStrokeIcon("M 17.5 6.5 L 6.5 17.5 M 6.5 6.5 L 17.5 17.5", 12, 2.1);
            _btnClose.Click += delegate { HandleCloseButtonClick(); };
            rightPanel.Children.Add(_btnClose);

            dock.Children.Add(rightPanel);

            // Left App Squircle Icon + "minitodo" title (title shown in Full Mode only)
            StackPanel leftPanel = new StackPanel();
            leftPanel.Orientation = Orientation.Horizontal;
            leftPanel.VerticalAlignment = VerticalAlignment.Center;

            Border logoBox = new Border();
            logoBox.Width = 20;
            logoBox.Height = 20;
            logoBox.CornerRadius = new CornerRadius(6);
            logoBox.VerticalAlignment = VerticalAlignment.Center;
            logoBox.SetResourceReference(Border.BackgroundProperty, "AccentBrush");
            logoBox.Child = ThemeManager.MakeStaticCheckIcon(11.5, Brushes.White, 2.8);
            leftPanel.Children.Add(logoBox);

            _titleText = new TextBlock();
            _titleText.Text = "nbTodo";
            _titleText.FontSize = 14;
            _titleText.FontWeight = FontWeights.SemiBold;
            _titleText.VerticalAlignment = VerticalAlignment.Center;
            _titleText.Margin = new Thickness(8, 0, 0, 1);
            _titleText.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimary");
            leftPanel.Children.Add(_titleText);

            dock.Children.Add(leftPanel);

            header.Child = dock;
            return header;
        }

        private Button MakeHeaderIconBtn(string tooltip, string styleKey)
        {
            Button b = new Button();
            b.Style = ResStyle(styleKey);
            b.Width = 25;
            b.Height = 25;
            b.Margin = new Thickness(1, 0, 1, 0);
            b.ToolTip = tooltip;
            return b;
        }

        // ==================== MODE 1: COMPACT FLOATING VIEW (Ultra-Minimal Viewer Only) ====================

        private Grid BuildCompactView()
        {
            Grid g = new Grid();
            g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            ScrollViewer sv = new ScrollViewer();
            sv.Background = Brushes.Transparent; // Ensures mouse-wheel scrolling still works when list is hit-test locked
            sv.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            sv.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
            sv.Padding = new Thickness(10, 9, 10, 10);

            _compactListPanel = new StackPanel();
            sv.Content = _compactListPanel;
            Grid.SetRow(sv, 0);
            g.Children.Add(sv);

            _compactUndoBar = BuildUndoBar(out _compactUndoMsg, out _compactUndoBtn);
            _compactUndoBar.Margin = new Thickness(10, 0, 10, 10);
            Grid.SetRow(_compactUndoBar, 1);
            g.Children.Add(_compactUndoBar);

            return g;
        }

        // ==================== MODE 2: FULL MANAGEMENT VIEW (Excel-Style Column Header Filter & Sort) ====================

        private Grid BuildFullView()
        {
            Grid g = new Grid();
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Interactive Excel Column Header
            g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // Project-Grouped Cards
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Undo Bar
            g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(36) }); // Footer with Stats

            // Row 0: Excel-Style Interactive Column Header (Status Filter | Project Filter | Created Sort | Completed Sort | Actions)
            Border colHeader = new Border();
            colHeader.Padding = new Thickness(23, 8, 26, 6);
            colHeader.BorderThickness = new Thickness(0, 0, 0, 1);
            colHeader.SetResourceReference(Border.BorderBrushProperty, "SeparatorColor");

            Grid chGrid = new Grid();
            chGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(34) }); // Status Filter over Checkboxes
            chGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); // Project Filter over Titles
            chGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(100) }); // Created Date Sort
            chGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(100) }); // Completed Date Sort
            chGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(54) }); // Actions

            // Col 0: Status Filter Header (aligned over circular checkboxes)
            _colStatusBtn = new Button();
            _colStatusBtn.Style = ResStyle("ColHdrBtnStyle");
            _colStatusBtn.Padding = new Thickness(4, 3, 4, 3);
            _colStatusBtn.HorizontalAlignment = HorizontalAlignment.Left;
            _colStatusBtn.Click += delegate { OpenStatusFilterPopup(); };
            Grid.SetColumn(_colStatusBtn, 0);
            chGrid.Children.Add(_colStatusBtn);

            // Col 1: Project Filter Header (aligned over Project groups & Task titles)
            _colProjectBtn = new Button();
            _colProjectBtn.Style = ResStyle("ColHdrBtnStyle");
            _colProjectBtn.Padding = new Thickness(6, 3, 6, 3);
            _colProjectBtn.HorizontalAlignment = HorizontalAlignment.Left;
            _colProjectBtn.Click += delegate { OpenProjectFilterPopup(); };
            Grid.SetColumn(_colProjectBtn, 1);
            chGrid.Children.Add(_colProjectBtn);

            // Col 2: Created Date Sort Header
            _colCreatedSortBtn = new Button();
            _colCreatedSortBtn.Style = ResStyle("ColHdrBtnStyle");
            _colCreatedSortBtn.HorizontalAlignment = HorizontalAlignment.Center;
            _colCreatedSortBtn.Click += delegate { ToggleColumnSort("CreatedDate"); };
            Grid.SetColumn(_colCreatedSortBtn, 2);
            chGrid.Children.Add(_colCreatedSortBtn);

            // Col 3: Completed Date Sort Header
            _colCompletedSortBtn = new Button();
            _colCompletedSortBtn.Style = ResStyle("ColHdrBtnStyle");
            _colCompletedSortBtn.HorizontalAlignment = HorizontalAlignment.Center;
            _colCompletedSortBtn.Click += delegate { ToggleColumnSort("CompletedDate"); };
            Grid.SetColumn(_colCompletedSortBtn, 3);
            chGrid.Children.Add(_colCompletedSortBtn);

            // Col 4: Actions static label
            _colActionsHeader = MakeColHeader(L10n.T("Actions", "操作"), 4, HorizontalAlignment.Right);
            chGrid.Children.Add(_colActionsHeader);

            colHeader.Child = chGrid;
            Grid.SetRow(colHeader, 0);
            g.Children.Add(colHeader);

            // Row 1: Scrollable iOS Inset Grouped List Area
            ScrollViewer fullSv = new ScrollViewer();
            fullSv.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            fullSv.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
            fullSv.Padding = new Thickness(14, 6, 14, 10);
            _fullListPanel = new StackPanel();
            fullSv.Content = _fullListPanel;
            Grid.SetRow(fullSv, 1);
            g.Children.Add(fullSv);

            // Row 2: Undo Bar
            _fullUndoBar = BuildUndoBar(out _fullUndoMsg, out _fullUndoBtn);
            _fullUndoBar.Margin = new Thickness(14, 0, 14, 8);
            Grid.SetRow(_fullUndoBar, 2);
            g.Children.Add(_fullUndoBar);

            // Row 3: Full Mode Footer (Stats + Reset Filter on left, Opacity slider + Export icon on right)
            Border fullFooter = new Border();
            fullFooter.CornerRadius = new CornerRadius(0, 0, WindowRadius - 1, WindowRadius - 1);
            fullFooter.BorderThickness = new Thickness(0, 1, 0, 0);
            fullFooter.SetResourceReference(Border.BackgroundProperty, "BgHeader");
            fullFooter.SetResourceReference(Border.BorderBrushProperty, "SeparatorColor");
            fullFooter.Padding = new Thickness(16, 0, 12, 0);

            DockPanel fDock = new DockPanel { LastChildFill = true };

            StackPanel fRight = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            StackPanel opFull = BuildOpacityControl(out _fullOpacitySlider);
            opFull.Margin = new Thickness(0, 0, 10, 0);
            fRight.Children.Add(opFull);

            _btnExport = new Button();
            _btnExport.Style = ResStyle("IconBtnStyle");
            _btnExport.Width = 26;
            _btnExport.Height = 26;
            _btnExport.ToolTip = L10n.T("Export CSV (Excel-compatible)", "导出 CSV（Excel 可直接打开）");
            _btnExport.Content = ThemeManager.MakeStrokeIcon("M 12 3 L 12 15 M 8 7 L 12 3 L 16 7 M 5 13 L 5 19 A 2 2 0 0 0 7 21 L 17 21 A 2 2 0 0 0 19 19 L 19 13", 13.5, 2.0);
            _btnExport.Click += delegate { ExportCsvDialog(); };
            fRight.Children.Add(_btnExport);

            DockPanel.SetDock(fRight, Dock.Right);
            fDock.Children.Add(fRight);

            StackPanel fLeft = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            _fullStatsText = new TextBlock();
            _fullStatsText.FontSize = 11.5;
            _fullStatsText.VerticalAlignment = VerticalAlignment.Center;
            _fullStatsText.SetResourceReference(TextBlock.ForegroundProperty, "TextMuted");
            fLeft.Children.Add(_fullStatsText);

            _btnResetFilter = new Button();
            _btnResetFilter.Style = ResStyle("IconBtnStyle");
            _btnResetFilter.Padding = new Thickness(7, 2, 7, 2);
            _btnResetFilter.Margin = new Thickness(8, 0, 0, 0);
            _btnResetFilter.FontSize = 11.5;
            _btnResetFilter.FontWeight = FontWeights.Medium;
            _btnResetFilter.Content = L10n.T("Reset", "重置筛选");
            _btnResetFilter.SetResourceReference(Button.ForegroundProperty, "AccentBrush");
            _btnResetFilter.Visibility = Visibility.Collapsed;
            _btnResetFilter.Click += delegate
            {
                _statusFilter = "all";
                _projectFilter = "__ALL__";
                if (_searchBox != null) _searchBox.Text = "";
                UpdateFilterButtonsVisual();
                RenderTasks();
            };
            fLeft.Children.Add(_btnResetFilter);

            fDock.Children.Add(fLeft);

            fullFooter.Child = fDock;
            Grid.SetRow(fullFooter, 3);
            g.Children.Add(fullFooter);

            return g;
        }

        private Popup BuildColumnFilterPopup(out StackPanel listHost, double minWidth)
        {
            Popup pop = new Popup();
            pop.StaysOpen = false;
            pop.AllowsTransparency = true;
            pop.Placement = PlacementMode.Bottom;
            pop.VerticalOffset = 4;

            Border card = new Border();
            card.MinWidth = minWidth;
            card.MaxHeight = 260;
            card.CornerRadius = new CornerRadius(11);
            card.BorderThickness = new Thickness(1);
            card.Padding = new Thickness(4);
            card.Margin = new Thickness(6);
            card.SetResourceReference(Border.BackgroundProperty, "BgSurface");
            card.SetResourceReference(Border.BorderBrushProperty, "BorderColor");
            card.Effect = new DropShadowEffect { BlurRadius = 18, ShadowDepth = 5, Opacity = 0.22, Direction = 270 };

            ScrollViewer sv = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
            StackPanel sp = new StackPanel();
            sv.Content = sp;
            card.Child = sv;
            pop.Child = card;

            listHost = sp;
            return pop;
        }

        private void OpenStatusFilterPopup()
        {
            _projectFilterPopup.IsOpen = false;
            _datePopup.IsOpen = false;
            _statusFilterList.Children.Clear();

            AddStatusMenuOption("all", L10n.T("All Tasks", "全部状态"), null);
            AddStatusMenuOption("active", L10n.T("Unfinished", "仅未完成"), "BorderStrong");
            AddStatusMenuOption("done", L10n.T("Completed", "仅已完成"), "SuccessBrush");

            _statusFilterPopup.PlacementTarget = _colStatusBtn;
            _statusFilterPopup.IsOpen = true;
        }

        private void AddStatusMenuOption(string key, string label, string iconBrushKey)
        {
            bool selected = _statusFilter == key;
            Button btn = new Button { Style = ResStyle("MenuRowBtnStyle") };
            DockPanel dp = new DockPanel { LastChildFill = true };

            if (selected)
            {
                ContentControl ck = new ContentControl { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0) };
                ck.SetResourceReference(Control.ForegroundProperty, "AccentBrush");
                ck.Content = ThemeManager.MakeStrokeIcon("M 19.5 6.5 L 9.5 16.5 L 4.5 11.5", 12, 2.5);
                DockPanel.SetDock(ck, Dock.Right);
                dp.Children.Add(ck);
            }

            StackPanel left = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            if (key == "active")
            {
                Ellipse ring = new Ellipse { Width = 11, Height = 11, StrokeThickness = 1.5, Margin = new Thickness(0, 0, 8, 0) };
                ring.SetResourceReference(Ellipse.StrokeProperty, iconBrushKey);
                left.Children.Add(ring);
            }
            else if (key == "done")
            {
                Border dot = new Border { Width = 12, Height = 12, CornerRadius = new CornerRadius(6), Margin = new Thickness(0, 0, 7, 0) };
                dot.SetResourceReference(Border.BackgroundProperty, iconBrushKey);
                dot.Child = ThemeManager.MakeStaticCheckIcon(8, Brushes.White, 3.0);
                left.Children.Add(dot);
            }
            else
            {
                Ellipse dot = new Ellipse { Width = 7, Height = 7, Margin = new Thickness(2, 0, 10, 0) };
                dot.SetResourceReference(Ellipse.FillProperty, "TextMuted");
                left.Children.Add(dot);
            }

            TextBlock tb = new TextBlock { Text = label, FontSize = 12, VerticalAlignment = VerticalAlignment.Center };
            tb.SetResourceReference(TextBlock.ForegroundProperty, selected ? "AccentBrush" : "TextPrimary");
            if (selected) tb.FontWeight = FontWeights.SemiBold;
            left.Children.Add(tb);

            dp.Children.Add(left);
            btn.Content = dp;

            string captured = key;
            btn.Click += delegate
            {
                _statusFilter = captured;
                _statusFilterPopup.IsOpen = false;
                UpdateFilterButtonsVisual();
                RenderTasks();
            };
            _statusFilterList.Children.Add(btn);
        }

        private void OpenProjectFilterPopup()
        {
            _statusFilterPopup.IsOpen = false;
            _datePopup.IsOpen = false;
            _projectFilterList.Children.Clear();

            bool dark = IsDark();
            AddProjectMenuOption("__ALL__", L10n.T("All Projects", "全部项目"), _data.Tasks.Count, null);

            List<string> projects = GetAllProjects();
            if (projects.Count > 0)
            {
                Border sep = new Border { Height = 1, Margin = new Thickness(8, 3, 8, 3) };
                sep.SetResourceReference(Border.BackgroundProperty, "SeparatorColor");
                _projectFilterList.Children.Add(sep);
            }

            for (int i = 0; i < projects.Count; i++)
            {
                string p = projects[i];
                int cnt = 0;
                for (int j = 0; j < _data.Tasks.Count; j++)
                    if (_data.Tasks[j].Project == p) cnt++;
                ProjectColorSet c = ThemeManager.GetProjectColors(p, dark);
                AddProjectMenuOption(p, p, cnt, c.Dot);
            }

            _projectFilterPopup.PlacementTarget = _colProjectBtn;
            _projectFilterPopup.IsOpen = true;
        }

        private void AddProjectMenuOption(string key, string label, int count, Brush dotBrush)
        {
            bool selected = _projectFilter == key;
            Button btn = new Button { Style = ResStyle("MenuRowBtnStyle") };
            DockPanel dp = new DockPanel { LastChildFill = true };

            StackPanel right = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0) };
            TextBlock cntTb = new TextBlock { Text = count.ToString(), FontSize = 11, VerticalAlignment = VerticalAlignment.Center };
            cntTb.SetResourceReference(TextBlock.ForegroundProperty, "TextMuted");
            right.Children.Add(cntTb);

            if (selected)
            {
                ContentControl ck = new ContentControl { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 0, 0) };
                ck.SetResourceReference(Control.ForegroundProperty, "AccentBrush");
                ck.Content = ThemeManager.MakeStrokeIcon("M 19.5 6.5 L 9.5 16.5 L 4.5 11.5", 12, 2.5);
                right.Children.Add(ck);
            }
            DockPanel.SetDock(right, Dock.Right);
            dp.Children.Add(right);

            StackPanel left = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            if (dotBrush != null)
            {
                left.Children.Add(new Ellipse { Width = 8, Height = 8, Fill = dotBrush, Margin = new Thickness(0, 0, 8, 0) });
            }
            TextBlock tb = new TextBlock { Text = label, FontSize = 12, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 120 };
            tb.SetResourceReference(TextBlock.ForegroundProperty, selected ? "AccentBrush" : "TextPrimary");
            if (selected) tb.FontWeight = FontWeights.SemiBold;
            left.Children.Add(tb);

            dp.Children.Add(left);
            btn.Content = dp;

            string captured = key;
            btn.Click += delegate
            {
                _projectFilter = captured;
                _projectFilterPopup.IsOpen = false;
                UpdateFilterButtonsVisual();
                RenderTasks();
            };
            _projectFilterList.Children.Add(btn);
        }

        private void ToggleColumnSort(string field)
        {
            if (string.Equals(_data.Settings.SortField, field, StringComparison.OrdinalIgnoreCase))
            {
                _data.Settings.SortAscending = !_data.Settings.SortAscending;
            }
            else
            {
                _data.Settings.SortField = field;
                _data.Settings.SortAscending = true;
            }
            SaveDataSafe();
            UpdateFilterButtonsVisual();
            RenderTasks();
        }

        private Button MakeSegTab(string text, string key)
        {
            Button b = new Button();
            b.Content = text;
            b.Tag = key;
            b.Style = ResStyle("SegTabBtnStyle");
            b.Click += delegate
            {
                _statusFilter = key;
                UpdateFilterButtonsVisual();
                RenderTasks();
            };
            return b;
        }

        private TextBlock MakeColHeader(string text, int col, HorizontalAlignment align)
        {
            TextBlock tb = new TextBlock();
            tb.Text = text;
            tb.FontSize = 11.5;
            tb.FontWeight = FontWeights.Medium;
            tb.HorizontalAlignment = align;
            tb.VerticalAlignment = VerticalAlignment.Center;
            tb.SetResourceReference(TextBlock.ForegroundProperty, "TextMuted");
            Grid.SetColumn(tb, col);
            return tb;
        }

        private StackPanel BuildOpacityControl(out Slider slider)
        {
            StackPanel sp = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

            // Half-filled circle opacity icon (no text)
            ContentControl icon = new ContentControl();
            icon.SetResourceReference(Control.ForegroundProperty, "TextMuted");
            icon.VerticalAlignment = VerticalAlignment.Center;
            icon.Margin = new Thickness(0, 0, 6, 0);
            icon.Content = ThemeManager.MakeStrokeIcon("M 12 3 A 9 9 0 1 0 12 21 A 9 9 0 1 0 12 3 Z M 12 3 L 12 21", 12.5, 1.9);
            sp.Children.Add(icon);

            Slider sl = new Slider();
            sl.Style = ResStyle("SlimSliderStyle");
            sl.Minimum = 45;
            sl.Maximum = 100;
            sl.Width = 76;
            sl.VerticalAlignment = VerticalAlignment.Center;
            sl.ToolTip = L10n.T("Adjust opacity", "调节透明度");
            sl.ValueChanged += delegate
            {
                if (_isInternalUpdating) return;
                ApplyOpacity(sl.Value / 100.0, true);
            };
            sp.Children.Add(sl);

            slider = sl;
            return sp;
        }

        private Border BuildUndoBar(out TextBlock msgText, out Button undoButton)
        {
            Border bar = new Border();
            bar.CornerRadius = new CornerRadius(12);
            bar.Padding = new Thickness(12, 8, 12, 8);
            bar.SetResourceReference(Border.BackgroundProperty, "ToastBg");
            bar.Visibility = Visibility.Collapsed;

            DockPanel dp = new DockPanel { LastChildFill = true };

            Button undoBtn = new Button();
            undoBtn.Content = L10n.T("Undo", "撤销");
            undoBtn.Background = Brushes.Transparent;
            undoBtn.BorderThickness = new Thickness(0);
            undoBtn.FontSize = 12.5;
            undoBtn.FontWeight = FontWeights.SemiBold;
            undoBtn.Cursor = Cursors.Hand;
            undoBtn.Margin = new Thickness(10, 0, 0, 0);
            undoBtn.SetResourceReference(Button.ForegroundProperty, "AccentBrush");
            undoBtn.Click += delegate { PerformUndo(); };
            DockPanel.SetDock(undoBtn, Dock.Right);
            dp.Children.Add(undoBtn);

            TextBlock tb = new TextBlock();
            tb.FontSize = 12;
            tb.TextTrimming = TextTrimming.CharacterEllipsis;
            tb.VerticalAlignment = VerticalAlignment.Center;
            tb.SetResourceReference(TextBlock.ForegroundProperty, "ToastFg");
            dp.Children.Add(tb);

            bar.Child = dp;
            msgText = tb;
            undoButton = undoBtn;
            return bar;
        }

        // ==================== iOS CIRCULAR CALENDAR DATE PICKER POPUP ====================

        private Popup BuildDatePopup()
        {
            Popup pop = new Popup();
            pop.StaysOpen = false;
            pop.AllowsTransparency = true;
            pop.Placement = PlacementMode.Bottom;
            pop.VerticalOffset = 6;

            Border card = new Border();
            card.Width = 258;
            card.CornerRadius = new CornerRadius(14);
            card.BorderThickness = new Thickness(1);
            card.Padding = new Thickness(13);
            card.Margin = new Thickness(10);
            card.SetResourceReference(Border.BackgroundProperty, "BgSurface");
            card.SetResourceReference(Border.BorderBrushProperty, "BorderColor");
            card.Effect = new DropShadowEffect { BlurRadius = 22, ShadowDepth = 6, Opacity = 0.24, Direction = 270 };

            StackPanel sp = new StackPanel();

            // Header
            DockPanel hd = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
            Button closePop = new Button { Style = ResStyle("IconBtnStyle"), Width = 24, Height = 24, Content = "×", FontSize = 14 };
            closePop.Click += delegate { _datePopup.IsOpen = false; };
            DockPanel.SetDock(closePop, Dock.Right);
            hd.Children.Add(closePop);

            _datePopTitle = new TextBlock();
            _datePopTitle.FontSize = 13;
            _datePopTitle.FontWeight = FontWeights.SemiBold;
            _datePopTitle.VerticalAlignment = VerticalAlignment.Center;
            _datePopTitle.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimary");
            hd.Children.Add(_datePopTitle);
            sp.Children.Add(hd);

            // iOS Tonal Quick Shortcuts
            UniformGrid quickGrid = new UniformGrid { Rows = 1, Margin = new Thickness(0, 0, 0, 10) };
            _datePopTodayBtn = new Button { Style = ResStyle("PillBtnStyle"), Content = L10n.T("Today", "今天"), Margin = new Thickness(0, 0, 5, 0) };
            _datePopTodayBtn.SetResourceReference(Button.BackgroundProperty, "AccentSoft");
            _datePopTodayBtn.SetResourceReference(Button.ForegroundProperty, "AccentBrush");
            _datePopTodayBtn.FontWeight = FontWeights.SemiBold;
            _datePopTodayBtn.Click += delegate { ApplyDateFromPopup(DateTime.Today.ToString("yyyy-MM-dd")); };
            quickGrid.Children.Add(_datePopTodayBtn);

            _datePopYestBtn = new Button { Style = ResStyle("PillBtnStyle"), Content = L10n.T("Yesterday", "昨天"), Margin = new Thickness(2, 0, 2, 0) };
            _datePopYestBtn.Click += delegate { ApplyDateFromPopup(DateTime.Today.AddDays(-1).ToString("yyyy-MM-dd")); };
            quickGrid.Children.Add(_datePopYestBtn);

            _datePopClearBtn = new Button { Style = ResStyle("PillBtnStyle"), Content = L10n.T("Clear", "清除"), Margin = new Thickness(5, 0, 0, 0) };
            _datePopClearBtn.SetResourceReference(Button.BackgroundProperty, "DangerSoft");
            _datePopClearBtn.SetResourceReference(Button.ForegroundProperty, "DangerBrush");
            _datePopClearBtn.FontWeight = FontWeights.Medium;
            _datePopClearBtn.Click += delegate { ApplyDateFromPopup(""); };
            quickGrid.Children.Add(_datePopClearBtn);
            sp.Children.Add(quickGrid);

            // Month navigation
            DockPanel nav = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
            Button prevM = new Button { Style = ResStyle("IconBtnStyle"), Width = 26, Height = 26, Content = "‹", FontSize = 16 };
            prevM.SetResourceReference(Button.ForegroundProperty, "AccentBrush");
            prevM.Click += delegate
            {
                _calMonth--;
                if (_calMonth < 1) { _calMonth = 12; _calYear--; }
                RenderCalendarDays();
            };
            DockPanel.SetDock(prevM, Dock.Left);
            nav.Children.Add(prevM);

            Button nextM = new Button { Style = ResStyle("IconBtnStyle"), Width = 26, Height = 26, Content = "›", FontSize = 16 };
            nextM.SetResourceReference(Button.ForegroundProperty, "AccentBrush");
            nextM.Click += delegate
            {
                _calMonth++;
                if (_calMonth > 12) { _calMonth = 1; _calYear++; }
                RenderCalendarDays();
            };
            DockPanel.SetDock(nextM, Dock.Right);
            nav.Children.Add(nextM);

            _calMonthLabel = new TextBlock();
            _calMonthLabel.FontSize = 12.5;
            _calMonthLabel.FontWeight = FontWeights.SemiBold;
            _calMonthLabel.HorizontalAlignment = HorizontalAlignment.Center;
            _calMonthLabel.VerticalAlignment = VerticalAlignment.Center;
            _calMonthLabel.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimary");
            nav.Children.Add(_calMonthLabel);
            sp.Children.Add(nav);

            // Weekdays
            _calWeekdaysGrid = new UniformGrid { Columns = 7, Margin = new Thickness(0, 0, 0, 5) };
            RebuildCalendarWeekdays();
            sp.Children.Add(_calWeekdaysGrid);

            // Circular Days Grid
            _calDaysGrid = new UniformGrid { Columns = 7 };
            sp.Children.Add(_calDaysGrid);

            // Manual YYYY-MM-DD input
            Border sep = new Border { Height = 1, Margin = new Thickness(0, 10, 0, 10) };
            sep.SetResourceReference(Border.BackgroundProperty, "SeparatorColor");
            sp.Children.Add(sep);

            DockPanel man = new DockPanel();
            _datePopApplyBtn = new Button { Style = ResStyle("PrimaryBtnStyle"), Content = L10n.T("Apply", "确定"), Height = 28, Padding = new Thickness(12, 0, 12, 0), Margin = new Thickness(7, 0, 0, 0) };
            _datePopApplyBtn.Click += delegate { ApplyManualDateInput(); };
            DockPanel.SetDock(_datePopApplyBtn, Dock.Right);
            man.Children.Add(_datePopApplyBtn);

            Border manInputBd = new Border { CornerRadius = new CornerRadius(9), Height = 28 };
            manInputBd.SetResourceReference(Border.BackgroundProperty, "BgSurface2");
            _dateManualBox = new TextBox();
            _dateManualBox.Background = Brushes.Transparent;
            _dateManualBox.BorderThickness = new Thickness(0);
            _dateManualBox.FontSize = 12;
            _dateManualBox.Padding = new Thickness(9, 0, 9, 0);
            _dateManualBox.VerticalContentAlignment = VerticalAlignment.Center;
            _dateManualBox.SetResourceReference(TextBox.ForegroundProperty, "TextPrimary");
            _dateManualBox.SetResourceReference(TextBox.CaretBrushProperty, "AccentBrush");
            _dateManualBox.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.Key == Key.Enter) { ApplyManualDateInput(); e.Handled = true; }
            };
            manInputBd.Child = _dateManualBox;
            man.Children.Add(manInputBd);
            sp.Children.Add(man);

            card.Child = sp;
            pop.Child = card;
            return pop;
        }

        private void RebuildCalendarWeekdays()
        {
            if (_calWeekdaysGrid == null) return;
            _calWeekdaysGrid.Children.Clear();
            string[] days = L10n.WeekdayLabels();
            for (int i = 0; i < days.Length; i++)
            {
                TextBlock d = new TextBlock { Text = days[i], FontSize = 11.5, FontWeight = FontWeights.Medium, HorizontalAlignment = HorizontalAlignment.Center };
                d.SetResourceReference(TextBlock.ForegroundProperty, "TextMuted");
                _calWeekdaysGrid.Children.Add(d);
            }
        }

        private void OpenDatePopup(TaskItem task, string field, UIElement anchor)
        {
            _dateTargetTask = task;
            _dateTargetField = field;

            string cur = field == "CreatedDate" ? task.CreatedDate : task.CompletedDate;
            DateTime dt;
            if (!DateTime.TryParseExact(cur, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out dt))
                dt = DateTime.Today;

            _calYear = dt.Year;
            _calMonth = dt.Month;

            _datePopTitle.Text = field == "CreatedDate"
                ? L10n.T("Edit Created Date", "修改添加日期")
                : L10n.T("Edit Completed Date", "修改完成日期");
            _datePopClearBtn.Visibility = field == "CompletedDate" ? Visibility.Visible : Visibility.Collapsed;
            _dateManualBox.Text = cur;

            RenderCalendarDays();
            _datePopup.PlacementTarget = anchor;
            _datePopup.IsOpen = true;
        }

        private void RenderCalendarDays()
        {
            _calDaysGrid.Children.Clear();
            _calMonthLabel.Text = L10n.MonthLabel(_calYear, _calMonth);

            DateTime first = new DateTime(_calYear, _calMonth, 1);
            int offset = ((int)first.DayOfWeek + 6) % 7;
            int daysInMonth = DateTime.DaysInMonth(_calYear, _calMonth);

            string cur = "";
            if (_dateTargetTask != null)
                cur = _dateTargetField == "CreatedDate" ? _dateTargetTask.CreatedDate : _dateTargetTask.CompletedDate;
            string todayStr = DateTime.Today.ToString("yyyy-MM-dd");

            for (int i = 0; i < offset; i++)
            {
                _calDaysGrid.Children.Add(new Border { Width = 28, Height = 28 });
            }

            for (int d = 1; d <= daysInMonth; d++)
            {
                string ds = string.Format("{0:0000}-{1:00}-{2:00}", _calYear, _calMonth, d);
                bool isSel = string.Equals(ds, cur, StringComparison.Ordinal);
                bool isToday = string.Equals(ds, todayStr, StringComparison.Ordinal);

                // Circular iOS Calendar day button (28x28, CornerRadius=14)
                Button btn = new Button();
                btn.Style = ResStyle("IconBtnStyle");
                btn.Width = 28;
                btn.Height = 28;
                btn.Margin = new Thickness(1.5);
                btn.Content = d.ToString();
                btn.FontSize = 12;

                if (isSel)
                {
                    btn.SetResourceReference(Button.BackgroundProperty, "AccentBrush");
                    btn.Foreground = Brushes.White;
                    btn.FontWeight = FontWeights.SemiBold;
                }
                else if (isToday)
                {
                    btn.SetResourceReference(Button.BackgroundProperty, "AccentSoft");
                    btn.SetResourceReference(Button.ForegroundProperty, "AccentBrush");
                    btn.FontWeight = FontWeights.SemiBold;
                }
                else
                {
                    btn.SetResourceReference(Button.ForegroundProperty, "TextPrimary");
                }

                string captured = ds;
                btn.Click += delegate { ApplyDateFromPopup(captured); };
                _calDaysGrid.Children.Add(btn);
            }
        }

        private void ApplyManualDateInput()
        {
            string val = (_dateManualBox.Text ?? "").Trim();
            if (_dateTargetField == "CompletedDate" && string.IsNullOrEmpty(val))
            {
                ApplyDateFromPopup("");
                return;
            }
            if (!DataStore.IsValidDate(val))
            {
                ShowNotice(L10n.T(
                    "Use YYYY-MM-DD format (e.g. " + DateTime.Today.ToString("yyyy-MM-dd") + ")",
                    "日期格式应为 YYYY-MM-DD（例如 " + DateTime.Today.ToString("yyyy-MM-dd") + "）"));
                return;
            }
            ApplyDateFromPopup(val);
        }

        private void ApplyDateFromPopup(string val)
        {
            if (_dateTargetTask == null) return;
            if (_dateTargetField == "CreatedDate")
            {
                if (!DataStore.IsValidDate(val)) return;
                _dateTargetTask.CreatedDate = val;
            }
            else
            {
                if (string.IsNullOrEmpty(val))
                {
                    _dateTargetTask.CompletedDate = "";
                    _dateTargetTask.IsCompleted = false;
                }
                else
                {
                    if (!DataStore.IsValidDate(val)) return;
                    _dateTargetTask.CompletedDate = val;
                    _dateTargetTask.IsCompleted = true;
                }
            }
            _datePopup.IsOpen = false;
            SaveDataSafe();
            RenderTasks();
        }

        // ==================== iOS SHEET EDIT OVERLAY ====================

        private Border BuildEditOverlay()
        {
            Border overlay = new Border();
            overlay.CornerRadius = new CornerRadius(WindowRadius - 1);
            overlay.SetResourceReference(Border.BackgroundProperty, "OverlayMask");
            overlay.Visibility = Visibility.Collapsed;

            Border card = new Border();
            card.Width = 370;
            card.VerticalAlignment = VerticalAlignment.Center;
            card.HorizontalAlignment = HorizontalAlignment.Center;
            card.CornerRadius = new CornerRadius(16);
            card.BorderThickness = new Thickness(1);
            card.Padding = new Thickness(18);
            card.SetResourceReference(Border.BackgroundProperty, "BgSurface");
            card.SetResourceReference(Border.BorderBrushProperty, "BorderColor");
            card.Effect = new DropShadowEffect { BlurRadius = 28, ShadowDepth = 8, Opacity = 0.28, Direction = 270 };

            StackPanel sp = new StackPanel();

            DockPanel hdr = new DockPanel { Margin = new Thickness(0, 0, 0, 14) };
            Button closeBtn = new Button { Style = ResStyle("IconBtnStyle"), Width = 26, Height = 26, Content = "×", FontSize = 15 };
            closeBtn.Click += delegate { CloseEditOverlay(); };
            DockPanel.SetDock(closeBtn, Dock.Right);
            hdr.Children.Add(closeBtn);

            _editModalTitle = new TextBlock { Text = L10n.T("Edit Task", "编辑任务"), FontSize = 15, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center };
            _editModalTitle.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimary");
            hdr.Children.Add(_editModalTitle);
            sp.Children.Add(hdr);

            _editTitleLbl = MakeFieldLabel(L10n.T("Task", "任务内容"));
            sp.Children.Add(_editTitleLbl);
            _editTitleBox = MakeThemedTextBox();
            sp.Children.Add(WrapInput(_editTitleBox, 0, 12));

            _editProjectLbl = MakeFieldLabel(L10n.T("Project", "项目名称"));
            sp.Children.Add(_editProjectLbl);
            _editProjectCombo = new ComboBox();
            _editProjectCombo.Style = ResStyle("FlatComboStyle");
            _editProjectCombo.IsEditable = true;
            _editProjectCombo.Height = 32;
            _editProjectCombo.Margin = new Thickness(0, 0, 0, 12);
            sp.Children.Add(_editProjectCombo);

            Grid dateRow = new Grid { Margin = new Thickness(0, 0, 0, 6) };
            dateRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            dateRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            dateRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            StackPanel leftD = new StackPanel();
            _editCreatedLbl = MakeFieldLabel(L10n.T("Created Date", "添加日期"));
            leftD.Children.Add(_editCreatedLbl);
            _editCreatedBox = MakeThemedTextBox();
            leftD.Children.Add(WrapInput(_editCreatedBox, 0, 0));
            Grid.SetColumn(leftD, 0);
            dateRow.Children.Add(leftD);

            StackPanel rightD = new StackPanel();
            _editCompletedLbl = MakeFieldLabel(L10n.T("Completed (optional)", "完成日期（留空未完成）"));
            rightD.Children.Add(_editCompletedLbl);
            _editCompletedBox = MakeThemedTextBox();
            rightD.Children.Add(WrapInput(_editCompletedBox, 0, 0));
            Grid.SetColumn(rightD, 2);
            dateRow.Children.Add(rightD);
            sp.Children.Add(dateRow);

            _editErrorText = new TextBlock();
            _editErrorText.FontSize = 11.5;
            _editErrorText.Margin = new Thickness(0, 4, 0, 6);
            _editErrorText.SetResourceReference(TextBlock.ForegroundProperty, "DangerBrush");
            _editErrorText.Visibility = Visibility.Collapsed;
            sp.Children.Add(_editErrorText);

            StackPanel btns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 12, 0, 0) };
            _editCancelBtn = new Button { Style = ResStyle("PillBtnStyle"), Content = L10n.T("Cancel", "取消"), Height = 32, Padding = new Thickness(16, 0, 16, 0), Margin = new Thickness(0, 0, 8, 0) };
            _editCancelBtn.Click += delegate { CloseEditOverlay(); };
            btns.Children.Add(_editCancelBtn);

            _editSaveBtn = new Button { Style = ResStyle("PrimaryBtnStyle"), Content = L10n.T("Save", "保存"), Height = 32, Padding = new Thickness(18, 0, 18, 0) };
            _editSaveBtn.Click += delegate { SaveEditOverlay(); };
            btns.Children.Add(_editSaveBtn);
            sp.Children.Add(btns);

            KeyEventHandler onEnter = delegate(object s, KeyEventArgs e)
            {
                if (e.Key == Key.Enter) { SaveEditOverlay(); e.Handled = true; }
            };
            _editTitleBox.KeyDown += onEnter;
            _editCreatedBox.KeyDown += onEnter;
            _editCompletedBox.KeyDown += onEnter;

            card.Child = sp;
            overlay.Child = card;
            return overlay;
        }

        // ==================== AUTHENTIC APPLE iOS SETTINGS SHEET ====================

        private Border BuildSettingsOverlay()
        {
            Border overlay = new Border();
            overlay.CornerRadius = new CornerRadius(WindowRadius - 1);
            overlay.SetResourceReference(Border.BackgroundProperty, "OverlayMask");
            overlay.Visibility = Visibility.Collapsed;
            overlay.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
            {
                if (e.OriginalSource == overlay) CloseSettingsOverlay();
            };

            Border sheet = new Border();
            sheet.MaxWidth = 376;
            sheet.Margin = new Thickness(16);
            sheet.HorizontalAlignment = HorizontalAlignment.Stretch;
            sheet.VerticalAlignment = VerticalAlignment.Center;
            sheet.CornerRadius = new CornerRadius(16);
            sheet.BorderThickness = new Thickness(1);
            sheet.SetResourceReference(Border.BackgroundProperty, "BgWindow");
            sheet.SetResourceReference(Border.BorderBrushProperty, "BorderWindow");
            sheet.Effect = new DropShadowEffect { BlurRadius = 30, ShadowDepth = 8, Opacity = 0.30, Direction = 270 };

            Grid sheetLayout = new Grid();
            sheetLayout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(44) }); // iOS Nav Bar
            sheetLayout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // Inset Grouped Body

            // 1. iOS Navigation Bar: [Reset]  ---  Settings  ---  [Done]
            Border navBar = new Border();
            navBar.CornerRadius = new CornerRadius(15, 15, 0, 0);
            navBar.Padding = new Thickness(12, 0, 12, 0);
            navBar.BorderThickness = new Thickness(0, 0, 0, 1);
            navBar.SetResourceReference(Border.BackgroundProperty, "BgHeader");
            navBar.SetResourceReference(Border.BorderBrushProperty, "SeparatorColor");

            Grid navGrid = new Grid();
            _setResetBtn = new Button
            {
                Style = ResStyle("IconBtnStyle"),
                Content = L10n.T("Reset", "恢复默认"),
                FontSize = 12.5,
                Padding = new Thickness(6, 4, 6, 4),
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center
            };
            _setResetBtn.SetResourceReference(Button.ForegroundProperty, "TextSecondary");
            _setResetBtn.ToolTip = L10n.T("Reset theme & colors to default", "恢复默认配色与外观");
            _setResetBtn.Click += delegate
            {
                _data.Settings.Theme = "System";
                _data.Settings.AccentColor = "Blue";
                _data.Settings.BgPreset = "Default";
                ApplyCurrentColorTheme();
                SaveDataSafe();
                ShowNotice(L10n.T("Theme & colors reset to default", "已恢复默认外观与配色"));
            };
            navGrid.Children.Add(_setResetBtn);

            _setNavTitle = new TextBlock
            {
                Text = L10n.T("Settings", "设置"),
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            _setNavTitle.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimary");
            navGrid.Children.Add(_setNavTitle);

            _setDoneBtn = new Button
            {
                Style = ResStyle("IconBtnStyle"),
                Content = L10n.T("Done", "完成"),
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                Padding = new Thickness(8, 4, 8, 4),
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center
            };
            _setDoneBtn.SetResourceReference(Button.ForegroundProperty, "AccentBrush");
            _setDoneBtn.Click += delegate { CloseSettingsOverlay(); };
            navGrid.Children.Add(_setDoneBtn);

            navBar.Child = navGrid;
            Grid.SetRow(navBar, 0);
            sheetLayout.Children.Add(navBar);

            // 2. Scrollable Inset Grouped Settings Body
            ScrollViewer sv = new ScrollViewer();
            sv.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            sv.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
            sv.Padding = new Thickness(16, 12, 16, 16);

            StackPanel sp = new StackPanel();

            // --- Section 1: Appearance ---
            _setSecAppear = MakeSettingsSectionHeader(L10n.T("Appearance", "外观"));
            sp.Children.Add(_setSecAppear);

            StackPanel appearRows = new StackPanel();

            // Row 1.1: Theme [Light | Dark | Auto]
            Border themeSeg = new Border { CornerRadius = new CornerRadius(8), Padding = new Thickness(2) };
            themeSeg.SetResourceReference(Border.BackgroundProperty, "BgSegTrackOnCard");
            StackPanel themeSegPanel = new StackPanel { Orientation = Orientation.Horizontal };
            _setThemeLightBtn = new Button { Content = L10n.T("Light", "浅色"), Style = ResStyle("SegTabBtnStyle"), Padding = new Thickness(10, 2.5, 10, 2.5), FontSize = 12 };
            _setThemeLightBtn.Click += delegate { SetThemeMode("Light"); };
            _setThemeDarkBtn = new Button { Content = L10n.T("Dark", "深色"), Style = ResStyle("SegTabBtnStyle"), Padding = new Thickness(10, 2.5, 10, 2.5), FontSize = 12 };
            _setThemeDarkBtn.Click += delegate { SetThemeMode("Dark"); };
            _setThemeSystemBtn = new Button { Content = L10n.T("Auto", "自动"), Style = ResStyle("SegTabBtnStyle"), Padding = new Thickness(10, 2.5, 10, 2.5), FontSize = 12, ToolTip = L10n.T("Follow Windows light/dark theme", "跟随 Windows 系统深浅外观") };
            _setThemeSystemBtn.Click += delegate { SetThemeMode("System"); };
            themeSegPanel.Children.Add(_setThemeLightBtn);
            themeSegPanel.Children.Add(_setThemeDarkBtn);
            themeSegPanel.Children.Add(_setThemeSystemBtn);
            themeSeg.Child = themeSegPanel;
            appearRows.Children.Add(MakeSettingsRow(L10n.T("Theme", "外观模式"), themeSeg, out _setLblTheme));
            appearRows.Children.Add(MakeSettingsInsetSep());

            // Row 1.2: Accent (7 compact 18px Apple macOS/iOS swatches on a single horizontal row)
            _accentSwatchesPanel = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            appearRows.Children.Add(MakeSettingsRow(L10n.T("Accent", "强调色"), _accentSwatchesPanel, out _setLblAccent));
            appearRows.Children.Add(MakeSettingsInsetSep());

            // Row 1.3: Background (Clean iOS right-aligned value picker -> Popover menu)
            _setBgPickerBtn = new Button { Style = ResStyle("ColHdrBtnStyle"), Padding = new Thickness(8, 4, 6, 4) };
            _setBgPickerBtn.Click += delegate { OpenBgPresetPopup(); };
            appearRows.Children.Add(MakeSettingsRow(L10n.T("Background", "背景色调"), _setBgPickerBtn, out _setLblBg));

            Border appearCard = CreateInsetGroupedCard(appearRows);
            appearCard.Margin = new Thickness(0, 0, 0, 14);
            sp.Children.Add(appearCard);

            // --- Section 2: General ---
            _setSecGeneral = MakeSettingsSectionHeader(L10n.T("General", "通用"));
            sp.Children.Add(_setSecGeneral);

            StackPanel genRows = new StackPanel();

            // Row 2.1: Language [EN | 中文]
            Border langSeg = new Border { CornerRadius = new CornerRadius(8), Padding = new Thickness(2) };
            langSeg.SetResourceReference(Border.BackgroundProperty, "BgSegTrackOnCard");
            StackPanel langSegPanel = new StackPanel { Orientation = Orientation.Horizontal };
            _setLangEnBtn = new Button { Content = "EN", Style = ResStyle("SegTabBtnStyle"), Padding = new Thickness(12, 2.5, 12, 2.5), FontSize = 12 };
            _setLangEnBtn.Click += delegate { SetLanguageMode("en"); };
            _setLangZhBtn = new Button { Content = "中文", Style = ResStyle("SegTabBtnStyle"), Padding = new Thickness(12, 2.5, 12, 2.5), FontSize = 12 };
            _setLangZhBtn.Click += delegate { SetLanguageMode("zh"); };
            langSegPanel.Children.Add(_setLangEnBtn);
            langSegPanel.Children.Add(_setLangZhBtn);
            langSeg.Child = langSegPanel;
            genRows.Children.Add(MakeSettingsRow(L10n.T("Language", "语言"), langSeg, out _setLblLang));
            genRows.Children.Add(MakeSettingsInsetSep());

            // Row 2.2: Start with Windows (iOS Green UISwitch)
            _setAutoStartSwitch = new CheckBox();
            _setAutoStartSwitch.Style = ResStyle("IosSwitchStyle");
            _setAutoStartSwitch.VerticalAlignment = VerticalAlignment.Center;
            _setAutoStartSwitch.ToolTip = L10n.T("Launch nbTodo automatically at Windows sign-in", "登录 Windows 时自动启动 nbTodo");
            _setAutoStartSwitch.Click += delegate
            {
                bool target = _setAutoStartSwitch.IsChecked == true;
                bool ok = AutoStartManager.SetEnabled(target);
                if (ok) ShowNotice(target
                    ? L10n.T("Start with Windows enabled", "已开启开机自启")
                    : L10n.T("Start with Windows disabled", "已关闭开机自启"));
                else
                {
                    _setAutoStartSwitch.IsChecked = AutoStartManager.IsEnabled();
                    ShowNotice(L10n.T("Failed to update startup setting", "修改开机自启失败，请检查系统安全软件拦截"));
                }
            };
            genRows.Children.Add(MakeSettingsRow(L10n.T("Start with Windows", "开机自动启动"), _setAutoStartSwitch, out _setLblAutoStart));
            genRows.Children.Add(MakeSettingsInsetSep());

            // Row 2.3: Close Button (Clean iOS right-aligned value picker -> Popover menu)
            _setClosePickerBtn = new Button { Style = ResStyle("ColHdrBtnStyle"), Padding = new Thickness(8, 4, 6, 4) };
            _setClosePickerBtn.Click += delegate { OpenCloseBehaviorPopup(); };
            genRows.Children.Add(MakeSettingsRow(L10n.T("Close Button", "关闭按钮行为"), _setClosePickerBtn, out _setLblClose));

            Border genCard = CreateInsetGroupedCard(genRows);
            genCard.Margin = new Thickness(0, 0, 0, 14);
            sp.Children.Add(genCard);

            // --- Section 3: Destructive Action Card (Authentic iOS Settings Sign-Out / Quit Card) ---
            Button quitCardBtn = new Button();
            quitCardBtn.Height = 38;
            quitCardBtn.Cursor = Cursors.Hand;
            quitCardBtn.FocusVisualStyle = null;
            quitCardBtn.Click += delegate { _isForceClosing = true; Close(); };

            Border quitCardBd = new Border { CornerRadius = new CornerRadius(12) };
            quitCardBd.SetResourceReference(Border.BackgroundProperty, "BgSurface");
            quitCardBtn.MouseEnter += delegate { quitCardBd.SetResourceReference(Border.BackgroundProperty, "BgRowHover"); };
            quitCardBtn.MouseLeave += delegate { quitCardBd.SetResourceReference(Border.BackgroundProperty, "BgSurface"); };

            _setQuitTxt = new TextBlock
            {
                Text = L10n.T("Quit nbTodo", "退出 nbTodo"),
                FontSize = 13,
                FontWeight = FontWeights.Medium,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            _setQuitTxt.SetResourceReference(TextBlock.ForegroundProperty, "DangerBrush");
            quitCardBd.Child = _setQuitTxt;

            ControlTemplate qTpl = new ControlTemplate(typeof(Button));
            qTpl.VisualTree = new FrameworkElementFactory(typeof(ContentPresenter));
            quitCardBtn.Template = qTpl;
            quitCardBtn.Content = quitCardBd;
            sp.Children.Add(quitCardBtn);

            sv.Content = sp;
            Grid.SetRow(sv, 1);
            sheetLayout.Children.Add(sv);

            sheet.Child = sheetLayout;
            overlay.Child = sheet;
            return overlay;
        }

        private Grid MakeSettingsRow(string label, UIElement rightControl, out TextBlock labelTb)
        {
            Grid row = new Grid { Height = 40, Margin = new Thickness(14, 0, 12, 0) };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            TextBlock lbl = new TextBlock
            {
                Text = label,
                FontSize = 13,
                FontWeight = FontWeights.Normal,
                VerticalAlignment = VerticalAlignment.Center
            };
            lbl.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimary");
            Grid.SetColumn(lbl, 0);
            row.Children.Add(lbl);

            FrameworkElement fe = rightControl as FrameworkElement;
            if (fe != null) fe.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(rightControl, 1);
            row.Children.Add(rightControl);

            labelTb = lbl;
            return row;
        }

        private Border MakeSettingsInsetSep()
        {
            Border sep = new Border { Height = 1, Margin = new Thickness(14, 0, 0, 0) };
            sep.SetResourceReference(Border.BackgroundProperty, "SeparatorColor");
            return sep;
        }

        private TextBlock MakeSettingsSectionHeader(string text)
        {
            TextBlock tb = new TextBlock { Text = text, FontSize = 11.5, FontWeight = FontWeights.Medium, Margin = new Thickness(12, 0, 0, 6) };
            tb.SetResourceReference(TextBlock.ForegroundProperty, "TextMuted");
            return tb;
        }

        private void OpenBgPresetPopup()
        {
            _setClosePopup.IsOpen = false;
            _setBgPopupList.Children.Clear();
            bool dark = IsDark();

            for (int i = 0; i < ThemeManager.BgPresets.Length; i++)
            {
                BgPresetInfo bg = ThemeManager.BgPresets[i];
                bool selected = string.Equals(_data.Settings.BgPreset, bg.Key, StringComparison.OrdinalIgnoreCase);

                Button btn = new Button { Style = ResStyle("MenuRowBtnStyle") };
                DockPanel dp = new DockPanel { LastChildFill = true };

                if (selected)
                {
                    ContentControl ck = new ContentControl { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0) };
                    ck.SetResourceReference(Control.ForegroundProperty, "AccentBrush");
                    ck.Content = ThemeManager.MakeStrokeIcon("M 19.5 6.5 L 9.5 16.5 L 4.5 11.5", 12, 2.5);
                    DockPanel.SetDock(ck, Dock.Right);
                    dp.Children.Add(ck);
                }

                StackPanel left = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                Ellipse dot = new Ellipse
                {
                    Width = 13,
                    Height = 13,
                    Fill = ThemeManager.BrushFromHex(dark ? bg.DarkSwatch : bg.LightSwatch),
                    StrokeThickness = 1,
                    Margin = new Thickness(0, 0, 9, 0)
                };
                dot.SetResourceReference(Ellipse.StrokeProperty, "BorderStrong");
                left.Children.Add(dot);

                TextBlock tb = new TextBlock { Text = L10n.BgLabel(bg.Key), FontSize = 12.5, VerticalAlignment = VerticalAlignment.Center };
                tb.SetResourceReference(TextBlock.ForegroundProperty, selected ? "AccentBrush" : "TextPrimary");
                if (selected) tb.FontWeight = FontWeights.SemiBold;
                left.Children.Add(tb);

                dp.Children.Add(left);
                btn.Content = dp;

                string captured = bg.Key;
                btn.Click += delegate
                {
                    _setBgPopup.IsOpen = false;
                    _data.Settings.BgPreset = captured;
                    ApplyCurrentColorTheme();
                    SaveDataSafe();
                };
                _setBgPopupList.Children.Add(btn);
            }

            _setBgPopup.PlacementTarget = _setBgPickerBtn;
            _setBgPopup.IsOpen = true;
        }

        private void OpenCloseBehaviorPopup()
        {
            _setBgPopup.IsOpen = false;
            _setClosePopupList.Children.Clear();
            string cur = _data.Settings.CloseBehavior ?? "MinimizeToTaskbar";

            AddCloseMenuOption("MinimizeToTaskbar", L10n.T("Minimize to Taskbar", "最小化到任务栏"), cur);
            AddCloseMenuOption("MinimizeToTray", L10n.T("Hide to System Tray", "隐藏到系统托盘"), cur);
            AddCloseMenuOption("Exit", L10n.T("Exit App", "直接退出程序"), cur);

            _setClosePopup.PlacementTarget = _setClosePickerBtn;
            _setClosePopup.IsOpen = true;
        }

        private void AddCloseMenuOption(string key, string label, string cur)
        {
            bool selected = string.Equals(cur, key, StringComparison.OrdinalIgnoreCase);
            Button btn = new Button { Style = ResStyle("MenuRowBtnStyle") };
            DockPanel dp = new DockPanel { LastChildFill = true };

            if (selected)
            {
                ContentControl ck = new ContentControl { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0) };
                ck.SetResourceReference(Control.ForegroundProperty, "AccentBrush");
                ck.Content = ThemeManager.MakeStrokeIcon("M 19.5 6.5 L 9.5 16.5 L 4.5 11.5", 12, 2.5);
                DockPanel.SetDock(ck, Dock.Right);
                dp.Children.Add(ck);
            }

            TextBlock tb = new TextBlock { Text = label, FontSize = 12.5, VerticalAlignment = VerticalAlignment.Center };
            tb.SetResourceReference(TextBlock.ForegroundProperty, selected ? "AccentBrush" : "TextPrimary");
            if (selected) tb.FontWeight = FontWeights.SemiBold;
            dp.Children.Add(tb);

            btn.Content = dp;
            string captured = key;
            btn.Click += delegate
            {
                _setClosePopup.IsOpen = false;
                SetCloseBehavior(captured);
            };
            _setClosePopupList.Children.Add(btn);
        }

        private void OpenSettingsOverlay()
        {
            if (_isCollapsed) ToggleCollapse();
            _datePopup.IsOpen = false;
            _statusFilterPopup.IsOpen = false;
            _projectFilterPopup.IsOpen = false;
            CloseEditOverlay();
            RefreshSettingsUI();
            _settingsOverlay.Visibility = Visibility.Visible;
        }

        private void CloseSettingsOverlay()
        {
            if (_setBgPopup != null) _setBgPopup.IsOpen = false;
            if (_setClosePopup != null) _setClosePopup.IsOpen = false;
            _settingsOverlay.Visibility = Visibility.Collapsed;
        }

        private void RefreshSettingsUI()
        {
            bool dark = IsDark();
            bool followSys = IsFollowSystemTheme();
            StyleSegTab(_setThemeLightBtn, !followSys && !dark);
            StyleSegTab(_setThemeDarkBtn, !followSys && dark);
            StyleSegTab(_setThemeSystemBtn, followSys);

            if (_setLangEnBtn != null && _setLangZhBtn != null)
            {
                StyleSegTab(_setLangEnBtn, !L10n.IsZh);
                StyleSegTab(_setLangZhBtn, L10n.IsZh);
            }

            // Rebuild sleek single-row Apple Accent Color dots (18px, concentric white inner dot on selected)
            _accentSwatchesPanel.Children.Clear();
            for (int i = 0; i < ThemeManager.AccentPresets.Length; i++)
            {
                AccentPreset p = ThemeManager.AccentPresets[i];
                bool selected = string.Equals(_data.Settings.AccentColor, p.Key, StringComparison.OrdinalIgnoreCase);

                Button sw = new Button();
                sw.Width = 22;
                sw.Height = 22;
                sw.Margin = new Thickness(i == 0 ? 0 : 6, 0, 0, 0);
                sw.Cursor = Cursors.Hand;
                sw.FocusVisualStyle = null;
                sw.ToolTip = L10n.AccentLabel(p.Key);

                Border outer = new Border();
                outer.Width = 18;
                outer.Height = 18;
                outer.CornerRadius = new CornerRadius(9);
                outer.Background = ThemeManager.BrushFromHex(dark ? p.DarkHex : p.LightHex);
                if (selected)
                {
                    // Classic Apple macOS System Settings inner white center dot
                    outer.Child = new Ellipse
                    {
                        Width = 6,
                        Height = 6,
                        Fill = Brushes.White,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center
                    };
                }

                ControlTemplate tpl = new ControlTemplate(typeof(Button));
                tpl.VisualTree = new FrameworkElementFactory(typeof(ContentPresenter));
                sw.Template = tpl;
                sw.Content = outer;

                string capturedKey = p.Key;
                sw.Click += delegate
                {
                    _data.Settings.AccentColor = capturedKey;
                    ApplyCurrentColorTheme();
                    SaveDataSafe();
                };
                _accentSwatchesPanel.Children.Add(sw);
            }

            // Update Background Tint iOS Value Picker
            BgPresetInfo curBg = ThemeManager.FindBgPreset(_data.Settings.BgPreset);
            StackPanel bgVal = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            Ellipse bgDot = new Ellipse
            {
                Width = 11,
                Height = 11,
                Fill = ThemeManager.BrushFromHex(dark ? curBg.DarkSwatch : curBg.LightSwatch),
                StrokeThickness = 1,
                Margin = new Thickness(0, 0, 6, 0)
            };
            bgDot.SetResourceReference(Ellipse.StrokeProperty, "BorderStrong");
            bgVal.Children.Add(bgDot);
            TextBlock bgName = new TextBlock { Text = L10n.BgLabel(curBg.Key), FontSize = 12.5, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 5, 0) };
            bgName.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondary");
            bgVal.Children.Add(bgName);
            bgVal.Children.Add(ThemeManager.MakeStrokeIcon("M 7 10 L 12 5 L 17 10 M 7 14 L 12 19 L 17 14", 11, 2.0));
            _setBgPickerBtn.Content = bgVal;

            // Sync Auto-Start switch directly from Windows HKCU Run registry
            if (_setAutoStartSwitch != null)
            {
                _setAutoStartSwitch.IsChecked = AutoStartManager.IsEnabled();
            }

            // Update Close Behavior iOS Value Picker
            string cb = _data.Settings.CloseBehavior ?? "MinimizeToTaskbar";
            string cbLabel = L10n.T("Minimize to Taskbar", "最小化到任务栏");
            if (string.Equals(cb, "MinimizeToTray", StringComparison.OrdinalIgnoreCase)) cbLabel = L10n.T("Hide to Tray", "隐藏到托盘");
            else if (string.Equals(cb, "Exit", StringComparison.OrdinalIgnoreCase)) cbLabel = L10n.T("Exit App", "直接退出");

            StackPanel cbVal = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            TextBlock cbTxt = new TextBlock { Text = cbLabel, FontSize = 12.5, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 5, 0) };
            cbTxt.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondary");
            cbVal.Children.Add(cbTxt);
            cbVal.Children.Add(ThemeManager.MakeStrokeIcon("M 7 10 L 12 5 L 17 10 M 7 14 L 12 19 L 17 14", 11, 2.0));
            _setClosePickerBtn.Content = cbVal;
        }

        public void SetLanguageMode(string lang)
        {
            string normalized = string.Equals(lang, "zh", StringComparison.OrdinalIgnoreCase) ? "zh" : "en";
            if (string.Equals(_data.Settings.Language, normalized, StringComparison.OrdinalIgnoreCase)) return;
            _data.Settings.Language = normalized;
            L10n.SetLanguage(normalized);
            ApplyLanguageUI();
            SaveDataSafe();
        }

        private void ApplyLanguageUI()
        {
            if (_searchPlaceholder != null) _searchPlaceholder.Text = L10n.T("Search", "搜索");
            if (_btnAddHeader != null) _btnAddHeader.ToolTip = L10n.T("Add task (Ctrl+N)", "添加新待办 (Ctrl+N)");
            if (_btnSwitchMode != null)
                _btnSwitchMode.ToolTip = IsCompactMode()
                    ? L10n.T("Switch to Full Mode", "切换到完整模式")
                    : L10n.T("Switch to Compact Widget", "切换到精简浮窗");
            if (_btnPin != null) _btnPin.ToolTip = L10n.T("Always on top", "始终置顶（悬浮窗）");
            if (_btnSettings != null) _btnSettings.ToolTip = L10n.T("Settings", "设置（外观、语言与常规）");
            if (_btnCollapse != null) _btnCollapse.ToolTip = L10n.T("Collapse / Expand (or double-click header)", "折叠为标题栏 / 展开（也可双击标题栏）");
            if (_btnTray != null) _btnTray.ToolTip = L10n.T("Hide to system tray", "隐藏到右下角系统托盘");

            if (_colActionsHeader != null) _colActionsHeader.Text = L10n.T("Actions", "操作");
            if (_btnExport != null) _btnExport.ToolTip = L10n.T("Export CSV (Excel-compatible)", "导出 CSV（Excel 可直接打开）");
            if (_btnResetFilter != null) _btnResetFilter.Content = L10n.T("Reset", "重置筛选");
            if (_compactUndoBtn != null) _compactUndoBtn.Content = L10n.T("Undo", "撤销");
            if (_fullUndoBtn != null) _fullUndoBtn.Content = L10n.T("Undo", "撤销");

            if (_datePopTodayBtn != null) _datePopTodayBtn.Content = L10n.T("Today", "今天");
            if (_datePopYestBtn != null) _datePopYestBtn.Content = L10n.T("Yesterday", "昨天");
            if (_datePopClearBtn != null) _datePopClearBtn.Content = L10n.T("Clear", "清除");
            if (_datePopApplyBtn != null) _datePopApplyBtn.Content = L10n.T("Apply", "确定");
            RebuildCalendarWeekdays();

            if (_editTitleLbl != null) _editTitleLbl.Text = L10n.T("Task", "任务内容");
            if (_editProjectLbl != null) _editProjectLbl.Text = L10n.T("Project", "项目名称");
            if (_editCreatedLbl != null) _editCreatedLbl.Text = L10n.T("Created Date", "添加日期");
            if (_editCompletedLbl != null) _editCompletedLbl.Text = L10n.T("Completed (optional)", "完成日期（留空未完成）");
            if (_editCancelBtn != null) _editCancelBtn.Content = L10n.T("Cancel", "取消");

            if (_setResetBtn != null)
            {
                _setResetBtn.Content = L10n.T("Reset", "恢复默认");
                _setResetBtn.ToolTip = L10n.T("Reset theme & colors to default", "恢复默认配色与外观");
            }
            if (_setNavTitle != null) _setNavTitle.Text = L10n.T("Settings", "设置");
            if (_setDoneBtn != null) _setDoneBtn.Content = L10n.T("Done", "完成");
            if (_setSecAppear != null) _setSecAppear.Text = L10n.T("Appearance", "外观");
            if (_setLblTheme != null) _setLblTheme.Text = L10n.T("Theme", "外观模式");
            if (_setThemeLightBtn != null) _setThemeLightBtn.Content = L10n.T("Light", "浅色");
            if (_setThemeDarkBtn != null) _setThemeDarkBtn.Content = L10n.T("Dark", "深色");
            if (_setThemeSystemBtn != null)
            {
                _setThemeSystemBtn.Content = L10n.T("Auto", "自动");
                _setThemeSystemBtn.ToolTip = L10n.T("Follow Windows light/dark theme", "跟随 Windows 系统深浅外观");
            }
            if (_setLblAccent != null) _setLblAccent.Text = L10n.T("Accent", "强调色");
            if (_setLblBg != null) _setLblBg.Text = L10n.T("Background", "背景色调");
            if (_setSecGeneral != null) _setSecGeneral.Text = L10n.T("General", "通用");
            if (_setLblLang != null) _setLblLang.Text = L10n.T("Language", "语言");
            if (_setLblAutoStart != null) _setLblAutoStart.Text = L10n.T("Start with Windows", "开机自动启动");
            if (_setAutoStartSwitch != null) _setAutoStartSwitch.ToolTip = L10n.T("Launch nbTodo automatically at Windows sign-in", "登录 Windows 时自动启动 nbTodo");
            if (_setLblClose != null) _setLblClose.Text = L10n.T("Close Button", "关闭按钮行为");
            if (_setQuitTxt != null) _setQuitTxt.Text = L10n.T("Quit nbTodo", "退出 nbTodo");

            if (_trayShowHideMenu != null) _trayShowHideMenu.Text = L10n.T("Show / Hide Window", "显示 / 隐藏窗口");
            if (_trayModeMenu != null) _trayModeMenu.Text = L10n.T("Switch Compact / Full Mode", "切换精简浮窗 / 完整模式");
            if (_trayTopmostMenu != null) _trayTopmostMenu.Text = L10n.T("Always on Top", "始终置顶");
            if (_trayThemeMenu != null) _trayThemeMenu.Text = L10n.T("Cycle Theme (Light / Dark / Auto)", "切换浅色 / 深色 / 跟随系统");
            if (_traySettingsMenu != null) _traySettingsMenu.Text = L10n.T("Settings...", "设置...");
            if (_trayQuitMenu != null) _trayQuitMenu.Text = L10n.T("Quit nbTodo", "退出程序");

            if (_fullOpacitySlider != null)
            {
                int pct = (int)Math.Round(_data.Settings.Opacity * 100);
                _fullOpacitySlider.ToolTip = L10n.T(string.Format("Opacity: {0}%", pct), string.Format("透明度：{0}%", pct));
            }

            ApplyThemeToDynamicParts();
            UpdateFilterButtonsVisual();
            RefreshSettingsUI();
            RenderTasks();
        }

        private void SetThemeMode(string theme)
        {
            if (string.Equals(_data.Settings.Theme, theme, StringComparison.OrdinalIgnoreCase)) return;
            _data.Settings.Theme = theme;
            ApplyCurrentColorTheme();
            SaveDataSafe();
        }

        private void SetCloseBehavior(string behavior)
        {
            _data.Settings.CloseBehavior = behavior;
            UpdateCloseButtonTooltip();
            RefreshSettingsUI();
            SaveDataSafe();
        }

        private void ApplyCurrentColorTheme()
        {
            ThemeManager.ApplyTheme(Application.Current.Resources, IsDark(), _data.Settings.AccentColor, _data.Settings.BgPreset);
            ApplyThemeToDynamicParts();
            UpdateFilterButtonsVisual();
            RenderTasks();
            if (_settingsOverlay != null && _settingsOverlay.Visibility == Visibility.Visible)
                RefreshSettingsUI();
        }

        private void UpdateCloseButtonTooltip()
        {
            if (_btnClose == null) return;
            string cb = _data.Settings.CloseBehavior ?? "MinimizeToTaskbar";
            if (string.Equals(cb, "MinimizeToTaskbar", StringComparison.OrdinalIgnoreCase))
                _btnClose.ToolTip = L10n.T("Minimize to taskbar (configurable in Settings)", "最小化到任务栏（可在设置中修改）");
            else if (string.Equals(cb, "MinimizeToTray", StringComparison.OrdinalIgnoreCase))
                _btnClose.ToolTip = L10n.T("Hide to system tray (configurable in Settings)", "隐藏到系统托盘（可在设置中修改）");
            else
                _btnClose.ToolTip = L10n.T("Quit nbTodo", "退出程序");
        }

        private void HandleCloseButtonClick()
        {
            string cb = _data.Settings.CloseBehavior ?? "MinimizeToTaskbar";
            if (string.Equals(cb, "MinimizeToTaskbar", StringComparison.OrdinalIgnoreCase))
            {
                MinimizeToTaskbar();
            }
            else if (string.Equals(cb, "MinimizeToTray", StringComparison.OrdinalIgnoreCase))
            {
                HideToTray();
            }
            else
            {
                _isForceClosing = true;
                Close();
            }
        }

        private void MinimizeToTaskbar()
        {
            _datePopup.IsOpen = false;
            CaptureCurrentBounds();
            SaveDataSafe();
            ShowInTaskbar = true;
            WindowState = WindowState.Minimized;
        }

        private TextBlock MakeFieldLabel(string text)
        {
            TextBlock tb = new TextBlock { Text = text, FontSize = 11.5, FontWeight = FontWeights.Medium, Margin = new Thickness(2, 0, 0, 5) };
            tb.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondary");
            return tb;
        }

        private TextBox MakeThemedTextBox()
        {
            TextBox tb = new TextBox();
            tb.Background = Brushes.Transparent;
            tb.BorderThickness = new Thickness(0);
            tb.FontSize = 13;
            tb.Padding = new Thickness(10, 0, 10, 0);
            tb.VerticalContentAlignment = VerticalAlignment.Center;
            tb.SetResourceReference(TextBox.ForegroundProperty, "TextPrimary");
            tb.SetResourceReference(TextBox.CaretBrushProperty, "AccentBrush");
            return tb;
        }

        private Border WrapInput(TextBox tb, double topMargin, double bottomMargin)
        {
            Border b = new Border();
            b.Height = 32;
            b.CornerRadius = new CornerRadius(9);
            b.Margin = new Thickness(0, topMargin, 0, bottomMargin);
            b.SetResourceReference(Border.BackgroundProperty, "BgSurface2");
            b.Child = tb;
            return b;
        }

        private void OpenAddOverlay()
        {
            _datePopup.IsOpen = false;
            _editingTask = null; // null indicates Add mode
            _editModalTitle.Text = L10n.T("New Task", "添加任务");
            _editSaveBtn.Content = L10n.T("Add", "添加");
            _editTitleBox.Text = "";
            _editProjectCombo.Items.Clear();
            List<string> projects = GetAllProjects();
            for (int i = 0; i < projects.Count; i++) _editProjectCombo.Items.Add(projects[i]);
            if (_projectFilter != "__ALL__")
                _editProjectCombo.Text = _projectFilter;
            else
                _editProjectCombo.Text = _data.Settings.LastProject ?? "";
            _editCreatedBox.Text = DateTime.Today.ToString("yyyy-MM-dd");
            _editCompletedBox.Text = "";
            _editErrorText.Visibility = Visibility.Collapsed;
            _editOverlay.Visibility = Visibility.Visible;
            _editTitleBox.Focus();
        }

        private void OpenEditOverlay(TaskItem task)
        {
            _datePopup.IsOpen = false;
            _editingTask = task;
            _editModalTitle.Text = L10n.T("Edit Task", "编辑任务");
            _editSaveBtn.Content = L10n.T("Save", "保存");
            _editTitleBox.Text = task.Title;
            _editProjectCombo.Items.Clear();
            List<string> projects = GetAllProjects();
            for (int i = 0; i < projects.Count; i++) _editProjectCombo.Items.Add(projects[i]);
            _editProjectCombo.Text = task.Project;
            _editCreatedBox.Text = task.CreatedDate;
            _editCompletedBox.Text = task.CompletedDate;
            _editErrorText.Visibility = Visibility.Collapsed;
            _editOverlay.Visibility = Visibility.Visible;
            _editTitleBox.Focus();
            _editTitleBox.SelectAll();
        }

        private void CloseEditOverlay()
        {
            _editOverlay.Visibility = Visibility.Collapsed;
            _editingTask = null;
        }

        private void SaveEditOverlay()
        {
            string title = (_editTitleBox.Text ?? "").Trim();
            if (string.IsNullOrEmpty(title))
            {
                _editErrorText.Text = L10n.T("Task title cannot be empty", "任务内容不能为空");
                _editErrorText.Visibility = Visibility.Visible;
                return;
            }
            string created = (_editCreatedBox.Text ?? "").Trim();
            if (!DataStore.IsValidDate(created))
            {
                _editErrorText.Text = L10n.T("Created date must be YYYY-MM-DD", "添加日期格式应为 YYYY-MM-DD");
                _editErrorText.Visibility = Visibility.Visible;
                return;
            }
            string completed = (_editCompletedBox.Text ?? "").Trim();
            if (!string.IsNullOrEmpty(completed) && !DataStore.IsValidDate(completed))
            {
                _editErrorText.Text = L10n.T("Completed date must be YYYY-MM-DD or blank", "完成日期格式应为 YYYY-MM-DD，或留空");
                _editErrorText.Visibility = Visibility.Visible;
                return;
            }

            string proj = (_editProjectCombo.Text ?? "").Trim();
            if (string.IsNullOrEmpty(proj)) proj = L10n.T("General", "未分类");

            if (_editingTask == null)
            {
                // Add new task
                TaskItem item = new TaskItem();
                item.Id = _data.NextId++;
                item.CreatedSeq = _data.NextSeq++;
                item.Title = title;
                item.Project = proj;
                item.CreatedDate = created;
                item.CompletedDate = completed;
                item.IsCompleted = !string.IsNullOrEmpty(completed);
                _data.Tasks.Add(item);
                _data.Settings.LastProject = proj;

                if (_projectFilter != "__ALL__" && _projectFilter != proj) _projectFilter = "__ALL__";
                if (_statusFilter == "done" && !item.IsCompleted) _statusFilter = "all";
                if (_statusFilter == "active" && item.IsCompleted) _statusFilter = "all";
            }
            else
            {
                _editingTask.Title = title;
                _editingTask.Project = proj;
                _editingTask.CreatedDate = created;
                _editingTask.CompletedDate = completed;
                _editingTask.IsCompleted = !string.IsNullOrEmpty(completed);
                _data.Settings.LastProject = proj;
            }

            CloseEditOverlay();
            SaveDataSafe();
            SyncProjectLists();
            UpdateFilterButtonsVisual();
            RenderTasks();
        }

        // ==================== TASK OPERATIONS & iOS INSET GROUPED RENDERING ====================

        private List<string> GetAllProjects()
        {
            List<string> list = new List<string>();
            HashSet<string> seen = new HashSet<string>();
            for (int i = 0; i < _data.Tasks.Count; i++)
            {
                string p = _data.Tasks[i].Project;
                if (!seen.Contains(p))
                {
                    seen.Add(p);
                    list.Add(p);
                }
            }
            return list;
        }

        private void SyncProjectLists()
        {
            if (_projectFilter != "__ALL__")
            {
                List<string> projects = GetAllProjects();
                if (!projects.Contains(_projectFilter)) _projectFilter = "__ALL__";
            }
            UpdateFilterButtonsVisual();
        }

        private List<TaskItem> SortByCreatedTime(List<TaskItem> source)
        {
            List<TaskItem> list = new List<TaskItem>(source);
            bool asc = _data.Settings.SortAscending;
            bool byCompleted = string.Equals(_data.Settings.SortField, "CompletedDate", StringComparison.OrdinalIgnoreCase);

            list.Sort(delegate(TaskItem a, TaskItem b)
            {
                if (byCompleted)
                {
                    bool aEmpty = string.IsNullOrEmpty(a.CompletedDate);
                    bool bEmpty = string.IsNullOrEmpty(b.CompletedDate);
                    if (aEmpty && bEmpty)
                    {
                        int fallback = string.CompareOrdinal(a.CreatedDate, b.CreatedDate);
                        if (fallback == 0) fallback = a.CreatedSeq.CompareTo(b.CreatedSeq);
                        return fallback;
                    }
                    if (aEmpty != bEmpty) return aEmpty ? 1 : -1;
                    int cCmp = string.CompareOrdinal(a.CompletedDate, b.CompletedDate);
                    if (cCmp == 0) cCmp = a.CreatedSeq.CompareTo(b.CreatedSeq);
                    return asc ? cCmp : -cCmp;
                }

                // Default: strictly by CreatedDate + CreatedSeq (completed tasks never pushed to bottom)
                int cmp = string.CompareOrdinal(a.CreatedDate, b.CreatedDate);
                if (cmp == 0) cmp = a.CreatedSeq.CompareTo(b.CreatedSeq);
                return asc ? cmp : -cmp;
            });
            return list;
        }

        private void RenderTasks()
        {
            UpdateStatsAndBadges();

            if (IsCompactMode()) RenderCompactTasks();
            else RenderFullTasks();
        }

        private void UpdateStatsAndBadges()
        {
            int total = _data.Tasks.Count;
            int active = 0;
            for (int i = 0; i < total; i++)
                if (!_data.Tasks[i].IsCompleted) active++;
            int done = total - active;

            if (_fullStatsText != null)
            {
                bool hasFilter = _statusFilter != "all" || _projectFilter != "__ALL__" || !string.IsNullOrWhiteSpace(_searchQuery);
                _fullStatsText.Text = L10n.T(
                    string.Format("Total {0} · Done {1} · Active {2}", total, done, active),
                    string.Format("共 {0} 项 · 已完成 {1} · 未完成 {2}", total, done, active));
                if (_btnResetFilter != null)
                    _btnResetFilter.Visibility = hasFilter ? Visibility.Visible : Visibility.Collapsed;
            }

            if (_trayIcon != null)
            {
                _trayIcon.Text = L10n.T(
                    string.Format("nbTodo ({0} active)", active),
                    string.Format("nbTodo（{0} 项未完成）", active));
            }
        }

        private Border CreateInsetGroupedCard(StackPanel rowsHost)
        {
            Border card = new Border();
            card.CornerRadius = new CornerRadius(12);
            card.SetResourceReference(Border.BackgroundProperty, "BgSurface");
            card.Padding = new Thickness(0, 2, 0, 2);
            card.Child = rowsHost;
            return card;
        }

        private Border CreateInsetSeparator(double leftIndent)
        {
            Border sep = new Border();
            sep.Height = 1;
            sep.Margin = new Thickness(leftIndent, 0, 12, 0);
            sep.SetResourceReference(Border.BackgroundProperty, "SeparatorColor");
            return sep;
        }

        private void RenderCompactTasks()
        {
            _compactListPanel.Children.Clear();

            List<TaskItem> activeOnly = new List<TaskItem>();
            for (int i = 0; i < _data.Tasks.Count; i++)
            {
                if (!_data.Tasks[i].IsCompleted) activeOnly.Add(_data.Tasks[i]);
            }
            activeOnly = SortByCreatedTime(activeOnly);

            if (activeOnly.Count == 0)
            {
                StackPanel empty = new StackPanel
                {
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 62, 0, 0)
                };
                TextBlock t1 = new TextBlock
                {
                    Text = _data.Tasks.Count > 0 ? L10n.T("✓ All tasks completed", "✓ 所有待办已完成") : L10n.T("No tasks yet", "暂无待办事项"),
                    FontSize = 14,
                    FontWeight = FontWeights.SemiBold,
                    HorizontalAlignment = HorizontalAlignment.Center
                };
                t1.SetResourceReference(TextBlock.ForegroundProperty, _data.Tasks.Count > 0 ? "SuccessBrush" : "TextSecondary");
                empty.Children.Add(t1);

                Button goFull = new Button
                {
                    Style = ResStyle("PillBtnStyle"),
                    Content = L10n.T("Add tasks in Full Mode", "去完整模式添加任务"),
                    Margin = new Thickness(0, 12, 0, 0),
                    Padding = new Thickness(14, 6, 14, 6)
                };
                goFull.SetResourceReference(Button.BackgroundProperty, "AccentSoft");
                goFull.SetResourceReference(Button.ForegroundProperty, "AccentBrush");
                goFull.FontWeight = FontWeights.Medium;
                goFull.Click += delegate { SwitchMode("Full"); };
                empty.Children.Add(goFull);
                _compactListPanel.Children.Add(empty);
                return;
            }

            // Group unfinished tasks by Project with collapsible left-aligned iOS section headers
            bool dark = IsDark();
            List<string> order = new List<string>();
            Dictionary<string, List<TaskItem>> groups = new Dictionary<string, List<TaskItem>>();
            for (int i = 0; i < activeOnly.Count; i++)
            {
                TaskItem t = activeOnly[i];
                if (!groups.ContainsKey(t.Project))
                {
                    groups[t.Project] = new List<TaskItem>();
                    order.Add(t.Project);
                }
                groups[t.Project].Add(t);
            }

            for (int gIdx = 0; gIdx < order.Count; gIdx++)
            {
                string proj = order[gIdx];
                List<TaskItem> items = groups[proj];
                bool folded = _collapsedGroups.ContainsKey(proj) && _collapsedGroups[proj];
                ProjectColorSet colors = ThemeManager.GetProjectColors(proj, dark);

                Button grpHdr = new Button();
                grpHdr.Style = ResStyle("GroupHdrBtnStyle");
                grpHdr.Padding = new Thickness(10, 4, 10, 4);
                grpHdr.Margin = new Thickness(0, gIdx == 0 ? 0 : 10, 0, 4);

                DockPanel gDock = new DockPanel { LastChildFill = true };

                ContentControl chevron = new ContentControl();
                chevron.VerticalAlignment = VerticalAlignment.Center;
                chevron.SetResourceReference(Control.ForegroundProperty, "TextMuted");
                chevron.Content = ThemeManager.MakeStrokeIcon(folded ? "M 9 6 L 15 12 L 9 18" : "M 6 9 L 12 15 L 18 9", 11.5, 2.0);
                DockPanel.SetDock(chevron, Dock.Right);
                gDock.Children.Add(chevron);

                StackPanel gLeft = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                gLeft.Children.Add(new Ellipse { Width = 7.5, Height = 7.5, Fill = colors.Dot, Margin = new Thickness(0, 0, 7, 0) });

                TextBlock pName = new TextBlock { Text = proj, FontSize = 12, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) };
                pName.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimary");
                gLeft.Children.Add(pName);

                Border cntPill = new Border { CornerRadius = new CornerRadius(7), Padding = new Thickness(5.5, 0.5, 5.5, 0.5), VerticalAlignment = VerticalAlignment.Center };
                cntPill.SetResourceReference(Border.BackgroundProperty, "BgSurface2");
                TextBlock pCount = new TextBlock { Text = items.Count.ToString(), FontSize = 10.5, FontWeight = FontWeights.Medium };
                pCount.SetResourceReference(TextBlock.ForegroundProperty, "TextMuted");
                cntPill.Child = pCount;
                gLeft.Children.Add(cntPill);

                gDock.Children.Add(gLeft);
                grpHdr.Content = gDock;

                string capturedProj = proj;
                grpHdr.Click += delegate
                {
                    bool curFold = _collapsedGroups.ContainsKey(capturedProj) && _collapsedGroups[capturedProj];
                    _collapsedGroups[capturedProj] = !curFold;
                    RenderCompactTasks();
                };
                _compactListPanel.Children.Add(grpHdr);

                if (!folded)
                {
                    StackPanel rows = new StackPanel();
                    for (int k = 0; k < items.Count; k++)
                    {
                        rows.Children.Add(BuildCompactRow(items[k]));
                        if (k < items.Count - 1) rows.Children.Add(CreateInsetSeparator(40));
                    }
                    _compactListPanel.Children.Add(CreateInsetGroupedCard(rows));
                }
            }
        }

        private Border BuildCompactRow(TaskItem task)
        {
            Border row = new Border();
            row.CornerRadius = new CornerRadius(10);
            row.Margin = new Thickness(3, 1, 3, 1);
            row.Padding = new Thickness(9, 8.5, 10, 8.5);
            row.Background = Brushes.Transparent;
            row.ToolTip = L10n.T(
                string.Format("Project: {0}\nCreated: {1}\n(Checking records today as completed date)", task.Project, task.CreatedDate),
                string.Format("项目：{0}\n添加日期：{1}\n（勾选即自动记录今天为完成日期）", task.Project, task.CreatedDate));
            AttachIosRowHover(row);

            Grid g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(28) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            Button chk = BuildCheckButton(false);
            chk.VerticalAlignment = VerticalAlignment.Top;
            chk.Margin = new Thickness(0, 0.5, 0, 0);
            chk.ToolTip = L10n.T("Mark as completed", "勾选标记完成");
            chk.Click += delegate
            {
                task.IsCompleted = true;
                task.CompletedDate = DateTime.Today.ToString("yyyy-MM-dd");
                SaveDataSafe();
                ShowUndo("complete", task, -1, L10n.T(
                    string.Format("Completed \"{0}\"", task.Title),
                    string.Format("已完成「{0}」", task.Title)));
                RenderTasks();
            };
            Grid.SetColumn(chk, 0);
            g.Children.Add(chk);

            TextBlock title = new TextBlock();
            title.Text = task.Title;
            title.FontSize = 12.5;
            title.FontWeight = FontWeights.Normal;
            title.TextWrapping = TextWrapping.Wrap;
            title.VerticalAlignment = VerticalAlignment.Center;
            title.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimary");
            Grid.SetColumn(title, 1);
            g.Children.Add(title);

            row.Child = g;
            return row;
        }

        private void RenderFullTasks()
        {
            _fullListPanel.Children.Clear();

            string q = (_searchQuery ?? "").Trim().ToLowerInvariant();
            List<TaskItem> filtered = new List<TaskItem>();
            for (int i = 0; i < _data.Tasks.Count; i++)
            {
                TaskItem t = _data.Tasks[i];
                if (_statusFilter == "active" && t.IsCompleted) continue;
                if (_statusFilter == "done" && !t.IsCompleted) continue;
                if (_projectFilter != "__ALL__" && t.Project != _projectFilter) continue;
                if (!string.IsNullOrEmpty(q))
                {
                    bool hitTitle = t.Title.ToLowerInvariant().IndexOf(q) >= 0;
                    bool hitProj = t.Project.ToLowerInvariant().IndexOf(q) >= 0;
                    if (!hitTitle && !hitProj) continue;
                }
                filtered.Add(t);
            }

            filtered = SortByCreatedTime(filtered);

            if (filtered.Count == 0)
            {
                StackPanel empty = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 64, 0, 0) };
                TextBlock t1 = new TextBlock { Text = L10n.T("No matching tasks", "暂无匹配的任务"), FontSize = 14, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center };
                t1.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondary");
                empty.Children.Add(t1);
                TextBlock t2 = new TextBlock { Text = L10n.T("Click + in the top bar to add a task, or adjust filters", "点击右上角 + 图标添加新任务，或调整筛选条件"), FontSize = 12, Margin = new Thickness(0, 5, 0, 0), HorizontalAlignment = HorizontalAlignment.Center };
                t2.SetResourceReference(TextBlock.ForegroundProperty, "TextMuted");
                empty.Children.Add(t2);
                _fullListPanel.Children.Add(empty);
                return;
            }

            // Always grouped cleanly by Project with strict left-aligned iOS section headers
            bool dark = IsDark();
            List<string> order = new List<string>();
            Dictionary<string, List<TaskItem>> groups = new Dictionary<string, List<TaskItem>>();
            for (int i = 0; i < filtered.Count; i++)
            {
                TaskItem t = filtered[i];
                if (!groups.ContainsKey(t.Project))
                {
                    groups[t.Project] = new List<TaskItem>();
                    order.Add(t.Project);
                }
                groups[t.Project].Add(t);
            }

            for (int gIdx = 0; gIdx < order.Count; gIdx++)
            {
                string proj = order[gIdx];
                List<TaskItem> items = groups[proj];
                int doneCnt = 0;
                for (int k = 0; k < items.Count; k++) if (items[k].IsCompleted) doneCnt++;
                bool folded = _collapsedGroups.ContainsKey(proj) && _collapsedGroups[proj];
                ProjectColorSet colors = ThemeManager.GetProjectColors(proj, dark);

                Button grpHdr = new Button();
                grpHdr.Style = ResStyle("GroupHdrBtnStyle");
                grpHdr.Padding = new Thickness(12, 5, 12, 5);
                grpHdr.Margin = new Thickness(0, gIdx == 0 ? 4 : 12, 0, 4);

                DockPanel gDock = new DockPanel { LastChildFill = true };

                // Right-aligned crisp vector chevron
                ContentControl chevron = new ContentControl();
                chevron.VerticalAlignment = VerticalAlignment.Center;
                chevron.SetResourceReference(Control.ForegroundProperty, "TextMuted");
                chevron.Content = ThemeManager.MakeStrokeIcon(folded ? "M 9 6 L 15 12 L 9 18" : "M 6 9 L 12 15 L 18 9", 12, 2.0);
                DockPanel.SetDock(chevron, Dock.Right);
                gDock.Children.Add(chevron);

                // Strictly Left-aligned dot + Project Name + compact count (0/2)
                StackPanel gLeft = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                Ellipse dot = new Ellipse { Width = 8, Height = 8, Fill = colors.Dot, Margin = new Thickness(0, 0, 8, 0) };
                gLeft.Children.Add(dot);

                TextBlock pName = new TextBlock { Text = proj, FontSize = 12.5, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) };
                pName.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimary");
                gLeft.Children.Add(pName);

                Border cntPill = new Border { CornerRadius = new CornerRadius(7), Padding = new Thickness(6, 1, 6, 1), VerticalAlignment = VerticalAlignment.Center };
                cntPill.SetResourceReference(Border.BackgroundProperty, "BgSurface2");
                TextBlock pCount = new TextBlock { Text = string.Format("{0}/{1}", doneCnt, items.Count), FontSize = 11, FontWeight = FontWeights.Medium };
                pCount.SetResourceReference(TextBlock.ForegroundProperty, "TextMuted");
                cntPill.Child = pCount;
                gLeft.Children.Add(cntPill);

                gDock.Children.Add(gLeft);
                grpHdr.Content = gDock;

                string capturedProj = proj;
                grpHdr.Click += delegate
                {
                    bool curFold = _collapsedGroups.ContainsKey(capturedProj) && _collapsedGroups[capturedProj];
                    _collapsedGroups[capturedProj] = !curFold;
                    RenderFullTasks();
                };
                _fullListPanel.Children.Add(grpHdr);

                if (!folded)
                {
                    StackPanel rows = new StackPanel();
                    for (int k = 0; k < items.Count; k++)
                    {
                        rows.Children.Add(BuildFullRow(items[k], dark));
                        if (k < items.Count - 1) rows.Children.Add(CreateInsetSeparator(46));
                    }
                    _fullListPanel.Children.Add(CreateInsetGroupedCard(rows));
                }
            }
        }

        private Border BuildFullRow(TaskItem task, bool dark)
        {
            Border row = new Border();
            row.CornerRadius = new CornerRadius(10);
            row.Margin = new Thickness(3, 1, 3, 1);
            row.Padding = new Thickness(9, 9, 9, 9);
            row.Background = Brushes.Transparent;
            AttachIosRowHover(row);

            Grid g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(34) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(100) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(100) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(54) });

            // Col 0: Circular iOS Reminders CheckBox
            Button chk = BuildCheckButton(task.IsCompleted);
            chk.ToolTip = task.IsCompleted
                ? L10n.T("Mark as unfinished (clears completed date)", "点击取消完成（清空完成日期）")
                : L10n.T("Mark as completed (sets today's date)", "点击标记完成（自动记录今天日期）");
            chk.Click += delegate
            {
                task.IsCompleted = !task.IsCompleted;
                task.CompletedDate = task.IsCompleted ? DateTime.Today.ToString("yyyy-MM-dd") : "";
                _datePopup.IsOpen = false;
                SaveDataSafe();
                RenderTasks();
            };
            Grid.SetColumn(chk, 0);
            g.Children.Add(chk);

            // Col 1: Title
            Border titleHit = new Border { Background = Brushes.Transparent, Padding = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center };
            TextBlock title = new TextBlock();
            title.Text = task.Title;
            title.FontSize = 13;
            title.FontWeight = FontWeights.Normal;
            title.TextWrapping = TextWrapping.Wrap;
            title.ToolTip = L10n.T("Double-click to edit", "双击编辑任务");
            if (task.IsCompleted)
            {
                title.TextDecorations = TextDecorations.Strikethrough;
                title.SetResourceReference(TextBlock.ForegroundProperty, "TextMuted");
            }
            else
            {
                title.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimary");
            }
            titleHit.Child = title;
            titleHit.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
            {
                if (e.ClickCount == 2) OpenEditOverlay(task);
            };
            Grid.SetColumn(titleHit, 1);
            g.Children.Add(titleHit);

            // Col 2: Created Date
            Button createdBtn = new Button();
            createdBtn.Style = ResStyle("DateChipBtnStyle");
            createdBtn.Content = task.CreatedDate;
            createdBtn.ToolTip = L10n.T("Click to edit created date", "点击修改添加日期");
            createdBtn.HorizontalAlignment = HorizontalAlignment.Center;
            createdBtn.VerticalAlignment = VerticalAlignment.Center;
            createdBtn.Click += delegate { OpenDatePopup(task, "CreatedDate", createdBtn); };
            Grid.SetColumn(createdBtn, 2);
            g.Children.Add(createdBtn);

            // Col 3: Completed Date
            Button compBtn = new Button();
            compBtn.Style = ResStyle("DateChipBtnStyle");
            compBtn.HorizontalAlignment = HorizontalAlignment.Center;
            compBtn.VerticalAlignment = VerticalAlignment.Center;
            if (!string.IsNullOrEmpty(task.CompletedDate))
            {
                compBtn.Content = task.CompletedDate;
                compBtn.SetResourceReference(Button.ForegroundProperty, "SuccessBrush");
                compBtn.FontWeight = FontWeights.Medium;
                compBtn.ToolTip = L10n.T("Click to edit or clear completed date", "点击修改或清除完成日期");
            }
            else
            {
                compBtn.Content = "—";
                compBtn.SetResourceReference(Button.ForegroundProperty, "TextMuted");
                compBtn.ToolTip = L10n.T("Click to set completed date (marks as completed)", "点击补填完成日期（将自动标记为已完成）");
            }
            compBtn.Click += delegate { OpenDatePopup(task, "CompletedDate", compBtn); };
            Grid.SetColumn(compBtn, 3);
            g.Children.Add(compBtn);

            // Col 4: Actions
            StackPanel actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, Opacity = 0.42 };
            row.MouseEnter += delegate { actions.Opacity = 1.0; };
            row.MouseLeave += delegate { actions.Opacity = 0.42; };

            Button editBtn = new Button { Style = ResStyle("IconBtnStyle"), Width = 23, Height = 23, ToolTip = L10n.T("Edit task", "编辑任务") };
            editBtn.Content = ThemeManager.MakeStrokeIcon("M 12 20 L 21 20 M 16.5 3.5 L 20.5 7.5 L 7 21 L 3 21 L 3 17 Z", 12, 2.0);
            editBtn.Click += delegate { OpenEditOverlay(task); };
            actions.Children.Add(editBtn);

            Button delBtn = new Button { Style = ResStyle("DangerIconBtnStyle"), Width = 23, Height = 23, Margin = new Thickness(2, 0, 0, 0), ToolTip = L10n.T("Delete task", "删除任务") };
            delBtn.Content = ThemeManager.MakeStrokeIcon("M 17.5 6.5 L 6.5 17.5 M 6.5 6.5 L 17.5 17.5", 11.5, 2.1);
            delBtn.Click += delegate
            {
                int idx = _data.Tasks.IndexOf(task);
                if (idx >= 0)
                {
                    _data.Tasks.RemoveAt(idx);
                    SaveDataSafe();
                    SyncProjectLists();
                    ShowUndo("delete", task, idx, L10n.T(
                        string.Format("Deleted \"{0}\"", task.Title),
                        string.Format("已删除「{0}」", task.Title)));
                    RenderTasks();
                }
            };
            actions.Children.Add(delBtn);

            Grid.SetColumn(actions, 4);
            g.Children.Add(actions);

            row.Child = g;
            return row;
        }

        /// <summary>
        /// Signature Apple Reminders circular checkbox (18x18 circle)
        /// </summary>
        private Button BuildCheckButton(bool isChecked)
        {
            Button btn = new Button();
            btn.Width = 19;
            btn.Height = 19;
            btn.Cursor = Cursors.Hand;
            btn.FocusVisualStyle = null;
            btn.HorizontalAlignment = HorizontalAlignment.Left;
            btn.VerticalAlignment = VerticalAlignment.Center;

            Border circle = new Border();
            circle.Width = 18;
            circle.Height = 18;
            circle.CornerRadius = new CornerRadius(9);
            circle.BorderThickness = new Thickness(1.6);

            if (isChecked)
            {
                circle.SetResourceReference(Border.BackgroundProperty, "SuccessBrush");
                circle.SetResourceReference(Border.BorderBrushProperty, "SuccessBrush");
                circle.Child = ThemeManager.MakeStaticCheckIcon(11, Brushes.White, 3.0);
            }
            else
            {
                circle.Background = Brushes.Transparent;
                circle.SetResourceReference(Border.BorderBrushProperty, "BorderStrong");
                btn.MouseEnter += delegate
                {
                    circle.SetResourceReference(Border.BorderBrushProperty, "AccentBrush");
                    circle.SetResourceReference(Border.BackgroundProperty, "AccentSoft");
                };
                btn.MouseLeave += delegate
                {
                    circle.SetResourceReference(Border.BorderBrushProperty, "BorderStrong");
                    circle.Background = Brushes.Transparent;
                };
            }

            ControlTemplate tpl = new ControlTemplate(typeof(Button));
            FrameworkElementFactory presenter = new FrameworkElementFactory(typeof(ContentPresenter));
            tpl.VisualTree = presenter;
            btn.Template = tpl;
            btn.Content = circle;
            return btn;
        }

        private Border BuildProjectPill(string project, bool dark, double maxWidth)
        {
            ProjectColorSet colors = ThemeManager.GetProjectColors(project, dark);
            Border pill = new Border();
            pill.CornerRadius = new CornerRadius(10);
            pill.Padding = new Thickness(8, 2.5, 8, 2.5);
            pill.Background = colors.TagBg;
            pill.MaxWidth = maxWidth;

            TextBlock tb = new TextBlock();
            tb.Text = project;
            tb.FontSize = 11.5;
            tb.FontWeight = FontWeights.Medium;
            tb.Foreground = colors.TagFg;
            tb.TextTrimming = TextTrimming.CharacterEllipsis;
            pill.Child = tb;
            return pill;
        }

        private void AttachIosRowHover(Border b)
        {
            b.MouseEnter += delegate { b.SetResourceReference(Border.BackgroundProperty, "BgRowHover"); };
            b.MouseLeave += delegate { b.Background = Brushes.Transparent; };
        }

        // ==================== MODE, THEME, PIN, COLLAPSE, OPACITY ====================

        private void ToggleMode()
        {
            SwitchMode(IsCompactMode() ? "Full" : "Compact");
        }

        private void SwitchMode(string targetMode)
        {
            if (string.Equals(_data.Settings.Mode, targetMode, StringComparison.OrdinalIgnoreCase))
            {
                if (_isCollapsed) ToggleCollapse();
                return;
            }
            CaptureCurrentBounds();
            _isCollapsed = false;
            _datePopup.IsOpen = false;
            _statusFilterPopup.IsOpen = false;
            _projectFilterPopup.IsOpen = false;
            CloseEditOverlay();
            CloseSettingsOverlay();
            _data.Settings.Mode = targetMode;
            ApplyModeLayout(IsCompactMode(), true);
            SaveDataSafe();
        }

        private void SetBoundsAtomic(double left, double top, double width, double height)
        {
            IntPtr hwnd = IsLoaded ? new WindowInteropHelper(this).Handle : IntPtr.Zero;
            if (hwnd != IntPtr.Zero)
            {
                double scaleX = 1.0;
                double scaleY = 1.0;
                PresentationSource src = PresentationSource.FromVisual(this);
                if (src != null && src.CompositionTarget != null)
                {
                    scaleX = src.CompositionTarget.TransformToDevice.M11;
                    scaleY = src.CompositionTarget.TransformToDevice.M22;
                }

                int pxL = (int)Math.Round(left * scaleX);
                int pxT = (int)Math.Round(top * scaleY);
                int pxW = (int)Math.Round(width * scaleX);
                int pxH = (int)Math.Round(height * scaleY);

                // Single atomic Win32 move+resize prevents in-place expand-then-jump flicker
                SetWindowPos(hwnd, IntPtr.Zero, pxL, pxT, pxW, pxH, SWP_NOZORDER | SWP_NOACTIVATE);
            }
            else
            {
                Left = left;
                Top = top;
                Width = width;
                Height = height;
            }
        }

        private void ApplyModeLayout(bool compact, bool saveAfter)
        {
            _isInternalUpdating = true;
            try
            {
                _compactView.Visibility = compact ? Visibility.Visible : Visibility.Collapsed;
                _fullView.Visibility = compact ? Visibility.Collapsed : Visibility.Visible;
                _headerRowDef.Height = new GridLength(compact ? CompactHeaderHeight : FullHeaderHeight);
                _titleText.Visibility = compact ? Visibility.Collapsed : Visibility.Visible;
                _headerFullTools.Visibility = compact ? Visibility.Collapsed : Visibility.Visible;

                // Compact mode keeps only 4 essential viewer buttons: Expand, Lock, Pin, Collapse (no Close button)
                Visibility fullOnlyVis = compact ? Visibility.Collapsed : Visibility.Visible;
                _btnTheme.Visibility = fullOnlyVis;
                _btnSettings.Visibility = fullOnlyVis;
                _btnTray.Visibility = fullOnlyVis;
                _btnClose.Visibility = fullOnlyVis;
                _btnLock.Visibility = compact ? Visibility.Visible : Visibility.Collapsed;

                if (compact)
                {
                    _btnSwitchMode.Content = ThemeManager.MakeStrokeIcon("M 15 3 L 21 3 L 21 9 M 9 21 L 3 21 L 3 15 M 21 3 L 14 10 M 3 21 L 10 14", 12.5, 2.0);
                    _btnSwitchMode.ToolTip = L10n.T("Switch to Full Mode", "切换到完整模式");
                }
                else
                {
                    _btnSwitchMode.Content = ThemeManager.MakeStrokeIcon("M 4 14 L 10 14 L 10 20 M 20 10 L 14 10 L 14 4 M 14 10 L 21 3 M 3 21 L 10 14", 12.5, 2.0);
                    _btnSwitchMode.ToolTip = L10n.T("Switch to Compact Widget", "切换到精简浮窗");
                }

                _bodyContainer.Visibility = Visibility.Visible;
                _headerBorder.CornerRadius = new CornerRadius(WindowRadius - 1, WindowRadius - 1, 0, 0);
                _headerBorder.BorderThickness = new Thickness(0, 0, 0, 1);
                ApplyCompactLockVisuals();
                UpdateCollapseIcon();

                // Populate target mode visual tree BEFORE atomic move+resize so first frame is already complete
                SyncProjectLists();
                UpdateFilterButtonsVisual();
                RenderTasks();

                double w = compact ? _data.Settings.CompactWidth : _data.Settings.FullWidth;
                double h = compact ? _data.Settings.CompactHeight : _data.Settings.FullHeight;
                double l = compact ? _data.Settings.CompactLeft : _data.Settings.FullLeft;
                double t = compact ? _data.Settings.CompactTop : _data.Settings.FullTop;

                Rect wa = SystemParameters.WorkArea;
                if (l < 0 || t < 0)
                {
                    if (compact)
                    {
                        l = wa.Right - w - 24;
                        t = wa.Top + 60;
                    }
                    else
                    {
                        l = wa.Left + (wa.Width - w) / 2.0;
                        t = wa.Top + (wa.Height - h) / 2.0;
                    }
                }

                double vLeft = SystemParameters.VirtualScreenLeft;
                double vTop = SystemParameters.VirtualScreenTop;
                double vRight = vLeft + SystemParameters.VirtualScreenWidth;
                double vBottom = vTop + SystemParameters.VirtualScreenHeight;

                if (l + w > vRight) l = Math.Max(vLeft + 10, vRight - w - 16);
                if (t + h > vBottom) t = Math.Max(vTop + 10, vBottom - h - 16);
                if (l < vLeft) l = vLeft + 10;
                if (t < vTop) t = vTop + 10;

                _expandedHeight = h;
                ShowInTaskbar = !compact;
                SetBoundsAtomic(l, t, w, h);
                if (IsLoaded) UpdateLayout();
            }
            finally
            {
                _isInternalUpdating = false;
            }

            if (saveAfter) SaveDataSafe();
        }

        private void CaptureCurrentBounds()
        {
            if (_isInternalUpdating || !IsLoaded || WindowState != WindowState.Normal) return;
            if (IsCompactMode())
            {
                _data.Settings.CompactLeft = Left;
                _data.Settings.CompactTop = Top;
                _data.Settings.CompactWidth = Width;
                if (!_isCollapsed) _data.Settings.CompactHeight = Height;
            }
            else
            {
                _data.Settings.FullLeft = Left;
                _data.Settings.FullTop = Top;
                _data.Settings.FullWidth = Width;
                if (!_isCollapsed) _data.Settings.FullHeight = Height;
            }
        }

        private bool IsEffectivelyLocked()
        {
            return IsCompactMode() && _data.Settings.CompactLocked;
        }

        private void ToggleCompactLock()
        {
            if (!IsCompactMode()) return;
            _data.Settings.CompactLocked = !_data.Settings.CompactLocked;
            ApplyCompactLockVisuals();
            SaveDataSafe();
            ShowNotice(_data.Settings.CompactLocked
                ? L10n.T("Widget locked (anti-misclick)", "已锁定浮窗（防误触）")
                : L10n.T("Widget unlocked", "已解锁浮窗"));
        }

        private void ApplyCompactLockVisuals()
        {
            bool locked = IsEffectivelyLocked();

            if (_btnLock != null)
            {
                if (locked)
                {
                    _btnLock.Content = ThemeManager.MakeStrokeIcon(
                        "M 5 11 L 19 11 A 2 2 0 0 1 21 13 L 21 20 A 2 2 0 0 1 19 22 L 5 22 A 2 2 0 0 1 3 20 L 3 13 A 2 2 0 0 1 5 11 Z M 7 11 L 7 7 A 5 5 0 0 1 17 7 L 17 11",
                        12.5, 2.1);
                    _btnLock.SetResourceReference(Button.BackgroundProperty, "AccentSoft");
                    _btnLock.SetResourceReference(Button.ForegroundProperty, "AccentBrush");
                    _btnLock.ToolTip = L10n.T("Locked (click to unlock)", "已锁定防误触（点击解锁）");
                }
                else
                {
                    _btnLock.Content = ThemeManager.MakeStrokeIcon(
                        "M 5 11 L 19 11 A 2 2 0 0 1 21 13 L 21 20 A 2 2 0 0 1 19 22 L 5 22 A 2 2 0 0 1 3 20 L 3 13 A 2 2 0 0 1 5 11 Z M 7 11 L 7 7 A 5 5 0 0 1 15.8 4.2",
                        12.5, 2.0);
                    _btnLock.Background = Brushes.Transparent;
                    _btnLock.SetResourceReference(Button.ForegroundProperty, "TextSecondary");
                    _btnLock.ToolTip = L10n.T("Lock widget (prevent accidental drag, resize & clicks)", "锁定浮窗（防止误触拖动、缩放与勾选）");
                }
            }

            if (_compactListPanel != null)
            {
                _compactListPanel.IsHitTestVisible = !locked;
            }

            // Disable sibling header controls in Compact Mode when locked so only Unlock is clickable
            bool otherEnabled = !locked;
            double otherOpacity = locked ? 0.32 : 1.0;
            if (_btnSwitchMode != null) { _btnSwitchMode.IsEnabled = otherEnabled; _btnSwitchMode.Opacity = otherOpacity; }
            if (_btnPin != null) { _btnPin.IsEnabled = otherEnabled; _btnPin.Opacity = otherOpacity; }
            if (_btnCollapse != null) { _btnCollapse.IsEnabled = otherEnabled; _btnCollapse.Opacity = otherOpacity; }

            SetResizeThumbsVisible(!_isCollapsed && !locked);
        }

        private void ToggleTopmost()
        {
            Topmost = !Topmost;
            _data.Settings.Topmost = Topmost;
            ApplyThemeToDynamicParts();
            if (_trayTopmostMenu != null) _trayTopmostMenu.Checked = Topmost;
            SaveDataSafe();
            ShowNotice(Topmost ? L10n.T("Always on top enabled", "已开启悬浮置顶") : L10n.T("Always on top disabled", "已取消置顶"));
        }

        private void ToggleTheme()
        {
            // Cycle: Light -> Dark -> System (Follow Windows) -> Light
            if (IsFollowSystemTheme())
            {
                _data.Settings.Theme = "Light";
                ShowNotice(L10n.T("Theme: Light", "外观：浅色"));
            }
            else if (string.Equals(_data.Settings.Theme, "Light", StringComparison.OrdinalIgnoreCase))
            {
                _data.Settings.Theme = "Dark";
                ShowNotice(L10n.T("Theme: Dark", "外观：深色"));
            }
            else
            {
                _data.Settings.Theme = "System";
                ShowNotice(L10n.T(
                    "Theme: Auto (" + (IsDark() ? "Dark" : "Light") + ")",
                    "外观：跟随系统（当前" + (IsDark() ? "深色" : "浅色") + "）"));
            }
            ApplyCurrentColorTheme();
            SaveDataSafe();
        }

        private void ToggleCollapse()
        {
            _datePopup.IsOpen = false;
            if (!_isCollapsed)
            {
                _expandedHeight = Height;
                CaptureCurrentBounds();
                _isCollapsed = true;
                _bodyContainer.Visibility = Visibility.Collapsed;
                _headerFullTools.Visibility = Visibility.Collapsed;
                _headerBorder.CornerRadius = new CornerRadius(WindowRadius - 1);
                _headerBorder.BorderThickness = new Thickness(0);
                double hdrH = IsCompactMode() ? CompactHeaderHeight : FullHeaderHeight;
                Height = hdrH + (ShadowMargin * 2) + 2;
                SetResizeThumbsVisible(false);
            }
            else
            {
                _isCollapsed = false;
                _bodyContainer.Visibility = Visibility.Visible;
                _headerFullTools.Visibility = IsCompactMode() ? Visibility.Collapsed : Visibility.Visible;
                _headerBorder.CornerRadius = new CornerRadius(WindowRadius - 1, WindowRadius - 1, 0, 0);
                _headerBorder.BorderThickness = new Thickness(0, 0, 0, 1);
                Height = _expandedHeight > 180 ? _expandedHeight : (IsCompactMode() ? 420 : 560);
                SetResizeThumbsVisible(!IsEffectivelyLocked());
            }
            UpdateCollapseIcon();
        }

        private void UpdateCollapseIcon()
        {
            if (_isCollapsed)
                _btnCollapse.Content = ThemeManager.MakeStrokeIcon("M 6 9 L 12 15 L 18 9", 13, 2.1);
            else
                _btnCollapse.Content = ThemeManager.MakeStrokeIcon("M 18 15 L 12 9 L 6 15", 13, 2.1);
        }

        private void ApplyOpacity(double opacity, bool save)
        {
            if (opacity < 0.45) opacity = 0.45;
            if (opacity > 1.0) opacity = 1.0;
            _data.Settings.Opacity = opacity;
            Opacity = opacity;

            int pct = (int)Math.Round(opacity * 100);
            string tip = L10n.T(string.Format("Opacity: {0}%", pct), string.Format("透明度：{0}%", pct));
            _isInternalUpdating = true;
            try
            {
                if (_fullOpacitySlider != null) { _fullOpacitySlider.Value = pct; _fullOpacitySlider.ToolTip = tip; }
            }
            finally
            {
                _isInternalUpdating = false;
            }
            if (save) SaveDataSafe();
        }

        private void ApplyThemeToDynamicParts()
        {
            bool dark = IsDark();
            _shadowEffect.Color = (Color)Application.Current.Resources["ShadowColor"];
            _shadowEffect.Opacity = (double)Application.Current.Resources["ShadowOpacity"];

            if (IsFollowSystemTheme())
            {
                // Monitor icon for Follow System theme
                _btnTheme.Content = ThemeManager.MakeStrokeIcon(
                    "M 3 5 A 2 2 0 0 1 5 3 L 19 3 A 2 2 0 0 1 21 5 L 21 15 A 2 2 0 0 1 19 17 L 5 17 A 2 2 0 0 1 3 15 Z M 8 21 L 16 21 M 12 17 L 12 21",
                    13.5, 1.9);
                _btnTheme.ToolTip = L10n.T("Theme: Auto (click for Light)", "当前外观：跟随系统（点击切换浅色）");
            }
            else if (dark)
            {
                _btnTheme.Content = ThemeManager.MakeStrokeIcon(
                    "M 12 7 A 5 5 0 1 0 12 17 A 5 5 0 1 0 12 7 Z M 12 1 L 12 3 M 12 21 L 12 23 M 4.22 4.22 L 5.64 5.64 M 18.36 18.36 L 19.78 19.78 M 1 12 L 3 12 M 21 12 L 23 12 M 4.22 19.78 L 5.64 18.36 M 18.36 5.64 L 19.78 4.22",
                    13.5, 2.0);
                _btnTheme.ToolTip = L10n.T("Theme: Dark (click for Auto)", "当前外观：深色（点击切换跟随系统）");
            }
            else
            {
                _btnTheme.Content = ThemeManager.MakeStrokeIcon(
                    "M 21 12.79 A 9 9 0 1 1 11.21 3 A 7 7 0 0 0 21 12.79 Z",
                    13.5, 2.0);
                _btnTheme.ToolTip = L10n.T("Theme: Light (click for Dark)", "当前外观：浅色（点击切换深色）");
            }

            if (Topmost)
            {
                _btnPin.SetResourceReference(Button.BackgroundProperty, "PinActiveBg");
                _btnPin.SetResourceReference(Button.ForegroundProperty, "PinActiveFg");
            }
            else
            {
                _btnPin.Background = Brushes.Transparent;
                _btnPin.SetResourceReference(Button.ForegroundProperty, "TextSecondary");
            }

            UpdateCloseButtonTooltip();
            ApplyCompactLockVisuals();
        }

        private void UpdateFilterButtonsVisual()
        {
            if (_colStatusBtn == null) return;
            bool dark = IsDark();

            // 1. Col 0: Status Filter Header (Checkbox column)
            StackPanel stSp = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            if (_statusFilter == "done")
            {
                Border dot = new Border { Width = 12, Height = 12, CornerRadius = new CornerRadius(6), Margin = new Thickness(0, 0, 3, 0) };
                dot.SetResourceReference(Border.BackgroundProperty, "SuccessBrush");
                dot.Child = ThemeManager.MakeStaticCheckIcon(8, Brushes.White, 3.0);
                stSp.Children.Add(dot);
                _colStatusBtn.SetResourceReference(Button.BackgroundProperty, "SuccessSoft");
                _colStatusBtn.SetResourceReference(Button.ForegroundProperty, "SuccessBrush");
                _colStatusBtn.ToolTip = L10n.T("Status filter: Completed (click to change)", "完成状态筛选：仅已完成（点击切换）");
            }
            else if (_statusFilter == "active")
            {
                Ellipse ring = new Ellipse { Width = 11, Height = 11, StrokeThickness = 1.6, Margin = new Thickness(0, 0, 3, 0) };
                ring.SetResourceReference(Ellipse.StrokeProperty, "AccentBrush");
                stSp.Children.Add(ring);
                _colStatusBtn.SetResourceReference(Button.BackgroundProperty, "AccentSoft");
                _colStatusBtn.SetResourceReference(Button.ForegroundProperty, "AccentBrush");
                _colStatusBtn.ToolTip = L10n.T("Status filter: Unfinished (click to change)", "完成状态筛选：仅未完成（点击切换）");
            }
            else
            {
                Ellipse ring = new Ellipse { Width = 11, Height = 11, StrokeThickness = 1.4, Margin = new Thickness(0, 0, 3, 0) };
                ring.SetResourceReference(Ellipse.StrokeProperty, "TextMuted");
                stSp.Children.Add(ring);
                _colStatusBtn.Background = Brushes.Transparent;
                _colStatusBtn.SetResourceReference(Button.ForegroundProperty, "TextMuted");
                _colStatusBtn.ToolTip = L10n.T("Status filter: All (click to filter)", "完成状态筛选：全部（点击筛选）");
            }
            stSp.Children.Add(ThemeManager.MakeStrokeIcon("M 6 9 L 12 15 L 18 9", 9, 2.3));
            _colStatusBtn.Content = stSp;

            // 2. Col 1: Project Filter Header (Project / Task column)
            StackPanel pjSp = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            if (_projectFilter != "__ALL__")
            {
                ProjectColorSet c = ThemeManager.GetProjectColors(_projectFilter, dark);
                pjSp.Children.Add(new Ellipse { Width = 7, Height = 7, Fill = c.Dot, Margin = new Thickness(0, 0, 5, 0) });
                pjSp.Children.Add(new TextBlock { Text = _projectFilter, FontSize = 11.5, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 4, 0) });
                pjSp.Children.Add(ThemeManager.MakeStrokeIcon("M 6 9 L 12 15 L 18 9", 9.5, 2.3));
                _colProjectBtn.SetResourceReference(Button.BackgroundProperty, "AccentSoft");
                _colProjectBtn.SetResourceReference(Button.ForegroundProperty, "AccentBrush");
                _colProjectBtn.ToolTip = L10n.T("Project filter: " + _projectFilter + " (click to change)", "项目筛选：" + _projectFilter + "（点击切换）");
            }
            else
            {
                pjSp.Children.Add(new TextBlock { Text = L10n.T("Project / Task", "项目 / 任务"), FontSize = 11.5, FontWeight = FontWeights.Medium, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 4, 0) });
                pjSp.Children.Add(ThemeManager.MakeStrokeIcon("M 6 9 L 12 15 L 18 9", 9.5, 2.2));
                _colProjectBtn.Background = Brushes.Transparent;
                _colProjectBtn.SetResourceReference(Button.ForegroundProperty, "TextMuted");
                _colProjectBtn.ToolTip = L10n.T("Click to filter by project (double-click task to edit)", "点击按项目名称筛选（双击任务可编辑）");
            }
            _colProjectBtn.Content = pjSp;

            // 3. Col 2 & Col 3: Date Sort Headers
            bool sortByCreated = !string.Equals(_data.Settings.SortField, "CompletedDate", StringComparison.OrdinalIgnoreCase);
            bool asc = _data.Settings.SortAscending;

            BuildSortColHeader(_colCreatedSortBtn, L10n.T("Created", "添加日期"), sortByCreated, asc, L10n.T("Sort by created date (earliest / latest first)", "点击按添加日期切换排序（早期在上 / 最新在上）"));
            BuildSortColHeader(_colCompletedSortBtn, L10n.T("Completed", "完成日期"), !sortByCreated, asc, L10n.T("Sort by completed date", "点击按完成日期切换排序"));
        }

        private void BuildSortColHeader(Button btn, string label, bool isActive, bool asc, string tooltip)
        {
            StackPanel sp = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            sp.Children.Add(new TextBlock
            {
                Text = label,
                FontSize = 11.5,
                FontWeight = isActive ? FontWeights.SemiBold : FontWeights.Medium,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, isActive ? 3 : 0, 0)
            });

            if (isActive)
            {
                string arrowPath = asc ? "M 12 19 L 12 5 M 7 10 L 12 5 L 17 10" : "M 12 5 L 12 19 M 7 14 L 12 19 L 17 14";
                sp.Children.Add(ThemeManager.MakeStrokeIcon(arrowPath, 10, 2.4));
                btn.SetResourceReference(Button.ForegroundProperty, "AccentBrush");
                btn.Background = Brushes.Transparent;
            }
            else
            {
                btn.SetResourceReference(Button.ForegroundProperty, "TextMuted");
                btn.Background = Brushes.Transparent;
            }

            btn.Content = sp;
            btn.ToolTip = tooltip;
        }

        private void StyleSegTab(Button btn, bool active)
        {
            if (active)
            {
                btn.SetResourceReference(Button.BackgroundProperty, "BgSegActive");
                btn.SetResourceReference(Button.ForegroundProperty, "TextPrimary");
                btn.FontWeight = FontWeights.SemiBold;
                btn.Effect = new DropShadowEffect { BlurRadius = 4, ShadowDepth = 1, Direction = 270, Opacity = IsDark() ? 0.25 : 0.10, Color = Colors.Black };
            }
            else
            {
                btn.Background = Brushes.Transparent;
                btn.SetResourceReference(Button.ForegroundProperty, "TextSecondary");
                btn.FontWeight = FontWeights.Normal;
                btn.Effect = null;
            }
        }

        // ==================== UNDO, NOTICE, EXPORT ====================

        private void ShowUndo(string type, TaskItem task, int idx, string msg)
        {
            _undoType = type;
            _undoTask = task;
            _undoIndex = idx;

            if (IsCompactMode())
            {
                _compactUndoMsg.Text = msg;
                _compactUndoBar.Visibility = Visibility.Visible;
                _fullUndoBar.Visibility = Visibility.Collapsed;
            }
            else
            {
                _fullUndoMsg.Text = msg;
                _fullUndoBar.Visibility = Visibility.Visible;
                _compactUndoBar.Visibility = Visibility.Collapsed;
            }

            _undoTimer.Stop();
            _undoTimer.Start();
        }

        private void HideUndoBars()
        {
            _compactUndoBar.Visibility = Visibility.Collapsed;
            _fullUndoBar.Visibility = Visibility.Collapsed;
            _undoType = null;
            _undoTask = null;
        }

        private void PerformUndo()
        {
            if (_undoTask == null) return;
            if (_undoType == "complete")
            {
                _undoTask.IsCompleted = false;
                _undoTask.CompletedDate = "";
            }
            else if (_undoType == "delete")
            {
                int pos = _undoIndex;
                if (pos < 0 || pos > _data.Tasks.Count) pos = _data.Tasks.Count;
                _data.Tasks.Insert(pos, _undoTask);
            }
            _undoTimer.Stop();
            HideUndoBars();
            SaveDataSafe();
            SyncProjectLists();
            RenderTasks();
        }

        private void ShowNotice(string text)
        {
            _noticeText.Text = text;
            _noticeBorder.Visibility = Visibility.Visible;
            _noticeTimer.Stop();
            _noticeTimer.Start();
        }

        private void ExportCsvDialog()
        {
            SaveFileDialog dlg = new SaveFileDialog();
            dlg.Title = L10n.T("Export nbTodo to CSV", "导出 nbTodo 为 CSV 表格");
            dlg.Filter = L10n.T("CSV Files (*.csv)|*.csv", "CSV 表格文件 (*.csv)|*.csv");
            dlg.FileName = string.Format("nbTodo_{0}.csv", DateTime.Today.ToString("yyyy-MM-dd"));
            dlg.InitialDirectory = System.IO.Path.GetDirectoryName(DataStore.GetDataFilePath());
            if (dlg.ShowDialog(this) == true)
            {
                try
                {
                    List<TaskItem> sorted = SortByCreatedTime(_data.Tasks);
                    DataStore.ExportCsv(dlg.FileName, sorted);
                    ShowNotice(L10n.T(
                        string.Format("Exported {0} tasks to {1}", sorted.Count, System.IO.Path.GetFileName(dlg.FileName)),
                        string.Format("已导出 {0} 条任务到 {1}", sorted.Count, System.IO.Path.GetFileName(dlg.FileName))));
                }
                catch (Exception ex)
                {
                    MessageBox.Show(L10n.T("Export failed: ", "导出失败：") + ex.Message, "nbTodo", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        // ==================== CUSTOM EDGE RESIZING & DRAG ====================

        private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (IsEffectivelyLocked()) return;
            if (e.ClickCount == 2)
            {
                ToggleCollapse();
                return;
            }
            if (e.ButtonState == MouseButtonState.Pressed)
            {
                try
                {
                    DragMove();
                    CaptureCurrentBounds();
                    SaveDataSafe();
                }
                catch { }
            }
        }

        private void AddResizeThumbs(Grid rootGrid)
        {
            double edge = 6;
            double corner = 12;

            AddThumb(rootGrid, HorizontalAlignment.Left, VerticalAlignment.Stretch, edge, double.NaN, Cursors.SizeWE, -1, 0);
            AddThumb(rootGrid, HorizontalAlignment.Right, VerticalAlignment.Stretch, edge, double.NaN, Cursors.SizeWE, 1, 0);
            AddThumb(rootGrid, HorizontalAlignment.Stretch, VerticalAlignment.Top, double.NaN, edge, Cursors.SizeNS, 0, -1);
            AddThumb(rootGrid, HorizontalAlignment.Stretch, VerticalAlignment.Bottom, double.NaN, edge, Cursors.SizeNS, 0, 1);

            AddThumb(rootGrid, HorizontalAlignment.Left, VerticalAlignment.Top, corner, corner, Cursors.SizeNWSE, -1, -1);
            AddThumb(rootGrid, HorizontalAlignment.Right, VerticalAlignment.Top, corner, corner, Cursors.SizeNESW, 1, -1);
            AddThumb(rootGrid, HorizontalAlignment.Left, VerticalAlignment.Bottom, corner, corner, Cursors.SizeNESW, -1, 1);
            AddThumb(rootGrid, HorizontalAlignment.Right, VerticalAlignment.Bottom, corner, corner, Cursors.SizeNWSE, 1, 1);
        }

        private void AddThumb(Grid parent, HorizontalAlignment ha, VerticalAlignment va, double w, double h, Cursor cursor, int dx, int dy)
        {
            Thumb thumb = new Thumb();
            thumb.HorizontalAlignment = ha;
            thumb.VerticalAlignment = va;
            if (!double.IsNaN(w)) thumb.Width = w;
            if (!double.IsNaN(h)) thumb.Height = h;
            thumb.Margin = new Thickness(ShadowMargin - 2);
            thumb.Opacity = 0;
            thumb.Cursor = cursor;

            thumb.DragDelta += delegate(object s, DragDeltaEventArgs e)
            {
                double minW = IsCompactMode() ? 220 : 580;
                double minH = IsCompactMode() ? 220 : 390;

                double nl = Left;
                double nt = Top;
                double nw = Width;
                double nh = Height;

                if (dx == 1)
                {
                    if (nw + e.HorizontalChange >= minW) nw += e.HorizontalChange;
                }
                else if (dx == -1)
                {
                    if (nw - e.HorizontalChange >= minW) { nl += e.HorizontalChange; nw -= e.HorizontalChange; }
                }

                if (dy == 1)
                {
                    if (nh + e.VerticalChange >= minH) nh += e.VerticalChange;
                }
                else if (dy == -1)
                {
                    if (nh - e.VerticalChange >= minH) { nt += e.VerticalChange; nh -= e.VerticalChange; }
                }

                _expandedHeight = nh;
                SetBoundsAtomic(nl, nt, nw, nh);
            };

            thumb.DragCompleted += delegate
            {
                CaptureCurrentBounds();
                SaveDataSafe();
            };

            _resizeThumbs.Add(thumb);
            parent.Children.Add(thumb);
        }

        private void SetResizeThumbsVisible(bool visible)
        {
            Visibility v = visible ? Visibility.Visible : Visibility.Collapsed;
            for (int i = 0; i < _resizeThumbs.Count; i++) _resizeThumbs[i].Visibility = v;
        }

        // ==================== SYSTEM TRAY & LIFECYCLE ====================

        private void InitTrayIcon()
        {
            try
            {
                _trayIcon = new WinForms.NotifyIcon();
                _trayIcon.Text = "nbTodo";
                try
                {
                    _trayIcon.Icon = Drawing.Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location);
                }
                catch
                {
                    _trayIcon.Icon = Drawing.SystemIcons.Application;
                }

                WinForms.ContextMenuStrip menu = new WinForms.ContextMenuStrip();
                _trayShowHideMenu = new WinForms.ToolStripMenuItem(L10n.T("Show / Hide Window", "显示 / 隐藏窗口"));
                _trayShowHideMenu.Click += delegate { Dispatcher.Invoke(new Action(ToggleShowHideFromTray)); };
                menu.Items.Add(_trayShowHideMenu);

                _trayModeMenu = new WinForms.ToolStripMenuItem(L10n.T("Switch Compact / Full Mode", "切换精简浮窗 / 完整模式"));
                _trayModeMenu.Click += delegate
                {
                    Dispatcher.Invoke(new Action(delegate { RestoreFromTray(); ToggleMode(); }));
                };
                menu.Items.Add(_trayModeMenu);

                _trayTopmostMenu = new WinForms.ToolStripMenuItem(L10n.T("Always on Top", "始终置顶"));
                _trayTopmostMenu.Checked = _data.Settings.Topmost;
                _trayTopmostMenu.Click += delegate { Dispatcher.Invoke(new Action(ToggleTopmost)); };
                menu.Items.Add(_trayTopmostMenu);

                _trayThemeMenu = new WinForms.ToolStripMenuItem(L10n.T("Cycle Theme (Light / Dark / Auto)", "切换浅色 / 深色 / 跟随系统"));
                _trayThemeMenu.Click += delegate { Dispatcher.Invoke(new Action(ToggleTheme)); };
                menu.Items.Add(_trayThemeMenu);

                _traySettingsMenu = new WinForms.ToolStripMenuItem(L10n.T("Settings...", "设置..."));
                _traySettingsMenu.Click += delegate
                {
                    Dispatcher.Invoke(new Action(delegate { RestoreFromTray(); OpenSettingsOverlay(); }));
                };
                menu.Items.Add(_traySettingsMenu);

                menu.Items.Add(new WinForms.ToolStripSeparator());

                _trayQuitMenu = new WinForms.ToolStripMenuItem(L10n.T("Quit nbTodo", "退出程序"));
                _trayQuitMenu.Click += delegate
                {
                    Dispatcher.Invoke(new Action(delegate { _isForceClosing = true; Close(); }));
                };
                menu.Items.Add(_trayQuitMenu);

                _trayIcon.ContextMenuStrip = menu;
                _trayIcon.MouseClick += delegate(object s, WinForms.MouseEventArgs e)
                {
                    if (e.Button == WinForms.MouseButtons.Left)
                        Dispatcher.Invoke(new Action(ToggleShowHideFromTray));
                };
                _trayIcon.Visible = true;
            }
            catch { }
        }

        private void HideToTray()
        {
            CaptureCurrentBounds();
            SaveDataSafe();
            Hide();
            ShowInTaskbar = false;
        }

        public void RestoreFromTray()
        {
            ShowInTaskbar = !IsCompactMode();
            Show();
            if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
            Activate();
            Focus();
        }

        private void ToggleShowHideFromTray()
        {
            if (IsVisible && WindowState != WindowState.Minimized) HideToTray();
            else RestoreFromTray();
        }

        private void MainWindow_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                if (_datePopup.IsOpen) { _datePopup.IsOpen = false; e.Handled = true; }
                else if (_setBgPopup.IsOpen) { _setBgPopup.IsOpen = false; e.Handled = true; }
                else if (_setClosePopup.IsOpen) { _setClosePopup.IsOpen = false; e.Handled = true; }
                else if (_statusFilterPopup.IsOpen) { _statusFilterPopup.IsOpen = false; e.Handled = true; }
                else if (_projectFilterPopup.IsOpen) { _projectFilterPopup.IsOpen = false; e.Handled = true; }
                else if (_settingsOverlay.Visibility == Visibility.Visible) { CloseSettingsOverlay(); e.Handled = true; }
                else if (_editOverlay.Visibility == Visibility.Visible) { CloseEditOverlay(); e.Handled = true; }
            }
            else if (e.Key == Key.N && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
            {
                if (!IsCompactMode() && _editOverlay.Visibility != Visibility.Visible && _settingsOverlay.Visibility != Visibility.Visible)
                {
                    OpenAddOverlay();
                    e.Handled = true;
                }
            }
        }

        private void MainWindow_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            CaptureCurrentBounds();
            SaveDataSafe();
            if (!_isForceClosing)
            {
                string cb = _data.Settings.CloseBehavior ?? "MinimizeToTaskbar";
                if (string.Equals(cb, "MinimizeToTaskbar", StringComparison.OrdinalIgnoreCase))
                {
                    e.Cancel = true;
                    MinimizeToTaskbar();
                    return;
                }
                if (string.Equals(cb, "MinimizeToTray", StringComparison.OrdinalIgnoreCase))
                {
                    e.Cancel = true;
                    HideToTray();
                    return;
                }
            }
        }

        private void MainWindow_Closed(object sender, EventArgs e)
        {
            SystemEvents.UserPreferenceChanged -= OnSystemUserPreferenceChanged;
            if (_trayIcon != null)
            {
                _trayIcon.Visible = false;
                _trayIcon.Dispose();
                _trayIcon = null;
            }
        }

        private void SaveDataSafe()
        {
            try { DataStore.Save(_data); }
            catch { }
        }
    }
}
