using UnityEngine;
[CreateAssetMenu(menuName="Horror/Inventory Item", fileName="NewItem")]
public class ItemData : ScriptableObject {
    public string itemID, itemName;
    [TextArea] public string description;
    public Sprite icon;
}