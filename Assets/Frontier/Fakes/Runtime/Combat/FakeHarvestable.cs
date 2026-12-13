using Frontier.Contracts;

namespace Frontier.Fakes
{
    /// <summary>
    /// Deterministic <see cref="IHarvestable"/>: returns <see cref="Yield"/> for each of <see cref="UsesLeft"/>
    /// harvests when the tool has <see cref="RequiredToolTag"/>, then reports depleted. Set <see cref="Ready"/> false
    /// to simulate a live animal or out-of-season plant. Raises <see cref="Harvested"/> (a plain C# event) with the
    /// <see cref="HarvestCompleted"/> payload that a real implementation would publish on the bus.
    /// </summary>
    public sealed class FakeHarvestable : IHarvestable
    {
        public FakeHarvestable(string id, HarvestKind kind, string sourceDefinitionId, string requiredToolTag,
            HarvestYield yield, int uses = 1)
        {
            HarvestableId = id ?? string.Empty;
            Kind = kind;
            SourceDefinitionId = sourceDefinitionId ?? string.Empty;
            RequiredToolTag = requiredToolTag ?? string.Empty;
            Yield = yield;
            UsesLeft = uses;
        }

        public string HarvestableId { get; }
        public HarvestKind Kind { get; }
        public string SourceDefinitionId { get; }
        public string RequiredToolTag { get; set; }

        /// <summary>What every successful harvest returns.</summary>
        public HarvestYield Yield { get; set; }

        public int UsesLeft { get; set; }

        public bool Ready { get; set; } = true;

        public bool IsDepleted => UsesLeft <= 0;

        public int HarvestCount { get; private set; }

        public event System.Action<HarvestCompleted> Harvested;

        public HarvestYield Harvest(in HarvestRequest request)
        {
            if (IsDepleted) return HarvestYield.Failed(HarvestFailure.Depleted);
            if (!Ready) return HarvestYield.Failed(HarvestFailure.NotReady);
            if (!request.HasTag(RequiredToolTag)) return HarvestYield.Failed(HarvestFailure.WrongTool);

            UsesLeft--;
            HarvestCount++;
            var result = Yield;
            result.Failure = HarvestFailure.None;
            Harvested?.Invoke(new HarvestCompleted
            {
                HarvestableId = HarvestableId,
                Kind = Kind,
                SourceDefinitionId = SourceDefinitionId,
                HarvesterId = request.HarvesterId,
                ToolItemId = request.ToolItemId,
                Items = result.Items,
                Quality01 = result.Quality01,
                Depleted = IsDepleted,
            });
            return result;
        }
    }
}
