using Frontier.Contracts;

namespace Frontier.Fakes
{
    /// <summary>Installs <see cref="FakeWeatherService"/> and <see cref="FakeSkyService"/> if the real ones are missing.</summary>
    public sealed class WeatherFakeInstaller : IFakeInstaller
    {
        public int Order => 0;

        public void Install(FakeContext ctx)
        {
            bool hadWeather = ctx.Registry.IsRegistered<IWeatherService>();
            var weather = ctx.Offer<IWeatherService>(() => new FakeWeatherService(ctx.Clock, ctx.Events));
            if (!hadWeather && weather is FakeWeatherService fake) fake.RegisterCommands(ctx);
            ctx.Offer<ISkyService>(() => new FakeSkyService(ctx.Clock, weather));
        }
    }
}
