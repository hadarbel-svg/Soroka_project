using UnityEngine;

namespace Soroka.Core
{
    /// <summary>Head and hands at one moment, relative to the room anchor.</summary>
    public struct PoseSample
    {
        public Pose head;
        public Pose leftHand;
        public Pose rightHand;
        public bool leftTracked;
        public bool rightTracked;
    }

    /// <summary>Gives the current positions. The real version, which reads the headset, is written in a later step.</summary>
    public interface IPoseSource
    {
        /// <summary>Returns false when there is nothing to record now, for example before the room is loaded.</summary>
        bool TryGetSample(out PoseSample sample);
    }
}
