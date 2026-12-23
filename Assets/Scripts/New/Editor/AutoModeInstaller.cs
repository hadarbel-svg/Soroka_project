using System;
using System.Linq;
using Soroka.Core;
using Soroka.EditorTools;
using Soroka.Quest;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

/// <summary>
/// Menu command that adds the new Auto, Manual and Preset modes to the game scene and connects their buttons.
/// It can be run again at any time. It does not save: Hadar checks the scene and saves it.
/// It is in this folder, not in Scripts/Editor, because it uses the current menu scripts.
/// </summary>
internal static class AutoModeInstaller
{
    private const string ScenePath = "Assets/NM.unity";
    private const string PrefabFolder = "Assets/Prefab/Core/";
    private static readonly string[] CoinPrefabs = { "CoinSmall", "CoinRegular", "CoinBig" };
    private static readonly string[] ObjectPrefabs = CoinPrefabs.Concat(new[] { "Virus", "Chair", "MovingObstacle" }).ToArray();
    private const string RootName = "Game modes (new)";
    private const string EarlierRootName = "Auto mode (new)"; // Its name in migration step 3.
    private const string OrderName = "Coin order (new)";
    private const string ButtonCalls = "_whenSelect.m_PersistentCalls.m_Calls";

    [MenuItem("Soroka/3. Add the new modes to the game scene")]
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
        Debug.Log("[Soroka] The new Auto, Manual and Preset modes are in the scene and their buttons use them. Save the scene to keep it.");
        EditorUtility.DisplayDialog("Soroka",
            "The new Auto, Manual and Preset modes are in the scene, and their buttons use them.\n\nSave the scene now with File > Save.", "OK");
    }

    private static void AddTo(Scene scene)
    {
        MenuController menu = Only<MenuController>();
        OVRCameraRig rig = Only<OVRCameraRig>();
        SerializedProperty startCall = FindCall<AutoMode>(nameof(AutoMode.PressStart));
        SerializedProperty playCall = FindCall<ManualMode>(nameof(ManualMode.PressPlay));
        SerializedProperty presetsCall = FindCall<PresetMode>(nameof(PresetMode.PressPresets));

        foreach (string prefab in CoinPrefabs) CoinShape.MakePrefabRound(PrefabFolder + prefab + ".prefab");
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

        // The names of the holders say nothing. The texts next to them are in another part of the menu.
        AutoChoices choices = game.AddComponent<AutoChoices>();
        SceneWiring.Set(choices,
            ("leftButton", ConnectChoice(menu, "Side/GameObject (3)", choices, nameof(AutoChoices.ChooseLeft))),
            ("bothButton", ConnectChoice(menu, "Side/GameObject", choices, nameof(AutoChoices.ChooseBoth))),
            ("rightButton", ConnectChoice(menu, "Side/GameObject (4)", choices, nameof(AutoChoices.ChooseRight))),
            ("easyButton", ConnectChoice(menu, "Difficulty/GameObject", choices, nameof(AutoChoices.ChooseEasy))),
            ("mediumButton", ConnectChoice(menu, "Difficulty/GameObject (3)", choices, nameof(AutoChoices.ChooseMedium))),
            ("hardButton", ConnectChoice(menu, "Difficulty/GameObject (4)", choices, nameof(AutoChoices.ChooseHard))),
            ("startButton", Cube(InAutoMenu(menu, "playing/start").gameObject)),
            ("menuButton", Cube(InAutoMenu(menu, "playing/menu").gameObject)));

        AutoMode auto = game.AddComponent<AutoMode>();
        SceneWiring.Set(auto,
            ("flow", flow), ("spawner", spawner), ("room", room), ("choices", choices), ("menu", menu),
            ("coins", Counter(menu, "coins")), ("viruses", Counter(menu, "virus")), ("chairs", Counter(menu, "chair")),
            ("mainMenu", menu.mainMenuPanel), ("settingsMenu", menu.settingsGroup));
        Connect(startCall, auto, nameof(AutoMode.PressStart));

        LayoutEditor editor = game.AddComponent<LayoutEditor>();
        SceneWiring.Set(editor,
            ("flow", flow), ("spawner", spawner), ("player", player), ("roomAnchor", anchor),
            ("seeThrough", SeeThroughMaterial.LoadOrCreate(PrefabFolder + "Preview.mat", new Color(0.6f, 0.9f, 1f, 0.5f))),
            ("helpText", CreateText("Building help", game.transform, 0.7f, 0.5f, 0.3f)),
            ("nameText", CreateText("Object name", game.transform, 0.5f, 0.08f, 0.25f)),
            ("handMenu", Only<LeftHandMenuActivator>().bubbleMenu));

        ChoicePanel panel = game.AddComponent<ChoicePanel>();
        LayoutMenus layouts = game.AddComponent<LayoutMenus>();
        SceneWiring.Set(layouts, ("flow", flow), ("room", room), ("editor", editor), ("panel", panel));

        ManualMode manual = game.AddComponent<ManualMode>();
        SceneWiring.Set(manual,
            ("flow", flow), ("room", room), ("layouts", layouts), ("menu", menu),
            ("mainMenu", menu.mainMenuPanel), ("manualMenu", menu.manualPanel));
        Connect(playCall, manual, nameof(ManualMode.PressPlay));
        AddCoinOrder(menu.manualPanel, playCall, manual);

        PresetMode preset = game.AddComponent<PresetMode>();
        SceneWiring.Set(preset,
            ("flow", flow), ("room", room), ("layouts", layouts), ("panel", panel), ("menu", menu), ("mainMenu", menu.mainMenuPanel));
        Connect(presetsCall, preset, nameof(PresetMode.PressPresets));
        FillPanel(panel, player, menu.manualPanel.transform, playCall);
        AssetDatabase.SaveAssets();
    }

    // ---------- Buttons ----------

    /// <summary>The line in a button's "When Select" list that calls this method.</summary>
    private static SerializedProperty FindCall<T>(string method) where T : MonoBehaviour
    {
        SerializedProperty found = null;
        foreach (MonoBehaviour script in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            SerializedProperty calls = new SerializedObject(script).FindProperty(ButtonCalls);
            if (calls == null) continue;
            for (int i = 0; i < calls.arraySize; i++)
            {
                SerializedProperty call = calls.GetArrayElementAtIndex(i);
                if (!(call.FindPropertyRelative("m_Target").objectReferenceValue is T)) continue;
                if (call.FindPropertyRelative("m_MethodName").stringValue != method) continue;
                if (found != null) throw new InvalidOperationException($"More than one button calls {typeof(T).Name}.{method}.");
                found = call;
            }
        }
        return found ?? throw new InvalidOperationException($"No button that calls {typeof(T).Name}.{method} was found.");
    }

    private static void Connect(SerializedProperty call, MonoBehaviour target, string method)
    {
        call.FindPropertyRelative("m_Target").objectReferenceValue = target;
        call.FindPropertyRelative("m_TargetAssemblyTypeName").stringValue = target.GetType().Name + ", Assembly-CSharp";
        call.FindPropertyRelative("m_MethodName").stringValue = method;
        call.FindPropertyRelative("m_Mode").intValue = (int)PersistentListenerMode.Void; // The method gets no value from the button.
        call.serializedObject.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Makes a button of the Auto menu call only this method. Returns its visible cube.</summary>
    private static Renderer ConnectChoice(MenuController menu, string path, MonoBehaviour target, string method)
    {
        GameObject button = InAutoMenu(menu, path).gameObject;
        SerializedProperty calls = button.GetComponentsInChildren<MonoBehaviour>(true)
            .Select(script => new SerializedObject(script).FindProperty(ButtonCalls))
            .FirstOrDefault(list => list != null && list.arraySize > 0);
        if (calls == null) throw new InvalidOperationException($"The button '{path}' of the Auto menu does nothing when it is pressed.");

        calls.arraySize = 1;
        Connect(calls.GetArrayElementAtIndex(0), target, method);
        return Cube(button);
    }

    private static Transform InAutoMenu(MenuController menu, string path)
    {
        Transform part = menu.settingsGroup.transform.Find(path);
        return part != null ? part : throw new InvalidOperationException($"The Auto menu has no part '{path}'.");
    }

    /// <summary>
    /// Adds the two coin order buttons and their list to the Manual menu.
    /// The new buttons are copies of the Play button. Sizes and places are in the menu's own units (1 = 5 cm).
    /// </summary>
    private static void AddCoinOrder(GameObject panel, SerializedProperty playCall, ManualMode manual)
    {
        TMP_Text playLabel = panel.GetComponentsInChildren<TextMeshProUGUI>(true).FirstOrDefault(l => l.text.Trim() == "play");
        if (playLabel == null) throw new InvalidOperationException("The Manual menu does not look as expected.");

        Transform earlier = panel.transform.Find(OrderName);
        if (earlier != null) Object.DestroyImmediate(earlier.gameObject);
        Transform order = Group(OrderName, panel.transform);
        Transform list = Group("List", order);

        Transform playButton = ((MonoBehaviour)playCall.serializedObject.targetObject).transform.parent;
        float depth = panel.transform.InverseTransformPoint(playButton.position).z;

        MenuText("Title", order, new Vector3(1f, 2.2f, depth), 4f, playLabel).text = "Coin order";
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
            rows[i] = MenuText($"Row {i + 1}", list, new Vector3(5.4f, y, depth), 3f, playLabel);
            if (i == 0) continue;
            Button(list, new Vector3(7.8f, y, depth), 1.4f, i == 1 ? nameof(ManualMode.MoveSecondUp) : nameof(ManualMode.MoveThirdUp));
            MenuText("Up text", list, new Vector3(7.8f, y, depth), 1.4f, playLabel).text = "up";
        }

        SceneWiring.Set(manual, ("anyOrderButton", Cube(anyOrder)), ("inOrderButton", Cube(inOrder)),
            ("anyOrderText", anyText), ("inOrderText", inText), ("orderList", list.gameObject));
        SceneWiring.SetList(manual, "orderRows", rows);

        GameObject Button(Transform parent, Vector3 place, float width, string method)
            => CopyButton(playCall, method, parent, place, new Vector2(width, 1f), manual, method);
    }

    /// <summary>
    /// The menu around a layout: a text, five wide buttons and three small ones, all copies of the Play button.
    /// It uses the units of the Manual menu (1 = 5 cm), so the copies look and work the same.
    /// </summary>
    private static void FillPanel(ChoicePanel choices, QuestPlayer player, Transform manualMenu, SerializedProperty playCall)
    {
        const float firstRow = 2.2f, spacing = 1.55f, height = 1.4f;

        Transform panel = Group("Layout menu", choices.transform);
        panel.localScale = manualMenu.lossyScale;

        TextMeshPro title = CreateText("Text", panel, 16f, 5f, 4.5f);
        title.alignment = TextAlignmentOptions.Bottom;
        title.transform.localPosition = new Vector3(0f, firstRow + height / 2f + 0.3f + 2.5f, 0f);

        var rows = new Object[ChoicePanel.MaxRows];
        for (int i = 0; i < rows.Length; i++) rows[i] = AddButton($"Row {i + 1}", panel, new Vector3(0f, firstRow - spacing * i, 0f), 12f);

        Transform bottomRow = Group("Bottom row", panel);
        var bottom = new Object[3];
        for (int i = 0; i < bottom.Length; i++) bottom[i] = AddButton($"Small {i + 1}", bottomRow, new Vector3(4.1f * (i - 1), 0f, 0f), 3.8f);

        SceneWiring.Set(choices, ("player", player), ("panel", panel), ("title", title), ("bottomRow", bottomRow));
        SceneWiring.SetList(choices, "rows", rows);
        SceneWiring.SetList(choices, "bottom", bottom);

        PanelButton AddButton(string name, Transform parent, Vector3 place, float width)
        {
            Transform group = Group(name, parent);
            group.localPosition = place;
            PanelButton button = group.gameObject.AddComponent<PanelButton>();
            GameObject copy = CopyButton(playCall, "Button", group, Vector3.zero, new Vector2(width, height), button, nameof(PanelButton.Press));

            // A little closer to the eyes than the button, about 1 cm.
            TextMeshPro label = CreateText("Text", group, width - 0.2f, height, 4.5f);
            label.transform.localPosition = Vector3.back * 0.1f;
            SceneWiring.Set(button, ("visible", Cube(copy)), ("label", label));
            return button;
        }
    }

    /// <summary>A copy of the Play button that calls something else. The Play button is a cube inside an empty holder, and the holder has the place.</summary>
    private static GameObject CopyButton(SerializedProperty playCall, string name, Transform parent, Vector3 place, Vector2 size,
        MonoBehaviour target, string method)
    {
        var playButton = (MonoBehaviour)playCall.serializedObject.targetObject;
        GameObject copy = Object.Instantiate(playButton.transform.parent.gameObject, parent);
        copy.name = name;
        copy.transform.localPosition = place;
        copy.transform.localRotation = Quaternion.identity;
        copy.transform.localScale = new Vector3(size.x, size.y, 1f);

        Component wrapper = copy.GetComponentsInChildren(playButton.GetType(), true)
            .First(c => new SerializedObject(c).FindProperty(ButtonCalls).arraySize > 0);
        Connect(new SerializedObject(wrapper).FindProperty(ButtonCalls).GetArrayElementAtIndex(0), target, method);
        return copy;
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

    /// <summary>The + and - buttons in this row of the Auto menu.</summary>
    private static RowCounterController Counter(MenuController menu, string row)
        => InAutoMenu(menu, row).TryGetComponent(out RowCounterController counter)
            ? counter
            : throw new InvalidOperationException($"The + and - buttons for {row} were not found.");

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
