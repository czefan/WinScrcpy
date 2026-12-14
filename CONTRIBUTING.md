# 贡献指南

## 开发环境

1. Windows 10 或 Windows 11（x64）。
2. .NET 10 SDK（用于编译主程序与运行 xUnit 测试）。
3. 普通 .NET 构建直接嵌入仓库中的 [android/ClipboardHelper.jar](android/ClipboardHelper.jar)。仅修改 [android/ClipboardHelper.java](android/ClipboardHelper.java) 时，才需要 JDK 25，以及 `ANDROID_HOME` 下的 Android SDK 平台 `android-37.0` 和 Build Tools `36.0.0`。

## 构建与发布

在项目根目录执行：

```powershell
# 普通构建（输出到 bin\Release\net10.0-windows\WinScrcpy.exe）
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
.\bin\Release\net10.0-windows\WinScrcpy.exe
```

单文件发布产物输出到 `bin\Release\net10.0-windows\win-x64\publish-<类型>\WinScrcpy.exe`（对应 `publish-framework-dependent`、`publish-selfcontained`、`publish-selfcontained-compressed`）：

```powershell
# 框架依赖单文件发布（目标机需安装 .NET 10 Desktop Runtime）
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -Publish

# 自包含单文件发布（不压缩，无需目标机安装 .NET 运行时）
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -Publish -SelfContained

# 压缩的自包含单文件发布（体积更小，启动时需解压）
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -Publish -SelfContained -Compress

# 打包便携发布压缩包（输出到 bin\Release\WinScrcpy-win-x64-selfcontained.zip，内含 WinScrcpy.exe 与 winscrcpy.example.json，MIT 许可全文嵌入 EXE）
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -Publish -SelfContained -Package

# 可选：重新生成 assets\app.ico 与 assets\icon.png
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\generate-icon.ps1 -Force
```

也可直接调用 `dotnet`：

```powershell
dotnet build .\WinScrcpy.csproj -c Release
dotnet publish .\WinScrcpy.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

## 剪贴板辅助程序

修改 [android/ClipboardHelper.java](android/ClipboardHelper.java) 后，运行脚本重新生成 JAR，并将 Java 源码与 JAR 一并提交：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\build-clipboard-helper.ps1
```

加 `-Check` 参数会重新编译并与仓库中的 `android/ClipboardHelper.jar` 比对 SHA-256，CI 也会执行此检查：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\build-clipboard-helper.ps1 -Check
```

## 测试与基线

```powershell
# 构建并运行单元测试
.\build.ps1 -Test

# 直接运行单元测试
dotnet test .\WinScrcpy.sln -c Release

# 运行性能与体积基线脚本（默认先构建并输出到 bin\Release\baseline-report.md，加 -NoBuild 跳过构建）
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\measure-baseline.ps1
```

## 目录结构

```text
WinScrcpy/
├─ android/
│  ├─ ClipboardHelper.java        # 设备端剪贴板读写辅助程序源码
│  └─ ClipboardHelper.jar         # 编译后的 DEX JAR（嵌入主程序）
├─ assets/
│  ├─ app.ico                     # 应用程序图标
│  └─ icon.png                    # README 展示图标
├─ scripts/
│  ├─ build-clipboard-helper.ps1  # 编译与校验 ClipboardHelper.jar
│  ├─ generate-icon.ps1           # 重新生成图标资源
│  └─ measure-baseline.ps1        # 性能与产物体积基线脚本
├─ WinScrcpy.sln                  # 解决方案（应用项目 + 测试项目）
├─ WinScrcpy.csproj               # .NET 10 WinForms 应用项目文件
├─ build.ps1                      # 构建、发布、打包与测试脚本
├─ winscrcpy.example.json         # 配置文件示例
├─ CONTRIBUTING.md                # 贡献指南
├─ README.md                      # 使用说明
├─ LICENSE                        # MIT 开源协议
├─ src/
│  ├─ Program.cs                  # 程序入口与未捕获异常处理
│  ├─ Models.cs                   # 设备信息与通道状态定义
│  ├─ ConfigManager.cs            # JSON 配置读写、原子保存、备份与设备匹配
│  ├─ ProcessRunner.cs            # 查找外部工具与执行子进程
│  ├─ DetachedProcessLauncher.cs  # 独立启动 scrcpy 进程并记录启动日志
│  ├─ AdbScanner.cs               # adb devices 与 mDNS 服务解析归并
│  ├─ AdbClient.cs                # ADB 查询、连接、断开、配对与截屏
│  ├─ ClipboardService.cs         # 剪贴板文本校验与设备端传输
│  ├─ DeviceDiscoveryService.cs   # 设备扫描、无线端口探活与信息补全
│  ├─ ScrcpyLauncher.cs           # scrcpy 参数构造、启动监控与批量投屏结果
│  ├─ TerminalLauncher.cs         # Windows Terminal / PowerShell 启动与脚本构造
│  ├─ QrEncoder.cs                # QR 码矩阵生成与位图渲染
│  ├─ UiTheme.cs                  # PerMonitorV2 DPI 换算、窗口图标与自绘控件
│  ├─ DeviceListView.cs           # 设备列表布局、增量刷新与行内操作
│  ├─ MainForm.cs                 # 主窗口界面与交互
│  ├─ PairDialog.cs               # 无线调试配对对话框（扫码 / 配对码）
│  ├─ ManualConnectDialog.cs      # 手动 IP:Port 直连对话框
│  ├─ SavedEndpointsDialog.cs     # 常用无线地址与别名管理对话框
│  └─ AboutDialog.cs              # 关于 WinScrcpy 对话框
└─ tests/
   └─ WinScrcpy.Tests/            # xUnit 单元测试（含界面与预览测试）
```
