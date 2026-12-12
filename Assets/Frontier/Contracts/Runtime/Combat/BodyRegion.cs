using System;
using System.Collections.Generic;

namespace Frontier.Contracts
{
    /// <summary>
    /// Where a hit landed. Used for people and for animals (shot placement decides clean kills and pelt quality).
    /// Animals map their forelegs to the arm regions and their hind legs to the leg regions.
    /// Numbers are pinned (saves and events). Add new values at the end.
    /// </summary>
    public enum BodyRegion
    {
        /// <summary>Not located (bleeding, starvation, drowning): applies to the whole body.</summary>
        None = 0,
        Head = 1,
        Neck = 2,

        /// <summary>Heart and lungs. The "vitals" shot for game animals.</summary>
        Chest = 3,
        Abdomen = 4,

        /// <summary>Spine, for animals mostly. A spine hit drops an animal where it stands.</summary>
        Spine = 5,
        LeftArm = 6,
        RightArm = 7,
        LeftHand = 8,
        RightHand = 9,
        LeftLeg = 10,
        RightLeg = 11,
        LeftFoot = 12,
        RightFoot = 13,
    }

    /// <summary>Which side of the body a region is on.</summary>
    public enum BodySide
    {
        Centre = 0,
        Left = 1,
        Right = 2,
    }

    /// <summary>Plain helpers for <see cref="BodyRegion"/>. No game rules live here, only classification.</summary>
    public static class BodyRegions
    {
        private static readonly BodyRegion[] _located =
        {
            BodyRegion.Head, BodyRegion.Neck, BodyRegion.Chest, BodyRegion.Abdomen, BodyRegion.Spine,
            BodyRegion.LeftArm, BodyRegion.RightArm, BodyRegion.LeftHand, BodyRegion.RightHand,
            BodyRegion.LeftLeg, BodyRegion.RightLeg, BodyRegion.LeftFoot, BodyRegion.RightFoot,
        };

        /// <summary>Every region a hit can land on (everything except <see cref="BodyRegion.None"/>).</summary>
        public static IReadOnlyList<BodyRegion> Located => _located;

        /// <summary>Head, neck, chest, abdomen and spine: hits here can kill outright.</summary>
        public static bool IsVital(BodyRegion r)
        {
            return r == BodyRegion.Head || r == BodyRegion.Neck || r == BodyRegion.Chest
                || r == BodyRegion.Abdomen || r == BodyRegion.Spine;
        }

        public static bool IsArm(BodyRegion r)
        {
            return r == BodyRegion.LeftArm || r == BodyRegion.RightArm
                || r == BodyRegion.LeftHand || r == BodyRegion.RightHand;
        }

        /// <summary>Legs and feet. Wounds here slow movement (limp).</summary>
        public static bool IsLeg(BodyRegion r)
        {
            return r == BodyRegion.LeftLeg || r == BodyRegion.RightLeg
                || r == BodyRegion.LeftFoot || r == BodyRegion.RightFoot;
        }

        /// <summary>Arms and hands. Wounds here slow reloading and spoil aim.</summary>
        public static bool IsLimb(BodyRegion r)
        {
            return IsArm(r) || IsLeg(r);
        }

        public static BodySide SideOf(BodyRegion r)
        {
            switch (r)
            {
                case BodyRegion.LeftArm:
                case BodyRegion.LeftHand:
                case BodyRegion.LeftLeg:
                case BodyRegion.LeftFoot:
                    return BodySide.Left;
                case BodyRegion.RightArm:
                case BodyRegion.RightHand:
                case BodyRegion.RightLeg:
                case BodyRegion.RightFoot:
                    return BodySide.Right;
                default:
                    return BodySide.Centre;
            }
        }

        /// <summary>Parses a debug-command name such as "leftleg" or "LeftLeg" (case is ignored).</summary>
        public static bool TryParse(string name, out BodyRegion region)
        {
            return Enum.TryParse(name, true, out region) && Enum.IsDefined(typeof(BodyRegion), region);
        }
    }
}
