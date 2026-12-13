using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class AdvancedPuzzleTools
{
    static GameObject Make(string name, Transform parent, Vector3 position, Vector3 scale)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name=name;
        Undo.RegisterCreatedObjectUndo(go,"Create "+name);
        if(parent!=null) go.transform.SetParent(parent,false);
        go.transform.localPosition=position;
        go.transform.localScale=scale;
        return go;
    }
    static Vector3 Pivot => SceneView.lastActiveSceneView != null ? SceneView.lastActiveSceneView.pivot : Vector3.zero;
    static void Finish(GameObject go)
    {
        Selection.activeGameObject=go;
        EditorSceneManager.MarkSceneDirty(go.scene);
        AssetDatabase.SaveAssets();
    }
    [MenuItem("Horror Tools/Advanced Puzzles/Create Sequence Panel")]
    static void Sequence()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        var go=Make("SequencePanel",null,Pivot,new Vector3(.35f,.45f,.12f));
        Undo.AddComponent<PatternPuzzle>(go);
        Finish(go);
    }
    [MenuItem("Horror Tools/Advanced Puzzles/Create Symbol Lock")]
    static void Symbols()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        var go=Make("SymbolLock",null,Pivot,new Vector3(.35f,.45f,.12f));
        var puzzle=Undo.AddComponent<PatternPuzzle>(go);
        puzzle.puzzleTitle="Замок с символами";
        // Text labels are intentionally used for compatibility with the current font.
        puzzle.choices=new[]{"Круг","Крест","Треугольник","Квадрат"};
        puzzle.solution=new[]{2,0,1};
        EditorUtility.SetDirty(puzzle);
        Finish(go);
    }
    [MenuItem("Horror Tools/Advanced Puzzles/Create Assembly Kit")]
    static void Assembly()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        var root=new GameObject("AssemblyPuzzle");
        Undo.RegisterCreatedObjectUndo(root,"Create assembly kit");
        root.transform.position=Pivot;
        if(!AssetDatabase.IsValidFolder("Assets/Items"))AssetDatabase.CreateFolder("Assets","Items");
        // Each kit uses unique item IDs, so copies cannot consume each other's parts.
        string suffix=System.Guid.NewGuid().ToString("N").Substring(0,12);
        var a=Item("key_fragment_a_"+suffix,"Головка ключа","Часть сломанного ключа.");
        var b=Item("key_fragment_b_"+suffix,"Стержень ключа","Вторая часть сломанного ключа.");
        var result=Item("assembled_key_"+suffix,"Собранный ключ","Ключ восстановлен на верстаке.");
        var recipe=ScriptableObject.CreateInstance<ItemRecipe>();
        recipe.first=a;recipe.second=b;recipe.result=result;
        AssetDatabase.CreateAsset(recipe,AssetDatabase.GenerateUniqueAssetPath("Assets/Items/KeyRecipe.asset"));
        var station=Undo.AddComponent<AssemblyStation>(Make("AssemblyStation",root.transform,Vector3.zero,new Vector3(.45f,.3f,.25f)));
        station.recipe=recipe;
        var first=Undo.AddComponent<ItemPickup>(Make("KeyFragment_A",root.transform,new Vector3(-.6f,0,0),Vector3.one*.12f));
        var second=Undo.AddComponent<ItemPickup>(Make("KeyFragment_B",root.transform,new Vector3(.6f,0,0),Vector3.one*.12f));
        first.item=a;second.item=b;
        EditorUtility.SetDirty(station);EditorUtility.SetDirty(first);EditorUtility.SetDirty(second);
        Finish(root);
    }
    static ItemData Item(string id,string label,string description)
    {
        var item=ScriptableObject.CreateInstance<ItemData>();
        item.itemID=id;item.itemName=label;item.description=description;
        AssetDatabase.CreateAsset(item,AssetDatabase.GenerateUniqueAssetPath("Assets/Items/"+id+".asset"));
        return item;
    }
    [MenuItem("Horror Tools/Advanced Puzzles/Validate Puzzles")]
    static void Validate()
    {
        foreach(var puzzle in Object.FindObjectsByType<PatternPuzzle>(FindObjectsSortMode.None))
        {
            if(!puzzle.IsConfigured) Debug.LogWarning("Invalid pattern choices or solution indexes.",puzzle);
            if(puzzle.targetDoor==null&&puzzle.onSolved.GetPersistentEventCount()==0) Debug.LogWarning("Pattern has no configured reward.",puzzle);
        }
        foreach(var station in Object.FindObjectsByType<AssemblyStation>(FindObjectsSortMode.None))
            if(!station.IsConfigured) Debug.LogWarning("Invalid assembly recipe.",station);
        Debug.Log("Advanced puzzle validation finished. Check progression and play-test.");
    }
}