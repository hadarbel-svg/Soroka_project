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
        private readonly Func<RehabObjectType, ObjectSize, float> footprintOf;
        private readonly float obstacleLine;
        private readonly EnvironmentData layout = new EnvironmentData();
        private RoomShape room;

        /// <param name="footprintOf">Distance from an object's pivot to its furthest part, seen from above.</param>
        /// <param name="obstacleLine">Length of the line of a moving obstacle, in metres.</param>
        /// <param name="start">A saved layout to start from. It is copied, never changed. Null: an empty room.</param>
        public ManualBuilder(RoomShape room, Func<RehabObjectType, ObjectSize, float> footprintOf, float obstacleLine,
            EnvironmentData start = null)
        {
            this.room = room;
            this.footprintOf = footprintOf;
            this.obstacleLine = obstacleLine;
            if (start == null) return;
            foreach (EnvironmentObject o in start.objects) layout.Add(o.type, o.size, o.collectionOrder, o.position, o.rotation);
        }

        /// <summary>The room was read again, for example because the round starts now.</summary>
        public void UpdateRoom(RoomShape newRoom) => room = newRoom;

        public IReadOnlyList<EnvironmentObject> Objects => layout.objects;

        public bool HasCoin => layout.CountOf(RehabObjectType.Coin) > 0;

        public EnvironmentObject Place(PlaceableKind kind, Vector3 position, Quaternion rotation)
            => layout.Add(kind.Type, kind.Size, 0, position, rotation);

        public void Delete(EnvironmentObject o) => layout.objects.Remove(o);

        /// <summary>False for an object of a saved layout that has no place in this room. It is left out of the round.</summary>
        public bool FitsInRoom(EnvironmentObject o) => FitsInRoom(o.type, o.size, o.position, o.rotation);

        public int FittingCount => layout.objects.FindAll(FitsInRoom).Count;

        public bool HasFittingCoin => layout.objects.Exists(o => o.type == RehabObjectType.Coin && FitsInRoom(o));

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

        /// <summary>The objects of the round that leave less than 40 cm free next to the patient's body.</summary>
        /// <param name="extra">Added to the 40 cm.</param>
        public List<EnvironmentObject> TooCloseTo(Vector3 head, float extra)
        {
            return layout.objects.FindAll(o => FitsInRoom(o) && PlacesOf(o.type, o.position, o.rotation)
                .Exists(p => PlacementCheck.GapToBody(head, p, footprintOf(o.type, o.size)) < TouchRules.StartGap + extra));
        }

        /// <summary>The whole layout, with new ids without gaps and the chosen coin order. This is what gets saved.</summary>
        public EnvironmentData Finish(CoinOrder order, string roomId) => Copy(order, roomId, o => true);

        /// <summary>The same, without the objects that do not fit in the room now.</summary>
        public EnvironmentData FinishForRound(CoinOrder order, string roomId) => Copy(order, roomId, FitsInRoom);

        private EnvironmentData Copy(CoinOrder order, string roomId, Predicate<EnvironmentObject> include)
        {
            var finished = new EnvironmentData { roomId = roomId };
            foreach (EnvironmentObject o in layout.objects.FindAll(include))
            {
                finished.Add(o.type, o.size, o.type == RehabObjectType.Coin ? order.CollectionOrderFor(o.size) : 0, o.position, o.rotation);
            }
            return finished;
        }
    }
}
