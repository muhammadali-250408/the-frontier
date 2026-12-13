using Frontier.Contracts;

namespace Frontier.Fakes
{
    /// <summary>Offers a <see cref="FakePlayer"/> as <see cref="IPlayer"/> when no real player registered first.</summary>
    public sealed class PlayerFakeInstaller : IFakeInstaller
    {
        public int Order => 0;

        public void Install(FakeContext ctx)
        {
            ctx.Offer<IPlayer>(() => new FakePlayer());
        }
    }
}
