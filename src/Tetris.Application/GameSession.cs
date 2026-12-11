using System.Diagnostics;
using Tetris.Core;
namespace Tetris.Application;
public sealed class GameSession : IGameSession
{
    private readonly IGameEngine _engine; private readonly SemaphoreSlim _gate=new(1,1); private readonly CancellationTokenSource _stop=new(); private readonly Task _clockTask; private GameState _state; private GameSnapshot _current; private long _version; private bool _stopped; private int _disposed;
    public GameSession(IGameEngine engine,int seed){_engine=engine??throw new ArgumentNullException(nameof(engine));_state=engine.CreateInitialState(seed);_current=new GameSnapshot(0,_state);_clockTask=ClockLoopAsync(_stop.Token);}
    public GameSnapshot Current=>Volatile.Read(ref _current); public event EventHandler<GameChangedEventArgs>? Changed;
    public async Task<SessionCommandResult> SubmitAsync(GameCommand command,CancellationToken cancellationToken=default){await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);try{if(_stopped)return new(_version,false,CommandRejection.InvalidPhase,Array.Empty<GameEvent>());var result=_engine.Apply(_state,command);if(result.Accepted){_state=result.State.Clone();_version=checked(_version+1);Publish(result.Events);}return new(_version,result.Accepted,result.Rejection,result.Events);}finally{_gate.Release();}}
    private async Task ClockLoopAsync(CancellationToken token){var watch=Stopwatch.StartNew();long last=watch.ElapsedTicks;while(!token.IsCancellationRequested){try{await Task.Delay(16,token).ConfigureAwait(false);}catch(OperationCanceledException){break;}long now=watch.ElapsedTicks;double ms=(now-last)*1000d/Stopwatch.Frequency;last=now;if(ms<=0||ms>1000||Current.Phase!=GamePhase.Running)continue;try{await SubmitAsync(GameCommand.Advance(TimeSpan.FromMilliseconds(ms)),token).ConfigureAwait(false);}catch(OperationCanceledException){break;}}}
    private void Publish(IReadOnlyList<GameEvent> events){var snapshot=new GameSnapshot(_version,_state);Volatile.Write(ref _current,snapshot);var handlers=Changed;if(handlers is null)return;var args=new GameChangedEventArgs(snapshot,events);foreach(EventHandler<GameChangedEventArgs> h in handlers.GetInvocationList())try{h(this,args);}catch{/* Subscriber failures cannot stop the game loop. */}}
    public async Task StopAsync(){if(_stopped)return;_stopped=true;try{_stop.Cancel();}catch(ObjectDisposedException){}try{await _clockTask.ConfigureAwait(false);}catch(OperationCanceledException){}}
    public async ValueTask DisposeAsync(){if(Interlocked.Exchange(ref _disposed,1)!=0)return;await StopAsync().ConfigureAwait(false);_stop.Dispose();/* Keep _gate alive: an in-flight UI command may still release it. */}
}
