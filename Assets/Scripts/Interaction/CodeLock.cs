using UnityEngine;
using UnityEngine.Events;
public class CodeLock : MonoBehaviour,IInteractable {
    [SerializeField] string code="0427";
    public DoorController targetDoor;
    public string nextObjective;
    public UnityEvent onSolved=new UnityEvent();
    [SerializeField] bool solved;
    public bool IsSolved=>solved;
    public int CodeLength=>Mathf.Clamp(code==null?0:code.Length,1,8);
    public string GetInteractionPrompt()=>solved?"Замок открыт":"Ввести код";
    public void Interact(){if(!solved&&GameplayUI.Instance!=null)GameplayUI.Instance.OpenLock(this);}
    public bool TryCode(string attempt){
        if(solved)return true;
        if(string.IsNullOrEmpty(code)||attempt!=code)return false;
        solved=true;
        if(targetDoor!=null)targetDoor.Unlock();
        if(!string.IsNullOrWhiteSpace(nextObjective))ObjectiveManager.Set(nextObjective);
        onSolved.Invoke();return true;
    }
}