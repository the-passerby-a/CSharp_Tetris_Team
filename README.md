# 俄罗斯方块

Windows 桌面课程项目，使用 C#、.NET 10 和 WPF。棋盘为 **12 列 × 16 行**。一次消去 `k` 行得到 `100 × k` 分，游戏、历史最高分和排行榜均以十六进制显示分数。例如消去两行得 200 分，在界面上显示为 `C8`。每累计消去 10 行升一级。

## 构建与运行

开发环境为 Windows 10/11 x64、.NET 10 SDK。首次还原依赖时需要访问 NuGet。请在包含 `Tetris.sln` 的目录运行：

```powershell
dotnet build Tetris.sln
dotnet test Tetris.sln
dotnet run --project src/Tetris.Wpf/Tetris.Wpf.csproj
```

也可以直接双击根目录的 `启动游戏.cmd`。它会按 `publish` → `bin\Release` → `bin\Debug` 的顺序寻找可执行文件；都没有时，才使用 `dotnet run` 启动。启动脚本按自身所在目录定位程序，换一台电脑或换一个目录后不需要修改快捷方式。

发布可在其他电脑直接运行的 Windows x64 版本（自包含，不要求目标电脑安装 .NET）：

```powershell
dotnet publish src/Tetris.Wpf/Tetris.Wpf.csproj -c Release -r win-x64 --self-contained true -o publish
.\publish\Tetris.Wpf.exe
```

把整个 `publish` 文件夹复制到另一台 Windows 10/11 x64 电脑即可运行，不需要安装 .NET 运行时。若只需要体积较小的框架依赖版本，可把 `--self-contained true` 改为 `--self-contained false`，此时目标电脑必须安装 .NET 10 Windows Desktop Runtime（x64）。SQLite 使用 Windows 10/11 自带的 SQLite 引擎（`winsqlite3.dll`），不额外依赖第三方数据库服务。

本轮课程提交使用 `publish/` 的框架依赖版；目标电脑需安装 .NET 10 Windows Desktop Runtime（x64）。需要脱离运行时的版本时再运行 `发布游戏.cmd`。

## 操作

| 操作 | 按键或入口 |
| --- | --- |
| 开始游戏 | Enter 或“开始游戏” |
| 左右移动 | A / D 或左右方向键 |
| 逆时针 / 顺时针旋转 | Q / E |
| 加速下落 / 立即落底 | 按住 S / 空格 |
| 暂存或交换方块 | C 或左 Shift |
| 暂停 / 继续 | P；Esc 也可以暂停 |
| 重新开局 | R |
| 查看历史前十名 | 右侧“历史排行榜”按钮 |

游戏进行中打开排行榜会自动暂停。关闭排行榜后按 P 继续。

## 历史成绩与排行榜（SQLite 选做）

一局自然结束时，程序记录该局的结束时间、分数、等级和累计消行数。零分局也会保存。中途重新开局或退出的未完成对局不计入历史。每局有独立编号，重复写入同一编号只保留一条记录。

排行榜按数值分数从高到低取前十名，同分时最近结束的对局优先。分数在界面上转换成十六进制，时间按本机时区显示。第一局结束前打开排行榜，会看到空榜提示。

| 存档（相对可执行文件） | 用途 |
| --- | --- |
| `Save/Default/highscore.xml` | 必做功能：启动时读取历史最高分，游戏结束且打破纪录时更新。 |
| `Save/Default/history.db` | 本次选做：SQLite 保存多局成绩，供排行榜查询。首局完成时自动建库。 |

存档目录需要写权限。历史库损坏、被独占或不能写入时，游戏会提示本局保存失败，仍可继续开局。读取错误在排行榜窗口内显示。数据库损坏时保留原文件。解除占用或恢复权限后，下一局会再次尝试保存。XML 最高分与历史库独立读写。

`Config/game-rules.json` 位于可执行文件旁，用于调整下落间隔、锁定延迟和按键重复速度；文件缺失或内容非法时自动回退到内置默认值，不影响启动。

**验收示例**

1. 在空存档目录启动游戏，打开排行榜，确认显示空榜提示。
2. 开始游戏，连续按空格让方块堆到顶。完成两局后打开排行榜，确认有两条记录。
3. 关闭并重新启动程序，确认两条成绩仍在。游戏中途按 R 后打开排行榜，确认中断的对局没有计入。
4. 可在测试用发布目录中验证异常：退出程序，备份 `history.db`，用普通文本文件替代它。重新启动并完成一局，检查提示并再开一局。退出后还原备份。

## 运行截图

**游戏进行中**。右侧显示十六进制分数、等级、累计消行数和下一个方块。

![游戏棋盘上正在下落的 O 方块及右侧状态栏](docs/screenshots/gameplay.png)

**历史排行榜**。第一名消去两行得到 200 分，显示为十六进制 `C8`；零分对局也有独立记录。

![历史前十名窗口显示 C8 分与零分两条对局记录](docs/screenshots/leaderboard.png)

再完成一局后，新成绩 `64`（100 分）排在 `C8`（200 分）和零分之间。

![三局成绩按分数从高到低排列：C8、64、0](docs/screenshots/leaderboard-three-rounds.png)

**数据库被占用**。本局结束时，界面提示成绩未能保存，玩家仍可点击“再来一局”。

![游戏结束画面和右侧数据库被占用的提示](docs/screenshots/database-busy.png)

## 代码与测试

- `src/Tetris.Core`：棋盘、方块、碰撞旋转、消行计分和等级规则。
- `src/Tetris.Application`：游戏会话、快照、历史成绩模型与存储接口。
- `src/Tetris.Infrastructure`：XML 最高分和 SQLite 历史成绩读写。
- `src/Tetris.Wpf`：主窗口、键盘操作与排行榜窗口。
- `tests/Tetris.Core.Tests`、`tests/Tetris.App.Tests`：核心玩法、状态复制、存储与异常场景。SQLite 测试使用独立临时目录。

更新前的说明保存在 [README.original.md](README.original.md)。

## 便携运行说明

- 按上面的自包含命令发布后，产物是 Windows x64 程序；复制时要保留整个 `publish` 文件夹，不能只复制 `Tetris.Wpf.exe`。本轮提交使用已验证的框架依赖版；需要自包含版时运行 `发布游戏.cmd`，首次会从 NuGet 还原 win-x64 运行时包。
- 指向原作者电脑绝对路径的旧快捷方式已删除；请使用 `启动游戏.cmd` 或 `publish\Tetris.Wpf.exe`。
- 程序把 `Save/Default` 写在可执行文件旁；若该目录只读，游戏会提示保存失败但继续运行，可以把整个发布目录放到用户可写的位置。
