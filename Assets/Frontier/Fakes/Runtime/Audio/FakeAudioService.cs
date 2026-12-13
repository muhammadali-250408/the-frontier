using System.Collections.Generic;
using Frontier.Contracts;
using Frontier.Core;
using UnityEngine;

namespace Frontier.Fakes
{
    /// <summary>
    /// Records every <see cref="IAudioService.Play"/> call and keeps simple instance bookkeeping; plays nothing.
    /// Follows the contract for ids, cooldown, instance stealing, AI noise forwarding and captions, so consumers can
    /// test against it. One-shots stay "playing" until <see cref="CompleteOneShots"/>; loops until stopped.
    /// Time for cooldowns and noise timestamps is <see cref="NowSeconds"/>, which only tests move.
    /// </summary>
    public sealed class FakeAudioService : IAudioService
    {
        public struct PlayRecord
        {
            public SoundHandle Handle;
            public SoundRequest Request;
            public AudioEventDefinition Definition;
            /// <summary>True if this play also emitted an AI noise.</summary>
            public bool EmittedNoise;
        }

        private struct Instance
        {
            public SoundHandle Handle;
            public AudioEventDefinition Definition;
            public Vector3 Position;
            public float OffsetDb;
        }

        private readonly Dictionary<string, AudioEventDefinition> _definitions = new Dictionary<string, AudioEventDefinition>();
        private readonly Dictionary<string, double> _lastPlayed = new Dictionary<string, double>();
        private readonly List<Instance> _playing = new List<Instance>();
        private readonly List<PlayRecord> _played = new List<PlayRecord>();
        private readonly HashSet<string> _unknownIds = new HashSet<string>();
        private readonly float[] _busVolumes = { 1f, 1f, 1f, 1f, 1f };
        private readonly IDefinitionCatalog _catalog;
        private readonly IEventBus _events;
        private int _nextHandle = 1;

        public FakeAudioService(IDefinitionCatalog catalog = null, INoiseService noise = null, IEventBus events = null)
        {
            _catalog = catalog;
            Noise = noise;
            _events = events;
        }

        /// <summary>Where AI noise goes. Null = noise is dropped (still recorded in <see cref="PlayRecord.EmittedNoise"/>).</summary>
        public INoiseService Noise { get; set; }

        /// <summary>Game time in seconds, used for cooldowns and noise timestamps.</summary>
        public double NowSeconds { get; set; }

        /// <summary>Every successful play, oldest first.</summary>
        public IReadOnlyList<PlayRecord> Played => _played;

        /// <summary>Ids that were requested but not found.</summary>
        public IReadOnlyCollection<string> UnknownIds => _unknownIds;

        public int PlayingCount => _playing.Count;

        public AudioSnapshot Snapshot { get; private set; } = AudioSnapshot.Default;

        /// <summary>Add a definition directly (tests without a catalog). Overrides a catalog entry with the same id.</summary>
        public void Register(AudioEventDefinition definition)
        {
            if (definition != null && !string.IsNullOrEmpty(definition.Id)) _definitions[definition.Id] = definition;
        }

        public SoundHandle Play(SoundRequest request)
        {
            var def = Resolve(request.EventId);
            if (def == null)
            {
                if (request.EventId != null && _unknownIds.Add(request.EventId))
                    Log.Warn("Audio", $"Unknown audio event '{request.EventId}'.");
                return SoundHandle.None;
            }

            if (def.CooldownSeconds > 0f && _lastPlayed.TryGetValue(def.Id, out double last) && NowSeconds - last < def.CooldownSeconds)
                return SoundHandle.None;
            _lastPlayed[def.Id] = NowSeconds;

            if (def.MaxInstances > 0)
            {
                int count = 0, oldest = -1;
                for (int i = 0; i < _playing.Count; i++)
                {
                    if (_playing[i].Definition != def) continue;
                    if (oldest < 0) oldest = i;
                    count++;
                }
                if (count >= def.MaxInstances) _playing.RemoveAt(oldest);
            }

            var handle = new SoundHandle(_nextHandle++);
            Vector3 pos = request.ResolvePosition();
            _playing.Add(new Instance { Handle = handle, Definition = def, Position = pos, OffsetDb = request.EffectiveOffsetDb });

            bool emitted = false;
            if (!request.SuppressNoise && def.TryMakeNoise(pos, request.SourceId, NowSeconds, request.EffectiveOffsetDb, out var noise))
            {
                emitted = true;
                Noise?.Emit(noise);
            }

            if (!string.IsNullOrEmpty(def.Caption))
                _events?.Publish(new SoundCaptioned { EventId = def.Id, Caption = def.Caption, Position = pos, Spatial = def.Spatial });

            _played.Add(new PlayRecord { Handle = handle, Request = request, Definition = def, EmittedNoise = emitted });
            return handle;
        }

        public bool Stop(SoundHandle handle, float fadeSeconds = 0f)
        {
            int i = IndexOf(handle);
            if (i < 0) return false;
            _playing.RemoveAt(i);
            return true;
        }

        public bool IsPlaying(SoundHandle handle) => IndexOf(handle) >= 0;

        public bool SetPosition(SoundHandle handle, Vector3 position)
        {
            int i = IndexOf(handle);
            if (i < 0) return false;
            var inst = _playing[i]; inst.Position = position; _playing[i] = inst;
            return true;
        }

        public bool SetVolumeOffsetDb(SoundHandle handle, float offsetDb)
        {
            int i = IndexOf(handle);
            if (i < 0) return false;
            var inst = _playing[i]; inst.OffsetDb = Mathf.Min(offsetDb, SoundRequest.MaxVolumeOffsetDb); _playing[i] = inst;
            return true;
        }

        /// <summary>Position of a playing sound, for tests. False if it is not playing.</summary>
        public bool TryGetPosition(SoundHandle handle, out Vector3 position)
        {
            int i = IndexOf(handle);
            position = i >= 0 ? _playing[i].Position : default;
            return i >= 0;
        }

        /// <summary>Volume offset of a playing sound, for tests. False if it is not playing.</summary>
        public bool TryGetVolumeOffsetDb(SoundHandle handle, out float offsetDb)
        {
            int i = IndexOf(handle);
            offsetDb = i >= 0 ? _playing[i].OffsetDb : 0f;
            return i >= 0;
        }

        public float GetBusVolume01(AudioBus bus) => _busVolumes[(int)bus];

        public void SetBusVolume01(AudioBus bus, float volume01) => _busVolumes[(int)bus] = Mathf.Clamp01(volume01);

        public void SetSnapshot(AudioSnapshot snapshot, float fadeSeconds = 0.5f) => Snapshot = snapshot;

        public void StopAll() => _playing.Clear();

        /// <summary>Ends every playing one-shot, as if their clips finished. Loops keep playing.</summary>
        public void CompleteOneShots() => _playing.RemoveAll(p => !p.Definition.Loop);

        /// <summary>Forget the play history (not what is playing).</summary>
        public void ClearHistory() => _played.Clear();

        private AudioEventDefinition Resolve(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (_definitions.TryGetValue(id, out var d)) return d;
            if (_catalog != null && _catalog.TryGet(id, out AudioEventDefinition c)) return c;
            return null;
        }

        private int IndexOf(SoundHandle handle)
        {
            if (!handle.IsValid) return -1;
            for (int i = 0; i < _playing.Count; i++)
                if (_playing[i].Handle == handle) return i;
            return -1;
        }
    }
}
