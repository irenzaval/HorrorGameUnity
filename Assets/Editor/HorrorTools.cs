using UnityEditor;
using UnityEngine;
using UnityEditor.SceneManagement;
public static class HorrorTools {
    [MenuItem("Horror Tools/Setup Selected Player")]
    static void SetupPlayer(){
        var go=Selection.activeGameObject;
        if(go==null||go.GetComponent<PlayerMovement>()==null){EditorUtility.DisplayDialog("Horror Tools","Select Player with PlayerMovement.","OK");return;}
        var interaction=Ensure<PlayerInteraction>(go);
        if(interaction.playerCamera==null){Undo.RecordObject(interaction,"Assign camera");interaction.playerCamera=go.GetComponentInChildren<Camera>(true);EditorUtility.SetDirty(interaction);}
        Ensure<InventoryManager>(go);Ensure<ObjectiveManager>(go);Ensure<GameplayUI>(go);
        EditorSceneManager.MarkSceneDirty(go.scene);Debug.Log("Gameplay setup complete. Save scene.",go);
    }
    static T Ensure<T>(GameObject go) where T:Component {var c=go.GetComponent<T>();return c!=null?c:Undo.AddComponent<T>(go);}
    static GameObject Make(string name){
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;Undo.RegisterCreatedObjectUndo(go,"Create "+name);
        var view=SceneView.lastActiveSceneView;if(view!=null)go.transform.position=view.pivot;
        go.transform.localScale=Vector3.one*0.2f;Selection.activeGameObject=go;EditorSceneManager.MarkSceneDirty(go.scene);return go;
    }
    [MenuItem("Horror Tools/Create Key Pickup")]
    static void Key(){
        if(!AssetDatabase.IsValidFolder("Assets/Items"))AssetDatabase.CreateFolder("Assets","Items");
        var item=ScriptableObject.CreateInstance<ItemData>();string path=AssetDatabase.GenerateUniqueAssetPath("Assets/Items/DoctorOfficeKey.asset");
        item.itemID=System.IO.Path.GetFileNameWithoutExtension(path);item.itemName="Ключ от кабинета врача";item.description="Старый ключ с потёртой биркой.";
        AssetDatabase.CreateAsset(item,path);AssetDatabase.SaveAssets();var go=Make("KeyPickup");var pickup=Ensure<ItemPickup>(go);pickup.item=item;EditorUtility.SetDirty(pickup);
    }
    [MenuItem("Horror Tools/Create Readable Note")]
    static void Note(){var note=Ensure<NotePickup>(Make("ReadableNote"));note.title="Записка врача";note.body="Код замка: 0427";EditorUtility.SetDirty(note);}
    [MenuItem("Horror Tools/Create Code Lock")]
    static void Lock(){Ensure<CodeLock>(Make("CodeLock"));}
    [MenuItem("Horror Tools/Validate Scene")]
    static void Validate(){
        var players=Object.FindObjectsByType<PlayerMovement>(FindObjectsSortMode.None);
        if(players.Length!=1)Debug.LogWarning("Expected one PlayerMovement; found "+players.Length);
        foreach(var p in players){var i=p.GetComponent<PlayerInteraction>();if(i==null||i.playerCamera==null||p.GetComponent<GameplayUI>()==null)Debug.LogWarning("Player setup incomplete.",p);}
        foreach(var item in Object.FindObjectsByType<ItemPickup>(FindObjectsSortMode.None))if(item.item==null||string.IsNullOrWhiteSpace(item.item.itemID))Debug.LogWarning("Pickup missing item or ID.",item);
        foreach(var l in Object.FindObjectsByType<CodeLock>(FindObjectsSortMode.None))if(l.targetDoor==null)Debug.LogWarning("Code lock has no target door (unless using event).",l);
        Debug.Log("Validation finished. Check warnings and test in Play Mode.");
    }
}