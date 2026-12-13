using System;
using System.Collections.Generic;
using Frontier.Contracts;
using Frontier.Core;
using UnityEngine;

namespace Frontier.Fakes
{
    /// <summary>
    /// Runs the real request rule (<see cref="MusicArbiter"/>), publishes <see cref="MusicStateChanged"/> and records
    /// stingers; plays nothing. Stingers also go to the audio service if one was given.
    /// </summary>
    public sealed class FakeMusicService : IMusicService
    {
        private readonly MusicArbiter _arbiter = new MusicArbiter();
        private readonly List<string> _stingers = new List<string>();
        private readonly IEventBus _events;
        private readonly IAudioService _audio;
        private float _intensity = 0.5f;

        public FakeMusicService(IEventBus events = null, IAudioService audio = null)
        {
            _events = events;
            _audio = audio;
            _arbiter.Changed += OnChanged;
        }

        public MusicState State => _arbiter.State;

        public float Intensity01 { get => _intensity; set => _intensity = Mathf.Clamp01(value); }

        /// <summary>Active requests, oldest first.</summary>
        public IReadOnlyList<MusicArbiter.Entry> Requests => _arbiter.Entries;

        /// <summary>Every stinger id played, oldest first.</summary>
        public IReadOnlyList<string> Stingers => _stingers;

        public IDisposable Request(MusicState state, int priority, string reason) => _arbiter.Add(state, priority, reason);

        public void PlayStinger(string audioEventId)
        {
            if (string.IsNullOrEmpty(audioEventId)) return;
            _stingers.Add(audioEventId);
            _audio?.Play(SoundRequest.TwoD(audioEventId).WithoutNoise());
        }

        /// <summary>Drops every request (back to Silence).</summary>
        public void ClearRequests() => _arbiter.Clear();

        private void OnChanged(MusicState from, MusicState to, string reason)
        {
            _intensity = 0.5f;
            _events?.Publish(new MusicStateChanged { From = from, To = to, Reason = reason });
        }
    }
}
