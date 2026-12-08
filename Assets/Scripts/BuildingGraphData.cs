using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class GraphNode
{
    public string id;
    public string name;
    public int floor = 1;
    public string type = "CORRIDOR"; // ROOM, CORRIDOR, STAIR
    public Vector3 position;
}

[Serializable]
public class GraphEdge
{
    public string fromId;
    public string toId;
    public float weight;
    public bool bidirectional = true;
}

[Serializable]
public class BuildingGraph
{
    public string buildingName = "Gedung Pattimura";
    public float floorHeight = 3.8f;
    public List<GraphNode> nodes = new List<GraphNode>();
    public List<GraphEdge> edges = new List<GraphEdge>();

    [NonSerialized] Dictionary<string, GraphNode> lookup;

    public void BuildIndex()
    {
        lookup = new Dictionary<string, GraphNode>(StringComparer.OrdinalIgnoreCase);
        foreach (var n in nodes)
        {
            if (n != null && !string.IsNullOrEmpty(n.id))
                lookup[n.id] = n;
        }
    }

    public GraphNode GetNode(string id)
    {
        if (lookup == null) BuildIndex();
        return id != null && lookup.TryGetValue(id, out var node) ? node : null;
    }
}
