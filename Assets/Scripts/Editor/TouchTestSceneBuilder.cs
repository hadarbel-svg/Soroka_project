using Soroka.Core;
using Soroka.Quest;
using Soroka.TestScene;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Soroka.EditorTools
{
    /// <summary>Menu command that creates the new prefabs and the touch test scene. It can be run again at any time.</summary>
    internal static class TouchTestSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/TouchTest.unity";

        private const string MetaPrefabs = "Packages/com.meta.xr.sdk.core/Prefabs/";

        [MenuItem("Soroka/1. Create touch test scene")]
        private static void Create()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("Soroka", "Stop Play mode first.", "OK");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            // The scene comes first: opening a scene unloads unused assets, which would empty the links to new prefabs.
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Fill(RehabPrefabBuilder.BuildAll());
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();

            Debug.Log($"[Soroka] The touch test scene is ready: {ScenePath}");
            EditorUtility.DisplayDialog("Soroka", "The touch test scene and its prefabs are ready.", "OK");
        }

        private static void Fill(RehabPrefabBuilder.Prefabs prefabs)
        {
            var light = new GameObject("Light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            Transform anchor = new GameObject("Room anchor").transform;
            QuestPlayer player = CreatePlayer(anchor);

            var game = new GameObject("Game");
            SessionManager session = game.AddComponent<SessionManager>();
            SessionLogging logging = game.AddComponent<SessionLogging>();
            SceneWiring.Set(logging, ("sessionManager", session));

            ObjectSpawner spawner = game.AddComponent<ObjectSpawner>();
            SceneWiring.Set(spawner,
                ("sessionManager", session), ("roomAnchor", anchor),
                ("smallCoin", prefabs.SmallCoin), ("regularCoin", prefabs.RegularCoin), ("bigCoin", prefabs.BigCoin),
                ("virus", prefabs.Virus), ("chair", prefabs.Chair), ("movingObstacle", prefabs.MovingObstacle));

            TouchDetector detector = game.AddComponent<TouchDetector>();
            SceneWiring.Set(detector, ("sessionManager", session), ("spawner", spawner), ("player", player.gameObject));

            AudioSource startSound = game.AddComponent<AudioSource>();
            startSound.clip = RehabPrefabBuilder.SuccessSound;
            startSound.playOnAwake = false;
            startSound.spatialBlend = 0f;

            TouchTestRunner runner = game.AddComponent<TouchTestRunner>();
            SceneWiring.Set(runner,
                ("sessionManager", session), ("logging", logging), ("spawner", spawner), ("player", player),
                ("roomAnchor", anchor), ("panel", CreatePanel(anchor)), ("startSound", startSound));

            CreateShapeViewer(player);
        }

        private static QuestPlayer CreatePlayer(Transform anchor)
        {
            var rig = (GameObject)PrefabUtility.InstantiatePrefab(
                RehabPrefabBuilder.Load<GameObject>(MetaPrefabs + "OVRCameraRig.prefab"));

            // The same settings as the camera rig in NM.unity, but without asking for the room scan or the cameras.
            SceneWiring.SetNumber(rig.GetComponent<OVRManager>(),
                ("_trackingOriginType", (int)OVRManager.TrackingOrigin.FloorLevel),
                ("isInsightPassthroughEnabled", 1),
                ("requestScenePermissionOnStartup", 0),
                ("requestPassthroughCameraAccessPermissionOnStartup", 0));

            Camera eyes = rig.transform.Find("TrackingSpace/CenterEyeAnchor").GetComponent<Camera>();
            eyes.clearFlags = CameraClearFlags.SolidColor;
            eyes.backgroundColor = Color.clear;
            eyes.allowHDR = false;
            eyes.nearClipPlane = 0.1f;

            OVRPassthroughLayer room = new GameObject("Passthrough").AddComponent<OVRPassthroughLayer>();
            SceneWiring.SetNumber(room, ("overlayType", (int)OVROverlay.OverlayType.Underlay));

            QuestPlayer player = rig.AddComponent<QuestPlayer>();
            SceneWiring.Set(player,
                ("rig", rig.GetComponent<OVRCameraRig>()),
                ("leftHand", CreateHand(rig, "LeftHandAnchor", OVRPlugin.Hand.HandLeft,
                    OVRPlugin.SkeletonType.XRHandLeft, OVRPlugin.MeshType.XRHandLeft)),
                ("rightHand", CreateHand(rig, "RightHandAnchor", OVRPlugin.Hand.HandRight,
                    OVRPlugin.SkeletonType.XRHandRight, OVRPlugin.MeshType.XRHandRight)),
                ("roomAnchor", anchor));
            return player;
        }

        private static OVRHand CreateHand(GameObject rig, string anchorName, OVRPlugin.Hand side,
            OVRPlugin.SkeletonType skeleton, OVRPlugin.MeshType mesh)
        {
            var hand = (GameObject)PrefabUtility.InstantiatePrefab(
                RehabPrefabBuilder.Load<GameObject>(MetaPrefabs + "OVRHandPrefab.prefab"),
                rig.transform.Find("TrackingSpace/" + anchorName));
            // Unpacked, so the types below are always saved. The SDK changes the loaded prefab's types in memory,
            // and Unity then skips the left hand's values because they look the same as the prefab's.
            PrefabUtility.UnpackPrefabInstance(hand, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            hand.name = side.ToString();

            // Always shown: the default hides the hand when the headset is unsure whether it holds a controller.
            SceneWiring.SetNumber(hand.GetComponent<OVRHand>(), ("HandType", (int)side),
                ("m_showState", (int)OVRInput.InputDeviceShowState.Always));
            SceneWiring.SetNumber(hand.GetComponent<OVRSkeleton>(), ("_skeletonType", (int)skeleton));
            SceneWiring.SetNumber(hand.GetComponent<OVRMesh>(), ("_meshType", (int)mesh));
            return hand.GetComponent<OVRHand>();
        }

        private static TextMeshPro CreatePanel(Transform anchor)
        {
            TextMeshPro text = new GameObject("Panel").AddComponent<TextMeshPro>();
            text.transform.SetParent(anchor, false);
            text.transform.localPosition = new Vector3(0f, 1.9f, 3f);
            text.rectTransform.sizeDelta = new Vector2(2.4f, 1f);
            text.fontSize = 0.7f;
            text.alignment = TextAlignmentOptions.TopLeft;
            return text;
        }

        private static void CreateShapeViewer(QuestPlayer player)
        {
            Material material = CreateSeeThroughMaterial();
            TouchShapeViewer viewer = new GameObject("Touch shapes").AddComponent<TouchShapeViewer>();
            SceneWiring.Set(viewer,
                ("player", player),
                ("handBall", CreateShape(PrimitiveType.Sphere, viewer.transform, material)),
                ("bodyTube", CreateShape(PrimitiveType.Cylinder, viewer.transform, material)));
        }

        private static Transform CreateShape(PrimitiveType type, Transform parent, Material material)
        {
            GameObject shape = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(shape.GetComponent<Collider>());
            shape.transform.SetParent(parent, false);

            Renderer renderer = shape.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return shape.transform;
        }

        private static Material CreateSeeThroughMaterial()
        {
            const string path = RehabPrefabBuilder.Folder + "/TouchShape.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                AssetDatabase.CreateAsset(material, path);
            }

            // What the Inspector does when Surface Type is set to Transparent.
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = (int)RenderQueue.Transparent;
            material.SetColor("_BaseColor", new Color(0.1f, 0.7f, 1f, 0.35f));
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
