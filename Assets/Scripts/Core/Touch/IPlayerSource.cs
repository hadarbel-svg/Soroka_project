using System.Collections.Generic;
using UnityEngine;

namespace Soroka.Core
{
    /// <summary>The points of the player that can touch things, in world positions.</summary>
    public sealed class PlayerPoints
    {
        /// <summary>Between the eyes.</summary>
        public Vector3 Head;

        public float FloorHeight;

        /// <summary>Palm and fingertips, or the controller. Empty while the headset does not see the hand.</summary>
        public readonly List<Vector3> LeftHand = new List<Vector3>();

        public readonly List<Vector3> RightHand = new List<Vector3>();

        /// <summary>The points of this side come from a controller, not from a bare hand.</summary>
        public bool LeftIsController;
        public bool RightIsController;
    }

    /// <summary>Gives the player's current position. QuestPlayer is the real one.</summary>
    public interface IPlayerSource
    {
        /// <summary>Fills the points. Returns false when the headset gives no position yet.</summary>
        bool TryGetPoints(PlayerPoints points);
    }
}
