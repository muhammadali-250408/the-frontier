using System;
using System.Collections.Generic;
using System.IO;
using Frontier.Contracts;
using Frontier.Core;
using Frontier.Fakes;
using NUnit.Framework;

namespace Frontier.Fakes.Tests
{
    public class FakeSaveServiceTests
    {
        [Serializable]
        public class CounterStateV1 { public int Count; }

        [Serializable]
        public class CounterStateV2 { public int Count; public string Note; }

        private sealed class Counter : ISaveable, ISaveStateTypeProvider
        {
            public Counter(string key, int version = 1) { SaveKey = key; SchemaVersion = version; }
            public string SaveKey { get; }
            public int SchemaVersion { get; }
            public int Count;
            public string Note = "";
            public int RestoredFrom = -1;
            public bool ThrowOnCapture;
            public bool ThrowOnRestore;

            public object CaptureState()
            {
                if (ThrowOnCapture) throw new InvalidOperationException("boom");
                if (SchemaVersion == 1) return new CounterStateV1 { Count = Count };
                return new CounterStateV2 { Count = Count, Note = Note };
            }

            public void RestoreState(object state, int fromVersion)
            {
                if (ThrowOnRestore) throw new InvalidOperationException("boom");
                RestoredFrom = fromVersion;
                if (state is CounterStateV1 v1) { Count = v1.Count; Note = "migrated"; }
                else if (state is CounterStateV2 v2) { Count = v2.Count; Note = v2.Note; }
            }

            public Type GetStateType(int schemaVersion) => schemaVersion == 1 ? typeof(CounterStateV1) : typeof(CounterStateV2);
        }

        private sealed class NullSaver : ISaveable
        {
            public string SaveKey => "test.null";
            public int SchemaVersion => 1;
            public bool Restored;
            public object CaptureState() => null;
            public void RestoreState(object state, int fromVersion) { Restored = state == null; }
        }

        private static readonly DateTime Fixed = new DateTime(2026, 12, 13, 4, 0, 0, DateTimeKind.Utc);

        private static FakeSaveService NewService(GameKernel kernel, ISaveStorage storage = null)
        {
            return new FakeSaveService(kernel.Saves, kernel.Events, kernel.Clock, storage) { UtcNow = () => Fixed, GameVersion = "test" };
        }

        [Test]
        public void SaveThenLoadRestoresEverySaveable()
        {
            using (var kernel = GameKernel.Create(new DateTime(1851, 9, 14, 18, 0, 0)))
            {
                var counter = new Counter("test.counter") { Count = 7 };
                kernel.Saves.Register(counter);
                var svc = NewService(kernel);
                svc.PlaytimeSeconds = 123;

                var saved = svc.Save(SaveSlotId.Quicksave);
                Assert.That(saved.Ok, Is.True, saved.ToString());
                Assert.That(saved.Info.GameTime, Is.EqualTo(new DateTime(1851, 9, 14, 18, 0, 0)));
                Assert.That(saved.Info.SavedAtUtc, Is.EqualTo(Fixed));
                Assert.That(saved.Info.DisplayName, Does.Contain("September 14, 1851"));

                counter.Count = 0;
                kernel.Clock.SetTime(new DateTime(1852, 1, 1));
                svc.PlaytimeSeconds = 0;

                var loaded = svc.Load(SaveSlotId.Quicksave);
                Assert.That(loaded.Ok, Is.True, loaded.ToString());
                Assert.That(counter.Count, Is.EqualTo(7));
                Assert.That(counter.RestoredFrom, Is.EqualTo(1));
                Assert.That(kernel.Clock.Now, Is.EqualTo(new DateTime(1851, 9, 14, 18, 0, 0)));
                Assert.That(svc.PlaytimeSeconds, Is.EqualTo(123));
                Assert.That(loaded.FailedKeys, Is.Empty);
            }
        }

        [Test]
        public void SameStateWritesIdenticalFiles()
        {
            using (var kernel = GameKernel.Create(new DateTime(1851, 9, 14)))
            {
                kernel.Saves.Register(new Counter("b.second") { Count = 2 });
                kernel.Saves.Register(new Counter("a.first") { Count = 1 });
                var storage = new InMemorySaveStorage();
                var svc = NewService(kernel, storage);
                svc.Save(SaveSlotId.Manual(1));
                svc.Save(SaveSlotId.Manual(2));
                string one = storage.Raw["slot01"].Replace("slot01", "X");
                string two = storage.Raw["slot02"].Replace("slot02", "X");
                Assert.That(one, Is.EqualTo(two));
                Assert.That(one.IndexOf("a.first", StringComparison.Ordinal), Is.LessThan(one.IndexOf("b.second", StringComparison.Ordinal)));
            }
        }

        [Test]
        public void OldSchemaVersionIsPassedToRestore()
        {
            using (var kernel = GameKernel.Create())
            {
                var storage = new InMemorySaveStorage();
                var v1 = new Counter("test.counter", 1) { Count = 5 };
                kernel.Saves.Register(v1);
                NewService(kernel, storage).Save(SaveSlotId.Autosave);
                kernel.Saves.Unregister(v1);

                var v2 = new Counter("test.counter", 2);
                kernel.Saves.Register(v2);
                var r = NewService(kernel, storage).Load(SaveSlotId.Autosave);
                Assert.That(r.Ok, Is.True, r.ToString());
                Assert.That(v2.RestoredFrom, Is.EqualTo(1));
                Assert.That(v2.Count, Is.EqualTo(5));
                Assert.That(v2.Note, Is.EqualTo("migrated"));
            }
        }

        [Test]
        public void UnknownAndMissingKeysAreReportedNotFatal()
        {
            using (var kernel = GameKernel.Create())
            {
                var storage = new InMemorySaveStorage();
                var gone = new Counter("old.module");
                kernel.Saves.Register(gone);
                NewService(kernel, storage).Save(SaveSlotId.Quicksave);
                kernel.Saves.Unregister(gone);
                var added = new Counter("new.module") { Count = 9 };
                kernel.Saves.Register(added);

                var r = NewService(kernel, storage).Load(SaveSlotId.Quicksave);
                Assert.That(r.Ok, Is.True);
                Assert.That(r.UnknownKeys, Is.EqualTo(new[] { "old.module" }));
                Assert.That(r.MissingKeys, Is.EqualTo(new[] { "new.module" }));
                Assert.That(added.Count, Is.EqualTo(9), "missing saveables keep their state");
            }
        }

        [Test]
        public void NullStateRoundTrips()
        {
            using (var kernel = GameKernel.Create())
            {
                var n = new NullSaver();
                kernel.Saves.Register(n);
                var svc = NewService(kernel);
                Assert.That(svc.Save(SaveSlotId.Quicksave).Ok, Is.True);
                Assert.That(svc.Load(SaveSlotId.Quicksave).Ok, Is.True);
                Assert.That(n.Restored, Is.True);
            }
        }

        [Test]
        public void CaptureFailureWritesNothing()
        {
            using (var kernel = GameKernel.Create())
            {
                var storage = new InMemorySaveStorage();
                kernel.Saves.Register(new Counter("test.bad") { ThrowOnCapture = true });
                var failures = new List<SaveFailed>();
                using (kernel.Events.Subscribe<SaveFailed>(e => failures.Add(e)))
                {
                    var r = NewService(kernel, storage).Save(SaveSlotId.Quicksave);
                    Assert.That(r.Status, Is.EqualTo(SaveStatus.CaptureFailed));
                }
                Assert.That(storage.WriteCount, Is.EqualTo(0));
                Assert.That(failures.Count, Is.EqualTo(1));
                Assert.That(failures[0].WasLoad, Is.False);
            }
        }

        [Test]
        public void RestoreFailureSkipsOnlyThatSaveable()
        {
            using (var kernel = GameKernel.Create())
            {
                var bad = new Counter("a.bad") { Count = 1 };
                var good = new Counter("b.good") { Count = 2 };
                kernel.Saves.Register(bad);
                kernel.Saves.Register(good);
                var svc = NewService(kernel);
                svc.Save(SaveSlotId.Quicksave);
                good.Count = 0;
                bad.ThrowOnRestore = true;

                var r = svc.Load(SaveSlotId.Quicksave);
                Assert.That(r.Ok, Is.True);
                Assert.That(r.FailedKeys, Is.EqualTo(new[] { "a.bad" }));
                Assert.That(good.Count, Is.EqualTo(2));
            }
        }

        [Test]
        public void BadFilesAreRejected()
        {
            using (var kernel = GameKernel.Create())
            {
                var storage = new InMemorySaveStorage();
                var svc = NewService(kernel, storage);
                Assert.That(svc.Load(SaveSlotId.Quicksave).Status, Is.EqualTo(SaveStatus.SlotNotFound));
                Assert.That(svc.Load(default).Status, Is.EqualTo(SaveStatus.InvalidSlot));

                storage.Raw["quick"] = "";
                Assert.That(svc.Load(SaveSlotId.Quicksave).Status, Is.EqualTo(SaveStatus.Corrupt));
                storage.Raw["quick"] = "this is not json";
                Assert.That(svc.Load(SaveSlotId.Quicksave).Status, Is.EqualTo(SaveStatus.Corrupt));
                storage.Raw["quick"] = "{\"FormatVersion\":999,\"Header\":{},\"Entries\":[]}";
                Assert.That(svc.Load(SaveSlotId.Quicksave).Status, Is.EqualTo(SaveStatus.NewerFormat));
                Assert.That(svc.TryGetInfo(SaveSlotId.Quicksave, out _), Is.False);
            }
        }

        [Test]
        public void StorageErrorsAreReported()
        {
            using (var kernel = GameKernel.Create())
            {
                var storage = new InMemorySaveStorage { FailWrites = true };
                Assert.That(NewService(kernel, storage).Save(SaveSlotId.Quicksave).Status, Is.EqualTo(SaveStatus.StorageError));
            }
        }

        [Test]
        public void EventsFireInOrder()
        {
            using (var kernel = GameKernel.Create())
            {
                var log = new List<string>();
                var svc = NewService(kernel);
                using (kernel.Events.Subscribe<GameSaving>(e => log.Add("saving " + e.Slot)))
                using (kernel.Events.Subscribe<GameSaved>(e => log.Add("saved " + e.Slot)))
                using (kernel.Events.Subscribe<GameLoading>(e => log.Add("loading " + e.Slot)))
                using (kernel.Events.Subscribe<GameLoaded>(e => log.Add("loaded " + e.Slot)))
                {
                    svc.Save(SaveSlotId.Quicksave);
                    svc.Load(SaveSlotId.Quicksave);
                }
                Assert.That(log, Is.EqualTo(new[] { "saving quick", "saved quick", "loading quick", "loaded quick" }));
            }
        }

        [Test]
        public void ReentrantCallsAreBusy()
        {
            using (var kernel = GameKernel.Create())
            {
                var svc = NewService(kernel);
                SaveStatus inner = SaveStatus.Ok;
                bool busyInside = false;
                using (kernel.Events.Subscribe<GameSaving>(e => { busyInside = svc.IsBusy; inner = svc.Save(SaveSlotId.Autosave).Status; }))
                    Assert.That(svc.Save(SaveSlotId.Quicksave).Ok, Is.True);
                Assert.That(busyInside, Is.True);
                Assert.That(inner, Is.EqualTo(SaveStatus.Busy));
                Assert.That(svc.IsBusy, Is.False);
            }
        }

        [Test]
        public void ListSlotsNewestFirstAndDelete()
        {
            using (var kernel = GameKernel.Create())
            {
                var svc = NewService(kernel);
                svc.UtcNow = () => Fixed;
                svc.Save(SaveSlotId.Manual(1), "older");
                svc.UtcNow = () => Fixed.AddHours(1);
                svc.Save(SaveSlotId.Manual(2), "newer");

                var list = svc.ListSlots();
                Assert.That(list.Count, Is.EqualTo(2));
                Assert.That(list[0].DisplayName, Is.EqualTo("newer"));
                Assert.That(list[1].Slot, Is.EqualTo(SaveSlotId.Manual(1)));

                Assert.That(svc.Delete(SaveSlotId.Manual(1)).Ok, Is.True);
                Assert.That(svc.Exists(SaveSlotId.Manual(1)), Is.False);
                Assert.That(svc.Delete(SaveSlotId.Manual(1)).Status, Is.EqualTo(SaveStatus.SlotNotFound));
            }
        }

        [Test]
        public void DirectoryStorageRoundTrips()
        {
            string folder = Path.Combine(Path.GetTempPath(), "frontier-save-test-" + Guid.NewGuid().ToString("N"));
            try
            {
                using (var kernel = GameKernel.Create())
                {
                    var counter = new Counter("test.counter") { Count = 42 };
                    kernel.Saves.Register(counter);
                    var storage = new DirectorySaveStorage(folder);
                    var svc = NewService(kernel, storage);
                    Assert.That(svc.Save(SaveSlotId.Quicksave).Ok, Is.True);
                    Assert.That(svc.Save(SaveSlotId.Quicksave).Ok, Is.True, "overwrite goes through the temp file");
                    Assert.That(File.Exists(Path.Combine(folder, "quick.json")), Is.True);
                    Assert.That(File.Exists(Path.Combine(folder, "quick.json.tmp")), Is.False);
                    Assert.That(storage.List(), Is.EqualTo(new[] { SaveSlotId.Quicksave }));

                    counter.Count = 0;
                    var fresh = NewService(kernel, new DirectorySaveStorage(folder));
                    Assert.That(fresh.Load(SaveSlotId.Quicksave).Ok, Is.True);
                    Assert.That(counter.Count, Is.EqualTo(42));
                }
            }
            finally
            {
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }
    }
}
