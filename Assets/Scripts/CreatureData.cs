using UnityEngine;

[System.Serializable]
public class CreatureInfo
{
    public string creatureName;
    public GameObject creaturePrefab;
    public Sprite creatureIcon; 
    [HideInInspector] 
    public bool isCaptured = false;
}
