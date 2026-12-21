# FluentAppTemplate

一个开箱即用的 **WinUI 3 (Fluent Design) 桌面程序模板**，UI 框架取自微软官方 **WinUI Gallery**，已内置：

- **Gallery 框架**：`TitleBar`（返回 / 侧栏折叠 / 标题 / 图标）+ `NavigationView` 侧栏 + `Frame` 页面导航 + Mica 背景
- **三个页面**：主页（欢迎/说明）、演示页（自写示例：输入/按钮/开关/信息条）、设置页（Gallery 风格 SettingsCard：主题 / 导航位置 / 语言 / 关于）
- 多语言（9 种语言，运行时切换、实时刷新界面）
- 主题切换（跟随系统 / 浅色 / 深色，含标题栏按钮颜色同步）+ 导航位置切换（左侧 / 顶部）
- GitHub Actions 自动打包（**仅在推送 `v*` 标签时**打包并发布 Release）
- Inno Setup 多语言安装包（9 种安装向导语言）

> 说明：原版 WinUI Gallery 依赖 SourceGenerator、ControlInfoDataSource、ColorCode/Win2D 等演示设施，且需 net10 SDK。本模板**保留其 UI 框架外观与交互**，内核精简为 net8 + WinAppSDK 1.8，去掉全部演示依赖，便于直接编译与复用。

## 目录结构

```
FluentAppTemplate/
├── FluentAppTemplate.csproj        # 工程：unpackaged WinUI 3（net8 + WinAppSDK 1.8 + Toolkit 卡片控件）
├── Program.cs                      # 入口：COM 初始化 + Application.Start
├── App.xaml/.cs                    # 注册本地化服务、全局异常处理、崩溃日志、暴露 MainWindow
├── MainWindow.xaml/.cs             # Gallery 框架：TitleBar + NavigationView + Frame
├── Pages/
│   ├── HomePage.xaml/.cs           # 主页：欢迎与模板说明
│   ├── DemoPage.xaml/.cs           # 演示页：文本框/按钮/开关/InfoBar（新增页面范例）
│   └── SettingsPage.xaml/.cs       # 设置页：主题/导航位置/语言/关于
├── app.manifest                    # DPI 感知声明
├── Models/AppSettings.cs           # 设置持久化（JSON，存 LocalAppData；主题/语言/导航位置）
├── Services/
│   ├── LocalizationService.cs      # 多语言核心（扫描 lang/*.ts + 实时切换）
│   └── TitleBarHelper.cs           # 标题栏三键颜色跟随主题
├── Assets/app.ico                  # 程序图标
├── lang/
│   ├── _build_ts.py                # 词条生成脚本（改词条后运行）
│   └── *.ts                        # 9 种语言词条（随程序发布到输出目录）
├── installer/
│   ├── FluentAppTemplate.iss       # Inno Setup 打包脚本
│   └── Languages/*.isl             # 简中/繁中安装向导语言包
└── .github/workflows/build-installer.yml  # 自动打包 + 发布 Release
```

## 添加一个新页面

1. 在 `Pages/` 下新建 `XxxPage.xaml` + `.cs`（可复制 `DemoPage` 改 `x:Class`）。
2. 在 `MainWindow.xaml` 的 `NavigationView.MenuItems` 加一个 `NavigationViewItem`（设置 `Tag`/`Content`/图标）。
3. 在 `MainWindow.xaml.cs` 的 `OnNavigationViewSelectionChanged` 里加一个 `else if (item == XxxItem) rootFrame.Navigate(typeof(XxxPage));`。
4. 在 `MainWindow.ApplyLocalizationToUI()` 里给新项的 Content 加 `Loc.Get(...)`，并在 `lang/_build_ts.py` 增加对应词条后重新生成 `.ts`。


## 本地编译

在本机 WorkBuddy 环境中，dotnet 需要显式环境变量（避免 NuGet 路径为空）：

```bash
export APPDATA='C:\Users\TRSEIMC\AppData\Roaming' LOCALAPPDATA='C:\Users\TRSEIMC\AppData\Local' PROGRAMDATA='C:\ProgramData' PROGRAMFILES='C:\Program Files' ProgramFilesX86='C:\Program Files (x86)' CommonProgramFiles='C:\Program Files\Common Files'
dotnet build FluentAppTemplate.csproj -p:Platform=x64
```

> 遇到输出文件被占用（`MSB3026`），直接结束占用进程后用原目录重编，**不要改输出/中间目录**（改中间目录会导致 XAML 生成代码重复定义）。

## 复用步骤（改成自己的项目）

1. 复制整个文件夹到新目录。
2. 全局替换项目名 `FluentAppTemplate` 为你的项目名，同步修改：
   - `.csproj` 的 `RootNamespace` / `AssemblyName` / `StartupObject` / `ApplicationIcon`
   - `Program.cs` 的 AppUserModelID
   - `installer/*.iss` 的 `MyAppName` / `MyAppExeName` / `MyAppId`（换新 GUID）/ `DefaultDirName` / `OutputBaseFilename`
   - `.github/workflows/build-installer.yml` 中的 `dotnet build`、`OutputBaseFilename` 路径、`artifact` 名
   - 各 `.xaml` / `.cs` 中的 `x:Class` 与 namespace
3. 换掉 `Assets/app.ico`（程序图标）。
4. 改词条：`lang/_build_ts.py` 用 `add('中文原文', en_US='...', ...)` 增减词条，然后运行 `python lang/_build_ts.py` 重新生成 9 个 `.ts`。
5. 界面里取文本：
   - XAML：`Text="{x:Bind Loc.Get('词条key'), Mode=OneWay}"`（`Mode=OneWay` 才会随语言实时刷新）
   - 代码：`L10n.Get("词条key")`、`L10n.Fmt("你好，{0}！", name)`
   - **注意**：由代码设置的文本（如 ComboBoxItem 的 Content）不走 x:Bind，要在 `LanguageChanged` 事件里手动刷新（设置页 `ReloadThemeText()` 已示范）；窗口层文本在 `MainWindow.ApplyLocalizationToUI()` 刷新。
6. 提交代码，按术语规则推版本：只说「推送」= 推代码；说「推送版本/推送构建」= 推代码 + 建 tag + 推 tag。

## 自动打包说明

- 触发器只有两个：推送 `v*` 标签、手动 `workflow_dispatch`。**普通提交不打包**，也不会有 bot 回写版本号（本模板没有 `.version.json`）。
- 推 `v1.2.3` → 版本号取 `1.2.3`，安装包名为 `FluentAppTemplate_Setup_1.2.3.exe`，并发布同名 Release。
- Release 更新说明优先取仓库内的 `.github/release-notes/<tag>.md`（如 `.github/release-notes/v1.2.3.md`），其次取附注标签的标签说明（`git tag -a v1.2.3 -m "更新说明"`）；两者都没有时回退为 GitHub 自动生成的变更说明。自定义说明末尾会自动附加从上一个标签到当前标签的 Full Changelog 对比链接。
- tag 所指向的提交 message **不要**含 `[skip ci]`，否则 GitHub 会跳过整个 workflow。
- Windows runner 预装 Inno Setup 6；如需中文安装向导，保留 `installer/Languages/*.isl`。
- 手动触发会按最新 tag 递增版本并创建新 tag；推该 tag 会再次触发一次打包（这是设计如此）。

## 关键设计要点（来自实战）

- **unpackaged 正确组合**：`WindowsAppSDKSelfContained=true` + `SelfContained=true`（.NET 运行时自包含，安装包内置依赖，目标机器无需预装 .NET），不要开 `WindowsAppSdkBootstrapInitialize`，否则启动即退（exit 0x7F）。
- **XAML 属性初值**：可能抛异常的初值放 code-behind；`App` 挂 `UnhandledException` 写日志到 `%TEMP%\FluentAppTemplate_crash.log`，便于定位启动崩溃。
- **主题切换**：设 `RootGrid.RequestedTheme` 后要显式调 `TitleBarHelper.ApplySystemThemeToCaptionButtons`（`ActualTheme` 没变时不会触发事件）。
- **多语言**：翻译文件是 Qt `.ts` 格式，由 `LocalizationService` 自己解析，不依赖 Qt；缺省语言回退中文原文；语言代码用下划线（`zh_CN`），系统语言自动按前缀匹配。
- **Git 目录**：git 仓库必须在项目根目录初始化，任何 git 操作都用 `git -C <项目根>`，不要在会话根目录跑裸命令。
