using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "CreatureDatabase", menuName = "AR Creature Catcher/Creature Database", order = 1)]
public class CreatureDatabase : ScriptableObject
{
    public List<CreatureInfo> allCreatures = new List<CreatureInfo>();
}