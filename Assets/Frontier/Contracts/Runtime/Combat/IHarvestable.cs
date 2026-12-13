using System.Collections.Generic;
using UnityEngine;

namespace Frontier.Contracts
{
    /// <summary>What kind of thing is being harvested. Numbers are pinned. Add new values at the end.</summary>
    public enum HarvestKind
    {
        /// <summary>A dead animal: skin, butcher, take hide or pelt, meat, fat, sinew.</summary>
        Carcass = 0,

        /// <summary>A tree or log: firewood, poles, bark.</summary>
        Tree = 1,

        /// <summary>A plant: berries, roots, medicinal herbs (yarrow, willow bark).</summary>
        Plant = 2,

        /// <summary>A stone, clay or salt deposit.</summary>
        Deposit = 3,
    }

    /// <summary>Who harvests and with what. The tool's tags come from its <see cref="ItemDefinition.Tags"/>.</summary>
    public struct HarvestRequest
    {
        /// <summary>Item used ("item.skinning_knife"), or empty for bare hands.</summary>
        public string ToolItemId;

        /// <summary>Tags of the tool item, e.g. <see cref="ItemTags.EdgeTool"/>. Null or empty for bare hands.</summary>
        public IReadOnlyList<string> ToolTags;

        /// <summary>"player" or an NPC id.</summary>
        public string HarvesterId;

        public HarvestRequest(string toolItemId, IReadOnlyList<string> toolTags, string harvesterId = "player")
        {
            ToolItemId = toolItemId ?? string.Empty;
            ToolTags = toolTags;
            HarvesterId = harvesterId ?? string.Empty;
        }

        /// <summary>True if the tool carries <paramref name="tag"/>. An empty tag is always met (no tool needed).</summary>
        public bool HasTag(string tag)
        {
            if (string.IsNullOrEmpty(tag)) return true;
            if (ToolTags == null) return false;
            for (int i = 0; i < ToolTags.Count; i++)
                if (string.Equals(ToolTags[i], tag, System.StringComparison.Ordinal)) return true;
            return false;
        }
    }

    /// <summary>Why a harvest gave nothing.</summary>
    public enum HarvestFailure
    {
        None = 0,

        /// <summary>The tool lacks <see cref="IHarvestable.RequiredToolTag"/>.</summary>
        WrongTool = 1,

        /// <summary>Already harvested to nothing.</summary>
        Depleted = 2,

        /// <summary>Not ready yet (an animal still alive, berries out of season).</summary>
        NotReady = 3,
    }

    /// <summary>
    /// What one harvest produced. The caller adds <see cref="Items"/> to an inventory (and drops what does not fit).
    /// <see cref="Quality01"/> grades hides and meat: a clean kill to the vitals with one ball gives a good pelt; a
    /// gut shot or many shotgun pellets spoil it.
    /// </summary>
    public struct HarvestYield
    {
        public ItemStack[] Items;

        /// <summary>0 ruined to 1 perfect.</summary>
        public float Quality01;

        /// <summary>How long the action takes in game seconds (skinning an elk takes a while). The caller plays it out.</summary>
        public float DurationSeconds;

        public HarvestFailure Failure;

        public bool Succeeded => Failure == HarvestFailure.None;

        public static HarvestYield Failed(HarvestFailure reason)
        {
            return new HarvestYield { Items = new ItemStack[0], Failure = reason };
        }

        public static HarvestYield Of(float quality01, float durationSeconds, params ItemStack[] items)
        {
            return new HarvestYield
            {
                Items = items ?? new ItemStack[0],
                Quality01 = Mathf.Clamp01(quality01),
                DurationSeconds = Mathf.Max(0f, durationSeconds),
                Failure = HarvestFailure.None,
            };
        }
    }

    /// <summary>
    /// Something the player can take materials from: an animal carcass, a tree, a plant, a deposit. Found on a
    /// collider with <c>GetComponentInParent&lt;IHarvestable&gt;()</c> by the interaction system.
    /// <para>Main thread only. Implementations publish <see cref="HarvestCompleted"/> on success.</para>
    /// <para>Fake: <c>Frontier.Fakes.FakeHarvestable</c> returns a fixed yield a set number of times.</para>
    /// </summary>
    public interface IHarvestable
    {
        /// <summary>Stable id ("carcass.17", a tree's cell-local id).</summary>
        string HarvestableId { get; }

        HarvestKind Kind { get; }

        /// <summary>Content id of what this is ("species.elk", "plant.yarrow"), for the journal and UI.</summary>
        string SourceDefinitionId { get; }

        /// <summary>The tool tag needed (<see cref="ItemTags.EdgeTool"/> for carcasses, <see cref="ItemTags.ChoppingTool"/>
        /// for trees), or empty when bare hands will do.</summary>
        string RequiredToolTag { get; }

        bool IsDepleted { get; }

        /// <summary>Takes one harvest. Returns a failed yield (and changes nothing) when it cannot.</summary>
        HarvestYield Harvest(in HarvestRequest request);
    }
}
