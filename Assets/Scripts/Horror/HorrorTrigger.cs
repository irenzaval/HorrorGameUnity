using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class HorrorTrigger : MonoBehaviour
{
    public HorrorEvent horrorEvent;
    void Reset() { GetComponent<BoxCollider>().isTrigger=true; }
    void OnTriggerEnter(Collider other)
    {
        if (other.GetComponentInParent<PlayerMovement>() == null) return;
        if (horrorEvent != null) horrorEvent.Trigger();
    }
    void OnDrawGizmosSelected()
    {
        var box=GetComponent<BoxCollider>();
        if (box==null) return;
        var previous=Gizmos.matrix;
        Gizmos.matrix=transform.localToWorldMatrix;
        Gizmos.color=new Color(.65f,.2f,.2f,.8f);
        Gizmos.DrawWireCube(box.center,box.size);
        Gizmos.matrix=previous;
    }
}