using System;
using System.Linq;
using Soroka.Core;
using Soroka.EditorTools;
using Soroka.Quest;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

/// <summary>
/// Menu command that adds the new Auto mode to the game scene and connects the Start button to it.
/// It can be run again at any time. It does not save: Hadar checks the scene and saves it.
/// It is in this folder, not in Scripts/Editor, because it uses the old menu scripts.
/// </summary>
internal static class AutoModeInstaller
{
    private const string ScenePath = "Assets/NM.unity";
    private const string PrefabFolder = "Assets/Prefab/Core/";
    private const string RootName = "Auto mode (new)";
    private const string StartCalls = "_whenSelect.m_PersistentCalls.m_Calls";

    [MenuItem("Soroka/3. Add new Auto mode to the game scene")]
    private static void Install()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Soroka", "Stop Play mode first.", "OK");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        try
        {
            AddTo(scene);
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            // Opened again without saving, so a half-finished change never stays.
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            EditorUtility.DisplayDialog("Soroka", "Nothing was changed. The red line in the Console says why.\n\n" + e.Message, "OK");
            return;
        }

        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("[Soroka] The new Auto mode is in the scene and the Start button uses it. Save the scene to keep it.");
        EditorUtility.DisplayDialog("Soroka",
            "The new Auto mode is in the scene, and the Start button uses it.\n\nSave the scene now with File > Save.", "OK");
    }

    private static void AddTo(Scene scene)
    {
        SpawnerManager old = Only<SpawnerManager>();
        MenuController menu = Only<MenuController>();
        OVRCameraRig rig = Only<OVRCameraRig>();
        SerializedProperty startCall = FindStartCall(old);

        // From an earlier run of this command.
        foreach (GameObject root in scene.GetRootGameObjects().Where(g => g.name == RootName)) Object.DestroyImmediate(root);
        foreach (QuestPlayer earlier in rig.GetComponents<QuestPlayer>()) Object.DestroyImmediate(earlier);

        var game = new GameObject(RootName);
        SceneManager.MoveGameObjectToScene(game, scene);
        Transform anchor = new GameObject("Room anchor").transform;
        anchor.SetParent(game.transform, false);

        QuestPlayer player = rig.gameObject.AddComponent<QuestPlayer>();
        SceneWiring.Set(player, ("rig", rig),
            ("leftHand", Hand(rig, "LeftHandAnchor")), ("rightHand", Hand(rig, "RightHandAnchor")), ("roomAnchor", anchor));

        SessionManager session = game.AddComponent<SessionManager>();
        SessionLogging logging = game.AddComponent<SessionLogging>();
        SceneWiring.Set(logging, ("sessionManager", session));

        ObjectSpawner spawner = game.AddComponent<ObjectSpawner>();
        SceneWiring.Set(spawner, ("sessionManager", session), ("roomAnchor", anchor),
            ("smallCoin", Prefab("CoinSmall")), ("regularCoin", Prefab("CoinRegular")), ("bigCoin", Prefab("CoinBig")),
            ("virus", Prefab("Virus")), ("chair", Prefab("Chair")), ("movingObstacle", Prefab("MovingObstacle")));

        TouchDetector detector = game.AddComponent<TouchDetector>();
        SceneWiring.Set(detector, ("sessionManager", session), ("spawner", spawner), ("player", player.gameObject));

        QuestRoom room = game.AddComponent<QuestRoom>();
        SceneWiring.Set(room, ("roomAnchor", anchor), ("rig", rig));

        AutoMode auto = game.AddComponent<AutoMode>();
        SceneWiring.Set(auto,
            ("sessionManager", session), ("logging", logging), ("spawner", spawner), ("player", player), ("room", room),
            ("text", CreateText(game.transform)), ("oldSettings", old), ("menu", menu),
            ("coins", CounterFor(old.coinCountText, "coins")), ("viruses", CounterFor(old.virusCountText, "viruses")),
            ("chairs", CounterFor(old.chairCountText, "chairs")),
            ("mainMenu", menu.mainMenuPanel), ("settingsMenu", menu.settingsGroup));

        startCall.FindPropertyRelative("m_Target").objectReferenceValue = auto;
        startCall.FindPropertyRelative("m_TargetAssemblyTypeName").stringValue = "AutoMode, Assembly-CSharp";
        startCall.FindPropertyRelative("m_MethodName").stringValue = nameof(AutoMode.PressStart);
        startCall.serializedObject.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>The line in the Start button's "When Select" list that starts Auto mode, old or new.</summary>
    private static SerializedProperty FindStartCall(SpawnerManager old)
    {
        SerializedProperty found = null;
        foreach (MonoBehaviour script in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            SerializedProperty calls = new SerializedObject(script).FindProperty(StartCalls);
            if (calls == null) continue;
            for (int i = 0; i < calls.arraySize; i++)
            {
                SerializedProperty call = calls.GetArrayElementAtIndex(i);
                Object target = call.FindPropertyRelative("m_Target").objectReferenceValue;
                string method = call.FindPropertyRelative("m_MethodName").stringValue;
                bool isStart = target == old && method == nameof(SpawnerManager.StartGame) ||
                               target is AutoMode && method == nameof(AutoMode.PressStart);
                if (!isStart) continue;
                if (found != null) throw new InvalidOperationException("More than one button starts Auto mode.");
                found = call;
            }
        }
        return found ?? throw new InvalidOperationException("No button that starts Auto mode was found.");
    }

    private static OVRHand Hand(OVRCameraRig rig, string anchorName)
    {
        Transform anchor = rig.transform.Find("TrackingSpace/" + anchorName);
        OVRHand hand = anchor == null ? null : anchor.GetComponentsInChildren<OVRHand>(true).FirstOrDefault(h => h.GetComponent<OVRSkeleton>() != null);
        if (hand == null) throw new InvalidOperationException($"No tracked hand was found under {anchorName}.");

        // The anchor already moves with the real hand. With this on, the hand adds the same movement again and floats far away.
        SceneWiring.SetNumber(hand.GetComponent<OVRSkeleton>(), ("_updateRootPose", 0));
        return hand;
    }

    private static RowCounterController CounterFor(TMP_Text number, string what)
    {
        RowCounterController[] all = Object.FindObjectsByType<RowCounterController>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        RowCounterController counter = number == null ? null : all.FirstOrDefault(c => c.numberText == number);
        return counter != null ? counter : throw new InvalidOperationException($"The + and - buttons for {what} were not found.");
    }

    private static RehabObject Prefab(string name)
    {
        RehabObject prefab = AssetDatabase.LoadAssetAtPath<RehabObject>(PrefabFolder + name + ".prefab");
        return prefab != null ? prefab : throw new InvalidOperationException($"{PrefabFolder}{name}.prefab is missing.");
    }

    private static TextMeshPro CreateText(Transform parent)
    {
        TextMeshPro text = new GameObject("Message").AddComponent<TextMeshPro>();
        text.transform.SetParent(parent, false);
        text.rectTransform.sizeDelta = new Vector2(1.4f, 0.8f);
        text.fontSize = 0.6f;
        text.alignment = TextAlignmentOptions.Center;
        return text;
    }

    private static T Only<T>() where T : Object
    {
        T[] all = Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (all.Length != 1) throw new InvalidOperationException($"Expected one {typeof(T).Name} in the scene, but found {all.Length}.");
        return all[0];
    }
}
