# 俄罗斯方块

Windows 桌面课程项目，使用 C#、.NET 10 和 WPF。棋盘为 **12 列 × 16 行**。一次消去 `k` 行得到 `100 × k` 分，游戏、历史最高分和排行榜均以十六进制显示分数。例如消去两行得 200 分，在界面上显示为 `C8`。每累计消去 10 行升一级。

## 构建与运行

开发环境为 Windows 10/11 x64、.NET 10 SDK。首次还原依赖时需要访问 NuGet。请在包含 `Tetris.sln` 的目录运行：

```powershell
dotnet build Tetris.sln
dotnet test Tetris.sln
dotnet run --project src/Tetris.Wpf/Tetris.Wpf.csproj
```

发布 Windows x64 版本：

```powershell
dotnet publish src/Tetris.Wpf/Tetris.Wpf.csproj -c Release -r win-x64 --self-contained false -o publish
.\publish\Tetris.Wpf.exe
```

分发整个 `publish` 文件夹。运行该版本的电脑需要安装 .NET 10 Windows Desktop Runtime（x64）。程序使用 Windows 自带的 SQLite 引擎。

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
