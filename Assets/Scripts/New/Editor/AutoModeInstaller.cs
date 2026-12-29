using System;
using System.Linq;
using Oculus.Interaction;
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
/// Menu command that adds the game to the scene: the three modes and their menus. It also switches the old menus off.
/// It can be run again at any time. It does not save: Hadar checks the scene and saves it.
/// It is in this folder, not in Scripts/Editor, because it uses the scripts of the modes and menus.
/// </summary>
internal static class AutoModeInstaller
{
    private const string ScenePath = "Assets/NM.unity";
    private const string PrefabFolder = "Assets/Prefab/Core/";
    private static readonly string[] CoinPrefabs = { "CoinSmall", "CoinRegular", "CoinBig" };
    private static readonly string[] ObjectPrefabs = CoinPrefabs.Concat(new[] { "Virus", "Chair", "MovingObstacle" }).ToArray();
    private const string RootName = "Game modes (new)";
    private const string EarlierRootName = "Auto mode (new)"; // Its name in migration step 3.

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
        Debug.Log("[Soroka] The three modes and the new menus are in the scene, and the old menus are off. Save the scene to keep it.");
        EditorUtility.DisplayDialog("Soroka",
            "The three modes and the new menus are in the scene, and the old menus are off.\n\nSave the scene now with File > Save.", "OK");
    }

    private static void AddTo(Scene scene)
    {
        MenuController oldMenu = Only<MenuController>();
        OVRCameraRig rig = Only<OVRCameraRig>();
        Only<PointableCanvasModule>(); // The new menus get their presses from it.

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

        MenuPanel panel = game.AddComponent<MenuPanel>();
        SceneWiring.Set(panel, ("player", player));
        SummaryScreen summary = game.AddComponent<SummaryScreen>();
        SceneWiring.Set(summary, ("panel", panel));
        MessageScreen message = game.AddComponent<MessageScreen>();
        SceneWiring.Set(message, ("panel", panel));
        Keyboard keyboard = game.AddComponent<Keyboard>();
        SceneWiring.Set(keyboard, ("panel", panel));

        // The score has its own panel: farther away than a menu, and above the eyes.
        var scoreObject = new GameObject("Score");
        scoreObject.transform.SetParent(game.transform, false);
        MenuPanel scorePlace = scoreObject.AddComponent<MenuPanel>();
        SceneWiring.Set(scorePlace, ("player", player));
        SceneWiring.SetNumber(scorePlace, ("distance", 1.5f), ("aboveEyes", 0.27f), ("metresPerUnit", 0.001f));
        ScorePanel score = scoreObject.AddComponent<ScorePanel>();
        SceneWiring.Set(score, ("panel", scorePlace));

        GameMenus menus = game.AddComponent<GameMenus>();
        PatientMenu patient = game.AddComponent<PatientMenu>();
        SceneWiring.Set(patient, ("panel", panel), ("keyboard", keyboard), ("sessionManager", session), ("menus", menus));

        RoundFlow flow = game.AddComponent<RoundFlow>();
        SceneWiring.Set(flow, ("sessionManager", session), ("logging", logging), ("player", player), ("room", room),
            ("message", message), ("score", score), ("menus", menus));

        AutoMode auto = game.AddComponent<AutoMode>();
        SceneWiring.Set(auto, ("flow", flow), ("spawner", spawner), ("room", room), ("menus", menus), ("summary", summary));

        LayoutEditor editor = game.AddComponent<LayoutEditor>();
        SceneWiring.Set(editor,
            ("flow", flow), ("spawner", spawner), ("player", player), ("roomAnchor", anchor),
            ("seeThrough", SeeThroughMaterial.LoadOrCreate(PrefabFolder + "Preview.mat", new Color(0.6f, 0.9f, 1f, 0.5f))),
            ("helpText", CreateText("Building help", game.transform, 0.7f, 0.5f, 0.3f)),
            ("nameText", CreateText("Object name", game.transform, 0.5f, 0.08f, 0.25f)));

        ChoicePanel choices = game.AddComponent<ChoicePanel>();
        SceneWiring.Set(choices, ("panel", panel));
        LayoutMenus layouts = game.AddComponent<LayoutMenus>();
        SceneWiring.Set(layouts, ("flow", flow), ("room", room), ("editor", editor), ("panel", choices), ("summary", summary), ("keyboard", keyboard));

        ManualMode manual = game.AddComponent<ManualMode>();
        SceneWiring.Set(manual, ("flow", flow), ("room", room), ("layouts", layouts), ("menus", menus));
        PresetMode preset = game.AddComponent<PresetMode>();
        SceneWiring.Set(preset, ("flow", flow), ("room", room), ("layouts", layouts), ("panel", choices), ("menus", menus));

        SceneWiring.Set(menus, ("panel", panel), ("flow", flow), ("layouts", layouts),
            ("autoMode", auto), ("manualMode", manual), ("presetMode", preset), ("patient", patient), ("roomMesh", oldMenu.effectMeshObject));

        SwitchOldMenusOff(oldMenu);
        AssetDatabase.SaveAssets();
    }

    /// <summary>The old menus stay in the scene, switched off, until the new ones work on the headset.</summary>
    private static void SwitchOldMenusOff(MenuController oldMenu)
    {
        LeftHandMenuActivator handMenu = Only<LeftHandMenuActivator>();
        handMenu.enabled = false;
        KeepChange(handMenu);

        foreach (GameObject menu in new[] { oldMenu.mainMenuPanel, oldMenu.settingsGroup, oldMenu.manualPanel, handMenu.bubbleMenu })
        {
            if (menu == null) throw new InvalidOperationException("One of the old menus was not found.");
            menu.SetActive(false);
            KeepChange(menu);
        }
    }

    // A change to a part of a prefab is only saved with the scene when Unity is told about it.
    private static void KeepChange(Object changed)
    {
        EditorUtility.SetDirty(changed);
        PrefabUtility.RecordPrefabInstancePropertyModifications(changed);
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
