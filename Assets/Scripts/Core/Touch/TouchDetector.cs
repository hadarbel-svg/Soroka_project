using System.Collections.Generic;
using UnityEngine;

namespace Soroka.Core
{
    /// <summary>
    /// The one place that finds touches, for hands and body and for every mode.
    /// It asks Unity which objects are close to the player on every frame, so it needs no tags and no Rigidbody.
    /// </summary>
    public class TouchDetector : MonoBehaviour
    {
        private const int MaxCollidersPerCheck = 64;

        /// <summary>The objects one body part touches or is still close to.</summary>
        private sealed class Reach
        {
            public readonly HashSet<RehabObject> Touching = new HashSet<RehabObject>();
            public readonly HashSet<RehabObject> Near = new HashSet<RehabObject>();
            public double LastSeen;

            public void Clear()
            {
                Touching.Clear();
                Near.Clear();
            }
        }

        [SerializeField] private SessionManager sessionManager;
        [SerializeField] private ObjectSpawner spawner;

        [Tooltip("The object with QuestPlayer on it.")]
        [SerializeField] private GameObject player;

        private readonly PlayerPoints points = new PlayerPoints();
        private readonly Reach left = new Reach();
        private readonly Reach right = new Reach();
        private readonly Reach body = new Reach();
        private readonly Collider[] found = new Collider[MaxCollidersPerCheck];
        private readonly List<RehabObject> current = new List<RehabObject>();

        private IPlayerSource source;
        private SessionInfo session;
        private int roundId;
        private int layerMask;
        private Vector3 lastHead;
        private double lastTime;

        private void Awake()
        {
            layerMask = LayerMask.GetMask(ObjectSpawner.LayerName);
            if (player != null) source = player.GetComponent<IPlayerSource>();
            if (source == null) Debug.LogError("[TouchDetector] No player is set, so nothing can be touched.");
        }

        // After Update, so the head and hands already have this frame's positions.
        private void LateUpdate()
        {
            if (source == null || !sessionManager.IsRoundRunning || !source.TryGetPoints(points)) return;

            // This clock stands still while the app is paused, so a jump after a pause is seen too.
            double now = sessionManager.Clock.RoundSeconds;

            if (session != sessionManager.Session || roundId != sessionManager.RoundId)
            {
                session = sessionManager.Session;
                roundId = sessionManager.RoundId;
                ForgetTouches();
            }
            else if (TouchRules.IsJump((points.Head - lastHead).magnitude, now - lastTime))
            {
                ForgetTouches();
                foreach (RehabObject o in spawner.Objects) o.RestartTouch();
            }
            lastHead = points.Head;
            lastTime = now;

            // The project does not do this by itself, and the moving obstacle moved in this frame.
            Physics.SyncTransforms();

            FindHand(left, points.LeftHand, points.LeftIsController, now);
            FindHand(right, points.RightHand, points.RightIsController, now);
            FindBody();

            // A copy, because a counted touch can remove objects or end the round.
            current.Clear();
            current.AddRange(spawner.Objects);
            foreach (RehabObject o in current)
            {
                if (!sessionManager.IsRoundRunning) return;
                Report(o);
            }
        }

        private void ForgetTouches()
        {
            left.Clear();
            right.Clear();
            body.Clear();
        }

        private void Report(RehabObject o)
        {
            ObjectRule rule = ObjectRules.For(o.Data.type, o.Data.size);

            BodyPart? touchedBy = null;
            bool near = false;
            if (rule.HandsCount)
            {
                if (left.Touching.Contains(o)) touchedBy = BodyPart.LeftHand;
                else if (right.Touching.Contains(o)) touchedBy = BodyPart.RightHand;
                near = left.Near.Contains(o) || right.Near.Contains(o);
            }
            if (rule.BodyCounts)
            {
                if (touchedBy == null && body.Touching.Contains(o)) touchedBy = BodyPart.Body;
                near |= body.Near.Contains(o);
            }

            o.UpdateTouch(touchedBy, near, sessionManager);
        }

        private void FindHand(Reach hand, List<Vector3> handPoints, bool isController, double now)
        {
            hand.Touching.Clear();

            if (handPoints.Count == 0 || (isController && !sessionManager.ControllersTouch))
            {
                // Not seen, or a controller that someone picked up: it cannot touch, but a short loss does not count as moving away.
                if (now - hand.LastSeen > TouchRules.LostHandMemory) hand.Near.Clear();
                return;
            }

            hand.LastSeen = now;
            hand.Near.Clear();
            foreach (Vector3 point in handPoints)
            {
                AddFound(hand.Touching, Physics.OverlapSphereNonAlloc(point, TouchRules.HandTolerance,
                    found, layerMask, QueryTriggerInteraction.Collide));
                AddFound(hand.Near, Physics.OverlapSphereNonAlloc(point, TouchRules.HandTolerance + TouchRules.LeaveGap,
                    found, layerMask, QueryTriggerInteraction.Collide));
            }
        }

        private void FindBody()
        {
            body.Clear();
            FindBody(body.Touching, TouchRules.BodyRadius);
            FindBody(body.Near, TouchRules.BodyRadius + TouchRules.LeaveGap);
        }

        private void FindBody(HashSet<RehabObject> result, float radius)
        {
            // The round ends of the capsule are inside the body: the lowest point is the floor, the highest the top of the head.
            Vector3 bottom = new Vector3(points.Head.x, points.FloorHeight + TouchRules.BodyRadius, points.Head.z);
            Vector3 top = new Vector3(points.Head.x, points.Head.y + TouchRules.HeadTopAboveEyes - TouchRules.BodyRadius, points.Head.z);
            if (top.y < bottom.y) top.y = bottom.y;

            AddFound(result, Physics.OverlapCapsuleNonAlloc(bottom, top, radius, found, layerMask, QueryTriggerInteraction.Collide));
        }

        private void AddFound(HashSet<RehabObject> result, int count)
        {
            for (int i = 0; i < count; i++)
            {
                RehabObject o = spawner.Find(found[i]);
                if (o != null) result.Add(o);
            }
        }
    }
}
