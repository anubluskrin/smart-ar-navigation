using UnityEngine;

// Data satu ruangan.
public class Room
{
    public string Name;
    public Vector3 Position;   // posisi di lantai (koordinat dunia AR)
    public GameObject Marker;  // objek penanda di dunia AR
    public string NodeId;      // opsional: ID node bila berasal dari graf JSON gedung
    public int Floor = 1;      // lantai ruangan (1, 2, 3, ...)
}
