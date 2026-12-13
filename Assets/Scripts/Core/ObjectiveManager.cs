using UnityEngine;
public class ObjectiveManager : MonoBehaviour {
    public static ObjectiveManager Instance {get;private set;}
    [SerializeField] string current="Осмотреть больницу";
    public string Current=>current;
    void Awake(){if(Instance!=null&&Instance!=this){Destroy(this);return;}Instance=this;}
    void OnDestroy(){if(Instance==this)Instance=null;}
    public static void Set(string objective){if(Instance!=null&&!string.IsNullOrWhiteSpace(objective)){Instance.current=objective;GameplayUI.Notify("Новая цель");}}
    public void SetObjective(string objective)=>Set(objective);
}