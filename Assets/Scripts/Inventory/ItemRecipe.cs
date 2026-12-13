using UnityEngine;

[CreateAssetMenu(menuName="Horror/Item Recipe", fileName="NewRecipe")]
public class ItemRecipe : ScriptableObject
{
    public ItemData first;
    public ItemData second;
    public ItemData result;
    public bool IsConfigured =>
        Valid(first) && Valid(second) && Valid(result) &&
        first.itemID != result.itemID && second.itemID != result.itemID;
    static bool Valid(ItemData item) => item != null && !string.IsNullOrWhiteSpace(item.itemID);
}