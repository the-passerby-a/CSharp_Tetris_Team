namespace Tetris.Core;

public sealed class GameEngine : IGameEngine
{
    private readonly IPieceCatalog _catalog; private readonly IScoringRule _scoring; private readonly ILevelSpeedRule _speed; private readonly SevenBagGenerator _bags = new();
    private readonly GameTuningOptions _tuning;
    public GameEngine(IPieceCatalog? catalog = null, IScoringRule? scoring = null, ILevelSpeedRule? speed = null, GameTuningOptions? tuning = null) { _catalog = catalog ?? new StandardPieceCatalog(); _scoring = scoring ?? new DefaultScoringRule(); _tuning = (tuning ?? new GameTuningOptions()).Validate(); _speed = speed ?? new LinearLevelSpeedRule(_tuning.InitialDropIntervalMs, _tuning.MaximumSpeedIntervalMs, _tuning.SpeedCapLevel); }
    public GameState CreateInitialState(int seed) => new(new Board(), null, [], _bags.Create(seed), 0, 1, 0, GamePhase.Ready);
    public CommandResult Apply(GameState s, GameCommand c)
    {
        ArgumentNullException.ThrowIfNull(s); var ev = new List<GameEvent>();
        if (!Enum.IsDefined(c.Kind) || c.Kind == GameCommandKind.AdvanceTime && (c.Elapsed <= TimeSpan.Zero || c.Elapsed > TimeSpan.FromSeconds(1))) return Reject(s, CommandRejection.InvalidCommand);
        if (c.Kind == GameCommandKind.Start && s.Phase is not (GamePhase.Ready or GamePhase.GameOver)) return Reject(s, CommandRejection.InvalidPhase);
        if (c.Kind is GameCommandKind.Start or GameCommandKind.Restart) { var n = CreateInitialState(unchecked((int)(s.PieceSequence.RandomState + 1))); n = Spawn(n); ev.Add(new(GameEventKind.Started)); return Accept(n, ev); }
        if (c.Kind == GameCommandKind.TogglePause && s.Phase is GamePhase.Running or GamePhase.Paused) { var p = s.Phase == GamePhase.Running ? GamePhase.Paused : GamePhase.Running; ev.Add(new(p == GamePhase.Paused ? GameEventKind.Paused : GameEventKind.Resumed)); return Accept(Copy(s, phase:p), ev); }
        if (s.Phase != GamePhase.Running || s.ActivePiece is not { } a) return Reject(s, CommandRejection.InvalidPhase);
        switch (c.Kind)
        {
            case GameCommandKind.MoveLeft: return Move(s, a with { X=a.X-1 });
            case GameCommandKind.MoveRight: return Move(s, a with { X=a.X+1 });
            case GameCommandKind.RotateClockwise: return Rotate(s, a, 1);
            case GameCommandKind.RotateCounterclockwise: return Rotate(s, a, 3);
            case GameCommandKind.SoftDrop: return Can(s.Board,a with {Y=a.Y+1}) ? Accept(Copy(s,active:a with {Y=a.Y+1},lockMs:0),ev) : Accept(TickLock(s,TimeSpan.Zero,ev),ev);
            case GameCommandKind.HardDrop:
                while(Can(s.Board,a with {Y=a.Y+1})) a=a with {Y=a.Y+1}; return Accept(Lock(Copy(s,active:a),ev),ev);
            case GameCommandKind.Hold:
                if(!s.CanHold) return Reject(s,CommandRejection.InvalidPhase);
                var seq=s.PieceSequence; string id=s.HeldPieceId ?? s.NextPieces[0]; string held=a.PieceId; var q=s.NextPieces.ToArray();
                if(s.HeldPieceId is null) { q=q.Skip(1).ToArray(); if(q.Length==0) q=[_bags.Next(ref seq)]; }
                var n=new GameState(s.Board,new PiecePlacement(id,5,1,0),q,seq,s.Score,s.Level,s.TotalLines,GamePhase.Running,held,false);
                if(!Can(n.Board,n.ActivePiece!.Value)) n=Copy(n,phase:GamePhase.GameOver,clearActive:true); ev.Add(new(GameEventKind.PieceHeld)); if(n.Phase==GamePhase.GameOver) ev.Add(new(GameEventKind.GameOver)); return Accept(n,ev);
            case GameCommandKind.Tick: return Advance(s,TimeSpan.FromMilliseconds(_speed.GetDropInterval(s.Level).TotalMilliseconds),ev);
            case GameCommandKind.AdvanceTime: return Advance(s,c.Elapsed,ev);
            default:return Reject(s,CommandRejection.InvalidCommand);
        }
    }
    private CommandResult Move(GameState s,PiecePlacement p)=>Can(s.Board,p)?Accept(Adjusted(s,p),[]):Reject(s,CommandRejection.Collision);
    private CommandResult Rotate(GameState s,PiecePlacement a,int dir){int r=(a.Rotation+dir)%4; var kicks=new (int,int)[]{(0,0),(-1,0),(1,0),(0,-1),(-1,-1),(1,-1),(0,1)}; foreach(var k in kicks){var p=a with {Rotation=r,X=a.X+k.Item1,Y=a.Y+k.Item2};if(Can(s.Board,p))return Accept(Adjusted(s,p),[]);}return Reject(s,CommandRejection.Collision);}
    private GameState Adjusted(GameState s,PiecePlacement p){bool grounded=!Can(s.Board,p with {Y=p.Y+1});int reset=grounded?Math.Min(_tuning.MaximumLockResets,s.LockResets+1):0;double lockTime=grounded&&s.LockResets<_tuning.MaximumLockResets?0:s.LockElapsedMs;return Copy(s,active:p,reset:reset,lockMs:lockTime);}
    private CommandResult Advance(GameState s,TimeSpan elapsed,List<GameEvent> ev){double rem=elapsed.TotalMilliseconds, g=s.GravityRemainderMs, l=s.LockElapsedMs;var cur=s;while(rem>0&&cur.ActivePiece is { } a&&cur.Phase==GamePhase.Running){double interval=_speed.GetDropInterval(cur.Level).TotalMilliseconds;bool ground=!Can(cur.Board,a with {Y=a.Y+1});double step=Math.Min(rem,Math.Min(interval-g,ground?_tuning.LockDelayMs-l:double.PositiveInfinity));if(step<=0)step=Math.Min(rem,1);rem-=step;g+=step;if(ground)l+=step;if(g>=interval){g=0;if(Can(cur.Board,a with {Y=a.Y+1})){cur=Copy(cur,active:a with {Y=a.Y+1},lockMs:0);l=0;}}if(cur.ActivePiece is { } b&&!Can(cur.Board,b with {Y=b.Y+1})&&l>=_tuning.LockDelayMs){cur=Copy(cur,gravityMs:g,lockMs:l);cur=Lock(cur,ev);g=cur.GravityRemainderMs;l=cur.LockElapsedMs;}else if(cur.ActivePiece is { } d&&Can(cur.Board,d with {Y=d.Y+1}))l=0;}return Accept(Copy(cur,gravityMs:g,lockMs:l),ev);}
    private GameState Lock(GameState s,List<GameEvent> ev){if(s.ActivePiece is not { } a||!_catalog.TryGet(a.PieceId,out var def)||def is null)return Copy(s,phase:GamePhase.GameOver,clearActive:true);var b=s.Board;bool above=false;foreach(var z in def.Rotations[a.Rotation]){int x=a.X+z.X,y=a.Y+z.Y;if(y<0){above=true;continue;}if(y<Board.Height)b=b.WithCell(x,y,a.PieceId);}ev.Add(new(GameEventKind.PieceLocked));if(above){ev.Add(new(GameEventKind.GameOver));return Copy(s,board:b,phase:GamePhase.GameOver,clearActive:true);}int lines=0,write=Board.Height-1;for(int read=Board.Height-1;read>=0;read--){bool full=true;for(int x=0;x<Board.Width;x++)if(b.GetCell(x,read)==null){full=false;break;}if(full){lines++;continue;}if(write!=read)for(int x=0;x<Board.Width;x++)b=b.WithCell(x,write,b.GetCell(x,read));write--;}while(write>=0){for(int x=0;x<Board.Width;x++)b=b.WithCell(x,write,null);write--;}long score=checked(s.Score+_scoring.CalculatePoints(lines,s.Level));int total=checked(s.TotalLines+lines),level=_speed.GetLevel(total);if(lines>0){ev.Add(new(GameEventKind.LinesCleared,lines));ev.Add(new(GameEventKind.ScoreChanged,lines*100));}if(level!=s.Level)ev.Add(new(GameEventKind.LevelChanged,level));var n=new GameState(b,null,s.NextPieces,s.PieceSequence,score,level,total,GamePhase.Running,s.HeldPieceId,true);n=Spawn(n);if(n.Phase==GamePhase.GameOver)ev.Add(new(GameEventKind.GameOver));return n;}
    private GameState Spawn(GameState s){var seq=s.PieceSequence;string id;var q=s.NextPieces.ToArray();if(q.Length==0){id=_bags.Next(ref seq);q=[_bags.Next(ref seq)];}else{id=q[0];q=q.Skip(1).Append(_bags.Next(ref seq)).ToArray();}var p=new PiecePlacement(id,5,1,0);var n=new GameState(s.Board,p,q,seq,s.Score,s.Level,s.TotalLines,GamePhase.Running,s.HeldPieceId,true);return Can(n.Board,p)?n:Copy(n,phase:GamePhase.GameOver,clearActive:true);}
    private bool Can(Board b,PiecePlacement p){if(!_catalog.TryGet(p.PieceId,out var d)||d is null||p.Rotation<0||p.Rotation>=d.Rotations.Count)return false;foreach(var c in d.Rotations[p.Rotation]){int x=p.X+c.X,y=p.Y+c.Y;if(x<0||x>=Board.Width||y>=Board.Height||y>=0&&b.GetCell(x,y)!=null)return false;}return true;}
    private static GameState Copy(GameState s,Board? board=null,PiecePlacement? active=null,GamePhase? phase=null,string? hold=null,bool? canHold=null,int? reset=null,double? gravityMs=null,double? lockMs=null,bool clearActive=false)=>new(board??s.Board,clearActive?null:active??s.ActivePiece,s.NextPieces,s.PieceSequence,s.Score,s.Level,s.TotalLines,phase??s.Phase,hold??s.HeldPieceId,canHold??s.CanHold,reset??s.LockResets,gravityMs??s.GravityRemainderMs,lockMs??s.LockElapsedMs);
    private static GameState TickLock(GameState s,TimeSpan t,List<GameEvent> ev)=>Copy(s,lockMs:s.LockElapsedMs+t.TotalMilliseconds);
    private static CommandResult Accept(GameState s,IEnumerable<GameEvent> e)=>new(s,true,CommandRejection.None,e);
    private static CommandResult Reject(GameState s,CommandRejection r)=>new(s,false,r,[]);
}
