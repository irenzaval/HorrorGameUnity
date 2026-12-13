using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ChapterTools
{
    [MenuItem("Horror Tools/Chapter 1/Create Power Puzzle Kit")]
    static void CreateKit()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        foreach (var root in scene.GetRootGameObjects())
            if (root.name == "Chapter1_PowerPuzzle")
            {
                Selection.activeGameObject = root;
                EditorUtility.DisplayDialog("Horror Tools", "Power puzzle kit already exists in this scene.", "OK");
                return;
            }

        if (!AssetDatabase.IsValidFolder("Assets/Items")) AssetDatabase.CreateFolder("Assets", "Items");
        var group = new GameObject("Chapter1_PowerPuzzle");
        Undo.RegisterCreatedObjectUndo(group, "Create power puzzle kit");
        var view = SceneView.lastActiveSceneView;
        if (view != null) group.transform.position = view.pivot;
        var boxObject = Cube(group.transform, "FuseBox", Vector3.zero, new Vector3(.45f,.55f,.15f));
        var box = Undo.AddComponent<FuseBox>(boxObject);
        box.slots = new FuseBox.FuseSlot[3];
        string[] labels = {"Освещение", "Вентиляция", "Лифт"};
        for (int i = 0; i < 3; i++)
        {
            string path = "Assets/Items/Chapter1Fuse_" + (i+1) + ".asset";
            var item = AssetDatabase.LoadAssetAtPath<ItemData>(path);
            if (item == null)
            {
                item = ScriptableObject.CreateInstance<ItemData>();
                item.itemID = "chapter1_fuse_" + (i+1);
                item.itemName = "Предохранитель: " + labels[i];
                item.description = "Подходит к гнезду " + labels[i] + " в распределительном щитке.";
                AssetDatabase.CreateAsset(item, path);
            }
            box.slots[i] = new FuseBox.FuseSlot { label = labels[i], requiredItem = item };
            var pickup = Undo.AddComponent<ItemPickup>(Cube(group.transform, "Fuse_" + (i+1), new Vector3((i-1)*.45f,.35f, .8f), Vector3.one*.12f));
            pickup.item = item;
            EditorUtility.SetDirty(pickup);
        }
        var exit = Undo.AddComponent<LevelExit>(Cube(group.transform, "ElevatorButton", new Vector3(1.2f,0,0), new Vector3(.2f,.25f,.12f)));
        exit.requiredPower = box;
        EditorUtility.SetDirty(exit);
        EditorUtility.SetDirty(box);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = group;
        Debug.Log("Power puzzle kit created. Move its children to the intended rooms, then save the scene.", group);
    }

    static GameObject Cube(Transform parent, string name, Vector3 position, Vector3 scale)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        Undo.RegisterCreatedObjectUndo(go, "Create " + name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localScale = scale;
        return go;
    }

    [MenuItem("Horror Tools/Chapter 1/Validate Power Puzzle")]
    static void Validate()
    {
        foreach (var box in Object.FindObjectsByType<FuseBox>(FindObjectsSortMode.None))
            if (!box.IsConfigured) Debug.LogWarning("FuseBox requires valid items in every slot.", box);
        foreach (var exit in Object.FindObjectsByType<LevelExit>(FindObjectsSortMode.None))
            if (exit.requiredPower == null) Debug.LogWarning("Elevator has no linked FuseBox.", exit);
        Debug.Log("Power puzzle validation finished. Test the actual route in Play Mode.");
    }
}