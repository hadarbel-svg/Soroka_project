namespace Soroka.Core
{
    // The numbers are written into saved environments (JSON).
    // Never change or reuse a number. Add new values at the end.

    public enum SessionMode { Auto = 0, Manual = 1, Preset = 2 }

    public enum PlaySide { Both = 0, Left = 1, Right = 2 }

    public enum Difficulty { Easy = 0, Medium = 1, Hard = 2 }

    /// <summary>What touches objects. Hands: only bare hands (and the body). Controllers: controllers too.</summary>
    public enum InputMode { Hands = 0, Controllers = 1 }

    public enum RehabObjectType { Coin = 0, Virus = 1, Chair = 2, MovingObstacle = 3 }

    /// <summary>Only coins have a size. Medium is the regular coin.</summary>
    public enum ObjectSize { None = 0, Small = 1, Medium = 2, Big = 3 }

    public enum BodyPart { LeftHand = 0, RightHand = 1, Body = 2 }

    public enum RoundEndReason { EndButton = 0, AllCoins = 1, Timer = 2, AppClosed = 3 }
}
