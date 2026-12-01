# 开发与验证

## 开发环境

当前项目使用 C#、Windows Forms 和 Win32，目标为 Windows x64 / .NET Framework 4.8。默认 2D 模式使用 GDI+，可用 `--3d` 启动 OpenGL 预览。3D 着色器使用 GLSL 1.20，需要支持 OpenGL 2.1。

`build.ps1` 调用系统路径下的编译器：

```text
%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
```

当前构建不需要 Conda、Python、npm 或额外 NuGet 包。若后续单独增加 Python 素材处理工具，再按项目约定配置 Python 3.12 环境。

本项目是个人兴趣项目，当前按项目所有者已确认的约定直接使用 `master`，可以提交和推送。此约定仅适用于本项目。

项目文档、开发计划和进度仅维护在本仓库，不写入共用 kb-ai。

## 构建

在仓库根目录运行：

```powershell
.\build.ps1
```

产物为 `build/TurtleIsle.exe`。脚本复制四个 3D 运行资源到 `build/assets/`，并使用 `assets/app.ico` 作为 exe 图标。

构建前关闭正在使用同一路径 exe 的旧实例，避免文件锁导致编译失败。编译失败、资源缺失或无法创建输出目录时，脚本会报错。

## 验证输出位置

测试、截图和临时文件统一放在源码目录之外。

以下命令均在仓库根目录运行，显式指定测试输出位置：

```powershell
$appExe = Join-Path (Get-Location).Path 'build\TurtleIsle.exe'
$testRoot = Join-Path (Split-Path -Parent (Get-Location).Path) 'turtle-desktop-work\verification'
New-Item -ItemType Directory -Path $testRoot -Force | Out-Null
```

## 行为逻辑自检

```powershell
$logicFile = Join-Path $testRoot 'logic.txt'
Start-Process -FilePath $appExe -ArgumentList @('--self-test', ('"{0}"' -f $logicFile)) -WindowStyle Hidden -Wait
Get-Content -LiteralPath $logicFile
```

检查覆盖随机初始活动、缩头和悬停恢复、鼠标速度过期、暂停、活动指令、转身发力顺序、食物和涟漪上限、过期回收、活动范围和窗口位置修正。

当前自检会捕获异常并写入报告，**不能只看进程退出码判断通过**。报告必须没有 `FAIL`，且最后一行为 `PASS all logic checks`。其中“十分钟模拟”是累计推进 600 秒的逻辑时间，不是十分钟真实运行的内存耐久测试。

## 渲染采样

```powershell
$renderRoot = Join-Path $testRoot 'render-2d'
Start-Process -FilePath $appExe -ArgumentList @('--verify', ('"{0}"' -f $renderRoot)) -WindowStyle Hidden -Wait
Get-Content -LiteralPath (Join-Path $renderRoot 'render-report.txt')
```

程序约运行 15 秒，切换观景和透明桌面模式，采集缩头、投喂、场景和窗口截图。2D 采样检查两种窗口模式下点击投喂的位置映射，报告最后一行为 `PASS render sample completed`。要采样 3D 渲染，在 `--verify` 前加 `--3d` 并另选输出目录。3D 报告另含渲染设备、三角形数量和 OpenGL 错误码。

窗口截图会采集屏幕上的窗口区域；透明区域可能包含后方其它窗口内容。原始截图和报告留在本机工作区，分享前先检查内容。

右键设置子菜单、尺寸调整、窗口移动、多屏、高 DPI、实际帧率、长时间运行和动画观感仍需另外检查。缩放检查适用于 3D 模式。

## 运行包清单

2D 运行包包含 `TurtleIsle.exe` 和 `使用说明.txt`。分发 3D 预览时使用以下清单。

```text
TurtleIsle.exe
assets/reeves.tmesh
assets/reeves-0.jpg
assets/reeves-1.jpg
assets/reeves-2.jpg
使用说明.txt
THIRD-PARTY-NOTICES.txt
```

不分发 `data/reference/`、原始照片和视频、`settings.ini`、`error.log`、源码自检报告或原始截图。当前 exe 不是包含全部资源的单文件应用，资源作为独立文件一起解压。

## 原始素材

本机 `data/reference/` 保存：

- `龟仔-最初照片.jpg`：最初提供的曝光较强的照片。
- `龟仔.mp4`：约 41.77 秒的视频，用于核对背甲颜色、体态和活动节奏。
- `说明.txt`：原始素材用途说明。

`data/` 已被 Git 忽略。第三方扫描生成的运行资源在 `assets/` 中随代码跟踪，来源见 [素材说明](../THIRD-PARTY-NOTICES.txt)。当前仓库包含处理后的模型资源，完整的原始扫描处理链尚未整理为可复现工具。

## 运行故障

3D 模式需要完整的 `assets/`。OpenGL 初始化失败时，先检查显卡驱动及错误日志。`settings.ini` 和 `error.log` 位于 exe 所在目录，目录不可写时偏好可能无法保存。

开发期间 Windows 智能应用控制曾间歇拦截未签名构建，随后部分构建可正常启动。这与模型或显卡错误需要分别判断；项目没有修改系统保护或强制指定显卡。遇到应用信任拦截时，由设备所有者决定处理方式。
