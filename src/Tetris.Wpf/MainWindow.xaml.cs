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

namespace Tetris.Wpf;
public partial class MainWindow : Window
{
    private const int Cell=30; private readonly GameTuningOptions _tuning;
    private static readonly Dictionary<string,Color> Colors=new(StringComparer.Ordinal){{"I",Color.FromRgb(80,210,225)},{"O",Color.FromRgb(245,202,83)},{"T",Color.FromRgb(177,117,237)},{"S",Color.FromRgb(103,218,145)},{"Z",Color.FromRgb(245,105,112)},{"J",Color.FromRgb(93,145,244)},{"L",Color.FromRgb(246,155,86)}};
    private readonly GameEngine _engine; private readonly GameSession _session; private readonly HashSet<Key> _pressed=[]; private readonly System.Windows.Threading.DispatcherTimer _repeat; private readonly System.Windows.Threading.DispatcherTimer _softDropRepeat; private readonly string _savePath; private long _best; private bool _closing;
    public MainWindow(){InitializeComponent();_tuning=LoadTuning();_engine=new GameEngine(tuning:_tuning);_session=new GameSession(_engine,Random.Shared.Next(1,int.MaxValue));_session.Changed+=Session_Changed;_repeat=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(_tuning.KeyRepeatIntervalMs)};_repeat.Tick+=Repeat_Tick;_softDropRepeat=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(_tuning.SoftDropRepeatIntervalMs)};_softDropRepeat.Tick+=SoftDropRepeat_Tick;_savePath=System.IO.Path.Combine(AppContext.BaseDirectory,"Save","Default","highscore.xml");LoadBest();Render(_session.Current);}
    private async void Start_Click(object sender,RoutedEventArgs e)=>await DispatchCommandAsync(GameCommandKind.Start);
    private async void Restart_Click(object sender,RoutedEventArgs e)=>await DispatchCommandAsync(GameCommandKind.Restart);
    private async void Pause_Click(object sender,RoutedEventArgs e)=>await DispatchCommandAsync(GameCommandKind.TogglePause);
    private async Task DispatchCommandAsync(GameCommandKind command){var result=await _session.SubmitAsync(new(command));if(!result.Accepted)return;if(command is GameCommandKind.Start or GameCommandKind.Restart){StatusText.Text="游戏进行中";Keyboard.Focus(BoardCanvas);}else if(command==GameCommandKind.TogglePause)StatusText.Text=_session.Current.Phase==GamePhase.Paused?"已暂停":"继续游戏";}
    private void Session_Changed(object? sender,GameChangedEventArgs e){_ = Dispatcher.BeginInvoke(()=>{Render(e.Snapshot);if(e.Snapshot.Phase==GamePhase.GameOver){StatusText.Text="游戏结束 · 按 R 再来一局";if(e.Snapshot.Score>0 && e.Snapshot.Score>_best){_best=e.Snapshot.Score;SaveBest();BestText.Text=_best>0?$"BEST  {_best:X}":"BEST  —";}}});}
    private void Render(GameSnapshot s){BoardCanvas.Children.Clear();double w=BoardCanvas.Width/Board.Width,h=BoardCanvas.Height/Board.Height;for(int y=0;y<Board.Height;y++)for(int x=0;x<Board.Width;x++){var id=s.Board.GetCell(x,y);if(id is not null)DrawCell(x,y,id,w,h,0.98);else{var grid=new Rectangle{Width=w-1,Height=h-1,Fill=new SolidColorBrush(Color.FromRgb(15,22,36)),Stroke=new SolidColorBrush(Color.FromRgb(24,34,52)),StrokeThickness=.6};Canvas.SetLeft(grid,x*w);Canvas.SetTop(grid,y*h);BoardCanvas.Children.Add(grid);}}
        if(s.ActivePiece is { } a){var def=new StandardPieceCatalog();if(def.TryGet(a.PieceId,out var pd)&&pd is not null)foreach(var c in pd.Rotations[a.Rotation]){int y=a.Y+c.Y;if(y>=0)DrawCell(a.X+c.X,y,a.PieceId,w,h,.98);}}
        ScoreText.Text=s.Score.ToString("X");LevelText.Text=s.Level.ToString("00");LinesText.Text=s.TotalLines.ToString();NextText.Text=s.NextPieces.FirstOrDefault()??"—";HeldText.Text=s.HeldPieceId??"—";GameOverOverlay.Visibility=s.Phase==GamePhase.GameOver?Visibility.Visible:Visibility.Collapsed;if(s.Phase==GamePhase.GameOver){FinalScoreText.Text=$"本局分数  {s.Score:X}";StatusText.Text="游戏结束 · 按 R 再来一局";}else if(s.Phase==GamePhase.Ready)StatusText.Text="按 Enter 开始";else if(s.Phase==GamePhase.Paused)StatusText.Text="已暂停";}
    private void DrawCell(int x,int y,string id,double w,double h,double opacity){if(x<0||x>=Board.Width||y<0||y>=Board.Height)return;Color c=Colors.TryGetValue(id,out var color)?color:Colors["T"];var rect=new Rectangle{Width=w-2,Height=h-2,RadiusX=4,RadiusY=4,Fill=new SolidColorBrush(Color.FromArgb((byte)(255*opacity),c.R,c.G,c.B)),Stroke=new SolidColorBrush(Color.FromRgb((byte)Math.Min(255,c.R+35),(byte)Math.Min(255,c.G+35),(byte)Math.Min(255,c.B+35))),StrokeThickness=1};Canvas.SetLeft(rect,x*w+1);Canvas.SetTop(rect,y*h+1);BoardCanvas.Children.Add(rect);}
    private Task Send(GameCommandKind kind)=>DispatchCommandAsync(kind);
    private async void Window_KeyDown(object sender,KeyEventArgs e){if(e.Key is Key.A or Key.D or Key.Left or Key.Right or Key.S or Key.E or Key.Q or Key.Space or Key.C or Key.LeftShift or Key.P or Key.Enter or Key.R or Key.Escape)e.Handled=true;if(e.IsRepeat)return;if(e.Key is Key.A or Key.D or Key.Left or Key.Right){_pressed.Add(e.Key);_repeat.Start();}if(e.Key==Key.S){_pressed.Add(e.Key);_softDropRepeat.Start();}switch(e.Key){case Key.A:case Key.Left:await Send(GameCommandKind.MoveLeft);break;case Key.D:case Key.Right:await Send(GameCommandKind.MoveRight);break;case Key.S:await Send(GameCommandKind.SoftDrop);break;case Key.E:await Send(GameCommandKind.RotateClockwise);break;case Key.Q:await Send(GameCommandKind.RotateCounterclockwise);break;case Key.Space:await Send(GameCommandKind.HardDrop);break;case Key.C:case Key.LeftShift:await Send(GameCommandKind.Hold);break;case Key.P:await Send(GameCommandKind.TogglePause);break;case Key.Enter:if(_session.Current.Phase is GamePhase.Ready or GamePhase.GameOver)await DispatchCommandAsync(GameCommandKind.Start);break;case Key.R:await DispatchCommandAsync(GameCommandKind.Restart);break;case Key.Escape:if(_session.Current.Phase==GamePhase.Running)await Send(GameCommandKind.TogglePause);break;}}
    private void Window_KeyUp(object sender,KeyEventArgs e){_pressed.Remove(e.Key);if(!_pressed.Any(k=>k is Key.A or Key.D or Key.Left or Key.Right))_repeat.Stop();if(!_pressed.Contains(Key.S))_softDropRepeat.Stop();}
    private async void Repeat_Tick(object? sender,EventArgs e){if(_pressed.Contains(Key.A)||_pressed.Contains(Key.Left))await Send(GameCommandKind.MoveLeft);if(_pressed.Contains(Key.D)||_pressed.Contains(Key.Right))await Send(GameCommandKind.MoveRight);}
    private async void SoftDropRepeat_Tick(object? sender,EventArgs e){if(_pressed.Contains(Key.S))await Send(GameCommandKind.SoftDrop);}
    private void Window_LostKeyboardFocus(object sender,KeyboardFocusChangedEventArgs e){_pressed.Clear();_repeat.Stop();_softDropRepeat.Stop();}
    private static GameTuningOptions LoadTuning(){try{var path=System.IO.Path.Combine(AppContext.BaseDirectory,"Config","game-rules.json");if(File.Exists(path)){var options=JsonSerializer.Deserialize<GameTuningOptions>(File.ReadAllText(path));if(options is not null)return options.Validate();}}catch{}return new GameTuningOptions();}
    private void LoadBest(){try{if(File.Exists(_savePath)){var doc=XDocument.Load(_savePath);if(long.TryParse(doc.Root?.Element("Score")?.Value,out long v)&&v>=0)_best=v;}}catch{StatusText.Text="最高分存档无法读取，将以 0 开始";}BestText.Text=_best>0?$"BEST  {_best:X}":"BEST  —";}
    private void SaveBest(){try{Directory.CreateDirectory(System.IO.Path.GetDirectoryName(_savePath)!);var temp=_savePath+".tmp";new XDocument(new XElement("HighScore",new XAttribute("Version","1"),new XElement("Score",_best))).Save(temp);if(File.Exists(_savePath))File.Replace(temp,_savePath,null);else File.Move(temp,_savePath);}catch{StatusText.Text="新纪录仅保存在本次运行中，存档目录不可写";}}
    private async void Window_Closing(object? sender,CancelEventArgs e){if(_closing)return;e.Cancel=true;_closing=true;_repeat.Stop();_softDropRepeat.Stop();await _session.DisposeAsync();Closing-=Window_Closing;Close();}
}






