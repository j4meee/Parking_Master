using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

public static class LocalizationTestSetup
{
    [MenuItem("Tools/Parking Master/Set up language test")]
    public static void Configure()
    {
        var scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            scene.path != "Assets/Scenes/Testing/LocalizationTest.unity")
        {
            Debug.LogError("Stop Play Mode and open LocalizationTest.unity first.");
            return;
        }

        var roots = scene.GetRootGameObjects();
        var layout = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/Localization/LocalizedTest.uxml");
        var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/UI Toolkit/PanelSettings.asset");
        var docs = roots.SelectMany(r => r.GetComponentsInChildren<UIDocument>(true)).ToArray();
        if (layout == null || panel == null || docs.Length > 1 ||
            !roots.Any(r => r.GetComponent<LanguageManager>() != null && r.activeInHierarchy))
        {
            Debug.LogError("Check the layout, PanelSettings, active LanguageManager and number of UI Documents.");
            return;
        }
        var design = layout.CloneTree();
        if (design.Q<Label>("EnglishLabel") == null || design.Q<Label>("KhmerLabel") == null)
        {
            Debug.LogError("The test layout is missing a label.");
            return;
        }

        var doc = docs.FirstOrDefault();
        if (doc == null)
        {
            var go = new GameObject("LocalizationUI");
            Undo.RegisterCreatedObjectUndo(go, "Create test UI");
            doc = Undo.AddComponent<UIDocument>(go);
        }
        Undo.RecordObject(doc.gameObject, "Enable test UI");
        doc.gameObject.SetActive(true);
        Undo.RecordObject(doc, "Configure language test");
        doc.panelSettings = panel;
        doc.visualTreeAsset = layout;
        doc.enabled = true;
        if (!doc.TryGetComponent<LocalizedText>(out var localized))
            localized = Undo.AddComponent<LocalizedText>(doc.gameObject);
        Undo.RecordObject(localized, "Enable localized text");
        localized.enabled = true;
        foreach (var root in roots)
        {
            if (root.name == "Canvas" && root.transform.Find("KhmerTextTest") != null &&
                !doc.transform.IsChildOf(root.transform))
            {
                Undo.RecordObject(root, "Hide old Khmer test");
                root.SetActive(false);
            }
        }
        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = doc.gameObject;
        Debug.Log("Language test ready. Save the scene before entering Play Mode.");
    }
}
