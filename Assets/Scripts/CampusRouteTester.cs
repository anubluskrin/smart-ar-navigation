using System.Collections.Generic;
using System.Text;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

// Menguji pencarian rute di editor: isi titik awal dan tujuan di Inspector,
// rute terpendek digambar di Scene view.
public class CampusRouteTester : MonoBehaviour
{
    [SerializeField] TextAsset graphJson;

    [Header("Rute (id node ATAU nama lokasi)")]
    [SerializeField] string start = "L1_T1_END";
    [SerializeField] string destination = "PATT 1-2D";
    [SerializeField] bool accessibleOnly = false;
    [SerializeField] float walkSpeed = 1.2f;   // m/detik

    CampusGraph graph;
    int hash;
    bool dirty = true;
    string summary = "";
    readonly List<NodeData> pathNodes = new List<NodeData>();

    void OnValidate() { dirty = true; }
    void OnEnable() { dirty = true; }

    void Start()
    {
        if (!Application.isPlaying) return;
        Compute();
        Debug.Log("Rute: " + summary);
    }

    [ContextMenu("Hitung rute dan catat di Console")]
    void RecomputeAndLog()
    {
        Compute();
        Debug.Log("Rute: " + summary);
    }

    void Compute()
    {
        dirty = false;
        pathNodes.Clear();
        summary = "";

        if (graphJson == null) { summary = "File JSON belum dipasang"; return; }

        int h = graphJson.text.GetHashCode();
        if (graph == null || h != hash)
        {
            hash = h;
            graph = new CampusGraph(JsonUtility.FromJson<CampusData>(graphJson.text));
        }

        // titik awal
        string startId = null;
        if (graph.Nodes.ContainsKey(start)) startId = start;
        else
        {
            var ls = graph.FindLocation(start);
            if (ls != null) startId = ls.nodeId;
        }
        if (startId == null) { summary = "Titik awal tidak ditemukan: " + start; return; }

        // tujuan
        var goals = new List<string>();
        string destName = destination;
        if (graph.Nodes.ContainsKey(destination)) goals.Add(destination);
        else
        {
            var ld = graph.FindLocation(destination);
            if (ld == null) { summary = "Tujuan tidak ditemukan: " + destination; return; }
            goals = graph.GoalNodes(ld);
            destName = ld.name;
        }

        var res = CampusRouteFinder.Find(graph, startId, goals, accessibleOnly);
        if (res == null)
        {
            summary = "Tidak ada rute" + (accessibleOnly ? " (mode akses)" : "");
            return;
        }

        foreach (var id in res.NodeIds) pathNodes.Add(graph.Nodes[id]);

        var sb = new StringBuilder();
        sb.Append($"{destName}: {res.Distance:0.0} m, sekitar {res.Distance / walkSpeed / 60f:0.0} menit, {pathNodes.Count} titik");
        for (int i = 1; i < pathNodes.Count; i++)
        {
            if (pathNodes[i].floor != pathNodes[i - 1].floor)
                sb.Append($"\n- pindah lantai {pathNodes[i - 1].floor} ke {pathNodes[i].floor} lewat {pathNodes[i - 1].type}");
        }
        summary = sb.ToString();
    }

    void OnDrawGizmos()
    {
        if (!isActiveAndEnabled) return; 
        if (graphJson == null) return;
        if (dirty) Compute();

        if (pathNodes.Count == 0)
        {
#if UNITY_EDITOR
            if (!string.IsNullOrEmpty(summary))
                Handles.Label(transform.position + Vector3.up * 2f, summary);
#endif
            return;
        }

        var pts = new Vector3[pathNodes.Count];
        for (int i = 0; i < pts.Length; i++)
            pts[i] = transform.TransformPoint(pathNodes[i].local) + Vector3.up * 0.2f;

#if UNITY_EDITOR
        Handles.color = Color.red;
        Handles.DrawAAPolyLine(8f, pts);

        var style = new GUIStyle(EditorStyles.boldLabel) { fontSize = 13 };
        style.normal.textColor = Color.white;
        Handles.Label(pts[0] + Vector3.up * 1.5f, "MULAI\n" + summary, style);
#endif

        Gizmos.color = Color.green;
        Gizmos.DrawSphere(pts[0], 0.6f);
        Gizmos.color = Color.white;
        Gizmos.DrawSphere(pts[pts.Length - 1], 0.6f);
    }
}