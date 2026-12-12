using System.Collections.Generic;

// Pencarian rute terpendek (Dijkstra) ke salah satu dari beberapa titik tujuan.
public static class CampusRouteFinder
{
    public class Result
    {
        public List<string> NodeIds;
        public float Distance;
    }

    public static Result Find(CampusGraph graph, string startId, ICollection<string> goalIds, bool accessibleOnly)
    {
        if (!graph.Nodes.ContainsKey(startId)) return null;

        var dist = new Dictionary<string, float> { [startId] = 0f };
        var prev = new Dictionary<string, string>();
        var open = new List<string> { startId };
        var done = new HashSet<string>();
        string reached = null;

        while (open.Count > 0)
        {
            // ambil titik terbuka dengan jarak terkecil
            int best = 0;
            for (int i = 1; i < open.Count; i++)
                if (dist[open[i]] < dist[open[best]]) best = i;
            string u = open[best];
            open.RemoveAt(best);

            if (!done.Add(u)) continue;
            if (goalIds.Contains(u)) { reached = u; break; }

            foreach (var link in graph.Neighbors(u))
            {
                if (accessibleOnly && !link.Accessible) continue;
                if (done.Contains(link.To)) continue;

                float nd = dist[u] + link.Weight;
                if (!dist.TryGetValue(link.To, out float old) || nd < old)
                {
                    dist[link.To] = nd;
                    prev[link.To] = u;
                    if (!open.Contains(link.To)) open.Add(link.To);
                }
            }
        }

        if (reached == null) return null;

        var path = new List<string>();
        for (string at = reached; at != null; at = prev.TryGetValue(at, out var p) ? p : null)
            path.Add(at);
        path.Reverse();

        return new Result { NodeIds = path, Distance = dist[reached] };
    }
}