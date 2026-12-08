using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

// Menyimpan daftar ruangan, memuat graf gedung JSON, dan menyelaraskan BuildingRoot.
public class RoomManager : MonoBehaviour
{
    public static RoomManager Instance { get; private set; }

    [SerializeField] Material roomMarkerMaterial;

    public readonly List<Room> Rooms = new List<Room>();
    public Action OnRoomsChanged;

    public BuildingGraph CurrentGraph { get; private set; }
    public Transform BuildingRoot { get; private set; }
    public bool IsGraphLoaded => CurrentGraph != null;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public Room AddRoom(string roomName, Vector3 position, string nodeId = null, int floor = 1, Transform parent = null)
    {
        roomName = string.IsNullOrWhiteSpace(roomName) ? "Ruangan " + (Rooms.Count + 1) : roomName.Trim();
        var root = new GameObject("Room_" + roomName);
        if (parent != null)
        {
            root.transform.SetParent(parent, false);
            root.transform.localPosition = position;
        }
        else
        {
            root.transform.position = position;
        }

        // Bola kecil sebagai penanda
        var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(sphere.GetComponent<Collider>());
        sphere.transform.SetParent(root.transform, false);
        sphere.transform.localScale = Vector3.one * 0.15f;
        sphere.transform.localPosition = new Vector3(0f, 0.08f, 0f);
        var sphereRenderer = sphere.GetComponent<Renderer>();
        if (roomMarkerMaterial != null) sphereRenderer.sharedMaterial = roomMarkerMaterial;
        else sphereRenderer.material.color = new Color(0f, 0.78f, 0.33f);

        // Label nama (selalu menghadap kamera)
        var labelGo = new GameObject("Label");
        labelGo.transform.SetParent(root.transform, false);
        labelGo.transform.localPosition = new Vector3(0f, 0.3f, 0f);
        var textMesh = labelGo.AddComponent<TextMesh>();
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        textMesh.font = font;
        textMesh.text = roomName;
        textMesh.fontSize = 64;
        textMesh.characterSize = 0.04f;
        textMesh.anchor = TextAnchor.MiddleCenter;
        textMesh.alignment = TextAlignment.Center;
        textMesh.color = Color.white;
        if (font != null) labelGo.GetComponent<MeshRenderer>().sharedMaterial = font.material;
        labelGo.AddComponent<Billboard>();

        var room = new Room
        {
            Name = roomName,
            Position = root.transform.position,
            Marker = root,
            NodeId = nodeId,
            Floor = floor
        };
        Rooms.Add(room);
        OnRoomsChanged?.Invoke();
        return room;
    }

    public void LoadBuildingGraph(string fileName = "pattimura_graph.json", int currentFloor = 1, Action<bool, string> onDone = null)
    {
        StartCoroutine(LoadGraphRoutine(fileName, currentFloor, onDone));
    }

    IEnumerator LoadGraphRoutine(string fileName, int currentFloor, Action<bool, string> onDone)
    {
        string path = Path.Combine(Application.streamingAssetsPath, fileName);
        string json = null;

        if (path.Contains("://") || path.Contains("jar:"))
        {
            using (var req = UnityWebRequest.Get(path))
            {
                yield return req.SendWebRequest();
                if (req.result == UnityWebRequest.Result.Success)
                    json = req.downloadHandler.text;
                else
                {
                    onDone?.Invoke(false, "Gagal memuat graf: " + req.error);
                    yield break;
                }
            }
        }
        else if (File.Exists(path))
        {
            json = File.ReadAllText(path);
        }
        else
        {
            onDone?.Invoke(false, "File graf tidak ditemukan: " + fileName);
            yield break;
        }

        var graph = JsonUtility.FromJson<BuildingGraph>(json);
        if (graph == null || graph.nodes == null || graph.nodes.Count == 0)
        {
            onDone?.Invoke(false, "Data graf kosong atau tidak valid.");
            yield break;
        }

        graph.BuildIndex();
        CurrentGraph = graph;
        ClearGraphRooms();

        if (BuildingRoot == null)
        {
            var rootGo = new GameObject("BuildingRoot");
            BuildingRoot = rootGo.transform;
        }

        AlignBuildingToCamera(currentFloor);

        foreach (var node in graph.nodes)
        {
            if (node != null && string.Equals(node.type, "ROOM", StringComparison.OrdinalIgnoreCase))
                AddRoom(node.name, node.position, node.id, node.floor, BuildingRoot);
        }

        SyncRoomWorldPositions();
        onDone?.Invoke(true, graph.buildingName + " dimuat (" + Rooms.Count + " ruangan)");
    }

    public void AlignBuildingToCamera(int floor = 1)
    {
        if (BuildingRoot == null) return;
        Camera cam = Camera.main;
        if (cam == null) return;

        float floorY = CurrentGraph != null ? (floor - 1) * CurrentGraph.floorHeight : 0f;
        Vector3 camFloor = new Vector3(cam.transform.position.x, cam.transform.position.y - 1.4f, cam.transform.position.z);

        Vector3 flatFwd = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up);
        float yaw = flatFwd.sqrMagnitude > 0.001f ? Quaternion.LookRotation(flatFwd).eulerAngles.y : 0f;

        BuildingRoot.rotation = Quaternion.Euler(0f, yaw, 0f);
        BuildingRoot.position = camFloor - BuildingRoot.rotation * new Vector3(0f, floorY, 0f);
        SyncRoomWorldPositions();
    }

    public void SyncRoomWorldPositions()
    {
        foreach (var r in Rooms)
        {
            if (r != null && r.Marker != null)
                r.Position = r.Marker.transform.position;
        }
    }

    void ClearGraphRooms()
    {
        for (int i = Rooms.Count - 1; i >= 0; i--)
        {
            if (!string.IsNullOrEmpty(Rooms[i].NodeId))
            {
                if (Rooms[i].Marker != null) Destroy(Rooms[i].Marker);
                Rooms.RemoveAt(i);
            }
        }
        OnRoomsChanged?.Invoke();
    }
}
