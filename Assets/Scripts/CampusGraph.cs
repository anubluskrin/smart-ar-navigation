using System;
using System.Collections.Generic;

public struct GraphLink
{
    public string To;
    public float Weight;
    public bool Accessible;
}

// Daftar tetangga dari data graf (jalur dianggap dua arah).
public class CampusGraph
{
    public readonly CampusData Data;
    public readonly Dictionary<string, NodeData> Nodes = new Dictionary<string, NodeData>();

    readonly Dictionary<string, List<GraphLink>> adjacency = new Dictionary<string, List<GraphLink>>();
    static readonly List<GraphLink> Empty = new List<GraphLink>();

    public CampusGraph(CampusData data)
    {
        Data = data;
        foreach (var n in data.nodes) Nodes[n.id] = n;
        foreach (var e in data.edges)
        {
            if (!Nodes.ContainsKey(e.fromId) || !Nodes.ContainsKey(e.toId)) continue;
            Add(e.fromId, e.toId, e.distance, e.accessible);
            Add(e.toId, e.fromId, e.distance, e.accessible);
        }
    }

    void Add(string from, string to, float weight, bool accessible)
    {
        if (!adjacency.TryGetValue(from, out var list))
        {
            list = new List<GraphLink>();
            adjacency[from] = list;
        }
        list.Add(new GraphLink { To = to, Weight = weight, Accessible = accessible });
    }

    public List<GraphLink> Neighbors(string id)
    {
        return adjacency.TryGetValue(id, out var list) ? list : Empty;
    }

    // Cari lokasi: nama persis dulu, lalu nama yang mengandung teks.
    public LocationData FindLocation(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        foreach (var l in Data.locations)
            if (l.id == text) return l;
        foreach (var l in Data.locations)
            if (string.Equals(l.name, text, StringComparison.OrdinalIgnoreCase)) return l;
        foreach (var l in Data.locations)
            if (l.name.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0) return l;
        return null;
    }

    // Semua pintu yang menuju satu ruangan.
    public List<string> GoalNodes(LocationData loc)
    {
        var goals = new List<string> { loc.nodeId };
        goals.AddRange(loc.altNodeIds);
        return goals;
    }
}