using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
public static class SurvivalTools
{
    [MenuItem("Horror Tools/Survival/Create Hide Spot")]
    static void CreateHideSpot()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        var root = new GameObject("HideSpot");
        Undo.RegisterCreatedObjectUndo(root,"Create hide spot");
        if (SceneView.lastActiveSceneView != null) root.transform.position = SceneView.lastActiveSceneView.pivot;
        var spot = Undo.AddComponent<HideSpot>(root);
        var button = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Undo.RegisterCreatedObjectUndo(button,"Create hide interaction");
        button.name = "InteractionMarker";
        button.transform.SetParent(root.transform,false);
        button.transform.localScale = Vector3.one*.2f;
        button.transform.localPosition = new Vector3(.65f,0,0);
        spot.hidePoint = Point(root.transform,"HidePoint",new Vector3(0,0,1.3f));
        spot.exitPoint = Point(root.transform,"ExitPoint",new Vector3(0,0,-1.3f));
        Selection.activeGameObject = root;
        EditorUtility.SetDirty(spot);
        EditorSceneManager.MarkSceneDirty(root.scene);
    }
    static Transform Point(Transform parent,string name,Vector3 position)
    {
        var go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go,"Create "+name);
        go.transform.SetParent(parent,false);
        go.transform.localPosition=position;
        return go.transform;
    }
    [MenuItem("Horror Tools/Survival/Validate Survival")]
    static void Validate()
    {
        foreach(var spot in Object.FindObjectsByType<HideSpot>(FindObjectsSortMode.None))
            if(spot.hidePoint==null||spot.exitPoint==null) Debug.LogWarning("Hide spot missing points.",spot);
        foreach(var enemy in Object.FindObjectsByType<EnemyChase>(FindObjectsSortMode.None))
            if(enemy.player==null||enemy.obstacleMask.value==0) Debug.LogWarning("Enemy needs Player and obstacle mask.",enemy);
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        bool found=false;
        foreach(var s in EditorBuildSettings.scenes) if(s.enabled&&s.path==scene.path) found=true;
        if(!found) Debug.LogWarning("Add active scene to Build Profiles for restart.");
        Debug.Log("Survival validation finished. Check positions and play-test.");
    }
}