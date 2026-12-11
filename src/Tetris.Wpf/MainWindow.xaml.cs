using System.ComponentModel;
using System.IO;
using System.Windows.Controls;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Xml.Linq;
using System.Text.Json;
using Tetris.Application;
using Tetris.Core;
using Tetris.Infrastructure;

namespace Tetris.Wpf;
public partial class MainWindow : Window
{
    private readonly IScoreHistory _history = new SqliteScoreHistory();
    private Task _pendingHistory = Task.CompletedTask;
    private Guid _roundId;

    private const int Cell=30; private readonly GameTuningOptions _tuning;
    private static readonly Dictionary<string,Color> Colors=new(StringComparer.Ordinal){{"I",Color.FromRgb(80,210,225)},{"O",Color.FromRgb(245,202,83)},{"T",Color.FromRgb(177,117,237)},{"S",Color.FromRgb(103,218,145)},{"Z",Color.FromRgb(245,105,112)},{"J",Color.FromRgb(93,145,244)},{"L",Color.FromRgb(246,155,86)}};
    private readonly GameEngine _engine; private readonly GameSession _session; private readonly HashSet<Key> _pressed=[]; private readonly System.Windows.Threading.DispatcherTimer _repeat; private readonly System.Windows.Threading.DispatcherTimer _softDropRepeat; private readonly IHighScoreStore _store; private long _best; private bool _bestLoaded; private bool _closing;
    public MainWindow(){InitializeComponent();_tuning=LoadTuning();_engine=new GameEngine(tuning:_tuning);_session=new GameSession(_engine,Random.Shared.Next(1,int.MaxValue));_session.Changed+=Session_Changed;_repeat=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(_tuning.KeyRepeatIntervalMs)};_repeat.Tick+=Repeat_Tick;_softDropRepeat=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(_tuning.SoftDropRepeatIntervalMs)};_softDropRepeat.Tick+=SoftDropRepeat_Tick;_store=new XmlHighScoreStore();StartButton.IsEnabled=false;Loaded+=Window_Loaded;DisableImeInput();Render(_session.Current);}
    // The game window has no text input, but an active IME (for example Microsoft Pinyin)
    // consumes gameplay keystrokes: WPF then reports Key.ImeProcessed and, depending on the
    // IME, the original key is lost. Keep the IME out of the way for this window and for every
    // element that can take keyboard focus so A/D/Q/E/S, Space and the arrow keys reach the game.
    private void DisableImeInput()
    {
        InputMethod.SetIsInputMethodEnabled(this,false);
        InputMethod.SetIsInputMethodSuspended(this,true);
        AddHandler(Keyboard.GotKeyboardFocusEvent,new KeyboardFocusChangedEventHandler((_,e)=>
        {
            if(e.NewFocus is DependencyObject target)
            {
                InputMethod.SetIsInputMethodSuspended(target,true);
                if(InputMethod.GetIsInputMethodEnabled(target))InputMethod.SetIsInputMethodEnabled(target,false);
                else if(target==Keyboard.FocusedElement){InputMethod.SetIsInputMethodEnabled(target,true);InputMethod.SetIsInputMethodEnabled(target,false);}
            }
        }),true);
    }
    private async void Start_Click(object sender,RoutedEventArgs e)=>await DispatchCommandAsync(GameCommandKind.Start);
    private async void Restart_Click(object sender,RoutedEventArgs e)=>await DispatchCommandAsync(GameCommandKind.Restart);
    private async void Pause_Click(object sender,RoutedEventArgs e)=>await DispatchCommandAsync(GameCommandKind.TogglePause);
    private async Task DispatchCommandAsync(GameCommandKind command)
    {
        if(!_bestLoaded && command is GameCommandKind.Start or GameCommandKind.Restart)return;
        try
        {
            var result=await _session.SubmitAsync(new(command));
            if(!result.Accepted)return;
            if(command is GameCommandKind.Start or GameCommandKind.Restart){StatusText.Text="游戏进行中";Keyboard.Focus(BoardCanvas);}
            else if(command==GameCommandKind.TogglePause)StatusText.Text=_session.Current.Phase==GamePhase.Paused?"已暂停":"继续游戏";
        }
        catch(Exception)
        {
            // A closing window or a stopped session must never turn an input into an app crash.
            if(!_closing)StatusText.Text="操作未能完成，请重试";
        }
    }
    private void Session_Changed(object? sender, GameChangedEventArgs e)
    {
        // GameSession publishes events in order, even when gravity and a key press coincide.
        if (e.Events.Any(item => item.Kind == GameEventKind.Started))
            _roundId = Guid.NewGuid();
        if (e.Events.Any(item => item.Kind == GameEventKind.GameOver))
        {
            var score = new RoundScore(_roundId, DateTimeOffset.UtcNow, e.Snapshot.Score,
                e.Snapshot.Level, e.Snapshot.TotalLines);
            var save = RecordHistoryAsync(Volatile.Read(ref _pendingHistory), score);
            Volatile.Write(ref _pendingHistory, save);
        }

        _ = Dispatcher.BeginInvoke(async () =>
        {
            Render(e.Snapshot);
            if (e.Snapshot.Phase == GamePhase.GameOver && e.Snapshot.Score > _best)
            {
                _best = e.Snapshot.Score;
                BestText.Text = $"BEST  {_best:X}";
                await SaveBestAsync();
            }
        });
    }

    private async Task RecordHistoryAsync(Task previous, RoundScore score)
    {
        try { await previous.ConfigureAwait(false); } catch { }
        StorageFailure failure;
        try { failure = await _history.RecordAsync(score).ConfigureAwait(false); }
        catch { failure = StorageFailure.IoError; }
        try
        {
            await Dispatcher.InvokeAsync(() =>
            {
                HistoryWarning.Text = failure == StorageFailure.None
                    ? string.Empty : "本局成绩未保存。" + LeaderboardWindow.Describe(failure);
            });
        }
        catch { }
    }

    private async void Leaderboard_Click(object sender, RoutedEventArgs e)
    {
        var button = (Button)sender;
        button.IsEnabled = false;
        try
        {
            if (_session.Current.Phase == GamePhase.Running)
                await DispatchCommandAsync(GameCommandKind.TogglePause);
            if (_closing) return;
            var window = new LeaderboardWindow(_history, Volatile.Read(ref _pendingHistory)) { Owner = this };
            window.ShowDialog();
            // Closing a modal dialog does not restore keyboard focus to this window, and without a
            // focused element the window stops receiving key input. Put focus back on the board.
            if (!_closing) { Activate(); Keyboard.Focus(BoardCanvas); }
        }
        catch (Exception)
        {
            if (!_closing) HistoryWarning.Text = "排行榜暂时无法打开。";
        }
        finally { button.IsEnabled = true; }
    }
    private void Render(GameSnapshot s){BoardCanvas.Children.Clear();double w=BoardCanvas.Width/Board.Width,h=BoardCanvas.Height/Board.Height;for(int y=0;y<Board.Height;y++)for(int x=0;x<Board.Width;x++){var id=s.Board.GetCell(x,y);if(id is not null)DrawCell(x,y,id,w,h,0.98);else{var grid=new Rectangle{Width=w-1,Height=h-1,Fill=new SolidColorBrush(Color.FromRgb(15,22,36)),Stroke=new SolidColorBrush(Color.FromRgb(24,34,52)),StrokeThickness=.6};Canvas.SetLeft(grid,x*w);Canvas.SetTop(grid,y*h);BoardCanvas.Children.Add(grid);}}
        if(s.ActivePiece is { } a){var def=new StandardPieceCatalog();if(def.TryGet(a.PieceId,out var pd)&&pd is not null)foreach(var c in pd.Rotations[a.Rotation]){int y=a.Y+c.Y;if(y>=0)DrawCell(a.X+c.X,y,a.PieceId,w,h,.98);}}
        ScoreText.Text=s.Score.ToString("X");LevelText.Text=s.Level.ToString("00");LinesText.Text=s.TotalLines.ToString();NextText.Text=s.NextPieces.FirstOrDefault()??"—";HeldText.Text=s.HeldPieceId??"—";GameOverOverlay.Visibility=s.Phase==GamePhase.GameOver?Visibility.Visible:Visibility.Collapsed;if(s.Phase==GamePhase.GameOver){FinalScoreText.Text=$"本局分数  {s.Score:X}";StatusText.Text="游戏结束 · 按 R 再来一局";}else if(s.Phase==GamePhase.Ready)StatusText.Text="按 Enter 开始";else if(s.Phase==GamePhase.Paused)StatusText.Text="已暂停";}
    private void DrawCell(int x,int y,string id,double w,double h,double opacity){if(x<0||x>=Board.Width||y<0||y>=Board.Height)return;Color c=Colors.TryGetValue(id,out var color)?color:Colors["T"];var rect=new Rectangle{Width=w-2,Height=h-2,RadiusX=4,RadiusY=4,Fill=new SolidColorBrush(Color.FromArgb((byte)(255*opacity),c.R,c.G,c.B)),Stroke=new SolidColorBrush(Color.FromRgb((byte)Math.Min(255,c.R+35),(byte)Math.Min(255,c.G+35),(byte)Math.Min(255,c.B+35))),StrokeThickness=1};Canvas.SetLeft(rect,x*w+1);Canvas.SetTop(rect,y*h+1);BoardCanvas.Children.Add(rect);}
    private Task Send(GameCommandKind kind)=>DispatchCommandAsync(kind);
    private static Key NormalizeKey(KeyEventArgs e)=>e.Key switch
    {
        // Some IME configurations still mark keys as processed; recover the original key when available.
        Key.ImeProcessed=>e.ImeProcessedKey,
        Key.System=>e.SystemKey,
        Key.DeadCharProcessed=>e.DeadCharProcessedKey,
        _=>e.Key
    };
    private static readonly Key[] GameKeys=[Key.A,Key.D,Key.Left,Key.Right,Key.S,Key.E,Key.Q,Key.Space,Key.C,Key.LeftShift,Key.P,Key.Enter,Key.R,Key.Escape];
    private async void Window_KeyDown(object sender,KeyEventArgs e){Key key=NormalizeKey(e);if(GameKeys.Contains(key))e.Handled=true;if(e.IsRepeat)return;if(key is Key.A or Key.D or Key.Left or Key.Right){_pressed.Add(key);_repeat.Start();}if(key==Key.S){_pressed.Add(key);_softDropRepeat.Start();}switch(key){case Key.A:case Key.Left:await Send(GameCommandKind.MoveLeft);break;case Key.D:case Key.Right:await Send(GameCommandKind.MoveRight);break;case Key.S:await Send(GameCommandKind.SoftDrop);break;case Key.E:await Send(GameCommandKind.RotateClockwise);break;case Key.Q:await Send(GameCommandKind.RotateCounterclockwise);break;case Key.Space:await Send(GameCommandKind.HardDrop);break;case Key.C:case Key.LeftShift:await Send(GameCommandKind.Hold);break;case Key.P:await Send(GameCommandKind.TogglePause);break;case Key.Enter:if(_session.Current.Phase is GamePhase.Ready or GamePhase.GameOver)await DispatchCommandAsync(GameCommandKind.Start);break;case Key.R:await DispatchCommandAsync(GameCommandKind.Restart);break;case Key.Escape:if(_session.Current.Phase==GamePhase.Running)await Send(GameCommandKind.TogglePause);break;}}
    private void Window_KeyUp(object sender,KeyEventArgs e){Key key=NormalizeKey(e);_pressed.Remove(key);if(!_pressed.Any(k=>k is Key.A or Key.D or Key.Left or Key.Right))_repeat.Stop();if(!_pressed.Contains(Key.S))_softDropRepeat.Stop();}
    private async void Repeat_Tick(object? sender,EventArgs e){if(_pressed.Contains(Key.A)||_pressed.Contains(Key.Left))await Send(GameCommandKind.MoveLeft);if(_pressed.Contains(Key.D)||_pressed.Contains(Key.Right))await Send(GameCommandKind.MoveRight);}
    private async void SoftDropRepeat_Tick(object? sender,EventArgs e){if(_pressed.Contains(Key.S))await Send(GameCommandKind.SoftDrop);}
    private void Window_LostKeyboardFocus(object sender,KeyboardFocusChangedEventArgs e){_pressed.Clear();_repeat.Stop();_softDropRepeat.Stop();}
    private static GameTuningOptions LoadTuning(){try{var path=System.IO.Path.Combine(AppContext.BaseDirectory,"Config","game-rules.json");if(File.Exists(path)){var options=JsonSerializer.Deserialize<GameTuningOptions>(File.ReadAllText(path));if(options is not null)return options.Validate();}}catch{}return new GameTuningOptions();}
    private async void Window_Loaded(object sender,RoutedEventArgs e)
    {
        try
        {
            var result=await _store.LoadAsync();
            if(_closing)return;
            _best=result.Score;
            BestText.Text=_best>0?$"BEST  {_best:X}":"BEST  —";
            if(result.Failure is StorageFailure.InvalidData)StatusText.Text="最高分存档损坏：原文件已保留，本次从 0 分开始";
            else if(result.Failure is StorageFailure.AccessDenied or StorageFailure.Busy or StorageFailure.IoError)
                StatusText.Text="最高分存档暂时无法读取，本次从 0 分开始";
        }
        catch(Exception) { StatusText.Text="最高分存档无法读取，本次从 0 分开始"; }
        finally { if(!_closing){_bestLoaded=true;StartButton.IsEnabled=true;} }
    }
    private async Task SaveBestAsync()
    {
        HighScoreSaveResult result;
        try { result=await _store.SaveAsync(_best); }
        catch(Exception) { if(!_closing)StatusText.Text="新纪录仅在本次运行中：最高分存档暂时无法写入";return; }
        if(_closing)return;
        if(result.Failure is StorageFailure.InvalidData)
            StatusText.Text="最高分存档损坏：原文件已保留，新纪录仅在本次运行中";
        else if(!result.Succeeded)
            StatusText.Text="新纪录仅在本次运行中：最高分存档暂时无法写入";
    }

    private async void Window_Closing(object? sender, CancelEventArgs e)
    {
        e.Cancel = true;
        if (_closing) return;
        _closing = true;
        IsEnabled = false;
        _repeat.Stop();
        _softDropRepeat.Stop();
        try { await _session.DisposeAsync(); } catch { }
        try { await Volatile.Read(ref _pendingHistory); } catch { }
        Closing -= Window_Closing;
        // The save may have completed synchronously inside the original Closing event.
        _ = Dispatcher.InvokeAsync(Close);
    }
}






