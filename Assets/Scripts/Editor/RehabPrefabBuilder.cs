using System;
using System.IO;
using System.Linq;
using Soroka.Core;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Soroka.EditorTools
{
    /// <summary>
    /// Makes the new object prefabs from the visible models of the old ones.
    /// The old prefabs are only read, never changed.
    /// </summary>
    internal static class RehabPrefabBuilder
    {
        public const string Folder = "Assets/Prefab/Core";

        private const string OldFolder = "Assets/Prefab/";
        private const string OldRegularCoin = OldFolder + "[preset]coin .prefab";
        private const string OldBigCoin = OldFolder + "[preset]coin  Green.prefab";
        private const string OldSmallCoin = OldFolder + "[preset]coin Blue.prefab";
        private const string OldVirus = OldFolder + "PresetVirous.prefab";
        private const string OldChair = OldFolder + "prestse _chair.prefab";
        private const string OldObstacle = OldFolder + "DynamicObstacle.prefab";
        private const string SuccessEffect = OldFolder + "CoinSuccessEffect.prefab";
        private const string WrongOrderSound =
            "Assets/Game sounds/OTHER SOUND PACK DEMO/Buttons Colletions Demo/marimba_1.wav";

        // The two sounds have unclear file names, so they are found by the id that the old prefabs use.
        private const string SuccessSoundGuid = "5b788051a1cf2fa47b3748f50a2cb91c";
        private const string FailureSoundGuid = "379bb66060fb94cbeaac20e1421ce065";

        public static AudioClip SuccessSound => LoadByGuid<AudioClip>(SuccessSoundGuid);

        internal sealed class Prefabs
        {
            public RehabObject SmallCoin, RegularCoin, BigCoin, Virus, Chair, MovingObstacle;
        }

        public static Prefabs BuildAll()
        {
            Directory.CreateDirectory(Folder);
            return new Prefabs
            {
                SmallCoin = Build("CoinSmall", OldSmallCoin, "CoinStar", true, FitBox),
                RegularCoin = Build("CoinRegular", OldRegularCoin, "CoinStar", true, FitBox),
                BigCoin = Build("CoinBig", OldBigCoin, "CoinStar", true, FitBox),
                Virus = Build("Virus", OldVirus, "Virus", true, FitSphere),
                Chair = Build("Chair", OldChair, null, false, KeepChairParts),
                MovingObstacle = Build("MovingObstacle", OldObstacle, null, true, FitUprightCapsule,
                    root => root.AddComponent<MovingObstacle>())
            };
        }

        /// <param name="modelName">The child that holds the visible model. Null: the whole old prefab.</param>
        /// <param name="centred">True puts the pivot in the middle of the model. False keeps it, for example on the floor.</param>
        private static RehabObject Build(string name, string oldPath, string modelName, bool centred,
            Action<GameObject> makeColliders, Action<GameObject> addMore = null)
        {
            GameObject old = Object.Instantiate(Load<GameObject>(oldPath));
            var root = new GameObject(name);
            try
            {
                old.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

                Transform model = modelName == null
                    ? old.transform
                    : old.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == modelName);
                if (model == null) throw new InvalidOperationException($"'{oldPath}' has no part named '{modelName}'.");

                // The step in between holds the offset, because the spin animation may overwrite the model's own position.
                Transform offset = new GameObject("Offset").transform;
                offset.SetParent(root.transform, false);
                model.SetParent(offset, true);
                model.name = "Model";
                RemoveOldBehaviour(model.gameObject);

                Vector3 centre = VisibleBounds(root).center;
                offset.position = centred ? -centre : new Vector3(-centre.x, 0f, -centre.z);

                makeColliders(root);
                RehabObject rehabObject = root.AddComponent<RehabObject>();
                addMore?.Invoke(root);
                Configure(rehabObject, Footprint(root));

                return PrefabUtility.SaveAsPrefabAsset(root, $"{Folder}/{name}.prefab").GetComponent<RehabObject>();
            }
            finally
            {
                Object.DestroyImmediate(root);
                if (old != null) Object.DestroyImmediate(old);
            }
        }

        /// <summary>Leaves only what is visible, the animation, and the solid colliders.</summary>
        private static void RemoveOldBehaviour(GameObject model)
        {
            foreach (MonoBehaviour b in model.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(b);
            PrefabCleanup.RemoveAgents(model);
            foreach (Rigidbody b in model.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(b);
            foreach (Collider c in model.GetComponentsInChildren<Collider>(true))
            {
                if (c.isTrigger) Object.DestroyImmediate(c);
            }
            foreach (Transform t in model.GetComponentsInChildren<Transform>(true)) t.gameObject.tag = "Untagged";
        }

        private static void Configure(RehabObject rehabObject, float footprint)
        {
            SceneWiring.Set(rehabObject,
                ("successSound", SuccessSound),
                ("failureSound", LoadByGuid<AudioClip>(FailureSoundGuid)),
                ("wrongOrderSound", Load<AudioClip>(WrongOrderSound)),
                ("successEffect", Load<GameObject>(SuccessEffect)));

            var settings = new SerializedObject(rehabObject);
            settings.FindProperty("footprintRadius").floatValue = footprint;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        // On the mesh itself, so the shape turns together with a spinning coin.
        private static void FitBox(GameObject root)
        {
            foreach (MeshFilter mesh in VisibleMeshes(root))
            {
                BoxCollider box = mesh.gameObject.AddComponent<BoxCollider>();
                box.center = mesh.sharedMesh.bounds.center;
                box.size = mesh.sharedMesh.bounds.size;
                box.isTrigger = true;
            }
        }

        private static void FitSphere(GameObject root)
        {
            Bounds bounds = VisibleBounds(root);
            SphereCollider sphere = root.AddComponent<SphereCollider>();
            sphere.center = bounds.center;
            sphere.radius = (bounds.extents.x + bounds.extents.y + bounds.extents.z) / 3f;
            sphere.isTrigger = true;
        }

        private static void FitUprightCapsule(GameObject root)
        {
            foreach (Collider c in root.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);

            Bounds bounds = VisibleBounds(root);
            CapsuleCollider capsule = root.AddComponent<CapsuleCollider>();
            capsule.center = bounds.center;
            capsule.radius = Mathf.Max(bounds.extents.x, bounds.extents.z);
            capsule.height = bounds.size.y;
            capsule.isTrigger = true;
        }

        // The old chair already has a solid shape for the seat, the back, the stand and each leg.
        private static void KeepChairParts(GameObject root)
        {
            Collider[] parts = root.GetComponentsInChildren<Collider>();
            if (parts.Length == 0) throw new InvalidOperationException("The old chair has no shapes for its parts.");
            foreach (Collider c in parts) c.isTrigger = true;
        }

        private static MeshFilter[] VisibleMeshes(GameObject root)
            => root.GetComponentsInChildren<MeshFilter>()
                .Where(m => m.sharedMesh != null && m.TryGetComponent(out MeshRenderer r) && r.enabled).ToArray();

        private static Bounds VisibleBounds(GameObject root)
        {
            Renderer[] visible = root.GetComponentsInChildren<Renderer>().Where(r => r.enabled).ToArray();
            if (visible.Length == 0) throw new InvalidOperationException($"'{root.name}' has nothing visible.");

            Bounds bounds = visible[0].bounds;
            foreach (Renderer r in visible) bounds.Encapsulate(r.bounds);
            return bounds;
        }

        /// <summary>From the pivot to the furthest corner, seen from above.</summary>
        private static float Footprint(GameObject root)
        {
            Bounds b = VisibleBounds(root);
            float x = Mathf.Max(Mathf.Abs(b.min.x), Mathf.Abs(b.max.x));
            float z = Mathf.Max(Mathf.Abs(b.min.z), Mathf.Abs(b.max.z));
            return new Vector2(x, z).magnitude;
        }

        private static T LoadByGuid<T>(string guid) where T : Object => Load<T>(AssetDatabase.GUIDToAssetPath(guid));

        public static T Load<T>(string path) where T : Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) throw new FileNotFoundException($"Cannot find the {typeof(T).Name} '{path}'.");
            return asset;
        }
    }
}
