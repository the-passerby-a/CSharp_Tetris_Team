# 俄罗斯方块

Windows 平台的 C# / .NET 10 WPF 课程设计。当前处于工程搭建阶段；玩法尚未实现。需求见 `../项目要求/老师项目要求.txt`，设计见 `项目架构详解.md`，六人分工与当前排期见 `六人分工与Git协作.md`。

第一版已落地的公开接口和各成员接入位置见 `docs/第一版接口契约.md`。当前仅有状态模型与接口，游戏规则、会话、存储、AI 和画面仍待实现。

## 运行环境

- Windows 10/11 x64。
- .NET 10 SDK，包含 Windows Desktop 构建支持。
- 本项目使用 `./.dotnet/dotnet.exe` 作为本地 SDK；该目录是本机开发工具，不纳入源码提交。其他 Windows 机器可安装官方 .NET 10 SDK 后直接使用 `dotnet`。

## 构建与测试

在 `项目代码` 目录中运行：

```powershell
.\.dotnet\dotnet.exe build Tetris.sln
.\.dotnet\dotnet.exe test Tetris.sln
```

若已在系统安装 .NET 10 SDK，可把 `.\.dotnet\dotnet.exe` 换成 `dotnet`。

## 运行与发布

界面项目完成后，运行：

```powershell
.\.dotnet\dotnet.exe run --project src/Tetris.Wpf/Tetris.Wpf.csproj
.\.dotnet\dotnet.exe publish src/Tetris.Wpf/Tetris.Wpf.csproj -c Release -o publish
```

操作按键、游戏模式、存档路径与故障恢复方式将在相应功能实现和验证后补齐。

## 项目结构

- `src/Tetris.Core`：棋盘、方块、规则和状态机。
- `src/Tetris.Application`：会话、计时、AI 和存储接口。
- `src/Tetris.Infrastructure`：XML 存档与扩展配置。
- `src/Tetris.Wpf`：界面和输入。
- `tests/Tetris.Core.Tests`：核心规则测试。
- `tests/Tetris.App.Tests`：应用、AI、存档与配置测试。

项目引用方向和拟建文件清单见 `项目架构详解.md`。
