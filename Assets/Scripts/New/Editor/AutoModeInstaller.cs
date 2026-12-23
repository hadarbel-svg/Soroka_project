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
/// Menu command that adds the new Auto and Manual modes to the game scene and connects their buttons.
/// It can be run again at any time. It does not save: Hadar checks the scene and saves it.
/// It is in this folder, not in Scripts/Editor, because it uses the old menu scripts.
/// </summary>
internal static class AutoModeInstaller
{
    private const string ScenePath = "Assets/NM.unity";
    private const string PrefabFolder = "Assets/Prefab/Core/";
    private static readonly string[] ObjectPrefabs = { "CoinSmall", "CoinRegular", "CoinBig", "Virus", "Chair", "MovingObstacle" };
    private const string RootName = "Game modes (new)";
    private const string EarlierRootName = "Auto mode (new)"; // Its name in migration step 3.
    private const string OrderName = "Coin order (new)";
    private const string ButtonCalls = "_whenSelect.m_PersistentCalls.m_Calls";

    [MenuItem("Soroka/3. Add new Auto and Manual modes to the game scene")]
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
        Debug.Log("[Soroka] The new Auto and Manual modes are in the scene and their buttons use them. Save the scene to keep it.");
        EditorUtility.DisplayDialog("Soroka",
            "The new Auto and Manual modes are in the scene, and their buttons use them.\n\nSave the scene now with File > Save.", "OK");
    }

    private static void AddTo(Scene scene)
    {
        SpawnerManager old = Only<SpawnerManager>();
        MenuController menu = Only<MenuController>();
        OVRCameraRig rig = Only<OVRCameraRig>();
        ManualModeManager oldManual = Only<ManualModeManager>();
        SerializedProperty startCall = FindCall("Auto", (target, method) =>
            target == old && method == nameof(SpawnerManager.StartGame) || target is AutoMode && method == nameof(AutoMode.PressStart));
        SerializedProperty playCall = FindCall("Manual", (target, method) =>
            target == oldManual && method == nameof(ManualModeManager.StartGame) || target is ManualMode && method == nameof(ManualMode.PressPlay));

        foreach (string prefab in ObjectPrefabs) PrefabCleanup.RemoveAgentsFromPrefab(PrefabFolder + prefab + ".prefab");

        // From an earlier run of this command.
        foreach (GameObject root in scene.GetRootGameObjects().Where(g => g.name == RootName || g.name == EarlierRootName)) Object.DestroyImmediate(root);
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

        RoundFlow flow = game.AddComponent<RoundFlow>();
        SceneWiring.Set(flow, ("sessionManager", session), ("logging", logging), ("player", player), ("room", room),
            ("text", CreateText("Message", game.transform, 1.4f, 0.8f, 0.6f)), ("menu", menu));

        AutoMode auto = game.AddComponent<AutoMode>();
        SceneWiring.Set(auto,
            ("flow", flow), ("spawner", spawner), ("room", room), ("oldSettings", old), ("menu", menu),
            ("coins", CounterFor(old.coinCountText, "coins")), ("viruses", CounterFor(old.virusCountText, "viruses")),
            ("chairs", CounterFor(old.chairCountText, "chairs")),
            ("mainMenu", menu.mainMenuPanel), ("settingsMenu", menu.settingsGroup));
        Connect(startCall, auto, nameof(AutoMode.PressStart));

        ManualMode manual = game.AddComponent<ManualMode>();
        SceneWiring.Set(manual,
            ("flow", flow), ("spawner", spawner), ("player", player), ("room", room), ("roomAnchor", anchor),
            ("seeThrough", SeeThroughMaterial.LoadOrCreate(PrefabFolder + "Preview.mat", new Color(0.6f, 0.9f, 1f, 0.5f))),
            ("helpText", CreateText("Building help", game.transform, 0.7f, 0.5f, 0.3f)),
            ("nameText", CreateText("Object name", game.transform, 0.5f, 0.08f, 0.25f)),
            ("mainMenu", menu.mainMenuPanel), ("manualMenu", menu.manualPanel),
            ("handMenu", Only<LeftHandMenuActivator>().bubbleMenu));
        ConnectPlay(playCall, manual);
        AddCoinOrder(menu.manualPanel, oldManual, playCall, manual);
        AssetDatabase.SaveAssets();
    }

    // ---------- Buttons ----------

    /// <summary>The line in a button's "When Select" list that starts a mode, old or new.</summary>
    private static SerializedProperty FindCall(string mode, Func<Object, string, bool> starts)
    {
        SerializedProperty found = null;
        foreach (MonoBehaviour script in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            SerializedProperty calls = new SerializedObject(script).FindProperty(ButtonCalls);
            if (calls == null) continue;
            for (int i = 0; i < calls.arraySize; i++)
            {
                SerializedProperty call = calls.GetArrayElementAtIndex(i);
                if (!starts(call.FindPropertyRelative("m_Target").objectReferenceValue, call.FindPropertyRelative("m_MethodName").stringValue)) continue;
                if (found != null) throw new InvalidOperationException($"More than one button starts {mode} mode.");
                found = call;
            }
        }
        return found ?? throw new InvalidOperationException($"No button that starts {mode} mode was found.");
    }

    private static void Connect(SerializedProperty call, MonoBehaviour target, string method)
    {
        call.FindPropertyRelative("m_Target").objectReferenceValue = target;
        call.FindPropertyRelative("m_TargetAssemblyTypeName").stringValue = target.GetType().Name + ", Assembly-CSharp";
        call.FindPropertyRelative("m_MethodName").stringValue = method;
        call.serializedObject.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>The Play button called several old methods. Now it only calls the new mode.</summary>
    private static void ConnectPlay(SerializedProperty playCall, ManualMode manual)
    {
        Connect(playCall, manual, nameof(ManualMode.PressPlay));
        SerializedProperty calls = playCall.serializedObject.FindProperty(ButtonCalls);
        for (int i = calls.arraySize - 1; i >= 0; i--)
        {
            if (calls.GetArrayElementAtIndex(i).FindPropertyRelative("m_Target").objectReferenceValue != manual) calls.DeleteArrayElementAtIndex(i);
        }
        calls.serializedObject.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>
    /// Replaces the chair + and - row of the Manual menu with the two coin order buttons and their list.
    /// The new buttons are copies of the Play button. Sizes and places are in the menu's own units (1 = 5 cm).
    /// </summary>
    private static void AddCoinOrder(GameObject panel, ManualModeManager oldManual, SerializedProperty playCall, ManualMode manual)
    {
        TMP_Text[] labels = panel.GetComponentsInChildren<TextMeshProUGUI>(true);
        TMP_Text playLabel = labels.FirstOrDefault(l => l.text.Trim() == "play");
        TMP_Text chairLabel = labels.FirstOrDefault(l => l.text.Trim() == "chair");
        RowCounterController chairRow = panel.GetComponentInChildren<RowCounterController>(true);
        if (playLabel == null || chairLabel == null || chairRow == null) throw new InvalidOperationException("The Manual menu does not look as expected.");

        chairRow.gameObject.SetActive(false);
        foreach (TMP_Text label in labels)
        {
            if (label == chairLabel || label == oldManual.chairCountText || label.text.Trim() == "+" || label.text.Trim() == "-") label.gameObject.SetActive(false);
        }

        Transform earlier = panel.transform.Find(OrderName);
        if (earlier != null) Object.DestroyImmediate(earlier.gameObject);
        Transform order = Group(OrderName, panel.transform);
        Transform list = Group("List", order);

        // The Play button is a cube inside an empty holder, and the holder has the place.
        var playButton = (MonoBehaviour)playCall.serializedObject.targetObject;
        Transform holder = playButton.transform.parent;
        float depth = panel.transform.InverseTransformPoint(holder.position).z;

        MenuText("Title", order, new Vector3(1f, 2.2f, depth), 4f, chairLabel).text = "Coin order";
        GameObject anyOrder = Button(order, new Vector3(-0.05f, 1.2f, depth), 1.9f, nameof(ManualMode.PressAnyOrder));
        GameObject inOrder = Button(order, new Vector3(2.05f, 1.2f, depth), 1.9f, nameof(ManualMode.PressInOrder));
        TextMeshPro anyText = MenuText("Any order text", order, new Vector3(-0.05f, 1.2f, depth), 1.9f, playLabel);
        TextMeshPro inText = MenuText("In order text", order, new Vector3(2.05f, 1.2f, depth), 1.9f, playLabel);
        anyText.text = "Any order";
        inText.text = "In order";

        var rows = new Object[3];
        for (int i = 0; i < rows.Length; i++)
        {
            float y = 1.2f - 1.2f * i;
            rows[i] = MenuText($"Row {i + 1}", list, new Vector3(5.4f, y, depth), 3f, chairLabel);
            if (i == 0) continue;
            Button(list, new Vector3(7.8f, y, depth), 1.4f, i == 1 ? nameof(ManualMode.MoveSecondUp) : nameof(ManualMode.MoveThirdUp));
            MenuText("Up text", list, new Vector3(7.8f, y, depth), 1.4f, playLabel).text = "up";
        }

        SceneWiring.Set(manual, ("anyOrderButton", Cube(anyOrder)), ("inOrderButton", Cube(inOrder)),
            ("anyOrderText", anyText), ("inOrderText", inText), ("orderList", list.gameObject));
        SceneWiring.SetList(manual, "orderRows", rows);

        GameObject Button(Transform parent, Vector3 place, float width, string method)
        {
            GameObject copy = Object.Instantiate(holder.gameObject, parent);
            copy.name = method;
            copy.transform.localPosition = place;
            copy.transform.localRotation = Quaternion.identity;
            copy.transform.localScale = new Vector3(width, 1f, 1f);

            Component wrapper = copy.GetComponentsInChildren(playButton.GetType(), true)
                .First(c => new SerializedObject(c).FindProperty(ButtonCalls).arraySize > 0);
            Connect(new SerializedObject(wrapper).FindProperty(ButtonCalls).GetArrayElementAtIndex(0), manual, method);
            return copy;
        }
    }

    /// <summary>The visible cube of a button.</summary>
    private static Renderer Cube(GameObject button) => button.GetComponentInChildren<MeshRenderer>(true);

    private static Transform Group(string name, Transform parent)
    {
        Transform group = new GameObject(name).transform;
        group.SetParent(parent, false);
        return group;
    }

    private static TextMeshPro MenuText(string name, Transform parent, Vector3 place, float width, TMP_Text sameLookAs)
    {
        TextMeshPro text = CreateText(name, parent, width, 1f, 3.5f);
        // A little closer to the eyes than the button. The menu is flattened, so this is about 1 cm.
        text.transform.localPosition = place + Vector3.back * 0.1f;
        text.font = sameLookAs.font;
        text.color = sameLookAs.color;
        return text;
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

    private static TextMeshPro CreateText(string name, Transform parent, float width, float height, float fontSize)
    {
        TextMeshPro text = new GameObject(name).AddComponent<TextMeshPro>();
        text.transform.SetParent(parent, false);
        text.rectTransform.sizeDelta = new Vector2(width, height);
        text.fontSize = fontSize;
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
