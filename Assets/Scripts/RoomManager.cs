using System;
using System.Collections.Generic;
using UnityEngine;

// Menyimpan daftar ruangan dan membuat penanda ruangan di dunia AR.
public class RoomManager : MonoBehaviour
{
    public static RoomManager Instance { get; private set; }

    [SerializeField] Material roomMarkerMaterial;

    public readonly List<Room> Rooms = new List<Room>();
    public Action OnRoomsChanged;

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

    public Room AddRoom(string roomName, Vector3 position)
    {
        roomName = string.IsNullOrWhiteSpace(roomName) ? "Ruangan " + (Rooms.Count + 1) : roomName.Trim();
        var root = new GameObject("Room_" + roomName);
        root.transform.position = position;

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

        var room = new Room { Name = roomName, Position = position, Marker = root };
        Rooms.Add(room);
        OnRoomsChanged?.Invoke();
        return room;
    }
}
