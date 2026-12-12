using System;
using System.Collections.Generic;

namespace Frontier.Core
{
    /// <summary>
    /// Registry of debug console / cheat commands. Every module registers commands that put the game in any state
    /// in seconds ("weather.set storm", "time.set 18:00", "spawn elk 3"). Play-mode smoke tests drive the game
    /// through the same commands.
    /// </summary>
    /// <remarks>
    /// Names are lowercase, dotted, domain first: "time.set", "stats.set". Arguments are whitespace separated;
    /// double quotes group an argument containing spaces. A handler returns a short result line for the console
    /// and throws <see cref="DebugCommandException"/> for bad input.
    /// </remarks>
    public interface IDebugCommands
    {
        /// <summary>Register a command. Dispose the handle to remove it. Throws if the name is taken.</summary>
        IDisposable Register(string name, string usage, Func<string[], string> handler);

        /// <summary>Run one command line. Never throws: errors come back as a result with <see cref="DebugCommandResult.Success"/> false.</summary>
        DebugCommandResult Execute(string commandLine);

        /// <summary>All registered commands, sorted by name.</summary>
        IReadOnlyList<DebugCommandInfo> Commands { get; }
    }

    public struct DebugCommandInfo
    {
        public string Name;
        public string Usage;
    }

    public struct DebugCommandResult
    {
        public bool Success;
        public string Output;

        public static DebugCommandResult Ok(string output) => new DebugCommandResult { Success = true, Output = output ?? string.Empty };
        public static DebugCommandResult Fail(string output) => new DebugCommandResult { Success = false, Output = output ?? string.Empty };
        public override string ToString() => (Success ? "" : "error: ") + Output;
    }

    /// <summary>Throw from a command handler to report bad arguments; the message is shown in the console.</summary>
    public sealed class DebugCommandException : Exception
    {
        public DebugCommandException(string message) : base(message) { }
    }
}
