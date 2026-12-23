using System;
using System.Collections.Generic;
using UnityEngine;

namespace Soroka.Core
{
    /// <summary>
    /// The layout the clinician is building, and where objects may stand in the room.
    /// Whether two objects overlap depends on their real shapes, so BuildCopy checks that.
    /// All positions are relative to the room anchor.
    /// </summary>
    public sealed class ManualBuilder
    {
        private readonly RoomShape room;
        private readonly Func<RehabObjectType, ObjectSize, float> footprintOf;
        private readonly float obstacleLine;
        private readonly EnvironmentData layout = new EnvironmentData();

        /// <param name="footprintOf">Distance from an object's pivot to its furthest part, seen from above.</param>
        /// <param name="obstacleLine">Length of the line of a moving obstacle, in metres.</param>
        public ManualBuilder(RoomShape room, Func<RehabObjectType, ObjectSize, float> footprintOf, float obstacleLine)
        {
            this.room = room;
            this.footprintOf = footprintOf;
            this.obstacleLine = obstacleLine;
        }

        public IReadOnlyList<EnvironmentObject> Objects => layout.objects;

        public bool HasCoin => layout.CountOf(RehabObjectType.Coin) > 0;

        public EnvironmentObject Place(PlaceableKind kind, Vector3 position, Quaternion rotation)
            => layout.Add(kind.Type, kind.Size, 0, position, rotation);

        public void Delete(EnvironmentObject o) => layout.objects.Remove(o);

        /// <summary>
        /// True when the object is inside the scanned floor and the safety boundary, for a moving obstacle on its whole line.
        /// Only chairs must also stay out of real furniture: a coin may hang above a table.
        /// </summary>
        public bool FitsInRoom(RehabObjectType type, ObjectSize size, Vector3 position, Quaternion rotation)
        {
            float radius = footprintOf(type, size);
            foreach (Vector3 place in PlacesOf(type, position, rotation))
            {
                var point = new Vector2(place.x, place.z);
                if (type == RehabObjectType.Chair ? !room.IsFree(point, radius) : !room.IsOnFloor(point, radius)) return false;
            }
            return true;
        }

        /// <summary>Every place the object can be during the round: one, or for a moving obstacle steps along its line.</summary>
        public List<Vector3> PlacesOf(RehabObjectType type, Vector3 position, Quaternion rotation)
        {
            var places = new List<Vector3>();
            if (type != RehabObjectType.MovingObstacle)
            {
                places.Add(position);
                return places;
            }

            Vector3 along = rotation * Vector3.right;
            int steps = Mathf.Max(1, Mathf.CeilToInt(obstacleLine / ManualRules.LineStep));
            for (int i = 0; i <= steps; i++) places.Add(position + along * (obstacleLine * ((float)i / steps - 0.5f)));
            return places;
        }

        /// <summary>The objects that leave less than 40 cm free next to the patient's body.</summary>
        /// <param name="extra">Added to the 40 cm.</param>
        public List<EnvironmentObject> TooCloseTo(Vector3 head, float extra)
        {
            return layout.objects.FindAll(o => PlacesOf(o.type, o.position, o.rotation)
                .Exists(p => PlacementCheck.GapToBody(head, p, footprintOf(o.type, o.size)) < TouchRules.StartGap + extra));
        }

        /// <summary>The finished layout, with new ids without gaps and the chosen coin order.</summary>
        public EnvironmentData Finish(CoinOrder order, string roomId)
        {
            var finished = new EnvironmentData { roomId = roomId };
            foreach (EnvironmentObject o in layout.objects)
            {
                finished.Add(o.type, o.size, o.type == RehabObjectType.Coin ? order.CollectionOrderFor(o.size) : 0, o.position, o.rotation);
            }
            return finished;
        }
    }
}
