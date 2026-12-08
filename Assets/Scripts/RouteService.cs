using System.Collections.Generic;
using UnityEngine;

// Pencarian rute terpendek berbasis graf menggunakan algoritma Dijkstra.
public static class RouteService
{
    public static List<GraphNode> ShortestPath(BuildingGraph graph, string startId, string goalId)
    {
        var result = new List<GraphNode>();
        if (graph == null || string.IsNullOrEmpty(startId) || string.IsNullOrEmpty(goalId))
            return result;

        graph.BuildIndex();
        if (graph.GetNode(startId) == null || graph.GetNode(goalId) == null)
            return result;

        var adj = new Dictionary<string, List<(string to, float w)>>();
        foreach (var n in graph.nodes)
            adj[n.id] = new List<(string, float)>();

        foreach (var e in graph.edges)
        {
            var a = graph.GetNode(e.fromId);
            var b = graph.GetNode(e.toId);
            if (a == null || b == null) continue;
            float w = e.weight > 0.001f ? e.weight : Vector3.Distance(a.position, b.position);
            adj[a.id].Add((b.id, w));
            if (e.bidirectional)
                adj[b.id].Add((a.id, w));
        }

        var dist = new Dictionary<string, float>();
        var prev = new Dictionary<string, string>();
        var unvisited = new HashSet<string>();

        foreach (var n in graph.nodes)
        {
            dist[n.id] = float.PositiveInfinity;
            unvisited.Add(n.id);
        }
        dist[startId] = 0f;

        while (unvisited.Count > 0)
        {
            string u = null;
            float best = float.PositiveInfinity;
            foreach (var id in unvisited)
            {
                if (dist[id] < best)
                {
                    best = dist[id];
                    u = id;
                }
            }

            if (u == null || float.IsPositiveInfinity(best) || u == goalId)
                break;

            unvisited.Remove(u);

            foreach (var (v, w) in adj[u])
            {
                if (!unvisited.Contains(v)) continue;
                float alt = dist[u] + w;
                if (alt < dist[v])
                {
                    dist[v] = alt;
                    prev[v] = u;
                }
            }
        }

        if (!prev.ContainsKey(goalId) && startId != goalId)
            return result;

        string cur = goalId;
        while (cur != null)
        {
            var node = graph.GetNode(cur);
            if (node != null) result.Add(node);
            if (cur == startId) break;
            prev.TryGetValue(cur, out cur);
        }
        result.Reverse();
        return result;
    }

    public static GraphNode FindNearestNode(BuildingGraph graph, Vector3 localPos, int preferredFloor = -1)
    {
        if (graph == null || graph.nodes.Count == 0) return null;

        GraphNode best = null;
        float bestScore = float.PositiveInfinity;

        foreach (var n in graph.nodes)
        {
            if (preferredFloor > 0 && n.floor != preferredFloor) continue;
            float d = Vector3.Distance(localPos, n.position);
            if (d < bestScore)
            {
                bestScore = d;
                best = n;
            }
        }

        if (best != null) return best;

        foreach (var n in graph.nodes)
        {
            float d = Vector3.Distance(localPos, n.position);
            if (d < bestScore)
            {
                bestScore = d;
                best = n;
            }
        }
        return best;
    }
}
