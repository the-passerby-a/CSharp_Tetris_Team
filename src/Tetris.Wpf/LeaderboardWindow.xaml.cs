using System.Windows;
using Tetris.Application;

namespace Tetris.Wpf;

public partial class LeaderboardWindow : Window
{
    public LeaderboardWindow(IScoreHistory history, Task pendingSave)
    {
        InitializeComponent();
        Loaded += async (_, _) =>
        {
            try
            {
                try { await pendingSave; } catch { }
                var result = await history.GetTopTenAsync();
                if (!IsVisible) return;
                if (result.Failure != StorageFailure.None)
                {
                    Notice.Text = "无法读取排行榜。" + Describe(result.Failure);
                    return;
                }
                if (result.Scores.Count == 0)
                {
                    Notice.Text = "还没有成绩。完成一局游戏后即可上榜。";
                    return;
                }
                ScoresGrid.ItemsSource = result.Scores.Select((score, index) => new
                {
                    Rank = index + 1,
                    HexScore = score.Score.ToString("X"),
                    score.Level,
                    score.Lines,
                    Finished = score.FinishedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss")
                }).ToList();
                Notice.Visibility = Visibility.Collapsed;
                ScoresGrid.Visibility = Visibility.Visible;
            }
            catch (Exception)
            {
                if (IsVisible) Notice.Text = "无法读取排行榜。请检查数据库路径和磁盘空间。";
            }
        };
    }

    internal static string Describe(StorageFailure failure) => failure switch
    {
        StorageFailure.Busy => "数据库正在被占用，请稍后再试。",
        StorageFailure.InvalidData => "数据库内容异常，请检查存档文件。",
        StorageFailure.AccessDenied => "请检查存档目录的访问权限。",
        _ => "请检查数据库路径和磁盘空间。"
    };
}
