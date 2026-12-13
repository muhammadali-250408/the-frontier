using System;
using System.Collections.Generic;
using Frontier.Contracts;
using Frontier.Core;

namespace Frontier.Fakes
{
    /// <summary>
    /// Installs <see cref="FakeAudioService"/>, <see cref="FakeAmbienceService"/> and <see cref="FakeMusicService"/> if the
    /// real ones are missing. Order 200: runs after weather, world, wildlife (noise, 10) and items (catalog, 100).
    /// <para>Commands: <c>audio.played [n]</c>, <c>ambience</c>, <c>ambience.habitat &lt;biome id|none&gt;</c>,
    /// <c>ambience.hush &lt;seconds&gt;</c>, <c>music</c>, <c>music.force &lt;state|clear&gt;</c>.</para>
    /// </summary>
    public sealed class AudioFakeInstaller : IFakeInstaller
    {
        public int Order => 200;

        public void Install(FakeContext ctx)
        {
            ctx.Registry.TryGet(out IDefinitionCatalog catalog);
            ctx.Registry.TryGet(out INoiseService noise);
            ctx.Registry.TryGet(out IWeatherService weather);
            ctx.Registry.TryGet(out IWorldQuery world);

            bool hadAudio = ctx.Registry.IsRegistered<IAudioService>();
            var audio = ctx.Offer<IAudioService>(() => new FakeAudioService(catalog, noise, ctx.Events));

            bool hadAmbience = ctx.Registry.IsRegistered<IAmbienceService>();
            var ambience = ctx.Offer<IAmbienceService>(() => new FakeAmbienceService(ctx.Clock, weather, world));
            if (!hadAmbience && ambience is FakeAmbienceService fakeAmbience && catalog != null)
                foreach (var layer in catalog.All<AmbienceLayerDefinition>()) fakeAmbience.AddLayer(layer);

            bool hadMusic = ctx.Registry.IsRegistered<IMusicService>();
            var music = ctx.Offer<IMusicService>(() => new FakeMusicService(ctx.Events, audio));

            if (!hadAudio && audio is FakeAudioService fa) RegisterAudioCommands(ctx, fa);
            if (!hadAmbience) RegisterAmbienceCommands(ctx, ambience);
            if (!hadMusic && music is FakeMusicService fm) RegisterMusicCommands(ctx, fm);
        }

        private static void RegisterAudioCommands(FakeContext ctx, FakeAudioService audio)
        {
            ctx.Command("audio.played", "audio.played [count] - list the last sounds requested", args =>
            {
                int n = args.Length > 0 ? DebugCommandRegistry.ParseInt(args, 0, "count") : 10;
                var lines = new List<string> { $"{audio.Played.Count} played, {audio.PlayingCount} playing" };
                for (int i = Math.Max(0, audio.Played.Count - n); i < audio.Played.Count; i++)
                {
                    var p = audio.Played[i];
                    lines.Add($"{p.Handle} {p.Definition.Id} at {p.Request.ResolvePosition()}{(p.EmittedNoise ? " +noise" : "")}");
                }
                return string.Join("\n", lines);
            });
        }

        private static void RegisterAmbienceCommands(FakeContext ctx, IAmbienceService ambience)
        {
            ctx.Command("ambience", "ambience - show the ambience context and active layers", _ =>
            {
                var c = ambience.Context;
                var layers = new List<ActiveAmbienceLayer>();
                ambience.GetActiveLayers(layers);
                var lines = new List<string> { $"habitat {c.Habitat} hour {c.Hour:0.0} {c.Season} {c.Weather.Kind} wildlife {c.WildlifeActivity01:0.00} hush {c.Hush01:0.00}" };
                foreach (var l in layers) lines.Add($"{l.LayerId} {l.Layer} {l.Weight01:0.00}");
                return string.Join("\n", lines);
            });
            ctx.Command("ambience.habitat", "ambience.habitat <biome id|none> - override the habitat", args =>
            {
                string id = DebugCommandRegistry.Require(args, 0, "biome id");
                if (id == "none") ambience.HabitatOverride = BiomeId.None;
                else if (DefinitionIds.HasPrefix(id, "biome")) ambience.HabitatOverride = new BiomeId(id);
                else throw new DebugCommandException($"'{id}' is not a biome id like biome.pnw_douglas_fir");
                ambience.Refresh();
                return $"habitat {ambience.Context.Habitat}";
            });
            ctx.Command("ambience.hush", "ambience.hush <seconds> - silence the animals", args =>
            {
                float s = DebugCommandRegistry.ParseFloat(args, 0, "seconds");
                ambience.Hush(s);
                return $"hushed for {s} s";
            });
        }

        private static void RegisterMusicCommands(FakeContext ctx, FakeMusicService music)
        {
            IDisposable forced = null;
            ctx.Command("music", "music - show the music state and requests", _ =>
            {
                var lines = new List<string> { $"{music.State} intensity {music.Intensity01:0.00}" };
                foreach (var r in music.Requests) lines.Add($"{r.State} p{r.Priority} {r.Reason}");
                return string.Join("\n", lines);
            });
            ctx.Command("music.force", "music.force <state|clear> - request a state at Menu priority", args =>
            {
                string s = DebugCommandRegistry.Require(args, 0, "state");
                forced?.Dispose();
                forced = null;
                if (s == "clear") return $"cleared, now {music.State}";
                if (!Enum.TryParse(s, true, out MusicState state) || !Enum.IsDefined(typeof(MusicState), state))
                    throw new DebugCommandException($"unknown music state '{s}'");
                forced = music.Request(state, MusicPriority.Menu, "debug.music.force");
                return $"now {music.State}";
            });
            ctx.Track(new DisposeAction(() => forced?.Dispose()));
        }

        private sealed class DisposeAction : IDisposable
        {
            private Action _action;
            public DisposeAction(Action action) { _action = action; }
            public void Dispose() { var a = _action; _action = null; a?.Invoke(); }
        }
    }
}
