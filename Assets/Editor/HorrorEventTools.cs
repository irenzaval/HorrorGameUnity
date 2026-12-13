using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class HorrorEventTools
{
    static GameObject Make(string name)
    {
        var go=new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go,"Create "+name);
        if(SceneView.lastActiveSceneView!=null) go.transform.position=SceneView.lastActiveSceneView.pivot;
        Selection.activeGameObject=go;
        EditorSceneManager.MarkSceneDirty(go.scene);
        return go;
    }
    static AudioSource ConfigureAudio(GameObject go)
    {
        var source=go.GetComponent<AudioSource>();
        if(source==null) source=Undo.AddComponent<AudioSource>(go);
        source.playOnAwake=false;
        source.loop=false;
        source.spatialBlend=1f;
        source.minDistance=1f;
        source.maxDistance=20f;
        EditorUtility.SetDirty(source);
        return source;
    }
    [MenuItem("Horror Tools/Horror Events/Create Scare Trigger")]
    static void CreateScare()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        var go=Make("ScareTrigger");
        var box=Undo.AddComponent<BoxCollider>(go);
        box.isTrigger=true;
        box.size=new Vector3(2f,2f,2f);
        var evt=Undo.AddComponent<HorrorEvent>(go);
        var trigger=Undo.AddComponent<HorrorTrigger>(go);
        trigger.horrorEvent=evt;
        ConfigureAudio(go);
        EditorUtility.SetDirty(trigger);
        EditorUtility.SetDirty(box);
    }
    [MenuItem("Horror Tools/Horror Events/Create Ambient Sound")]
    static void CreateAmbient()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        var go=Make("AmbientHorror");
        Undo.AddComponent<AmbientHorror>(go);
        ConfigureAudio(go);
    }
    [MenuItem("Horror Tools/Horror Events/Add Flicker To Selected Light")]
    static void Flicker()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        var go=Selection.activeGameObject;
        if(go==null||go.GetComponent<Light>()==null){EditorUtility.DisplayDialog("Horror Tools","Select an object with a Light component.","OK");return;}
        if(go.GetComponent<LightFlicker>()==null)Undo.AddComponent<LightFlicker>(go);
        EditorSceneManager.MarkSceneDirty(go.scene);
    }
    [MenuItem("Horror Tools/Horror Events/Validate Events")]
    static void Validate()
    {
        foreach(var trigger in Object.FindObjectsByType<HorrorTrigger>(FindObjectsSortMode.None))
            if(trigger.horrorEvent==null||!trigger.GetComponent<BoxCollider>().isTrigger)Debug.LogWarning("Scare trigger missing event or trigger collider.",trigger);
        foreach(var evt in Object.FindObjectsByType<HorrorEvent>(FindObjectsSortMode.None))
        {
            if(evt.scareSound==null && (evt.lights==null||evt.lights.Length==0) && evt.apparition==null && evt.doorToClose==null && evt.onTriggered.GetPersistentEventCount()==0)
                Debug.LogWarning("Scare has no configured effects.",evt);
            if(evt.apparition!=null && (evt.transform.IsChildOf(evt.apparition.transform)||evt.apparition.GetComponentInChildren<EnemyChase>(true)!=null))
                Debug.LogWarning("Use a separate visual apparition, never the event itself or the live enemy.",evt);
            var source=evt.GetComponent<AudioSource>();
            if(source.playOnAwake||source.spatialBlend<.99f)Debug.LogWarning("Check spatial audio and Play On Awake.",evt);
        }
        Debug.Log("Horror event validation finished. Test in Play Mode.");
    }
}