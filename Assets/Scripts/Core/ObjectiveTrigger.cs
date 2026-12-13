using UnityEngine;
public class ObjectiveTrigger : MonoBehaviour {
    public string objective;
    bool fired;
    void OnTriggerEnter(Collider other){
        if(fired||other.GetComponentInParent<PlayerMovement>()==null)return;
        fired=true;ObjectiveManager.Set(objective);
    }
}