using UnityEngine;

[CreateAssetMenu(fileName ="NewBrad",menuName = "Sandwich/Bread")]
public class BreadData : ScriptableObject
{
    [SerializeField] private string displayName;
    [SerializeField] private Sprite icon;
    
    public string DisplayName => displayName;
    public Sprite Icon => icon;


}
