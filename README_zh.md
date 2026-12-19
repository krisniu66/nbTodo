<div align="center">

<h1>nbTodo</h1>

<p><strong>极简、零依赖、iOS 风格的 Windows 桌面待办悬浮窗</strong></p>

<p><a href="README.md">English</a> · <strong>简体中文</strong></p>

<p>
  <img src="https://img.shields.io/badge/Platform-Windows%2010%20%2F%2011-007AFF?style=flat-square" alt="Platform" />
  <img src="https://img.shields.io/badge/Tech-WPF%20%2F%20.NET%204.x-5856D6?style=flat-square" alt="Tech" />
  <img src="https://img.shields.io/badge/Size-~270%20KB%20%E5%8D%95%E6%96%87%E4%BB%B6-34C759?style=flat-square" alt="Size" />
  <img src="https://img.shields.io/badge/i18n-EN%20%7C%20%E4%B8%AD%E6%96%87-AF52DE?style=flat-square" alt="双语支持" />
  <img src="https://img.shields.io/badge/Dependencies-Zero-FF9500?style=flat-square" alt="零依赖" />
  <a href="LICENSE">
    <img src="https://img.shields.io/badge/License-MIT-00C7BE?style=flat-square" alt="MIT License" />
  </a>
  <a href="https://github.com/krisniu66/nbTodo/issues">
    <img src="https://img.shields.io/badge/Feedback-%E6%AC%A2%E8%BF%8E%E6%8F%90%20Issue-FF2D55?style=flat-square" alt="欢迎提 Issue" />
  </a>
</p>

<p>
  <a href="#-界面预览">界面预览</a> ·
  <a href="#-核心特性">核心特性</a> ·
  <a href="#-快捷操作">快捷操作</a> ·
  <a href="#-快速开始与编译">快速编译</a> ·
  <a href="#-反馈与参与贡献">反馈与贡献</a>
</p>

</div>

---

## ✨ 为什么做 nbTodo？

市面上大多数桌面待办工具要么是动辄 200 MB 的 Electron 套壳软件、充斥着广告与强制登录，要么把创建日期和完成日期锁死，补录或回溯任务记录时极不方便；而直接用 Excel 虽然可控，但勾选框与静态时间戳自动化维护起来又很繁琐。

**nbTodo** 只做一件安静不打扰的事：基于 Windows 自带 `.NET Framework 4.x` WPF 直接编译的 **~270 KB 单文件原生桌面程序**。无需安装、无需联网登录、零第三方依赖，提供 Apple iOS 风格的双模式悬浮窗体验、中英文实时切换、纯本地 JSON 存储与一键导出 Excel 兼容 CSV。

---

## 🖼 界面预览

<table>
  <tr>
    <td align="center" width="50%">
      <img src="docs/screenshots/full-dark.png" alt="完整模式 - 深色" width="100%" /><br />
      <sub><b>完整模式（深色）</b> · 类 Excel 交互式表头筛选排序与项目分组卡片</sub>
    </td>
    <td align="center" width="50%">
      <img src="docs/screenshots/full-light.png" alt="完整模式 - 浅色" width="100%" /><br />
      <sub><b>完整模式（浅色）</b> · iOS 嵌入式分组卡片与圆形勾选框</sub>
    </td>
  </tr>
  <tr>
    <td align="center" width="50%">
      <img src="docs/screenshots/compact-dark.png" alt="精简悬浮模式" width="66%" /><br />
      <sub><b>精简悬浮模式</b> · 自动隐藏任务栏图标、折叠分组与一键防误触锁定</sub>
    </td>
    <td align="center" width="50%">
      <img src="docs/screenshots/settings-dark.png" alt="iOS 风格设置面板" width="100%" /><br />
      <sub><b>iOS 风格设置</b> · 跟随系统深浅色、中英文实时切换、配色预设与开机自启</sub>
    </td>
  </tr>
</table>

---

## 🚀 核心特性

### 1. 双模式无闪烁丝滑切换
* **精简模式（桌面悬浮窗）**：
  * 自动隐藏 Windows 底部任务栏图标，安静悬浮于桌面角落；
  * 顶部仅保留 4 个纯图标按钮（`展开完整模式` / `锁定` / `置顶` / `折叠`），零底部杂项干扰；
  * **仅展示未完成任务**，按项目名称分组并支持点击折叠；勾选即自动记录今天为完成日期并隐藏（附 4 秒撤销条）；
  * **一键防误触锁定（`🔓 / 🔒`）**：锁定后禁止拖动、缩放、勾选与按钮误触，同时保留滚轮浏览列表。
* **完整模式（全量管理视图）**：
  * 采用 Win32 `SetWindowPos` 原子化单帧重定位与缩放，彻底消除精简/完整切换闪烁；
  * 两种模式独立记忆窗口位置与尺寸，支持八向边缘自由拖拽缩放。

### 2. 类 Excel 表头筛选与排序
* **勾选列头（`○ ⌄`）**：点击即可筛选「全部 / 仅未完成 / 仅已完成」；
* **项目列头（`项目 / 任务 ⌄`）**：带色点标识与数量统计的项目下拉筛选；
* **日期列头（`添加日期 ↑` / `完成日期`）**：点击切换按添加日期或完成日期排序（默认早期在上，已完成任务**不强制置底**）；
* 顶部集成搜索框与圆形 `+` 添加弹窗（`Ctrl + N`），存在筛选条件时底部自动显示「重置筛选」。

### 3. 自动记录且可自由修改的日期
* 添加任务自动记录添加日期，勾选自动记录完成日期（取消勾选则清空）；
* 点击任意日期弹出 iOS 风格圆形日历选择器，支持 `今天` / `昨天` / `清除` 快捷操作与 `YYYY-MM-DD` 手动输入；
* 双击任意任务标题（或点击 `✎`）即可在一个面板中编辑内容、所属项目与两个日期。

### 4. Apple HIG 视觉打磨、双语支持与系统集成（`⚙`）
* **外观模式**：支持 `浅色`、`深色`、`自动`（实时跟随 Windows 系统深浅主题）；
* **色彩定制**：内置 7 种 iOS 系统强调色与 6 套自适应窗口背景色调；
* **中英双语（`EN` | `中文`）**：默认英文界面，可在设置页一键免重启实时切换 **English / 简体中文**（含系统托盘菜单与 CSV 导出表头）；
* **系统集成**：免管理员权限开启开机自启（`HKCU\...\Run`）、自定义关闭按钮行为（`最小化到任务栏` / `隐藏到托盘` / `直接退出`）、45%–100% 窗口透明度调节与单实例防重复唤醒。

### 5. 纯本地存储与 Excel 兼容
* 数据以人类可读 UTF-8 格式原子写入程序同目录的 `todos.json`，每次保存自动更新 `.bak` 备份；
* 一键导出带 UTF-8 BOM 的 `.csv` 表格，用 Microsoft Excel 或 WPS 打开无中文乱码。

---

## ⌨️ 快捷操作

| 操作 | 效果 |
| :--- | :--- |
| `Ctrl + N` | 在完整模式下快速打开添加任务弹窗 |
| 双击顶部标题栏 | 折叠为细长标题条 / 展开恢复 |
| 双击任意任务 | 打开编辑任务面板 |
| 单击任意日期 | 打开日历弹窗修改或清除日期 |
| 单击列标题 | 按状态、项目筛选，或切换日期排序 |
| 精简模式点击 `🔓 / 🔒` | 切换防误触锁定状态 |
| `Esc` | 关闭当前日历、编辑面板或设置窗口 |

---

## 🛠 快速开始与编译

**无需安装 Visual Studio、无需 .NET SDK、无需任何 NuGet 依赖包。**

在 Windows 10 / 11 上直接克隆仓库，使用系统内置的 .NET 编译器 1 秒即可生成独立可执行文件：

```powershell
git clone https://github.com/krisniu66/nbTodo.git
cd nbTodo
powershell -ExecutionPolicy Bypass -File .\src\build.ps1
```

脚本会自动生成多分辨率程序图标，并在项目根目录输出 `nbTodo.exe`。双击即可运行，首次使用会在同目录自动创建 `todos.json`。

<details>
<summary>📂 项目结构（仅 5 个纯 C# 源码文件）</summary>

```text
nbTodo/
├── src/
│   ├── Program.cs          # 程序入口与单实例防重复唤醒
│   ├── L10n.cs             # 轻量内置中英文双语本地化模块
│   ├── Models.cs           # 数据模型、原子 JSON 读写、CSV 导出与开机自启管理
│   ├── ThemeManager.cs     # iOS HIG 配色体系、系统深浅监听与自定义 WPF 控件样式
│   ├── MainWindow.cs       # 双模式主窗口、类 Excel 列筛选、圆形日历与设置面板
│   ├── app.manifest        # 高分屏 DPI 适配清单
│   └── build.ps1           # 生成多分辨率图标并调用 csc.exe 编译单文件 nbTodo.exe
├── docs/screenshots/       # 界面演示截图
├── .github/ISSUE_TEMPLATE/ # Issue 反馈模板
├── LICENSE                 # MIT 开源协议
├── README.md               # 英文主说明文档
└── README_zh.md            # 中文说明文档
```

</details>

---

## 💬 反馈与参与贡献

**nbTodo 围绕日常高频桌面使用场景持续打磨，你的每一条建议都会直接影响它的进化！**

* 🐛 **遇到 Bug 或高分屏 / 多屏适配问题？** → [提交 Bug 报告](https://github.com/krisniu66/nbTodo/issues/new?template=bug_report.md)
* 💡 **有新想法或交互细节挑刺？** → [提交功能建议](https://github.com/krisniu66/nbTodo/issues/new?template=feature_request.md) — 哪怕只是一个图标间距或小交互灵感也非常欢迎！
* 🔧 **想直接贡献代码？** 整个项目只有 5 个零依赖 C# 文件，执行 `.\src\build.ps1` 1 秒即可编译验证，随时欢迎 Fork 与 PR。

如果 **nbTodo** 让你的桌面更清爽了一点，欢迎点个 **⭐ Star** 支持一下！
