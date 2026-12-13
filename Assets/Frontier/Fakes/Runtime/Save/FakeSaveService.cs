using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Frontier.Contracts;
using Frontier.Core;
using UnityEngine;

namespace Frontier.Fakes
{
    /// <summary>
    /// Simple JSON-backed <see cref="ISaveService"/>: captures every <see cref="ISaveable"/> in an
    /// <see cref="ISaveRegistry"/> with <see cref="JsonUtility"/>, wraps them in <see cref="SaveFileData"/> and writes
    /// the text to an <see cref="ISaveStorage"/> (in memory unless one is given). Synchronous and deterministic when
    /// <see cref="UtcNow"/> is set. Good enough to build and test save/load in every module before the real Save
    /// module exists, and its files use the shared format, so they stay loadable later.
    /// </summary>
    /// <remarks>
    /// DTO rules (same as the real module): a [Serializable] class or struct with public fields that JsonUtility can
    /// write. No UnityEngine.Object references, no dictionaries, no top-level arrays or primitives. Use definition
    /// ids and <see cref="WorldObjectId"/> instead of references. A saveable may capture null to save nothing.
    /// </remarks>
    public sealed class FakeSaveService : ISaveService
    {
        private readonly ISaveRegistry _registry;
        private readonly IEventBus _events;
        private readonly IGameClock _clock;
        private readonly Dictionary<string, Type> _typeCache = new Dictionary<string, Type>(StringComparer.Ordinal);
        private bool _busy;

        public FakeSaveService(ISaveRegistry registry, IEventBus events = null, IGameClock clock = null, ISaveStorage storage = null)
        {
            _registry = registry ?? throw new ArgumentNullException(nameof(registry));
            _events = events;
            _clock = clock;
            Storage = storage ?? new InMemorySaveStorage();
        }

        public ISaveStorage Storage { get; }

        /// <summary>Total real seconds played. The fake does not count it by itself: set it, or add to it each frame. Restored on load.</summary>
        public double PlaytimeSeconds { get; set; }

        /// <summary>Written to the header. Defaults to <see cref="Application.version"/>.</summary>
        public string GameVersion { get; set; } = Application.version;

        /// <summary>Clock for <see cref="SaveHeader.SavedAtUtcTicks"/>. Replace in tests for deterministic files.</summary>
        public Func<DateTime> UtcNow { get; set; } = () => DateTime.UtcNow;

        /// <summary>Pretty-print the JSON (easier to diff by hand). Default true.</summary>
        public bool PrettyPrint { get; set; } = true;

        public bool IsBusy => _busy;

        public SaveResult Save(SaveSlotId slot, string displayName = null)
        {
            if (!slot.IsValid) return Fail(SaveStatus.InvalidSlot, slot, "invalid slot id", false);
            if (_busy) return SaveResult.Fail(SaveStatus.Busy, slot, "a save or load is already running");
            _busy = true;
            try
            {
                _events?.Publish(new GameSaving { Slot = slot });

                var file = new SaveFileData { FormatVersion = SaveFormat.CurrentVersion };
                file.Header = BuildHeader(slot, displayName);

                var saveables = new List<ISaveable>(_registry.All);
                foreach (var s in saveables)
                {
                    string error;
                    var entry = CaptureEntry(s, out error);
                    if (entry == null) return Fail(SaveStatus.CaptureFailed, slot, error, false);
                    file.Entries.Add(entry);
                }
                file.Entries.Sort((a, b) => string.CompareOrdinal(a.Key, b.Key));

                string text = JsonUtility.ToJson(file, PrettyPrint);
                try { Storage.Write(slot, text); }
                catch (Exception e) { return Fail(SaveStatus.StorageError, slot, e.Message, false); }

                var info = SaveSlotInfo.FromFile(slot, file);
                _events?.Publish(new GameSaved { Slot = slot, Info = info });
                return SaveResult.Success(slot, info, $"{file.Entries.Count} entries");
            }
            finally { _busy = false; }
        }

        public SaveResult Load(SaveSlotId slot)
        {
            if (!slot.IsValid) return Fail(SaveStatus.InvalidSlot, slot, "invalid slot id", true);
            if (_busy) return SaveResult.Fail(SaveStatus.Busy, slot, "a save or load is already running");
            _busy = true;
            try
            {
                var read = ReadFile(slot, out SaveFileData file);
                if (read.Status != SaveStatus.Ok) return Fail(read.Status, slot, read.Message, true);

                var info = SaveSlotInfo.FromFile(slot, file);
                _events?.Publish(new GameLoading { Slot = slot, Info = info });

                var missing = new List<string>();
                var failed = new List<string>();
                var seen = new HashSet<string>(StringComparer.Ordinal);
                var saveables = new List<ISaveable>(_registry.All);
                foreach (var s in saveables)
                {
                    seen.Add(s.SaveKey);
                    var entry = file.FindEntry(s.SaveKey);
                    if (entry == null) { missing.Add(s.SaveKey); continue; }
                    if (!RestoreEntry(s, entry, out string error))
                    {
                        failed.Add(s.SaveKey);
                        Log.Warn("Save", $"{s.SaveKey}: {error}");
                    }
                }

                var unknown = new List<string>();
                foreach (var e in file.Entries)
                    if (e != null && !seen.Contains(e.Key)) unknown.Add(e.Key);

                PlaytimeSeconds = file.Header.PlaytimeSeconds;
                _events?.Publish(new GameLoaded { Slot = slot, Info = info, FailedCount = failed.Count });

                var result = SaveResult.Success(slot, info, Summary(unknown, missing, failed));
                result.UnknownKeys = unknown.ToArray();
                result.MissingKeys = missing.ToArray();
                result.FailedKeys = failed.ToArray();
                return result;
            }
            finally { _busy = false; }
        }

        public SaveResult Delete(SaveSlotId slot)
        {
            if (!slot.IsValid) return SaveResult.Fail(SaveStatus.InvalidSlot, slot, "invalid slot id");
            if (_busy) return SaveResult.Fail(SaveStatus.Busy, slot, "a save or load is already running");
            try
            {
                return Storage.Delete(slot)
                    ? SaveResult.Success(slot, default, "deleted")
                    : SaveResult.Fail(SaveStatus.SlotNotFound, slot, "no save in this slot");
            }
            catch (Exception e) { return SaveResult.Fail(SaveStatus.StorageError, slot, e.Message); }
        }

        public bool Exists(SaveSlotId slot) => slot.IsValid && Storage.Exists(slot);

        public bool TryGetInfo(SaveSlotId slot, out SaveSlotInfo info)
        {
            info = default;
            if (!slot.IsValid) return false;
            if (ReadFile(slot, out SaveFileData file).Status != SaveStatus.Ok) return false;
            info = SaveSlotInfo.FromFile(slot, file);
            return true;
        }

        public IReadOnlyList<SaveSlotInfo> ListSlots()
        {
            var list = new List<SaveSlotInfo>();
            foreach (var slot in Storage.List())
                if (TryGetInfo(slot, out var info)) list.Add(info);
            list.Sort((a, b) =>
            {
                int c = b.SavedAtUtc.CompareTo(a.SavedAtUtc);
                return c != 0 ? c : string.CompareOrdinal(a.Slot.Value, b.Slot.Value);
            });
            return list;
        }

        /// <summary>Registers <c>save [slot]</c>, <c>load [slot]</c>, <c>save.list</c> and <c>save.delete &lt;slot&gt;</c>. Slot defaults to "quick".</summary>
        public void RegisterCommands(FakeContext ctx)
        {
            ctx.Command("save", "save [slot] [display name]", args =>
            {
                var slot = ParseSlot(args, 0);
                string name = args.Length > 1 ? string.Join(" ", args, 1, args.Length - 1) : null;
                var r = Save(slot, name);
                if (!r.Ok) throw new DebugCommandException(r.ToString());
                return $"saved {slot} ({r.Message})";
            });
            ctx.Command("load", "load [slot]", args =>
            {
                var slot = ParseSlot(args, 0);
                var r = Load(slot);
                if (!r.Ok) throw new DebugCommandException(r.ToString());
                return $"loaded {slot}" + (string.IsNullOrEmpty(r.Message) ? "" : " (" + r.Message + ")");
            });
            ctx.Command("save.list", "save.list", args =>
            {
                var slots = ListSlots();
                if (slots.Count == 0) return "no saves";
                var sb = new StringBuilder();
                foreach (var s in slots)
                {
                    if (sb.Length > 0) sb.Append('\n');
                    sb.Append(s.Slot.Value).Append("  ").Append(s.DisplayName)
                      .Append("  saved ").Append(s.SavedAtUtc.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)).Append(" UTC");
                }
                return sb.ToString();
            });
            ctx.Command("save.delete", "save.delete <slot>", args =>
            {
                if (args.Length < 1) throw new DebugCommandException("usage: save.delete <slot>");
                var slot = ParseSlot(args, 0);
                var r = Delete(slot);
                if (!r.Ok) throw new DebugCommandException(r.ToString());
                return $"deleted {slot}";
            });
        }

        // ---- internals ----

        private static SaveSlotId ParseSlot(string[] args, int index)
        {
            if (args.Length <= index) return SaveSlotId.Quicksave;
            if (!SaveSlotId.TryParse(args[index], out var slot))
                throw new DebugCommandException($"'{args[index]}' is not a slot id (a-z, 0-9, '-', '_')");
            return slot;
        }

        private SaveHeader BuildHeader(SaveSlotId slot, string displayName)
        {
            var h = new SaveHeader
            {
                SlotId = slot.Value,
                SavedAtUtcTicks = UtcNow().ToUniversalTime().Ticks,
                PlaytimeSeconds = PlaytimeSeconds,
                GameVersion = GameVersion ?? string.Empty,
            };
            if (_clock != null)
            {
                h.GameTimeTicks = _clock.Now.Ticks;
                h.DayIndex = _clock.DayIndex;
            }
            h.DisplayName = displayName ?? (_clock != null
                ? $"Day {_clock.DayIndex + 1}, {_clock.Now.ToString("MMMM d, yyyy", CultureInfo.InvariantCulture)}"
                : slot.Value);
            return h;
        }

        private SaveResult ReadFile(SaveSlotId slot, out SaveFileData file)
        {
            file = null;
            string text = null;
            try
            {
                if (!Storage.TryRead(slot, out text)) return SaveResult.Fail(SaveStatus.SlotNotFound, slot, "no save in this slot");
            }
            catch (Exception e) { return SaveResult.Fail(SaveStatus.StorageError, slot, e.Message); }

            if (string.IsNullOrWhiteSpace(text)) return SaveResult.Fail(SaveStatus.Corrupt, slot, "file is empty");
            try { file = JsonUtility.FromJson<SaveFileData>(text); }
            catch (Exception e) { return SaveResult.Fail(SaveStatus.Corrupt, slot, "not valid JSON: " + e.Message); }

            if (file == null || file.Header == null || file.FormatVersion <= 0)
                return SaveResult.Fail(SaveStatus.Corrupt, slot, "missing header or format version");
            if (file.FormatVersion > SaveFormat.CurrentVersion)
                return SaveResult.Fail(SaveStatus.NewerFormat, slot, $"format {file.FormatVersion} is newer than this build ({SaveFormat.CurrentVersion})");
            if (file.Entries == null) file.Entries = new List<SaveEntryData>();
            return SaveResult.Success(slot, default);
        }

        private static SaveEntryData CaptureEntry(ISaveable s, out string error)
        {
            error = null;
            object state;
            try { state = s.CaptureState(); }
            catch (Exception e)
            {
                error = $"{s.SaveKey} threw in CaptureState: {e.GetType().Name}: {e.Message}";
                Log.Warn("Save", error);
                return null;
            }

            var entry = new SaveEntryData { Key = s.SaveKey, SchemaVersion = s.SchemaVersion };
            if (state == null) return entry;

            var type = state.GetType();
            if (!IsSerializableDto(type))
            {
                error = $"{s.SaveKey}: {type.FullName} is not a [Serializable] class or struct JsonUtility can write";
                return null;
            }
            entry.StateType = type.FullName + ", " + type.Assembly.GetName().Name;
            try { entry.Json = JsonUtility.ToJson(state); }
            catch (Exception e)
            {
                error = $"{s.SaveKey}: JsonUtility failed: {e.Message}";
                return null;
            }
            return entry;
        }

        private bool RestoreEntry(ISaveable s, SaveEntryData entry, out string error)
        {
            error = null;
            object state = null;
            if (!string.IsNullOrEmpty(entry.Json))
            {
                Type type = null;
                if (s is ISaveStateTypeProvider provider) type = provider.GetStateType(entry.SchemaVersion);
                if (type == null) type = ResolveType(entry.StateType);
                if (type == null)
                {
                    error = $"state type '{entry.StateType}' not found";
                    return false;
                }
                try { state = JsonUtility.FromJson(entry.Json, type); }
                catch (Exception e)
                {
                    error = $"could not read state as {type.Name}: {e.Message}";
                    return false;
                }
            }
            try { s.RestoreState(state, entry.SchemaVersion); }
            catch (Exception e)
            {
                error = $"threw in RestoreState: {e.GetType().Name}: {e.Message}";
                return false;
            }
            return true;
        }

        private Type ResolveType(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (_typeCache.TryGetValue(name, out var cached)) return cached;
            Type t = Type.GetType(name, false);
            if (t == null)
            {
                int comma = name.IndexOf(',');
                string fullName = comma >= 0 ? name.Substring(0, comma).Trim() : name;
                foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
                {
                    t = asm.GetType(fullName, false);
                    if (t != null) break;
                }
            }
            _typeCache[name] = t;
            return t;
        }

        private static bool IsSerializableDto(Type t)
        {
            if (t.IsPrimitive || t.IsEnum || t == typeof(string) || t.IsArray) return false;
            if (typeof(UnityEngine.Object).IsAssignableFrom(t)) return false;
            if (t.IsGenericType) return false;
            return t.IsSerializable;
        }

        private static string Summary(List<string> unknown, List<string> missing, List<string> failed)
        {
            var parts = new List<string>();
            if (unknown.Count > 0) parts.Add($"{unknown.Count} unknown");
            if (missing.Count > 0) parts.Add($"{missing.Count} missing");
            if (failed.Count > 0) parts.Add($"{failed.Count} failed");
            return string.Join(", ", parts);
        }

        private SaveResult Fail(SaveStatus status, SaveSlotId slot, string message, bool wasLoad)
        {
            _events?.Publish(new SaveFailed { Slot = slot, WasLoad = wasLoad, Status = status, Message = message ?? string.Empty });
            return SaveResult.Fail(status, slot, message);
        }
    }
}
