using UnityEngine;

[CreateAssetMenu(fileName = "LevelSetting", menuName = "Scriptable Objects/LevelSetting")]
public class LevelSetting : ScriptableObject
{
    public GameObject levelPrefab;
    public int lapCount;
}
