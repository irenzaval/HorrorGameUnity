
using UnityEngine;

public class CollisionDebug : MonoBehaviour
{
    void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (Mathf.Abs(hit.moveDirection.y) > 0.5f)
            return;

        Debug.Log(
            "Столкновение с: " + hit.collider.gameObject.name +
            " | Родитель: " + hit.collider.transform.parent?.name +
            " | Тип: " + hit.collider.GetType().Name,
            hit.collider.gameObject
        );

        Debug.DrawRay(
            hit.point,
            hit.normal,
            Color.red,
            2f
        );
    }
}
