using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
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
        private Button _btnSwitchMode;
        private Button _btnPin;
        private Button _btnTheme;
        private Button _btnSettings;
        private Button _btnCollapse;
        private Button _btnClose;
        private UIElement _bodyContainer;
        private List<Thumb> _resizeThumbs = new List<Thumb>();

        // Compact view controls
        private Grid _compactView;
        private StackPanel _compactListPanel;
        private Border _compactUndoBar;
        private TextBlock _compactUndoMsg;
        private Slider _compactOpacitySlider;

        // Full view controls
        private Grid _fullView;
        private Button _tabAll;
        private Button _tabActive;
        private Button _tabDone;
        private ComboBox _filterProjectCombo;
        private Button _btnGroup;
        private Button _btnSort;
        private TextBox _searchBox;
        private TextBlock _searchPlaceholder;
        private Button _btnClearSearch;
        private ColumnDefinition _colHeaderProjDef;
        private TextBlock _colHeaderProjText;
        private StackPanel _fullListPanel;
        private Border _fullUndoBar;
        private TextBlock _fullUndoMsg;
        private TextBlock _fullStatsText;
        private Slider _fullOpacitySlider;

        // Date Picker Popup controls
        private Popup _datePopup;
        private TextBlock _datePopTitle;
        private Button _datePopClearBtn;
        private TextBlock _calMonthLabel;
        private UniformGrid _calDaysGrid;
        private TextBox _dateManualBox;

        // Add / Edit Modal controls
        private Border _editOverlay;
        private TextBlock _editModalTitle;
        private Button _editSaveBtn;
        private TextBox _editTitleBox;
        private ComboBox _editProjectCombo;
        private TextBox _editCreatedBox;
        private TextBox _editCompletedBox;
        private TextBlock _editErrorText;

        // Settings Modal controls
        private Border _settingsOverlay;
        private Button _setThemeLightBtn;
        private Button _setThemeDarkBtn;
        private WrapPanel _accentSwatchesPanel;
        private UniformGrid _bgPresetsGrid;
        private Button _setCloseTaskbarBtn;
        private Button _setCloseTrayBtn;
        private Button _setCloseExitBtn;
        private TextBlock _setCloseHintText;

        // Notice Pill
        private Border _noticeBorder;
        private TextBlock _noticeText;

        // System Tray
        private WinForms.NotifyIcon _trayIcon;
        private WinForms.ToolStripMenuItem _trayTopmostMenu;

        private const double ShadowMargin = 14.0;
        private const double CompactHeaderHeight = 36.0;
        private const double FullHeaderHeight = 40.0;
        private const double WindowRadius = 16.0;

        public MainWindow()
        {
            _data = DataStore.Load();

            Title = "nbtodo";
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = true;
            UseLayoutRounding = true;
            SnapsToDevicePixels = true;
            FontFamily = new FontFamily("PingFang SC, Microsoft YaHei UI, Segoe UI");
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
            ApplyThemeToDynamicParts();
            ApplyOpacity(_data.Settings.Opacity, false);
            ApplyModeLayout(IsCompactMode(), false);

            PreviewKeyDown += MainWindow_PreviewKeyDown;
            Closing += MainWindow_Closing;
            Closed += MainWindow_Closed;
            LocationChanged += delegate { CaptureCurrentBounds(); };
        }

        private bool IsDark()
        {
            return string.Equals(_data.Settings.Theme, "Dark", StringComparison.OrdinalIgnoreCase);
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

            // 5. iOS Circular Calendar Popup
            _datePopup = BuildDatePopup();
            innerHost.Children.Add(_datePopup);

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

            // Right Pure Icon Controls (Zero Text)
            StackPanel rightPanel = new StackPanel();
            rightPanel.Orientation = Orientation.Horizontal;
            rightPanel.VerticalAlignment = VerticalAlignment.Center;
            DockPanel.SetDock(rightPanel, Dock.Right);

            // Pure Icon Mode Switch
            _btnSwitchMode = MakeHeaderIconBtn("切换精简浮窗 / 完整模式", "IconBtnStyle");
            _btnSwitchMode.Click += delegate { ToggleMode(); };
            rightPanel.Children.Add(_btnSwitchMode);

            // Pin Button (iOS Notes Orange when active)
            _btnPin = MakeHeaderIconBtn("始终置顶（悬浮窗）", "IconBtnStyle");
            _btnPin.Content = ThemeManager.MakeFillIcon("M16 3l5 5-2 2-2-1-4 4 1 4-2 2-4-4-5 5-1-1 5-5-4-4 2-2 4 1 4-4-1-2 2-2z", 12.5);
            _btnPin.Click += delegate { ToggleTopmost(); };
            rightPanel.Children.Add(_btnPin);

            // Theme Toggle
            _btnTheme = MakeHeaderIconBtn("切换浅色 / 深色外观", "IconBtnStyle");
            _btnTheme.Click += delegate { ToggleTheme(); };
            rightPanel.Children.Add(_btnTheme);

            // Settings Gear Icon
            _btnSettings = MakeHeaderIconBtn("设置（颜色与关闭行为）", "IconBtnStyle");
            _btnSettings.Content = ThemeManager.MakeStrokeIcon(
                "M 12 8.8 A 3.2 3.2 0 1 0 12 15.2 A 3.2 3.2 0 1 0 12 8.8 Z M 19.4 15 A 1.65 1.65 0 0 0 19.73 16.82 L 19.79 16.88 A 2 2 0 1 1 16.96 19.71 L 16.9 19.65 A 1.65 1.65 0 0 0 15.08 19.32 A 1.65 1.65 0 0 0 14.08 20.83 L 14.08 21 A 2 2 0 1 1 10.08 21 L 10.08 20.91 A 1.65 1.65 0 0 0 9 19.4 A 1.65 1.65 0 0 0 7.18 19.73 L 7.12 19.79 A 2 2 0 1 1 4.29 16.96 L 4.35 16.9 A 1.65 1.65 0 0 0 4.68 15.08 A 1.65 1.65 0 0 0 3.17 14.08 L 3 14.08 A 2 2 0 1 1 3 10.08 L 3.09 10.08 A 1.65 1.65 0 0 0 4.6 9 A 1.65 1.65 0 0 0 4.27 7.18 L 4.21 7.12 A 2 2 0 1 1 7.04 4.29 L 7.1 4.35 A 1.65 1.65 0 0 0 8.92 4.68 L 9 4.68 A 1.65 1.65 0 0 0 10 3.17 L 10 3 A 2 2 0 1 1 14 3 L 14 3.09 A 1.65 1.65 0 0 0 15 4.6 A 1.65 1.65 0 0 0 16.82 4.27 L 16.88 4.21 A 2 2 0 1 1 19.71 7.04 L 19.65 7.1 A 1.65 1.65 0 0 0 19.32 8.92 L 19.32 9 A 1.65 1.65 0 0 0 20.83 10 L 21 10 A 2 2 0 1 1 21 14 L 20.91 14 A 1.65 1.65 0 0 0 19.4 15 Z",
                13.5, 1.85);
            _btnSettings.Click += delegate { OpenSettingsOverlay(); };
            rightPanel.Children.Add(_btnSettings);

            // Collapse Toggle
            _btnCollapse = MakeHeaderIconBtn("折叠为标题栏 / 展开（也可双击标题栏）", "IconBtnStyle");
            _btnCollapse.Click += delegate { ToggleCollapse(); };
            rightPanel.Children.Add(_btnCollapse);

            // Hide to Tray
            Button btnTray = MakeHeaderIconBtn("隐藏到右下角系统托盘", "IconBtnStyle");
            btnTray.Content = ThemeManager.MakeStrokeIcon("M 5 12 L 19 12", 12.5, 2.1);
            btnTray.Click += delegate { HideToTray(); };
            rightPanel.Children.Add(btnTray);

            // Close (respects CloseBehavior setting)
            _btnClose = MakeHeaderIconBtn("关闭", "DangerIconBtnStyle");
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
            _titleText.Text = "nbtodo";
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

        // ==================== MODE 1: COMPACT FLOATING VIEW (iOS Inset Grouped Reminders) ====================

        private Grid BuildCompactView()
        {
            Grid g = new Grid();
            g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(28) });

            ScrollViewer sv = new ScrollViewer();
            sv.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            sv.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
            sv.Padding = new Thickness(10, 8, 10, 6);

            _compactListPanel = new StackPanel();
            sv.Content = _compactListPanel;
            Grid.SetRow(sv, 0);
            g.Children.Add(sv);

            _compactUndoBar = BuildUndoBar(out _compactUndoMsg);
            _compactUndoBar.Margin = new Thickness(10, 0, 10, 6);
            Grid.SetRow(_compactUndoBar, 1);
            g.Children.Add(_compactUndoBar);

            // Ultra-minimal Icon-only Footer (Zero Text)
            Border footer = new Border();
            footer.CornerRadius = new CornerRadius(0, 0, WindowRadius - 1, WindowRadius - 1);
            footer.Padding = new Thickness(12, 0, 12, 4);

            StackPanel opPanel = BuildOpacityControl(out _compactOpacitySlider);
            opPanel.HorizontalAlignment = HorizontalAlignment.Right;
            footer.Child = opPanel;

            Grid.SetRow(footer, 2);
            g.Children.Add(footer);

            return g;
        }

        // ==================== MODE 2: FULL MANAGEMENT VIEW (iOS Inset Grouped Style) ====================

        private Grid BuildFullView()
        {
            Grid g = new Grid();
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Filter Bar + Add Icon
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Subtle Column Labels
            g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // Grouped List
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Undo Bar
            g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(36) }); // Footer with Stats

            // Row 0: iOS Segmented Control + Filters + Search + Circular Add (+) Button
            Border filterBar = new Border();
            filterBar.Padding = new Thickness(14, 11, 14, 10);

            Grid filterGrid = new Grid();
            filterGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            filterGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            filterGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            WrapPanel leftFilters = new WrapPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

            // Authentic iOS UISegmentedControl
            Border segBorder = new Border();
            segBorder.CornerRadius = new CornerRadius(9);
            segBorder.Padding = new Thickness(2.5);
            segBorder.Margin = new Thickness(0, 0, 8, 0);
            segBorder.SetResourceReference(Border.BackgroundProperty, "BgSegTrack");

            StackPanel segPanel = new StackPanel { Orientation = Orientation.Horizontal };
            _tabAll = MakeSegTab("全部", "all");
            _tabActive = MakeSegTab("未完成", "active");
            _tabDone = MakeSegTab("已完成", "done");
            segPanel.Children.Add(_tabAll);
            segPanel.Children.Add(_tabActive);
            segPanel.Children.Add(_tabDone);
            segBorder.Child = segPanel;
            leftFilters.Children.Add(segBorder);

            // Tonal Project Filter
            _filterProjectCombo = new ComboBox();
            _filterProjectCombo.Style = ResStyle("FlatComboStyle");
            _filterProjectCombo.Height = 28;
            _filterProjectCombo.MinWidth = 100;
            _filterProjectCombo.MaxWidth = 140;
            _filterProjectCombo.Margin = new Thickness(0, 0, 8, 0);
            _filterProjectCombo.ToolTip = "按项目名称筛选";
            _filterProjectCombo.SelectionChanged += delegate
            {
                if (_isInternalUpdating) return;
                ComboBoxItem item = _filterProjectCombo.SelectedItem as ComboBoxItem;
                if (item != null && item.Tag is string)
                {
                    _projectFilter = (string)item.Tag;
                    RenderTasks();
                }
            };
            leftFilters.Children.Add(_filterProjectCombo);

            // Group Toggle Pill
            _btnGroup = new Button();
            _btnGroup.Style = ResStyle("PillBtnStyle");
            _btnGroup.Height = 28;
            _btnGroup.Margin = new Thickness(0, 0, 8, 0);
            _btnGroup.Content = "按项目分组";
            _btnGroup.ToolTip = "按项目名称分组展示";
            _btnGroup.Click += delegate
            {
                _data.Settings.GroupByProject = !_data.Settings.GroupByProject;
                SaveDataSafe();
                UpdateFilterButtonsVisual();
                RenderTasks();
            };
            leftFilters.Children.Add(_btnGroup);

            // Time Sort Pill
            _btnSort = new Button();
            _btnSort.Style = ResStyle("PillBtnStyle");
            _btnSort.Height = 28;
            _btnSort.ToolTip = "按添加任务时间切换排序（已完成任务不置底）";
            _btnSort.Click += delegate
            {
                _data.Settings.SortAscending = !_data.Settings.SortAscending;
                SaveDataSafe();
                UpdateFilterButtonsVisual();
                RenderTasks();
            };
            leftFilters.Children.Add(_btnSort);

            Grid.SetColumn(leftFilters, 0);
            filterGrid.Children.Add(leftFilters);

            // Right: Search Bar + Circular iOS Blue Add (+) Icon Button
            StackPanel rightControls = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

            Border searchBorder = new Border();
            searchBorder.Width = 136;
            searchBorder.Height = 28;
            searchBorder.CornerRadius = new CornerRadius(9);
            searchBorder.Padding = new Thickness(9, 0, 6, 0);
            searchBorder.SetResourceReference(Border.BackgroundProperty, "BgSurface2");

            Grid searchGrid = new Grid();
            searchGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            searchGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            searchGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            ContentControl searchIcon = new ContentControl();
            searchIcon.SetResourceReference(Control.ForegroundProperty, "TextMuted");
            searchIcon.VerticalAlignment = VerticalAlignment.Center;
            searchIcon.Margin = new Thickness(0, 0, 5, 0);
            searchIcon.Content = ThemeManager.MakeStrokeIcon("M 11 4 A 7 7 0 1 0 11 18 A 7 7 0 1 0 11 4 Z M 21 21 L 16.65 16.65", 13, 2.0);
            Grid.SetColumn(searchIcon, 0);
            searchGrid.Children.Add(searchIcon);

            Grid sbHost = new Grid();
            _searchBox = new TextBox();
            _searchBox.Background = Brushes.Transparent;
            _searchBox.BorderThickness = new Thickness(0);
            _searchBox.FontSize = 12;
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
            _searchPlaceholder.Text = "搜索";
            _searchPlaceholder.FontSize = 12;
            _searchPlaceholder.VerticalAlignment = VerticalAlignment.Center;
            _searchPlaceholder.IsHitTestVisible = false;
            _searchPlaceholder.SetResourceReference(TextBlock.ForegroundProperty, "TextMuted");
            sbHost.Children.Add(_searchPlaceholder);

            Grid.SetColumn(sbHost, 1);
            searchGrid.Children.Add(sbHost);

            _btnClearSearch = new Button();
            _btnClearSearch.Style = ResStyle("IconBtnStyle");
            _btnClearSearch.Width = 18;
            _btnClearSearch.Height = 18;
            _btnClearSearch.Content = "×";
            _btnClearSearch.FontSize = 12;
            _btnClearSearch.Visibility = Visibility.Collapsed;
            _btnClearSearch.Click += delegate { _searchBox.Text = ""; };
            Grid.SetColumn(_btnClearSearch, 2);
            searchGrid.Children.Add(_btnClearSearch);

            searchBorder.Child = searchGrid;
            rightControls.Children.Add(searchBorder);

            // Crisp iOS Blue Circular Add (+) Button -> opens Add Modal
            Button addIconBtn = new Button();
            addIconBtn.Style = ResStyle("PrimaryBtnStyle");
            addIconBtn.Width = 28;
            addIconBtn.Height = 28;
            addIconBtn.Padding = new Thickness(0);
            addIconBtn.Margin = new Thickness(8, 0, 0, 0);
            addIconBtn.ToolTip = "添加新待办 (Ctrl+N)";
            addIconBtn.Content = ThemeManager.MakeStrokeIcon("M 12 5 L 12 19 M 5 12 L 19 12", 14, 2.5);
            addIconBtn.Click += delegate { OpenAddOverlay(); };
            rightControls.Children.Add(addIconBtn);

            Grid.SetColumn(rightControls, 2);
            filterGrid.Children.Add(rightControls);

            filterBar.Child = filterGrid;
            Grid.SetRow(filterBar, 0);
            g.Children.Add(filterBar);

            // Row 1: Subtle iOS Inset Section Column Header
            Border colHeader = new Border();
            colHeader.Padding = new Thickness(26, 2, 26, 6);

            Grid chGrid = new Grid();
            chGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(28) });
            chGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            _colHeaderProjDef = new ColumnDefinition { Width = new GridLength(94) };
            chGrid.ColumnDefinitions.Add(_colHeaderProjDef);
            chGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(96) });
            chGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(96) });
            chGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(50) });

            chGrid.Children.Add(MakeColHeader("任务内容（双击编辑）", 1, HorizontalAlignment.Left));
            _colHeaderProjText = MakeColHeader("项目", 2, HorizontalAlignment.Center);
            chGrid.Children.Add(_colHeaderProjText);
            chGrid.Children.Add(MakeColHeader("添加日期", 3, HorizontalAlignment.Center));
            chGrid.Children.Add(MakeColHeader("完成日期", 4, HorizontalAlignment.Center));
            chGrid.Children.Add(MakeColHeader("操作", 5, HorizontalAlignment.Right));

            colHeader.Child = chGrid;
            Grid.SetRow(colHeader, 1);
            g.Children.Add(colHeader);

            // Row 2: Scrollable iOS Inset Grouped List Area
            ScrollViewer fullSv = new ScrollViewer();
            fullSv.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            fullSv.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
            fullSv.Padding = new Thickness(14, 0, 14, 10);
            _fullListPanel = new StackPanel();
            fullSv.Content = _fullListPanel;
            Grid.SetRow(fullSv, 2);
            g.Children.Add(fullSv);

            // Row 3: Undo Bar
            _fullUndoBar = BuildUndoBar(out _fullUndoMsg);
            _fullUndoBar.Margin = new Thickness(14, 0, 14, 8);
            Grid.SetRow(_fullUndoBar, 3);
            g.Children.Add(_fullUndoBar);

            // Row 4: Full Mode Footer (Stats on left, Opacity slider + Export icon on right)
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

            Button exportBtn = new Button();
            exportBtn.Style = ResStyle("IconBtnStyle");
            exportBtn.Width = 26;
            exportBtn.Height = 26;
            exportBtn.ToolTip = "导出 CSV（Excel 可直接打开）";
            exportBtn.Content = ThemeManager.MakeStrokeIcon("M 12 3 L 12 15 M 8 7 L 12 3 L 16 7 M 5 13 L 5 19 A 2 2 0 0 0 7 21 L 17 21 A 2 2 0 0 0 19 19 L 19 13", 13.5, 2.0);
            exportBtn.Click += delegate { ExportCsvDialog(); };
            fRight.Children.Add(exportBtn);

            DockPanel.SetDock(fRight, Dock.Right);
            fDock.Children.Add(fRight);

            _fullStatsText = new TextBlock();
            _fullStatsText.FontSize = 11.5;
            _fullStatsText.VerticalAlignment = VerticalAlignment.Center;
            _fullStatsText.SetResourceReference(TextBlock.ForegroundProperty, "TextMuted");
            fDock.Children.Add(_fullStatsText);

            fullFooter.Child = fDock;
            Grid.SetRow(fullFooter, 4);
            g.Children.Add(fullFooter);

            return g;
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
            sl.ToolTip = "调节透明度";
            sl.ValueChanged += delegate
            {
                if (_isInternalUpdating) return;
                ApplyOpacity(sl.Value / 100.0, true);
            };
            sp.Children.Add(sl);

            slider = sl;
            return sp;
        }

        private Border BuildUndoBar(out TextBlock msgText)
        {
            Border bar = new Border();
            bar.CornerRadius = new CornerRadius(12);
            bar.Padding = new Thickness(12, 8, 12, 8);
            bar.SetResourceReference(Border.BackgroundProperty, "ToastBg");
            bar.Visibility = Visibility.Collapsed;

            DockPanel dp = new DockPanel { LastChildFill = true };

            Button undoBtn = new Button();
            undoBtn.Content = "撤销";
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
            Button btnToday = new Button { Style = ResStyle("PillBtnStyle"), Content = "今天", Margin = new Thickness(0, 0, 5, 0) };
            btnToday.SetResourceReference(Button.BackgroundProperty, "AccentSoft");
            btnToday.SetResourceReference(Button.ForegroundProperty, "AccentBrush");
            btnToday.FontWeight = FontWeights.SemiBold;
            btnToday.Click += delegate { ApplyDateFromPopup(DateTime.Today.ToString("yyyy-MM-dd")); };
            quickGrid.Children.Add(btnToday);

            Button btnYest = new Button { Style = ResStyle("PillBtnStyle"), Content = "昨天", Margin = new Thickness(2, 0, 2, 0) };
            btnYest.Click += delegate { ApplyDateFromPopup(DateTime.Today.AddDays(-1).ToString("yyyy-MM-dd")); };
            quickGrid.Children.Add(btnYest);

            _datePopClearBtn = new Button { Style = ResStyle("PillBtnStyle"), Content = "清除", Margin = new Thickness(5, 0, 0, 0) };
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
            UniformGrid wk = new UniformGrid { Columns = 7, Margin = new Thickness(0, 0, 0, 5) };
            string[] days = new string[] { "一", "二", "三", "四", "五", "六", "日" };
            for (int i = 0; i < days.Length; i++)
            {
                TextBlock d = new TextBlock { Text = days[i], FontSize = 11.5, FontWeight = FontWeights.Medium, HorizontalAlignment = HorizontalAlignment.Center };
                d.SetResourceReference(TextBlock.ForegroundProperty, "TextMuted");
                wk.Children.Add(d);
            }
            sp.Children.Add(wk);

            // Circular Days Grid
            _calDaysGrid = new UniformGrid { Columns = 7 };
            sp.Children.Add(_calDaysGrid);

            // Manual YYYY-MM-DD input
            Border sep = new Border { Height = 1, Margin = new Thickness(0, 10, 0, 10) };
            sep.SetResourceReference(Border.BackgroundProperty, "SeparatorColor");
            sp.Children.Add(sep);

            DockPanel man = new DockPanel();
            Button applyBtn = new Button { Style = ResStyle("PrimaryBtnStyle"), Content = "确定", Height = 28, Padding = new Thickness(12, 0, 12, 0), Margin = new Thickness(7, 0, 0, 0) };
            applyBtn.Click += delegate { ApplyManualDateInput(); };
            DockPanel.SetDock(applyBtn, Dock.Right);
            man.Children.Add(applyBtn);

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

            _datePopTitle.Text = field == "CreatedDate" ? "修改添加日期" : "修改完成日期";
            _datePopClearBtn.Visibility = field == "CompletedDate" ? Visibility.Visible : Visibility.Collapsed;
            _dateManualBox.Text = cur;

            RenderCalendarDays();
            _datePopup.PlacementTarget = anchor;
            _datePopup.IsOpen = true;
        }

        private void RenderCalendarDays()
        {
            _calDaysGrid.Children.Clear();
            _calMonthLabel.Text = string.Format("{0}年 {1}月", _calYear, _calMonth);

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
                ShowNotice("日期格式应为 YYYY-MM-DD（例如 " + DateTime.Today.ToString("yyyy-MM-dd") + "）");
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

            _editModalTitle = new TextBlock { Text = "编辑任务", FontSize = 15, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center };
            _editModalTitle.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimary");
            hdr.Children.Add(_editModalTitle);
            sp.Children.Add(hdr);

            sp.Children.Add(MakeFieldLabel("任务内容"));
            _editTitleBox = MakeThemedTextBox();
            sp.Children.Add(WrapInput(_editTitleBox, 0, 12));

            sp.Children.Add(MakeFieldLabel("项目名称"));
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
            leftD.Children.Add(MakeFieldLabel("添加日期"));
            _editCreatedBox = MakeThemedTextBox();
            leftD.Children.Add(WrapInput(_editCreatedBox, 0, 0));
            Grid.SetColumn(leftD, 0);
            dateRow.Children.Add(leftD);

            StackPanel rightD = new StackPanel();
            rightD.Children.Add(MakeFieldLabel("完成日期（留空未完成）"));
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
            Button cancelBtn = new Button { Style = ResStyle("PillBtnStyle"), Content = "取消", Height = 32, Padding = new Thickness(16, 0, 16, 0), Margin = new Thickness(0, 0, 8, 0) };
            cancelBtn.Click += delegate { CloseEditOverlay(); };
            btns.Children.Add(cancelBtn);

            _editSaveBtn = new Button { Style = ResStyle("PrimaryBtnStyle"), Content = "保存", Height = 32, Padding = new Thickness(18, 0, 18, 0) };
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

        // ==================== iOS SETTINGS SHEET OVERLAY ====================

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

            Border card = new Border();
            card.MaxWidth = 396;
            card.Margin = new Thickness(14);
            card.HorizontalAlignment = HorizontalAlignment.Stretch;
            card.VerticalAlignment = VerticalAlignment.Center;
            card.CornerRadius = new CornerRadius(16);
            card.BorderThickness = new Thickness(1);
            card.Padding = new Thickness(15, 13, 15, 13);
            card.SetResourceReference(Border.BackgroundProperty, "BgWindow");
            card.SetResourceReference(Border.BorderBrushProperty, "BorderWindow");
            card.Effect = new DropShadowEffect { BlurRadius = 28, ShadowDepth = 8, Opacity = 0.28, Direction = 270 };

            Grid cardLayout = new Grid();
            cardLayout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Fixed Header
            cardLayout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // Scrollable Body
            cardLayout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Fixed Footer

            // Header
            DockPanel hdr = new DockPanel { Margin = new Thickness(0, 0, 0, 9) };
            Button closeBtn = new Button { Style = ResStyle("IconBtnStyle"), Width = 24, Height = 24, Content = "×", FontSize = 15 };
            closeBtn.Click += delegate { CloseSettingsOverlay(); };
            DockPanel.SetDock(closeBtn, Dock.Right);
            hdr.Children.Add(closeBtn);

            TextBlock title = new TextBlock { Text = "设置", FontSize = 14.5, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center };
            title.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimary");
            hdr.Children.Add(title);
            Grid.SetRow(hdr, 0);
            cardLayout.Children.Add(hdr);

            ScrollViewer sv = new ScrollViewer();
            sv.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            sv.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;

            StackPanel sp = new StackPanel();

            // Section 1: 外观与颜色
            sp.Children.Add(MakeSettingsSectionHeader("外观与颜色"));
            Border colorCard = new Border { CornerRadius = new CornerRadius(12), Padding = new Thickness(12, 9, 12, 6), Margin = new Thickness(0, 0, 0, 10) };
            colorCard.SetResourceReference(Border.BackgroundProperty, "BgSurface");

            StackPanel colorRows = new StackPanel();

            // Row 1: Light / Dark Appearance
            DockPanel appRow = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
            Border themeSeg = new Border { CornerRadius = new CornerRadius(8), Padding = new Thickness(2) };
            themeSeg.SetResourceReference(Border.BackgroundProperty, "BgSegTrack");
            StackPanel themeSegPanel = new StackPanel { Orientation = Orientation.Horizontal };
            _setThemeLightBtn = new Button { Content = "浅色", Style = ResStyle("SegTabBtnStyle"), Padding = new Thickness(12, 2.5, 12, 2.5) };
            _setThemeLightBtn.Click += delegate { SetThemeMode("Light"); };
            _setThemeDarkBtn = new Button { Content = "深色", Style = ResStyle("SegTabBtnStyle"), Padding = new Thickness(12, 2.5, 12, 2.5) };
            _setThemeDarkBtn.Click += delegate { SetThemeMode("Dark"); };
            themeSegPanel.Children.Add(_setThemeLightBtn);
            themeSegPanel.Children.Add(_setThemeDarkBtn);
            themeSeg.Child = themeSegPanel;
            DockPanel.SetDock(themeSeg, Dock.Right);
            appRow.Children.Add(themeSeg);

            TextBlock appLbl = new TextBlock { Text = "外观模式", FontSize = 12.5, FontWeight = FontWeights.Medium, VerticalAlignment = VerticalAlignment.Center };
            appLbl.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimary");
            appRow.Children.Add(appLbl);
            colorRows.Children.Add(appRow);

            Border s1 = new Border { Height = 1, Margin = new Thickness(0, 0, 0, 8) };
            s1.SetResourceReference(Border.BackgroundProperty, "SeparatorColor");
            colorRows.Children.Add(s1);

            // Row 2: Accent Color Swatches
            TextBlock accLbl = new TextBlock { Text = "主题强调色", FontSize = 12, FontWeight = FontWeights.Medium, Margin = new Thickness(0, 0, 0, 6) };
            accLbl.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondary");
            colorRows.Children.Add(accLbl);

            _accentSwatchesPanel = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
            colorRows.Children.Add(_accentSwatchesPanel);

            Border s2 = new Border { Height = 1, Margin = new Thickness(0, 0, 0, 8) };
            s2.SetResourceReference(Border.BackgroundProperty, "SeparatorColor");
            colorRows.Children.Add(s2);

            // Row 3: Background Tint Presets
            TextBlock bgLbl = new TextBlock { Text = "窗口背景色调", FontSize = 12, FontWeight = FontWeights.Medium, Margin = new Thickness(0, 0, 0, 6) };
            bgLbl.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondary");
            colorRows.Children.Add(bgLbl);

            _bgPresetsGrid = new UniformGrid { Columns = 3 };
            colorRows.Children.Add(_bgPresetsGrid);

            colorCard.Child = colorRows;
            sp.Children.Add(colorCard);

            // Section 2: 关闭按钮行为
            sp.Children.Add(MakeSettingsSectionHeader("窗口关闭行为"));
            Border closeCard = new Border { CornerRadius = new CornerRadius(12), Padding = new Thickness(12, 9, 12, 9), Margin = new Thickness(0, 0, 0, 4) };
            closeCard.SetResourceReference(Border.BackgroundProperty, "BgSurface");

            StackPanel closeRows = new StackPanel();
            TextBlock closeLbl = new TextBlock { Text = "点击关闭按钮 (×) 时", FontSize = 12.5, FontWeight = FontWeights.Medium, Margin = new Thickness(0, 0, 0, 7) };
            closeLbl.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimary");
            closeRows.Children.Add(closeLbl);

            Border closeSeg = new Border { CornerRadius = new CornerRadius(9), Padding = new Thickness(2.5), Margin = new Thickness(0, 0, 0, 6) };
            closeSeg.SetResourceReference(Border.BackgroundProperty, "BgSegTrack");
            UniformGrid closeSegGrid = new UniformGrid { Rows = 1, Columns = 3 };

            _setCloseTaskbarBtn = new Button { Content = "最小化任务栏", Style = ResStyle("SegTabBtnStyle"), Padding = new Thickness(4, 3.5, 4, 3.5), FontSize = 11.5 };
            _setCloseTaskbarBtn.Click += delegate { SetCloseBehavior("MinimizeToTaskbar"); };
            _setCloseTrayBtn = new Button { Content = "隐藏到托盘", Style = ResStyle("SegTabBtnStyle"), Padding = new Thickness(4, 3.5, 4, 3.5), FontSize = 11.5 };
            _setCloseTrayBtn.Click += delegate { SetCloseBehavior("MinimizeToTray"); };
            _setCloseExitBtn = new Button { Content = "直接退出", Style = ResStyle("SegTabBtnStyle"), Padding = new Thickness(4, 3.5, 4, 3.5), FontSize = 11.5 };
            _setCloseExitBtn.Click += delegate { SetCloseBehavior("Exit"); };

            closeSegGrid.Children.Add(_setCloseTaskbarBtn);
            closeSegGrid.Children.Add(_setCloseTrayBtn);
            closeSegGrid.Children.Add(_setCloseExitBtn);
            closeSeg.Child = closeSegGrid;
            closeRows.Children.Add(closeSeg);

            _setCloseHintText = new TextBlock { FontSize = 11.5, TextWrapping = TextWrapping.Wrap };
            _setCloseHintText.SetResourceReference(TextBlock.ForegroundProperty, "TextMuted");
            closeRows.Children.Add(_setCloseHintText);

            closeCard.Child = closeRows;
            sp.Children.Add(closeCard);

            sv.Content = sp;
            Grid.SetRow(sv, 1);
            cardLayout.Children.Add(sv);

            // Fixed Footer buttons (Always visible, never clipped!)
            DockPanel foot = new DockPanel { LastChildFill = false, Margin = new Thickness(0, 10, 0, 0) };

            Button resetBtn = new Button { Style = ResStyle("PillBtnStyle"), Content = "恢复默认配色", Height = 29, Padding = new Thickness(11, 0, 11, 0) };
            resetBtn.Click += delegate
            {
                _data.Settings.AccentColor = "Blue";
                _data.Settings.BgPreset = "Default";
                ApplyCurrentColorTheme();
                SaveDataSafe();
                ShowNotice("已恢复默认配色");
            };
            DockPanel.SetDock(resetBtn, Dock.Left);
            foot.Children.Add(resetBtn);

            StackPanel rightBtns = new StackPanel { Orientation = Orientation.Horizontal };
            Button quitBtn = new Button { Style = ResStyle("PillBtnStyle"), Content = "退出程序", Height = 29, Padding = new Thickness(11, 0, 11, 0), Margin = new Thickness(0, 0, 7, 0) };
            quitBtn.SetResourceReference(Button.BackgroundProperty, "DangerSoft");
            quitBtn.SetResourceReference(Button.ForegroundProperty, "DangerBrush");
            quitBtn.FontWeight = FontWeights.Medium;
            quitBtn.Click += delegate { _isForceClosing = true; Close(); };
            rightBtns.Children.Add(quitBtn);

            Button doneBtn = new Button { Style = ResStyle("PrimaryBtnStyle"), Content = "完成", Height = 29, Padding = new Thickness(16, 0, 16, 0) };
            doneBtn.Click += delegate { CloseSettingsOverlay(); };
            rightBtns.Children.Add(doneBtn);

            DockPanel.SetDock(rightBtns, Dock.Right);
            foot.Children.Add(rightBtns);
            Grid.SetRow(foot, 2);
            cardLayout.Children.Add(foot);

            card.Child = cardLayout;
            overlay.Child = card;
            return overlay;
        }

        private TextBlock MakeSettingsSectionHeader(string text)
        {
            TextBlock tb = new TextBlock { Text = text, FontSize = 11.5, FontWeight = FontWeights.SemiBold, Margin = new Thickness(4, 0, 0, 5) };
            tb.SetResourceReference(TextBlock.ForegroundProperty, "TextMuted");
            return tb;
        }

        private void OpenSettingsOverlay()
        {
            if (_isCollapsed) ToggleCollapse();
            _datePopup.IsOpen = false;
            CloseEditOverlay();
            RefreshSettingsUI();
            _settingsOverlay.Visibility = Visibility.Visible;
        }

        private void CloseSettingsOverlay()
        {
            _settingsOverlay.Visibility = Visibility.Collapsed;
        }

        private void RefreshSettingsUI()
        {
            bool dark = IsDark();
            StyleSegTab(_setThemeLightBtn, !dark);
            StyleSegTab(_setThemeDarkBtn, dark);

            // Rebuild accent color circular swatches
            _accentSwatchesPanel.Children.Clear();
            for (int i = 0; i < ThemeManager.AccentPresets.Length; i++)
            {
                AccentPreset p = ThemeManager.AccentPresets[i];
                bool selected = string.Equals(_data.Settings.AccentColor, p.Key, StringComparison.OrdinalIgnoreCase);

                Button sw = new Button();
                sw.Width = 28;
                sw.Height = 28;
                sw.Margin = new Thickness(0, 0, 8, 4);
                sw.Cursor = Cursors.Hand;
                sw.FocusVisualStyle = null;
                sw.ToolTip = p.Label;

                Border ring = new Border();
                ring.Width = 26;
                ring.Height = 26;
                ring.CornerRadius = new CornerRadius(13);
                ring.Background = ThemeManager.BrushFromHex(dark ? p.DarkHex : p.LightHex);
                if (selected)
                {
                    ring.Child = ThemeManager.MakeStaticCheckIcon(13, Brushes.White, 3.0);
                }

                ControlTemplate tpl = new ControlTemplate(typeof(Button));
                tpl.VisualTree = new FrameworkElementFactory(typeof(ContentPresenter));
                sw.Template = tpl;
                sw.Content = ring;

                string capturedKey = p.Key;
                sw.Click += delegate
                {
                    _data.Settings.AccentColor = capturedKey;
                    ApplyCurrentColorTheme();
                    SaveDataSafe();
                };
                _accentSwatchesPanel.Children.Add(sw);
            }

            // Rebuild background tint chips
            _bgPresetsGrid.Children.Clear();
            for (int i = 0; i < ThemeManager.BgPresets.Length; i++)
            {
                BgPresetInfo bg = ThemeManager.BgPresets[i];
                bool selected = string.Equals(_data.Settings.BgPreset, bg.Key, StringComparison.OrdinalIgnoreCase);

                Button btn = new Button();
                btn.Style = ResStyle("PillBtnStyle");
                btn.Height = 30;
                btn.Margin = new Thickness(0, 0, 6, 6);
                btn.Padding = new Thickness(8, 0, 8, 0);
                btn.BorderThickness = new Thickness(selected ? 1.5 : 1);
                btn.SetResourceReference(Button.BorderBrushProperty, selected ? "AccentBrush" : "BorderColor");
                btn.SetResourceReference(Button.BackgroundProperty, selected ? "AccentSoft" : "BgSurface2");

                StackPanel chip = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                Ellipse dot = new Ellipse
                {
                    Width = 12,
                    Height = 12,
                    Fill = ThemeManager.BrushFromHex(dark ? bg.DarkSwatch : bg.LightSwatch),
                    StrokeThickness = 1,
                    Margin = new Thickness(0, 0, 6, 0)
                };
                dot.SetResourceReference(Ellipse.StrokeProperty, "BorderStrong");
                chip.Children.Add(dot);

                TextBlock lbl = new TextBlock { Text = bg.Label, FontSize = 12, VerticalAlignment = VerticalAlignment.Center };
                lbl.SetResourceReference(TextBlock.ForegroundProperty, selected ? "AccentBrush" : "TextPrimary");
                if (selected) lbl.FontWeight = FontWeights.SemiBold;
                chip.Children.Add(lbl);

                btn.Content = chip;
                string capturedBg = bg.Key;
                btn.Click += delegate
                {
                    _data.Settings.BgPreset = capturedBg;
                    ApplyCurrentColorTheme();
                    SaveDataSafe();
                };
                _bgPresetsGrid.Children.Add(btn);
            }

            // Close behavior segmented buttons
            string cb = _data.Settings.CloseBehavior ?? "MinimizeToTaskbar";
            StyleSegTab(_setCloseTaskbarBtn, string.Equals(cb, "MinimizeToTaskbar", StringComparison.OrdinalIgnoreCase));
            StyleSegTab(_setCloseTrayBtn, string.Equals(cb, "MinimizeToTray", StringComparison.OrdinalIgnoreCase));
            StyleSegTab(_setCloseExitBtn, string.Equals(cb, "Exit", StringComparison.OrdinalIgnoreCase));

            if (string.Equals(cb, "MinimizeToTaskbar", StringComparison.OrdinalIgnoreCase))
                _setCloseHintText.Text = "点击 × 缩到任务栏，右键托盘或点「退出程序」可彻底关闭";
            else if (string.Equals(cb, "MinimizeToTray", StringComparison.OrdinalIgnoreCase))
                _setCloseHintText.Text = "点击 × 收到右下角系统托盘，点击托盘图标可随时呼出";
            else
                _setCloseHintText.Text = "点击 × 自动保存待办数据并直接退出程序";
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
                _btnClose.ToolTip = "最小化到任务栏（可在设置中修改）";
            else if (string.Equals(cb, "MinimizeToTray", StringComparison.OrdinalIgnoreCase))
                _btnClose.ToolTip = "隐藏到系统托盘（可在设置中修改）";
            else
                _btnClose.ToolTip = "退出程序";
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
            _editModalTitle.Text = "添加任务";
            _editSaveBtn.Content = "添加";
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
            _editModalTitle.Text = "编辑任务";
            _editSaveBtn.Content = "保存";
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
                _editErrorText.Text = "任务内容不能为空";
                _editErrorText.Visibility = Visibility.Visible;
                return;
            }
            string created = (_editCreatedBox.Text ?? "").Trim();
            if (!DataStore.IsValidDate(created))
            {
                _editErrorText.Text = "添加日期格式应为 YYYY-MM-DD";
                _editErrorText.Visibility = Visibility.Visible;
                return;
            }
            string completed = (_editCompletedBox.Text ?? "").Trim();
            if (!string.IsNullOrEmpty(completed) && !DataStore.IsValidDate(completed))
            {
                _editErrorText.Text = "完成日期格式应为 YYYY-MM-DD，或留空";
                _editErrorText.Visibility = Visibility.Visible;
                return;
            }

            string proj = (_editProjectCombo.Text ?? "").Trim();
            if (string.IsNullOrEmpty(proj)) proj = "未分类";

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
            _isInternalUpdating = true;
            try
            {
                List<string> projects = GetAllProjects();

                _filterProjectCombo.Items.Clear();
                ComboBoxItem allItem = new ComboBoxItem { Content = "全部项目", Tag = "__ALL__" };
                _filterProjectCombo.Items.Add(allItem);

                ComboBoxItem selected = allItem;
                for (int i = 0; i < projects.Count; i++)
                {
                    string p = projects[i];
                    int cnt = 0;
                    for (int j = 0; j < _data.Tasks.Count; j++)
                        if (_data.Tasks[j].Project == p) cnt++;
                    ComboBoxItem item = new ComboBoxItem { Content = string.Format("{0} ({1})", p, cnt), Tag = p };
                    _filterProjectCombo.Items.Add(item);
                    if (_projectFilter == p) selected = item;
                }

                if (selected == allItem) _projectFilter = "__ALL__";
                _filterProjectCombo.SelectedItem = selected;
            }
            finally
            {
                _isInternalUpdating = false;
            }
        }

        private List<TaskItem> SortByCreatedTime(List<TaskItem> source)
        {
            List<TaskItem> list = new List<TaskItem>(source);
            bool asc = _data.Settings.SortAscending;
            list.Sort(delegate(TaskItem a, TaskItem b)
            {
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
                _fullStatsText.Text = string.Format("共 {0} 项 · 已完成 {1} · 未完成 {2}", total, done, active);
            }

            if (_trayIcon != null)
            {
                _trayIcon.Text = string.Format("nbtodo（{0} 项未完成）", active);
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
                    Text = _data.Tasks.Count > 0 ? "✓ 所有待办已完成" : "暂无待办事项",
                    FontSize = 14,
                    FontWeight = FontWeights.SemiBold,
                    HorizontalAlignment = HorizontalAlignment.Center
                };
                t1.SetResourceReference(TextBlock.ForegroundProperty, _data.Tasks.Count > 0 ? "SuccessBrush" : "TextSecondary");
                empty.Children.Add(t1);

                Button goFull = new Button
                {
                    Style = ResStyle("PillBtnStyle"),
                    Content = "去完整模式添加任务",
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

            // Single clean iOS Inset Grouped Card with inset hairline separators
            bool dark = IsDark();
            StackPanel rows = new StackPanel();
            for (int i = 0; i < activeOnly.Count; i++)
            {
                rows.Children.Add(BuildCompactRow(activeOnly[i], dark));
                if (i < activeOnly.Count - 1)
                {
                    rows.Children.Add(CreateInsetSeparator(42));
                }
            }
            _compactListPanel.Children.Add(CreateInsetGroupedCard(rows));
        }

        private Border BuildCompactRow(TaskItem task, bool dark)
        {
            Border row = new Border();
            row.CornerRadius = new CornerRadius(10);
            row.Margin = new Thickness(3, 1, 3, 1);
            row.Padding = new Thickness(9, 9, 9, 9);
            row.Background = Brushes.Transparent;
            row.ToolTip = string.Format("项目：{0}\n添加日期：{1}\n（勾选即自动记录今天为完成日期）", task.Project, task.CreatedDate);
            AttachIosRowHover(row);

            Grid g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(28) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            Button chk = BuildCheckButton(false);
            chk.VerticalAlignment = VerticalAlignment.Top;
            chk.Margin = new Thickness(0, 0.5, 0, 0);
            chk.ToolTip = "勾选标记完成";
            chk.Click += delegate
            {
                task.IsCompleted = true;
                task.CompletedDate = DateTime.Today.ToString("yyyy-MM-dd");
                SaveDataSafe();
                ShowUndo("complete", task, -1, string.Format("已完成「{0}」", task.Title));
                RenderTasks();
            };
            Grid.SetColumn(chk, 0);
            g.Children.Add(chk);

            TextBlock title = new TextBlock();
            title.Text = task.Title;
            title.FontSize = 13;
            title.FontWeight = FontWeights.Normal;
            title.TextWrapping = TextWrapping.Wrap;
            title.VerticalAlignment = VerticalAlignment.Center;
            title.Margin = new Thickness(0, 0, 8, 0);
            title.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimary");
            Grid.SetColumn(title, 1);
            g.Children.Add(title);

            Border tag = BuildProjectPill(task.Project, dark, 78);
            tag.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(tag, 2);
            g.Children.Add(tag);

            row.Child = g;
            return row;
        }

        private void RenderFullTasks()
        {
            _fullListPanel.Children.Clear();
            bool groupByProj = _data.Settings.GroupByProject;

            _colHeaderProjDef.Width = groupByProj ? new GridLength(0) : new GridLength(94);
            _colHeaderProjText.Visibility = groupByProj ? Visibility.Collapsed : Visibility.Visible;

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
                TextBlock t1 = new TextBlock { Text = "暂无匹配的任务", FontSize = 14, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center };
                t1.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondary");
                empty.Children.Add(t1);
                TextBlock t2 = new TextBlock { Text = "点击右上角 + 图标添加新任务，或调整筛选条件", FontSize = 12, Margin = new Thickness(0, 5, 0, 0), HorizontalAlignment = HorizontalAlignment.Center };
                t2.SetResourceReference(TextBlock.ForegroundProperty, "TextMuted");
                empty.Children.Add(t2);
                _fullListPanel.Children.Add(empty);
                return;
            }

            bool dark = IsDark();
            if (!groupByProj)
            {
                StackPanel rows = new StackPanel();
                for (int i = 0; i < filtered.Count; i++)
                {
                    rows.Children.Add(BuildFullRow(filtered[i], true, dark));
                    if (i < filtered.Count - 1) rows.Children.Add(CreateInsetSeparator(42));
                }
                _fullListPanel.Children.Add(CreateInsetGroupedCard(rows));
            }
            else
            {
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
                    grpHdr.Style = ResStyle("IconBtnStyle");
                    grpHdr.HorizontalContentAlignment = HorizontalAlignment.Stretch;
                    grpHdr.Padding = new Thickness(10, 4, 10, 4);
                    grpHdr.Margin = new Thickness(0, gIdx == 0 ? 0 : 12, 0, 4);

                    DockPanel gDock = new DockPanel { LastChildFill = true };
                    TextBlock arrow = new TextBlock { Text = folded ? "▸" : "▾", FontSize = 12, VerticalAlignment = VerticalAlignment.Center };
                    arrow.SetResourceReference(TextBlock.ForegroundProperty, "TextMuted");
                    DockPanel.SetDock(arrow, Dock.Right);
                    gDock.Children.Add(arrow);

                    StackPanel gLeft = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                    Ellipse dot = new Ellipse { Width = 8, Height = 8, Fill = colors.Dot, Margin = new Thickness(0, 0, 7, 0) };
                    gLeft.Children.Add(dot);

                    TextBlock pName = new TextBlock { Text = proj, FontSize = 12.5, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 8, 0) };
                    pName.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondary");
                    gLeft.Children.Add(pName);

                    TextBlock pCount = new TextBlock { Text = string.Format("已完成 {0}/{1}", doneCnt, items.Count), FontSize = 11.5 };
                    pCount.SetResourceReference(TextBlock.ForegroundProperty, "TextMuted");
                    gLeft.Children.Add(pCount);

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
                            rows.Children.Add(BuildFullRow(items[k], false, dark));
                            if (k < items.Count - 1) rows.Children.Add(CreateInsetSeparator(42));
                        }
                        _fullListPanel.Children.Add(CreateInsetGroupedCard(rows));
                    }
                }
            }
        }

        private Border BuildFullRow(TaskItem task, bool showProjCol, bool dark)
        {
            Border row = new Border();
            row.CornerRadius = new CornerRadius(10);
            row.Margin = new Thickness(3, 1, 3, 1);
            row.Padding = new Thickness(9, 9, 9, 9);
            row.Background = Brushes.Transparent;
            AttachIosRowHover(row);

            Grid g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(28) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = showProjCol ? new GridLength(94) : new GridLength(0) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(96) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(96) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(50) });

            // Col 0: Circular iOS Reminders CheckBox
            Button chk = BuildCheckButton(task.IsCompleted);
            chk.ToolTip = task.IsCompleted ? "点击取消完成（清空完成日期）" : "点击标记完成（自动记录今天日期）";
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
            title.ToolTip = "双击编辑任务";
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

            // Col 2: Capsule Project Tag
            if (showProjCol)
            {
                Border pill = BuildProjectPill(task.Project, dark, 86);
                pill.HorizontalAlignment = HorizontalAlignment.Center;
                pill.VerticalAlignment = VerticalAlignment.Center;
                Grid.SetColumn(pill, 2);
                g.Children.Add(pill);
            }

            // Col 3: Created Date
            Button createdBtn = new Button();
            createdBtn.Style = ResStyle("DateChipBtnStyle");
            createdBtn.Content = task.CreatedDate;
            createdBtn.ToolTip = "点击修改添加日期";
            createdBtn.HorizontalAlignment = HorizontalAlignment.Center;
            createdBtn.VerticalAlignment = VerticalAlignment.Center;
            createdBtn.Click += delegate { OpenDatePopup(task, "CreatedDate", createdBtn); };
            Grid.SetColumn(createdBtn, 3);
            g.Children.Add(createdBtn);

            // Col 4: Completed Date
            Button compBtn = new Button();
            compBtn.Style = ResStyle("DateChipBtnStyle");
            compBtn.HorizontalAlignment = HorizontalAlignment.Center;
            compBtn.VerticalAlignment = VerticalAlignment.Center;
            if (!string.IsNullOrEmpty(task.CompletedDate))
            {
                compBtn.Content = task.CompletedDate;
                compBtn.SetResourceReference(Button.ForegroundProperty, "SuccessBrush");
                compBtn.FontWeight = FontWeights.Medium;
                compBtn.ToolTip = "点击修改或清除完成日期";
            }
            else
            {
                compBtn.Content = "—";
                compBtn.SetResourceReference(Button.ForegroundProperty, "TextMuted");
                compBtn.ToolTip = "点击补填完成日期（将自动标记为已完成）";
            }
            compBtn.Click += delegate { OpenDatePopup(task, "CompletedDate", compBtn); };
            Grid.SetColumn(compBtn, 4);
            g.Children.Add(compBtn);

            // Col 5: Actions
            StackPanel actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, Opacity = 0.42 };
            row.MouseEnter += delegate { actions.Opacity = 1.0; };
            row.MouseLeave += delegate { actions.Opacity = 0.42; };

            Button editBtn = new Button { Style = ResStyle("IconBtnStyle"), Width = 23, Height = 23, ToolTip = "编辑任务" };
            editBtn.Content = ThemeManager.MakeStrokeIcon("M 12 20 L 21 20 M 16.5 3.5 L 20.5 7.5 L 7 21 L 3 21 L 3 17 Z", 12, 2.0);
            editBtn.Click += delegate { OpenEditOverlay(task); };
            actions.Children.Add(editBtn);

            Button delBtn = new Button { Style = ResStyle("DangerIconBtnStyle"), Width = 23, Height = 23, Margin = new Thickness(2, 0, 0, 0), ToolTip = "删除任务" };
            delBtn.Content = ThemeManager.MakeStrokeIcon("M 17.5 6.5 L 6.5 17.5 M 6.5 6.5 L 17.5 17.5", 11.5, 2.1);
            delBtn.Click += delegate
            {
                int idx = _data.Tasks.IndexOf(task);
                if (idx >= 0)
                {
                    _data.Tasks.RemoveAt(idx);
                    SaveDataSafe();
                    SyncProjectLists();
                    ShowUndo("delete", task, idx, string.Format("已删除「{0}」", task.Title));
                    RenderTasks();
                }
            };
            actions.Children.Add(delBtn);

            Grid.SetColumn(actions, 5);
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
            CloseEditOverlay();
            CloseSettingsOverlay();
            _data.Settings.Mode = targetMode;
            ApplyModeLayout(IsCompactMode(), true);
            SaveDataSafe();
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

                if (compact)
                {
                    _btnSwitchMode.Content = ThemeManager.MakeStrokeIcon("M 15 3 L 21 3 L 21 9 M 9 21 L 3 21 L 3 15 M 21 3 L 14 10 M 3 21 L 10 14", 12.5, 2.0);
                    _btnSwitchMode.ToolTip = "切换到完整模式";
                }
                else
                {
                    _btnSwitchMode.Content = ThemeManager.MakeStrokeIcon("M 4 14 L 10 14 L 10 20 M 20 10 L 14 10 L 14 4 M 14 10 L 21 3 M 3 21 L 10 14", 12.5, 2.0);
                    _btnSwitchMode.ToolTip = "切换到精简浮窗";
                }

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

                Width = w;
                Height = h;
                _expandedHeight = h;
                Left = l;
                Top = t;

                _bodyContainer.Visibility = Visibility.Visible;
                _headerBorder.CornerRadius = new CornerRadius(WindowRadius - 1, WindowRadius - 1, 0, 0);
                _headerBorder.BorderThickness = new Thickness(0, 0, 0, 1);
                SetResizeThumbsVisible(true);
                UpdateCollapseIcon();
            }
            finally
            {
                _isInternalUpdating = false;
            }

            SyncProjectLists();
            UpdateFilterButtonsVisual();
            RenderTasks();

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

        private void ToggleTopmost()
        {
            Topmost = !Topmost;
            _data.Settings.Topmost = Topmost;
            ApplyThemeToDynamicParts();
            if (_trayTopmostMenu != null) _trayTopmostMenu.Checked = Topmost;
            SaveDataSafe();
            ShowNotice(Topmost ? "已开启悬浮置顶" : "已取消置顶");
        }

        private void ToggleTheme()
        {
            _data.Settings.Theme = IsDark() ? "Light" : "Dark";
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
                _headerBorder.CornerRadius = new CornerRadius(WindowRadius - 1, WindowRadius - 1, 0, 0);
                _headerBorder.BorderThickness = new Thickness(0, 0, 0, 1);
                Height = _expandedHeight > 180 ? _expandedHeight : (IsCompactMode() ? 420 : 560);
                SetResizeThumbsVisible(true);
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
            string tip = string.Format("透明度：{0}%", pct);
            _isInternalUpdating = true;
            try
            {
                if (_compactOpacitySlider != null) { _compactOpacitySlider.Value = pct; _compactOpacitySlider.ToolTip = tip; }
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

            if (dark)
            {
                _btnTheme.Content = ThemeManager.MakeStrokeIcon(
                    "M 12 7 A 5 5 0 1 0 12 17 A 5 5 0 1 0 12 7 Z M 12 1 L 12 3 M 12 21 L 12 23 M 4.22 4.22 L 5.64 5.64 M 18.36 18.36 L 19.78 19.78 M 1 12 L 3 12 M 21 12 L 23 12 M 4.22 19.78 L 5.64 18.36 M 18.36 5.64 L 19.78 4.22",
                    13.5, 2.0);
            }
            else
            {
                _btnTheme.Content = ThemeManager.MakeStrokeIcon(
                    "M 21 12.79 A 9 9 0 1 1 11.21 3 A 7 7 0 0 0 21 12.79 Z",
                    13.5, 2.0);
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
        }

        private void UpdateFilterButtonsVisual()
        {
            StyleSegTab(_tabAll, _statusFilter == "all");
            StyleSegTab(_tabActive, _statusFilter == "active");
            StyleSegTab(_tabDone, _statusFilter == "done");

            if (_data.Settings.GroupByProject)
            {
                _btnGroup.SetResourceReference(Button.BackgroundProperty, "AccentSoft");
                _btnGroup.SetResourceReference(Button.ForegroundProperty, "AccentBrush");
                _btnGroup.FontWeight = FontWeights.SemiBold;
            }
            else
            {
                _btnGroup.SetResourceReference(Button.BackgroundProperty, "BgSurface2");
                _btnGroup.SetResourceReference(Button.ForegroundProperty, "TextPrimary");
                _btnGroup.FontWeight = FontWeights.Normal;
            }

            _btnSort.Content = _data.Settings.SortAscending ? "添加时间 ↑" : "添加时间 ↓";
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
            dlg.Title = "导出 nbtodo 为 CSV 表格";
            dlg.Filter = "CSV 表格文件 (*.csv)|*.csv";
            dlg.FileName = string.Format("nbtodo_{0}.csv", DateTime.Today.ToString("yyyy-MM-dd"));
            dlg.InitialDirectory = System.IO.Path.GetDirectoryName(DataStore.GetDataFilePath());
            if (dlg.ShowDialog(this) == true)
            {
                try
                {
                    List<TaskItem> sorted = SortByCreatedTime(_data.Tasks);
                    DataStore.ExportCsv(dlg.FileName, sorted);
                    ShowNotice(string.Format("已导出 {0} 条任务到 {1}", sorted.Count, System.IO.Path.GetFileName(dlg.FileName)));
                }
                catch (Exception ex)
                {
                    MessageBox.Show("导出失败：" + ex.Message, "nbtodo", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        // ==================== CUSTOM EDGE RESIZING & DRAG ====================

        private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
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
                double minW = IsCompactMode() ? 260 : 580;
                double minH = IsCompactMode() ? 220 : 390;

                if (dx == 1)
                {
                    double nw = Width + e.HorizontalChange;
                    if (nw >= minW) Width = nw;
                }
                else if (dx == -1)
                {
                    double nw = Width - e.HorizontalChange;
                    if (nw >= minW) { Left += e.HorizontalChange; Width = nw; }
                }

                if (dy == 1)
                {
                    double nh = Height + e.VerticalChange;
                    if (nh >= minH) Height = nh;
                }
                else if (dy == -1)
                {
                    double nh = Height - e.VerticalChange;
                    if (nh >= minH) { Top += e.VerticalChange; Height = nh; }
                }
                _expandedHeight = Height;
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
                _trayIcon.Text = "nbtodo";
                try
                {
                    _trayIcon.Icon = Drawing.Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location);
                }
                catch
                {
                    _trayIcon.Icon = Drawing.SystemIcons.Application;
                }

                WinForms.ContextMenuStrip menu = new WinForms.ContextMenuStrip();
                menu.Items.Add("显示 / 隐藏窗口", null, delegate { ToggleShowHideFromTray(); });
                menu.Items.Add("切换精简浮窗 / 完整模式", null, delegate
                {
                    Dispatcher.Invoke(new Action(delegate { RestoreFromTray(); ToggleMode(); }));
                });

                _trayTopmostMenu = new WinForms.ToolStripMenuItem("始终置顶");
                _trayTopmostMenu.Checked = _data.Settings.Topmost;
                _trayTopmostMenu.Click += delegate { Dispatcher.Invoke(new Action(ToggleTopmost)); };
                menu.Items.Add(_trayTopmostMenu);

                menu.Items.Add("切换浅色 / 深色外观", null, delegate { Dispatcher.Invoke(new Action(ToggleTheme)); });
                menu.Items.Add("设置...", null, delegate
                {
                    Dispatcher.Invoke(new Action(delegate { RestoreFromTray(); OpenSettingsOverlay(); }));
                });
                menu.Items.Add(new WinForms.ToolStripSeparator());
                menu.Items.Add("退出程序", null, delegate
                {
                    Dispatcher.Invoke(new Action(delegate { _isForceClosing = true; Close(); }));
                });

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
            ShowInTaskbar = true;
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
