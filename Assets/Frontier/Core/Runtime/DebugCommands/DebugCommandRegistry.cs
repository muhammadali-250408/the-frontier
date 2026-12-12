using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Frontier.Core
{
    /// <summary>Default <see cref="IDebugCommands"/>. Includes a built-in "help" command.</summary>
    public sealed class DebugCommandRegistry : IDebugCommands
    {
        private sealed class Command : IDisposable
        {
            public DebugCommandRegistry Owner;
            public string Name;
            public string Usage;
            public Func<string[], string> Handler;

            public void Dispose()
            {
                if (Owner == null) return;
                Owner.Remove(this);
                Owner = null;
            }
        }

        private readonly SortedDictionary<string, Command> _commands = new SortedDictionary<string, Command>(StringComparer.Ordinal);
        private List<DebugCommandInfo> _cache;

        public DebugCommandRegistry()
        {
            Register("help", "help [prefix] - list commands", Help);
        }

        public IDisposable Register(string name, string usage, Func<string[], string> handler)
        {
            if (string.IsNullOrWhiteSpace(name) || name.IndexOf(' ') >= 0) throw new ArgumentException("Command name must be one non-empty word", nameof(name));
            if (handler == null) throw new ArgumentNullException(nameof(handler));
            name = name.ToLowerInvariant();
            if (_commands.ContainsKey(name)) throw new InvalidOperationException($"Debug command '{name}' is already registered.");
            var c = new Command { Owner = this, Name = name, Usage = usage ?? name, Handler = handler };
            _commands.Add(name, c);
            _cache = null;
            return c;
        }

        public DebugCommandResult Execute(string commandLine)
        {
            var tokens = Tokenize(commandLine);
            if (tokens.Count == 0) return DebugCommandResult.Fail("empty command");
            string name = tokens[0].ToLowerInvariant();
            if (!_commands.TryGetValue(name, out var cmd)) return DebugCommandResult.Fail($"unknown command '{name}' (try 'help')");
            var args = tokens.GetRange(1, tokens.Count - 1).ToArray();
            try
            {
                return DebugCommandResult.Ok(cmd.Handler(args));
            }
            catch (DebugCommandException e)
            {
                return DebugCommandResult.Fail($"{e.Message}. Usage: {cmd.Usage}");
            }
            catch (Exception e)
            {
                Log.Exception(e);
                return DebugCommandResult.Fail($"{name} failed: {e.Message}");
            }
        }

        public IReadOnlyList<DebugCommandInfo> Commands
        {
            get
            {
                if (_cache == null)
                {
                    _cache = new List<DebugCommandInfo>(_commands.Count);
                    foreach (var c in _commands.Values) _cache.Add(new DebugCommandInfo { Name = c.Name, Usage = c.Usage });
                }
                return _cache;
            }
        }

        private void Remove(Command c)
        {
            if (_commands.TryGetValue(c.Name, out var existing) && ReferenceEquals(existing, c))
            {
                _commands.Remove(c.Name);
                _cache = null;
            }
        }

        private string Help(string[] args)
        {
            string prefix = args.Length > 0 ? args[0].ToLowerInvariant() : string.Empty;
            var sb = new StringBuilder();
            foreach (var c in _commands.Values)
            {
                if (prefix.Length > 0 && !c.Name.StartsWith(prefix, StringComparison.Ordinal)) continue;
                if (sb.Length > 0) sb.Append('\n');
                sb.Append(c.Usage);
            }
            return sb.ToString();
        }

        /// <summary>Split on whitespace; double quotes group. Exposed for tests.</summary>
        public static List<string> Tokenize(string line)
        {
            var result = new List<string>();
            if (string.IsNullOrEmpty(line)) return result;
            var sb = new StringBuilder();
            bool inQuotes = false, any = false;
            foreach (char ch in line)
            {
                if (ch == '"') { inQuotes = !inQuotes; any = true; continue; }
                if (!inQuotes && char.IsWhiteSpace(ch))
                {
                    if (any) { result.Add(sb.ToString()); sb.Clear(); any = false; }
                    continue;
                }
                sb.Append(ch); any = true;
            }
            if (any) result.Add(sb.ToString());
            return result;
        }

        // --- Argument helpers for command handlers ---

        public static float ParseFloat(string[] args, int index, string what)
        {
            if (index >= args.Length) throw new DebugCommandException($"missing {what}");
            if (!float.TryParse(args[index], NumberStyles.Float, CultureInfo.InvariantCulture, out float v)) throw new DebugCommandException($"'{args[index]}' is not a number");
            return v;
        }

        public static int ParseInt(string[] args, int index, string what)
        {
            if (index >= args.Length) throw new DebugCommandException($"missing {what}");
            if (!int.TryParse(args[index], NumberStyles.Integer, CultureInfo.InvariantCulture, out int v)) throw new DebugCommandException($"'{args[index]}' is not a whole number");
            return v;
        }

        public static string Require(string[] args, int index, string what)
        {
            if (index >= args.Length) throw new DebugCommandException($"missing {what}");
            return args[index];
        }
    }
}
