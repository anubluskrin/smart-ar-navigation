using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class BuildingData
{
    public string id;
    public string name;
    public string entranceNodeId;
}

[Serializable]
public class NodeData
{
    public string id;
    public string zone;     // id gedung, mis. "PATT"
    public string type;     // ROOM, CORRIDOR, LOBBY, STAIRS, LIFT, ENTRANCE
    public int floor;
    public Vector3 local;   // x, z = posisi mendatar (m); y = tinggi (m)
    public string note;     // catatan, mis. "perkiraan dari denah, perlu diukur"
}

[Serializable]
public class EdgeData
{
    public string fromId;
    public string toId;
    public float distance;       // meter
    public bool accessible = true;
}

[Serializable]
public class LocationData
{
    public string id;
    public string name;
    public string category;
    public string buildingId;
    public int floor;
    public string nodeId;                                   // pintu utama
    public List<string> altNodeIds = new List<string>();    // pintu lain ruangan yang sama
}

[Serializable]
public class CheckpointData
{
    public string id;
    public string imageName;
    public float widthMeters;
    public string nodeId;
    public string buildingId;
    public Vector3 position;
    public Vector3 eulerAngles;
}

[Serializable]
public class CampusData
{
    public List<BuildingData> buildings = new List<BuildingData>();
    public List<NodeData> nodes = new List<NodeData>();
    public List<EdgeData> edges = new List<EdgeData>();
    public List<LocationData> locations = new List<LocationData>();
    public List<CheckpointData> checkpoints = new List<CheckpointData>();
}