namespace Frontier.Contracts
{
    /// <summary>
    /// What kind of water body a sample comes from. Drives gameplay (where to look for water,
    /// how a crossing behaves), audio (ambience), wildlife (drinking spots) and rendering presets.
    /// Append new values at the end only: the numeric value may be saved.
    /// </summary>
    public enum WaterBodyType
    {
        /// <summary>Large flowing river (Columbia, Snake, Green, Colorado).</summary>
        River = 0,
        /// <summary>Creek or brook: shallow, often fordable, can still be fast.</summary>
        Stream = 1,
        /// <summary>Still water body, natural or dammed.</summary>
        Lake = 2,
        /// <summary>Small still water: stock pond, beaver pond, slough.</summary>
        Pond = 3,
        /// <summary>Cold spring rising from the ground; usually the best water in the desert.</summary>
        Spring = 4,
        /// <summary>Geothermal spring. Check <see cref="WaterSample.IsScalding"/>.</summary>
        HotSpring = 5,
        /// <summary>Rain-filled bedrock pocket in the Southwest (tinaja, tank). Small, still, often fouled.</summary>
        Tinaja = 6,
        /// <summary>Damp ground or trickle from rock; little volume, slow to drink from.</summary>
        Seep = 7,
        /// <summary>Marsh, bog or wetland: shallow, muddy, slow to cross.</summary>
        Marsh = 8,
        /// <summary>Normally dry wash or arroyo that is running (flash flood or after rain).</summary>
        Wash = 9,
        /// <summary>Salt water: Pacific coast, Puget Sound, estuaries.</summary>
        Ocean = 10,
    }

    /// <summary>
    /// Drinkability class of untreated water. Survival decides the actual effect of drinking;
    /// <see cref="WaterSample.IllnessRisk01"/> carries the severity.
    /// Append new values at the end only.
    /// </summary>
    public enum WaterQuality
    {
        /// <summary>Clear running or spring water. Safe to drink.</summary>
        Clean = 0,
        /// <summary>Muddy or glacial-milk water. Safe, but unpleasant; settles if left standing.</summary>
        Silty = 1,
        /// <summary>Standing water with algae or insects. Risk of illness unless boiled.</summary>
        Stagnant = 2,
        /// <summary>Alkali water (Forty Mile Desert, alkali flats). Makes people and animals sick; boiling does not fix it.</summary>
        Alkali = 3,
        /// <summary>Salt or brackish water. Not drinkable; worsens thirst.</summary>
        Saline = 4,
        /// <summary>Contaminated by camps, livestock or a carcass upstream. High illness (cholera, dysentery) risk unless boiled.</summary>
        Fouled = 5,
    }
}
