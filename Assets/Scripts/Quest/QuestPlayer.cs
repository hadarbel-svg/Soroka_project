using System.Collections.Generic;
using Soroka.Core;
using UnityEngine;

namespace Soroka.Quest
{
    /// <summary>
    /// Reads the head, hands and controllers from the headset, for touch detection and for the motion log.
    /// The only core script that knows the Meta SDK.
    /// </summary>
    public class QuestPlayer : MonoBehaviour, IPlayerSource, IPoseSource
    {
        [SerializeField] private OVRCameraRig rig;
        [SerializeField] private OVRHand leftHand;
        [SerializeField] private OVRHand rightHand;

        [Tooltip("The motion log is written relative to this. The same anchor as in ObjectSpawner.")]
        [SerializeField] private Transform roomAnchor;

        private OVRSkeleton leftSkeleton;
        private OVRSkeleton rightSkeleton;
        private readonly PlayerPoints sample = new PlayerPoints();

        /// <summary>What the headset sees at each hand now. For the test panel.</summary>
        public string LeftHandState { get; private set; } = NotSeen;
        public string RightHandState { get; private set; } = NotSeen;

        private const string NotSeen = "not seen";
        private const string Controller = "controller";

        /// <summary>False while the headset is taken off.</summary>
        public bool IsHeadsetWorn => OVRManager.instance != null && OVRManager.instance.isUserPresent;

        private void Awake()
        {
            leftSkeleton = leftHand.GetComponent<OVRSkeleton>();
            rightSkeleton = rightHand.GetComponent<OVRSkeleton>();
        }

        public bool TryGetPoints(PlayerPoints points)
        {
            points.LeftHand.Clear();
            points.RightHand.Clear();
            if (!HasHeadPosition()) return false;

            points.Head = rig.centerEyeAnchor.position;
            points.FloorHeight = rig.trackingSpace.position.y;
            LeftHandState = AddHand(points.LeftHand, leftHand, leftSkeleton,
                OVRInput.Controller.LHand, rig.leftHandAnchor, OVRInput.Controller.LTouch, rig.leftControllerAnchor);
            RightHandState = AddHand(points.RightHand, rightHand, rightSkeleton,
                OVRInput.Controller.RHand, rig.rightHandAnchor, OVRInput.Controller.RTouch, rig.rightControllerAnchor);
            points.LeftIsController = LeftHandState == Controller;
            points.RightIsController = RightHandState == Controller;
            return true;
        }

        /// <summary>The head and where it faces, level with the floor, in world positions.</summary>
        public bool TryGetHead(out Vector3 position, out Vector3 facing)
        {
            Transform eyes = rig.centerEyeAnchor;
            position = eyes.position;
            facing = LevelDirection(eyes);
            return HasHeadPosition();
        }

        /// <summary>Where something points, seen from above. When it points straight down or up, its top side shows the direction.</summary>
        private static Vector3 LevelDirection(Transform t)
        {
            Vector3 level = Vector3.ProjectOnPlane(t.forward, Vector3.up);
            if (level.sqrMagnitude < 0.01f) level = Vector3.ProjectOnPlane(t.forward.y < 0f ? t.up : -t.up, Vector3.up);
            return level.normalized;
        }

        /// <summary>A controller's real place in the room and where it points, level with the floor. False when it is not tracked.</summary>
        public bool TryGetController(bool right, out Vector3 position, out Vector3 pointing)
        {
            Transform anchor = right ? rig.rightControllerAnchor : rig.leftControllerAnchor;
            position = anchor.position;
            pointing = LevelDirection(anchor);
            return IsTracked(right ? OVRInput.Controller.RTouch : OVRInput.Controller.LTouch);
        }

        /// <summary>True when a bare hand is held up. A hand that holds a controller does not count.</summary>
        public bool IsBareHandRaised()
        {
            if (!TryGetPoints(sample)) return false;
            float lowest = sample.Head.y - AutoRules.RaisedHandBelowEyes;
            return IsRaised(LeftHandState, sample.LeftHand, lowest) || IsRaised(RightHandState, sample.RightHand, lowest);
        }

        private static bool IsRaised(string state, List<Vector3> points, float lowest)
            => state != Controller && points.Exists(p => p.y >= lowest);

        public bool TryGetSample(out PoseSample pose)
        {
            pose = default;
            if (!TryGetPoints(sample)) return false;

            pose.head = Relative(rig.centerEyeAnchor);
            pose.leftHand = Relative(rig.leftHandAnchor);
            pose.rightHand = Relative(rig.rightHandAnchor);
            pose.leftTracked = sample.LeftHand.Count > 0;
            pose.rightTracked = sample.RightHand.Count > 0;
            return true;
        }

        // Before tracking starts, the head is reported exactly on the floor at the origin.
        private bool HasHeadPosition() => rig.centerEyeAnchor.localPosition != Vector3.zero;

        /// <summary>Adds nothing when the headset does not see this hand or controller.</summary>
        private static string AddHand(List<Vector3> points, OVRHand hand, OVRSkeleton skeleton,
            OVRInput.Controller bareHand, Transform handAnchor, OVRInput.Controller controller, Transform controllerAnchor)
        {
            if (hand.IsDataValid && hand.IsTracked && skeleton.IsInitialized)
            {
                foreach (OVRBone bone in skeleton.Bones)
                {
                    if (CanTouch(bone.Id)) points.Add(bone.Transform.position);
                }
                if (points.Count > 0) return "hand with fingers";
            }

            if (IsTracked(controller))
            {
                points.Add(controllerAnchor.position);
                return Controller;
            }

            // The hand is seen but its fingers are not ready: use the one point that the old game used.
            if (IsTracked(bareHand))
            {
                points.Add(handAnchor.position);
                return "hand without fingers";
            }
            return NotSeen;
        }

        private static bool IsTracked(OVRInput.Controller device)
            => OVRInput.IsControllerConnected(device) && OVRInput.GetControllerPositionTracked(device);

        // The project uses the OpenXR hand skeleton (Assets/Resources/OculusRuntimeSettings).
        private static bool CanTouch(OVRSkeleton.BoneId id)
        {
            switch (id)
            {
                case OVRSkeleton.BoneId.XRHand_Palm:
                case OVRSkeleton.BoneId.XRHand_ThumbTip:
                case OVRSkeleton.BoneId.XRHand_IndexTip:
                case OVRSkeleton.BoneId.XRHand_MiddleTip:
                case OVRSkeleton.BoneId.XRHand_RingTip:
                case OVRSkeleton.BoneId.XRHand_LittleTip:
                    return true;
                default:
                    return false;
            }
        }

        private Pose Relative(Transform t)
            => new Pose(roomAnchor.InverseTransformPoint(t.position), Quaternion.Inverse(roomAnchor.rotation) * t.rotation);
    }
}
