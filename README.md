<div align="center">

<h1>nbTodo</h1>

<p><strong>一款极简、零依赖、原生 iOS 风格的 Windows 桌面待办悬浮窗</strong></p>

<p>
  <img src="https://img.shields.io/badge/Platform-Windows%2010%20%2F%2011-007AFF?style=flat-square" alt="Platform" />
  <img src="https://img.shields.io/badge/Tech-WPF%20%2F%20.NET%204.x-5856D6?style=flat-square" alt="Tech" />
  <img src="https://img.shields.io/badge/Size-~260%20KB%20单文件-34C759?style=flat-square" alt="Size" />
  <img src="https://img.shields.io/badge/Dependencies-0%20第三方依赖-FF9500?style=flat-square" alt="Zero Dependencies" />
  <a href="LICENSE">
    <img src="https://img.shields.io/badge/License-MIT-00C7BE?style=flat-square" alt="MIT License" />
  </a>
  <a href="https://github.com/krisniu66/nbTodo/issues">
    <img src="https://img.shields.io/badge/Feedback-欢迎提%20Issue-FF2D55?style=flat-square" alt="Issues Welcome" />
  </a>
</p>

<p>
  <a href="#-界面预览">界面预览</a> ·
  <a href="#-核心特性">核心特性</a> ·
  <a href="#-快速开始与编译">快速开始</a> ·
  <a href="#-路线图与想法征集">路线图</a> ·
  <a href="#-欢迎提-issue--参与共建">欢迎提建议</a>
</p>

</div>

---

## ✨ 为什么做 nbTodo？

平时在电脑上办公，只想安静地挂一张桌面待办浮窗：
- 不想为了记几条任务装一个几百 MB、动辄弹广告和会员弹窗的 Electron 大软件；
- 用 Excel 记待办又很难顺手实现「勾选自动记完成日期 + 随时手动改日期」；
- 现成待办 App 大多不支持手动修改创建/完成日期，或者桌面挂件按钮杂乱容易误触。

于是诞生了 **nbTodo** —— 基于 Windows 自带 `.NET Framework 4.x` WPF 打造的 **~260 KB 单文件原生小工具**。无需登录、无需联网、零外部依赖，数据纯本地 JSON 存放，还能随时一键导出 Excel 无乱码的 CSV。

---

## 🖼 界面预览

<table>
  <tr>
    <td align="center" width="50%">
      <img src="docs/screenshots/full-dark.png" alt="完整模式 - 深色" width="100%" /><br />
      <sub><b>完整模式（深色）</b> · 类 Excel 交互式表头筛选与排序</sub>
    </td>
    <td align="center" width="50%">
      <img src="docs/screenshots/full-light.png" alt="完整模式 - 浅色" width="100%" /><br />
      <sub><b>完整模式（浅色）</b> · iOS 分组卡片与圆形勾选框</sub>
    </td>
  </tr>
  <tr>
    <td align="center" width="50%">
      <img src="docs/screenshots/compact-dark.png" alt="精简浮窗模式" width="66%" /><br />
      <sub><b>精简浮窗模式</b> · 无任务栏占位、可折叠分组、一键锁定防误触</sub>
    </td>
    <td align="center" width="50%">
      <img src="docs/screenshots/settings-dark.png" alt="iOS 风格设置面板" width="100%" /><br />
      <sub><b>iOS 风格设置面板</b> · 外观跟随系统、多色板、开机自启</sub>
    </td>
  </tr>
</table>

---

## 🚀 核心特性

### 1. 双模式零闪烁切换
* **精简模式（桌面浮窗）**：
  * 隐藏 Windows 底部任务栏图标，仅作为纯粹的桌面悬浮组件存在；
  * 极简 4 图标顶栏（`展开完整模式` / `锁定防误触` / `置顶` / `折叠`），无多余底栏干扰；
  * 仅显示**未完成任务**，按项目可折叠分组，勾选完成即自动记录当天日期并隐去（底部 4 秒可撤销防误点）；
  * 支持**一键锁定防误触**：锁定时禁止拖动、禁止缩放、禁止误点勾选，同时仍支持滚轮浏览列表。
* **完整模式（管理视图）**：
  * 采用 Win32 原子 `SetWindowPos` 实现双模式位置与尺寸的一帧同步切换，告别闪跳；
  * 各自独立记忆精简模式与完整模式的窗口位置和大小，支持四边自由拖拽缩放。

### 2. 类 Excel 交互式列头（零冗余工具栏）
* **状态列头 (`○ ⌄`)**：点击直接下拉筛选「全部状态 / 仅未完成 / 仅已完成」；
* **项目列头 (`项目 / 任务 ⌄`)**：点击按项目筛选，选中后列头自动高亮；
* **日期列头 (`添加日期 ↑` / `完成日期`)**：点击即可切换排序字段与正序/倒序，默认**早期在上、已完成不置底**，勾选时原地打勾不跳行；
* 顶栏集成实时搜索框与圆形 `+` 添加按钮（快捷键 `Ctrl + N`），有筛选生效时底栏自动出现一键「重置筛选」。

### 3. 自动记录日期 + 随时手动修改
* 添加任务自动填入当天为添加日期；勾选自动记录当天为完成日期、取消勾选自动清空；
* 点击列表中的任意日期，弹出 iOS 圆形日历支持点选、快捷「今天 / 昨天 / 清除」或手输 `YYYY-MM-DD`；
* 双击任务标题或点击 `✎` 可快速编辑任务内容、所属项目与双日期。

### 4. 原生 iOS 视觉体验与个性化设置（`⚙`）
* **外观模式**：支持 `浅色` / `深色` / `自动（跟随 Windows 系统主题实时联动）`；
* **个性配色**：内置 **7 种 iOS 系统强调色** + **6 种浅深自适应背景色调**；
* **系统集成**：支持 **开机自动启动**（标准 `HKCU\...\Run` 无需管理员权限）、自定义关闭按钮 (`×`) 行为（最小化到任务栏 / 隐藏到托盘 / 直接退出）、45%–100% 透明度调节、单实例防多开唤醒。

### 5. 数据安全可控
* 所有待办与配置实时原子写入同目录 `todos.json`（纯 UTF-8 可读中文，自动保留 `.bak` 备份）；
* 一键导出带 UTF-8 BOM 的 `.csv` 表格，Microsoft Excel / WPS 直接打开零乱码。

---

## ⌨️ 常用操作

| 操作 | 效果 |
| :--- | :--- |
| `Ctrl + N` | 完整模式下快速弹窗添加任务 |
| 双击顶部标题栏 | 快速折叠为标题细条 / 展开恢复 |
| 双击任务标题 | 打开任务编辑弹窗 |
| 点击任意日期 | 打开圆形日历快速修改或清除日期 |
| 点击列头 `○ ⌄` / `项目 ⌄` / `日期` | 像 Excel 一样就地筛选或切换排序 |
| 精简模式点击 `🔓 / 🔒` | 开启或解除防误触锁定 |
| `Esc` | 关闭当前弹出的日历、编辑或设置面板 |

---

## 🛠 快速开始与本地编译

**零环境配置，无需安装 Visual Studio、.NET SDK 或任何 NuGet 依赖。**

只要是 Windows 10 / 11，克隆仓库后运行一行命令即可在 1 秒内生成图标并编译出单文件 `nbTodo.exe`：

```powershell
git clone https://github.com/krisniu66/nbTodo.git
cd nbTodo
powershell -ExecutionPolicy Bypass -File .\src\build.ps1
```

编译完成后双击根目录生成的 `nbTodo.exe` 即可运行（数据文件 `todos.json` 会自动创建在同目录）。

<details>
<summary>📂 查看项目源码结构（仅 4 个 C# 源文件）</summary>

```text
nbTodo/
├── src/
│   ├── Program.cs          # 程序入口与单实例唤醒
│   ├── Models.cs           # 数据模型、原子 JSON 持久化、CSV 导出与开机自启管理
│   ├── ThemeManager.cs     # iOS HIG 主题引擎、系统深浅联动与自定义控件模板
│   ├── MainWindow.cs       # 双模式主窗口、Excel 表头筛选排序、日历与设置面板
│   ├── app.manifest        # 高 DPI 清晰渲染清单
│   └── build.ps1           # 一键绘制多分辨率图标并调用系统 csc.exe 编译
├── docs/screenshots/       # README 展示截图
├── .github/ISSUE_TEMPLATE/ # Issue 反馈模板
├── .gitignore
└── README.md
```

</details>

---

## 🗺 路线图与想法征集

我们希望 `nbTodo` 始终保持**轻量、克制、零负担**，以下方向正在评估中，欢迎在 Issue 里投票或说说你的使用场景：

- [ ] 全局快捷键一键呼出 / 隐藏悬浮窗（如 `Alt + Space`）
- [ ] 任务备注 / 截止提醒（可选保持极简不打扰）
- [ ] 自定义数据文件目录（方便配合 OneDrive / 坚果云多电脑同步）
- [ ] 导出 / 导入 JSON 备份与批量清理已完成任务
- [ ] 发布 GitHub Releases 预编译单文件版本

---

## 💬 欢迎提 Issue & 参与共建

**这个项目正处于持续打磨期，每一条真实的使用反馈都非常宝贵！**

* 🐛 **发现 Bug 或高分屏/多屏显示别扭？** → [提交 Bug 反馈](https://github.com/krisniu66/nbTodo/issues/new?template=bug_report.md)
* 💡 **有更顺手的交互点子或 UI 吐槽？** → [提交功能建议 / 讨论](https://github.com/krisniu66/nbTodo/issues/new?template=feature_request.md)（哪怕只是觉得某个按钮位置别扭，也欢迎直接截图丢过来！）
* 🔧 **想直接动手改代码？** 整个项目只有 4 个原生 C# 文件、零依赖，Fork 后运行 `.\src\build.ps1` 1 秒即可编译调试，非常欢迎提交 Pull Request！

如果 `nbTodo` 让你的桌面清爽了一点，欢迎顺手点个 **⭐ Star** 支持一下！
