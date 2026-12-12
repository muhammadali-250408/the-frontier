using System;

namespace Frontier.Core
{
    /// <summary>
    /// The core services every module relies on, created and registered in one call. The bootstrap creates one at
    /// startup and drives it each frame; tests create one per test and dispose it.
    /// <code>
    /// using var kernel = GameKernel.Create();      // installs Services with a fresh registry and bus
    /// kernel.Clock.SetTime(new DateTime(1851, 9, 14, 18, 0, 0));
    /// kernel.Update(0.25f);                         // advance clock and ticks by 0.25 real seconds
    /// </code>
    /// Registers: <see cref="IEventBus"/>, <see cref="IGameClock"/>, <see cref="ITickScheduler"/>,
    /// <see cref="IDebugCommands"/>, <see cref="ISaveRegistry"/>. The clock is also registered as a saveable.
    /// </summary>
    public sealed class GameKernel : IDisposable
    {
        public IServiceRegistry Registry { get; }
        public IEventBus Events { get; }
        public GameClock Clock { get; }
        public TickScheduler Ticks { get; }
        public DebugCommandRegistry Commands { get; }
        public SaveRegistry Saves { get; }

        private readonly IDisposable _scope;
        private readonly IDisposable _hourSubscription;
        private readonly IDisposable _clockCommands;
        private bool _disposed;

        private GameKernel(DateTime? start)
        {
            Registry = new ServiceRegistry();
            Events = new EventBus();
            _scope = Services.Push(Registry, Events);

            Clock = new GameClock(Events, start);
            Ticks = new TickScheduler();
            Commands = new DebugCommandRegistry();
            Saves = new SaveRegistry();

            Registry.Register<IGameClock>(Clock);
            Registry.Register<ITickScheduler>(Ticks);
            Registry.Register<IDebugCommands>(Commands);
            Registry.Register<ISaveRegistry>(Saves);
            Saves.Register(Clock);

            _hourSubscription = Events.Subscribe<HourPassed>(_ => Ticks.RunHourTick());
            _clockCommands = CoreDebugCommands.RegisterClockCommands(Commands, Clock);
        }

        /// <summary>Create the kernel and make it the active <see cref="Services"/> registry and bus.</summary>
        public static GameKernel Create(DateTime? start = null) => new GameKernel(start);

        /// <summary>Call once per frame: advances the clock by real time, then runs frame and sim ticks.</summary>
        public void Update(float realDeltaSeconds)
        {
            Clock.Advance(realDeltaSeconds);
            Ticks.Update(realDeltaSeconds);
        }

        /// <summary>Call from FixedUpdate.</summary>
        public void FixedUpdate(float fixedDeltaSeconds) => Ticks.FixedUpdate(fixedDeltaSeconds);

        /// <summary>Restores the previous Services registry and bus.</summary>
        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _clockCommands.Dispose();
            _hourSubscription.Dispose();
            Events.Clear();
            Registry.Clear();
            _scope.Dispose();
        }
    }
}
