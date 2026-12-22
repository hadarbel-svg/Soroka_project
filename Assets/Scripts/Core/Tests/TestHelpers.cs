using System;
using UnityEngine;

namespace Soroka.Core.Tests
{
    /// <summary>A clock that only moves when the test says so.</summary>
    internal sealed class FakeTime
    {
        public double Seconds = 100;
        public DateTime Utc = new DateTime(2026, 12, 22, 12, 0, 0, DateTimeKind.Utc);

        public SessionClock CreateClock() => new SessionClock(() => Seconds, () => Utc);

        public void Advance(double seconds)
        {
            Seconds += seconds;
            Utc = Utc.AddSeconds(seconds);
        }
    }

    internal sealed class FakePoses : IPoseSource
    {
        public PoseSample Sample = new PoseSample
        {
            head = new Pose(new Vector3(0.5f, 1.6f, -0.25f), Quaternion.identity),
            leftHand = new Pose(new Vector3(0.2f, 1.1f, 0.3f), Quaternion.identity),
            rightHand = new Pose(new Vector3(0.8f, 1.1f, 0.3f), Quaternion.identity),
            leftTracked = true,
            rightTracked = true
        };

        public bool TryGetSample(out PoseSample sample)
        {
            sample = Sample;
            return true;
        }
    }

    internal static class Build
    {
        public static EnvironmentObject Put(this EnvironmentData env, RehabObjectType type, ObjectSize size = ObjectSize.None, int order = 0)
            => env.Add(type, size, order, Vector3.zero, Quaternion.identity);

        public static EnvironmentData OneOfEach()
        {
            var env = new EnvironmentData { roomId = "room-a" };
            env.Put(RehabObjectType.Coin, ObjectSize.Medium);
            env.Put(RehabObjectType.Virus);
            env.Put(RehabObjectType.Chair);
            env.Put(RehabObjectType.MovingObstacle);
            return env;
        }
    }
}
