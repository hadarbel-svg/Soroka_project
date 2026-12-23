using System;
using System.Collections.Generic;
using UnityEngine;

namespace Soroka.Core
{
    /// <summary>Creates the objects of a round from EnvironmentData and removes them again.</summary>
    public class ObjectSpawner : MonoBehaviour, IObjectSpawner
    {
        /// <summary>All objects of a round are on this layer, so touch detection skips walls and menus.</summary>
        public const string LayerName = "VirtualObjects";

        [SerializeField] private SessionManager sessionManager;

        [Tooltip("The room anchor. Positions in EnvironmentData are relative to it.")]
        [SerializeField] private Transform roomAnchor;

        [Header("Prefabs, each with a RehabObject")]
        [SerializeField] private RehabObject smallCoin;
        [SerializeField] private RehabObject regularCoin;
        [SerializeField] private RehabObject bigCoin;
        [SerializeField] private RehabObject virus;
        [SerializeField] private RehabObject chair;
        [SerializeField] private RehabObject movingObstacle;

        private readonly List<RehabObject> objects = new List<RehabObject>();
        private readonly Dictionary<Collider, RehabObject> byCollider = new Dictionary<Collider, RehabObject>();

        /// <summary>The objects in the room now.</summary>
        public IReadOnlyList<RehabObject> Objects => objects;

        private void OnEnable()
        {
            if (sessionManager != null) sessionManager.Spawner = this;
        }

        private void OnDisable()
        {
            if (sessionManager != null && ReferenceEquals(sessionManager.Spawner, this)) sessionManager.Spawner = null;
        }

        public void Spawn(EnvironmentData environment)
        {
            Clear();
            foreach (EnvironmentObject data in environment.objects) SpawnOne(data);
        }

        public void Remove(string objectId)
        {
            int index = objects.FindIndex(o => o.Data.id == objectId);
            if (index < 0) return;

            RehabObject removed = objects[index];
            objects.RemoveAt(index);
            Forget(removed);
        }

        public void Clear()
        {
            foreach (RehabObject o in objects) Forget(o);
            objects.Clear();
            byCollider.Clear();
        }

        /// <summary>The object this collider belongs to, or null.</summary>
        public RehabObject Find(Collider part) => byCollider.TryGetValue(part, out RehabObject found) ? found : null;

        /// <summary>From the pivot of this kind of object to its furthest part, seen from above, in metres.</summary>
        public float FootprintOf(RehabObjectType type, ObjectSize size) => PrefabFor(type, size).FootprintRadius;

        /// <summary>Length of the line of a moving obstacle, in metres.</summary>
        public float ObstacleLine => movingObstacle.GetComponent<MovingObstacle>().LineLength;

        /// <summary>
        /// A copy that is not part of a round: it stands still and nothing can touch it. For building in Manual mode.
        /// Whoever asks for it also destroys it.
        /// </summary>
        public GameObject CreateCopy(RehabObjectType type, ObjectSize size, Transform parent)
        {
            GameObject copy = Instantiate(PrefabFor(type, size), parent).gameObject;
            foreach (MovingObstacle m in copy.GetComponentsInChildren<MovingObstacle>()) m.enabled = false;
            foreach (Animator a in copy.GetComponentsInChildren<Animator>()) a.enabled = false;
            foreach (Animation a in copy.GetComponentsInChildren<Animation>()) a.enabled = false;
            return copy;
        }

        /// <summary>True when no object of this environment would start on the player.</summary>
        public bool IsClearOf(Vector3 head, EnvironmentData environment)
        {
            foreach (EnvironmentObject data in environment.objects)
            {
                Vector3 position = roomAnchor.TransformPoint(data.position);
                if (!PlacementCheck.IsClear(head, position, FootprintOf(data.type, data.size))) return false;
            }
            return true;
        }

        private void SpawnOne(EnvironmentObject data)
        {
            RehabObject prefab = PrefabFor(data.type, data.size);
            if (prefab == null)
            {
                Debug.LogError($"[ObjectSpawner] No prefab is set for {data.type} {data.size}, so '{data.id}' is missing.");
                return;
            }

            RehabObject spawned = Instantiate(prefab, roomAnchor.TransformPoint(data.position), roomAnchor.rotation * data.rotation);
            spawned.name = data.id;
            spawned.Setup(data);

            int layer = LayerMask.NameToLayer(LayerName);
            foreach (Transform part in spawned.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = layer;
            foreach (Collider part in spawned.GetComponentsInChildren<Collider>()) byCollider[part] = spawned;
            objects.Add(spawned);
        }

        private void Forget(RehabObject o)
        {
            if (o == null) return; // Already gone, for example while the app closes.
            foreach (Collider part in o.GetComponentsInChildren<Collider>()) byCollider.Remove(part);
            Destroy(o.gameObject);
        }

        private RehabObject PrefabFor(RehabObjectType type, ObjectSize size)
        {
            switch (type)
            {
                case RehabObjectType.Coin:
                    return size == ObjectSize.Small ? smallCoin : size == ObjectSize.Big ? bigCoin : regularCoin;
                case RehabObjectType.Virus: return virus;
                case RehabObjectType.Chair: return chair;
                case RehabObjectType.MovingObstacle: return movingObstacle;
                default: throw new ArgumentOutOfRangeException(nameof(type), type, null);
            }
        }
    }
}
