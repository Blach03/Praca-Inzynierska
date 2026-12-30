using static PlacementManager;
using System.Collections.Generic;

[System.Serializable]
public struct TechResourceCost 
{
    public string resource; 
    public int amount;
}

[System.Serializable]
public class TechnologyNode
{
    public string id;
    public string name;
    public string description;
    public string iconName;
    public string explanationSpriteName; 
    public List<TechResourceCost> cost; 
    public List<string> requiredIds;
    public List<string> unlockPreviewIcons;

    [System.NonSerialized] public int depth = 0;
    [System.NonSerialized] public float xPos = 0;
}

[System.Serializable]
public class TechnologyTreeData
{
    public List<TechnologyNode> technologies;
}