namespace Frontier.Fakes
{
    /// <summary>
    /// One per domain (<c>WeatherFakeInstaller</c>, <c>WaterFakeInstaller</c>...). Found by reflection in
    /// <see cref="FakeServices.InstallAll"/>, so no two domains edit a shared registration file.
    /// Needs a public parameterless constructor.
    /// </summary>
    public interface IFakeInstaller
    {
        /// <summary>Lower installs first. Use 0 unless your fake needs another fake to exist first (then use 100).</summary>
        int Order { get; }

        /// <summary>Register this domain's fakes with <see cref="FakeContext.Offer{T}"/> so real services win.</summary>
        void Install(FakeContext ctx);
    }
}
