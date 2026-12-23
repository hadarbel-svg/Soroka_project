using System.Collections.Generic;
using Meta.XR.MRUtilityKit;
using Soroka.Core;
using UnityEngine;

namespace Soroka.Quest
{
    /// <summary>
    /// Reads the headset's room scan (the floor, the real furniture and which room it is) and its safety boundary.
    /// Also puts the room anchor in place, so positions in the logs mean the same in every session in this room.
    /// </summary>
    public class QuestRoom : MonoBehaviour
    {
        public const string NoScanMessage = "No room scan was found.\nScan the room in the headset settings, then open the app again.";

        [Tooltip("Moved to the scanned floor. The same anchor as in ObjectSpawner and QuestPlayer.")]
        [SerializeField] private Transform roomAnchor;

        [SerializeField] private OVRCameraRig rig;

        /// <summary>Identity of the scanned room. Empty before the first successful TryRead.</summary>
        public string RoomId { get; private set; } = "";

        /// <summary>Reads the room again. Do not call it during a round: it can move the anchor.</summary>
        public bool TryRead(out RoomShape shape)
        {
            shape = null;
            MRUKRoom room = MRUK.Instance != null ? MRUK.Instance.GetCurrentRoom() : null;
            if (room == null || room.FloorAnchors.Count == 0) return false;

            PlaceAnchor(room.FloorAnchors[0].transform);
            RoomId = room.Anchor.Uuid.ToString();

            shape = new RoomShape();
            foreach (MRUKAnchor floor in room.FloorAnchors) shape.AddFloor(FromAbove(floor.transform, floor.PlaneBoundary2D));
            foreach (MRUKAnchor item in room.Anchors)
            {
                if (item.VolumeBounds.HasValue) shape.AddFurniture(FromAbove(item.transform, Corners(item.VolumeBounds.Value)));
            }
            shape.SetSafeArea(SafeArea());
            return shape.HasFloor;
        }

        /// <summary>Turns a world position and direction into a starting place in the room.</summary>
        public StartPlace ToStartPlace(Vector3 head, Vector3 facing)
            => new StartPlace(roomAnchor.InverseTransformPoint(head), roomAnchor.InverseTransformDirection(facing));

        /// <summary>
        /// The largest rectangle inside the safety boundary. The headset does not give the drawn line itself.
        /// Empty when there is none, for example with a stationary boundary.
        /// </summary>
        private List<Vector2> SafeArea()
        {
            var result = new List<Vector2>();
            Vector3[] corners = OVRManager.boundary?.GetGeometry(OVRBoundary.BoundaryType.PlayArea);
            if (corners == null) return result;
            foreach (Vector3 corner in corners)
            {
                Vector3 p = roomAnchor.InverseTransformPoint(rig.trackingSpace.TransformPoint(corner));
                result.Add(new Vector2(p.x, p.z));
            }
            return result;
        }

        // The scanned floor's own forward direction points up, so its up direction lies flat on the floor.
        private void PlaceAnchor(Transform floor)
            => roomAnchor.SetPositionAndRotation(floor.position,
                Quaternion.LookRotation(Vector3.ProjectOnPlane(floor.up, Vector3.up), Vector3.up));

        /// <summary>The bottom of a scanned box, in the box's own flat directions x and y.</summary>
        private static List<Vector2> Corners(Bounds box) => new List<Vector2>
        {
            new Vector2(box.min.x, box.min.y), new Vector2(box.max.x, box.min.y),
            new Vector2(box.max.x, box.max.y), new Vector2(box.min.x, box.max.y)
        };

        private List<Vector2> FromAbove(Transform scanned, List<Vector2> corners)
        {
            var result = new List<Vector2>(corners.Count);
            foreach (Vector2 corner in corners)
            {
                Vector3 p = roomAnchor.InverseTransformPoint(scanned.TransformPoint(corner));
                result.Add(new Vector2(p.x, p.z));
            }
            return result;
        }
    }
}
