using System;
using Frontier.Contracts;
using Frontier.Core;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Contracts.Tests
{
    public class SaveContractsTests
    {
        [Test]
        public void SlotIdsValidate()
        {
            Assert.That(SaveSlotId.Autosave.Value, Is.EqualTo("auto"));
            Assert.That(SaveSlotId.Quicksave.Value, Is.EqualTo("quick"));
            Assert.That(SaveSlotId.Manual(3).Value, Is.EqualTo("slot03"));
            Assert.Throws<ArgumentOutOfRangeException>(() => SaveSlotId.Manual(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => SaveSlotId.Manual(100));

            Assert.That(SaveSlotId.TryParse("my-camp_2", out var ok), Is.True);
            Assert.That(ok.IsValid, Is.True);
            foreach (var bad in new[] { null, "", "Upper", "has space", "../x", "a.b", new string('a', SaveSlotId.MaxLength + 1) })
                Assert.That(SaveSlotId.TryParse(bad, out _), Is.False, bad ?? "null");
            Assert.That(default(SaveSlotId).IsValid, Is.False);
            Assert.Throws<ArgumentException>(() => new SaveSlotId("A"));
        }

        [Test]
        public void SlotIdEqualityAndJson()
        {
            Assert.That(new SaveSlotId("slot01") == SaveSlotId.Manual(1), Is.True);
            Assert.That(SaveSlotId.Autosave != SaveSlotId.Quicksave, Is.True);
            var json = JsonUtility.ToJson(new SlotHolder { Slot = SaveSlotId.Manual(7) });
            Assert.That(JsonUtility.FromJson<SlotHolder>(json).Slot, Is.EqualTo(SaveSlotId.Manual(7)));
        }

        [Serializable]
        private class SlotHolder { public SaveSlotId Slot; public WorldObjectId Obj; }

        [Test]
        public void DerivedWorldObjectIdsAreStable()
        {
            var a = WorldObjectId.Derive("tree:cell(12,-4):17");
            var b = WorldObjectId.Derive("tree:cell(12,-4):17");
            var c = WorldObjectId.Derive("tree:cell(12,-4):18");
            Assert.That(a, Is.EqualTo(b));
            Assert.That(a, Is.Not.EqualTo(c));
            Assert.That(a.IsValid, Is.True);
            Assert.That(a.Value.Length, Is.EqualTo(WorldObjectId.HexLength));
            // Pinned: changing the hash would orphan every saved world object.
            Assert.That(WorldObjectId.Derive("a").Value, Is.EqualTo("af63dc4c8601ec8ce5c9b63722c2ee79"));
            Assert.Throws<ArgumentException>(() => WorldObjectId.Derive(""));
        }

        [Test]
        public void RandomWorldObjectIdsParseAndRoundTrip()
        {
            var id = WorldObjectId.NewRandom();
            Assert.That(id.IsValid, Is.True);
            Assert.That(id, Is.Not.EqualTo(WorldObjectId.NewRandom()));
            Assert.That(WorldObjectId.Parse(id.Value), Is.EqualTo(id));
            Assert.That(WorldObjectId.TryParse(id.Value.ToUpperInvariant(), out var upper) && upper == id, Is.True);
            Assert.That(WorldObjectId.TryParse(Guid.Empty.ToString("D"), out var dashed) && dashed.IsValid, Is.True);
            Assert.That(WorldObjectId.TryParse("xyz", out _), Is.False);
            Assert.That(WorldObjectId.None.IsValid, Is.False);
            Assert.That(WorldObjectId.None.ToString(), Is.EqualTo("none"));

            var json = JsonUtility.ToJson(new SlotHolder { Obj = id });
            Assert.That(JsonUtility.FromJson<SlotHolder>(json).Obj, Is.EqualTo(id));
        }

        [Test]
        public void SaveFileRoundTripsThroughJsonUtility()
        {
            var file = new SaveFileData();
            file.Header.SlotId = "quick";
            file.Header.GameTimeTicks = new DateTime(1851, 9, 14, 18, 0, 0).Ticks;
            file.Entries.Add(new SaveEntryData { Key = "core.clock", SchemaVersion = 2, StateType = "X, Y", Json = "{\"a\":1}" });
            var back = JsonUtility.FromJson<SaveFileData>(JsonUtility.ToJson(file));
            Assert.That(back.FormatVersion, Is.EqualTo(SaveFormat.CurrentVersion));
            Assert.That(back.FindEntry("core.clock").Json, Is.EqualTo("{\"a\":1}"));
            Assert.That(back.FindEntry("nope"), Is.Null);

            var info = SaveSlotInfo.FromFile(SaveSlotId.Quicksave, back);
            Assert.That(info.GameTime, Is.EqualTo(new DateTime(1851, 9, 14, 18, 0, 0)));
            Assert.That(info.SavedAtUtc.Kind, Is.EqualTo(DateTimeKind.Utc));
        }

        [Test]
        public void StatusNumbersArePinned()
        {
            Assert.That((int)SaveStatus.Ok, Is.EqualTo(0));
            Assert.That((int)SaveStatus.SlotNotFound, Is.EqualTo(1));
            Assert.That((int)SaveStatus.Corrupt, Is.EqualTo(2));
            Assert.That((int)SaveStatus.NewerFormat, Is.EqualTo(3));
            Assert.That((int)SaveStatus.StorageError, Is.EqualTo(4));
            Assert.That((int)SaveStatus.Busy, Is.EqualTo(5));
            Assert.That((int)SaveStatus.InvalidSlot, Is.EqualTo(6));
            Assert.That((int)SaveStatus.CaptureFailed, Is.EqualTo(7));
        }

        [Test]
        public void EventsAreGameEvents()
        {
            foreach (var t in new[] { typeof(GameSaving), typeof(GameSaved), typeof(GameLoading), typeof(GameLoaded), typeof(SaveFailed) })
                Assert.That(typeof(IGameEvent).IsAssignableFrom(t) && t.IsValueType, Is.True, t.Name);
        }
    }
}
