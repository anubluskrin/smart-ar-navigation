using System;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

// Menggambar graf kampus di Scene view (hanya untuk pemeriksaan, tidak tampil di aplikasi).
public class CampusGraphGizmos : MonoBehaviour
{
    [SerializeField] TextAsset graphJson;

    [Header("Tampilkan")]
    [SerializeField] bool showFloor1 = true;
    [SerializeField] bool showFloor2 = true;
    [SerializeField] bool showLabels = true;
    [SerializeField] bool showLobbyOutline = true;

    [Header("Ukuran")]
    [SerializeField] float nodeSize = 0.35f;

    // Pilar dan batas lobi dari denah, hanya sebagai acuan visual.
    static readonly Vector2[] Pillars =
    {
        new Vector2(-3.76f, 0f), new Vector2(0f, 0f),
        new Vector2(0f, 3.72f), new Vector2(-3.76f, 3.72f)
    };
    const float LobbyXMin = -8.98f, LobbyXMax = 3.72f, LobbyZMin = -3.87f, LobbyZMax = 8.93f;

    // Data sementara (cache); tidak boleh ikut tersimpan oleh Unity.
    [NonSerialized] CampusData data;
    [NonSerialized] Dictionary<string, NodeData> nodeById;
    [NonSerialized] Dictionary<string, string> nameByNode;
    [NonSerialized] int cachedHash;

    static readonly Color Floor1Color = new Color(0.1f, 0.85f, 0.95f);   // cyan
    static readonly Color Floor2Color = new Color(1f, 0.65f, 0.1f);      // oranye

    void EnsureLoaded()
    {
        if (graphJson == null)
        {
            data = null; nodeById = null; nameByNode = null;
            return;
        }

        int h = graphJson.text.GetHashCode();
        if (data != null && nodeById != null && nameByNode != null && h == cachedHash) return;

        var parsed = JsonUtility.FromJson<CampusData>(graphJson.text);
        if (parsed == null || parsed.nodes == null)
        {
            data = null; nodeById = null; nameByNode = null;
            return;
        }

        var byId = new Dictionary<string, NodeData>();
        foreach (var n in parsed.nodes)
            if (n != null) byId[n.id] = n;

        var byName = new Dictionary<string, string>();
        if (parsed.locations != null)
        {
            foreach (var l in parsed.locations)
            {
                if (l == null) continue;
                byName[l.nodeId] = l.name;
                if (l.altNodeIds != null)
                    foreach (var a in l.altNodeIds) byName[a] = l.name + " (pintu lain)";
            }
        }

        // semuanya baru dipasang setelah lengkap
        nodeById = byId;
        nameByNode = byName;
        data = parsed;
        cachedHash = h;
    }

    bool Visible(int floor) => (floor == 1 && showFloor1) || (floor == 2 && showFloor2);
    static Color FloorColor(int floor) => floor == 1 ? Floor1Color : Floor2Color;
    static Color Dim(Color c) => new Color(c.r * 0.6f, c.g * 0.6f, c.b * 0.6f, 1f);
    Vector3 P(NodeData n) => transform.TransformPoint(n.local);
    Vector3 L(float x, float y, float z) => transform.TransformPoint(new Vector3(x, y, z));

    void OnDrawGizmos()
    {
        EnsureLoaded();
        if (data == null || nodeById == null || data.edges == null) return;

        if (showLobbyOutline) DrawLobby();

        // jalur
        foreach (var e in data.edges)
        {
            if (e == null) continue;
            if (!nodeById.TryGetValue(e.fromId, out var a) || !nodeById.TryGetValue(e.toId, out var b)) continue;
            if (!Visible(a.floor) || !Visible(b.floor)) continue;

            if (a.floor != b.floor) Gizmos.color = Color.magenta;                     // tangga/lift antar lantai
            else Gizmos.color = e.accessible ? FloorColor(a.floor) : Dim(FloorColor(a.floor));
            Gizmos.DrawLine(P(a), P(b));
        }

        // titik
        foreach (var n in data.nodes)
        {
            if (n != null && Visible(n.floor)) DrawNode(n);
        }
    }

    void DrawNode(NodeData n)
    {
        Vector3 p = P(n);
        Color fc = FloorColor(n.floor);
        float s = nodeSize;

        switch (n.type)
        {
            case "ROOM":
                Gizmos.color = fc;
                Gizmos.DrawCube(p, Vector3.one * s * 1.2f);
                break;
            case "STAIRS":
                Gizmos.color = Color.red;
                Gizmos.DrawSphere(p, s * 1.6f);
                break;
            case "LIFT":
                Gizmos.color = new Color(0.7f, 0.3f, 1f);
                Gizmos.DrawCube(p, Vector3.one * s * 1.6f);
                break;
            case "ENTRANCE":
                Gizmos.color = Color.green;
                Gizmos.DrawSphere(p, s * 1.6f);
                break;
            default: // CORRIDOR, LOBBY
                Gizmos.color = Dim(fc);
                Gizmos.DrawSphere(p, s * 0.6f);
                break;
        }

        // lingkaran kuning = posisi masih perkiraan
        if (!string.IsNullOrEmpty(n.note))
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(p, s * 2.2f);
        }

#if UNITY_EDITOR
        if (showLabels && (n.type == "ROOM" || n.type == "STAIRS" || n.type == "LIFT" || n.type == "ENTRANCE"))
        {
            string text = (nameByNode != null && nameByNode.TryGetValue(n.id, out var nm)) ? nm : n.id;
            var style = new GUIStyle(EditorStyles.label) { fontSize = 11 };
            style.normal.textColor = fc;
            Handles.Label(p + Vector3.up * 0.6f, text, style);
        }
#endif
    }

    void DrawLobby()
    {
        for (int fl = 1; fl <= 2; fl++)
        {
            if (!Visible(fl)) continue;
            float y = (fl - 1) * 3f;

            Gizmos.color = new Color(1f, 1f, 1f, 0.6f);
            Vector3 a = L(LobbyXMin, y, LobbyZMin), b = L(LobbyXMax, y, LobbyZMin);
            Vector3 c = L(LobbyXMax, y, LobbyZMax), d = L(LobbyXMin, y, LobbyZMax);
            Gizmos.DrawLine(a, b); Gizmos.DrawLine(b, c); Gizmos.DrawLine(c, d); Gizmos.DrawLine(d, a);

            Gizmos.color = Color.gray;
            foreach (var pl in Pillars)
                Gizmos.DrawWireCube(L(pl.x, y + 1.5f, pl.y), new Vector3(0.4f, 3f, 0.4f));
        }
    }
}