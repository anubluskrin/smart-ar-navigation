using System;
using System.Collections.Generic;
using UnityEngine;

// Menempatkan graf gedung (objek ini) ke dunia AR dengan kalibrasi manual:
// pengguna berdiri di titik yang dikenal dan menghadap arah yang diketahui.
public class BuildingAligner : MonoBehaviour
{
 public bool IsCalibrated { get; private set; }
    [SerializeField] TextAsset graphJson;

    [Header("Titik kalibrasi")]
    [SerializeField] string calibrationNodeId = "L1_T1_END";                 // titik tempat pengguna berdiri
    [SerializeField] Vector3 facingLocal = new Vector3(-1f, 0f, 0f);         // arah hadap (koordinat gedung)
    [SerializeField] float eyeHeight = 1.4f;                                 // tinggi kamera dari lantai (m)

    // cache; tidak boleh ikut tersimpan oleh Unity
    [NonSerialized] readonly Dictionary<string, Vector3> localById = new Dictionary<string, Vector3>();
    [NonSerialized] int cachedHash;

    bool Load()
    {
        if (graphJson == null) return false;

        int h = graphJson.text.GetHashCode();
        if (localById.Count > 0 && h == cachedHash) return true;

        localById.Clear();
        var data = JsonUtility.FromJson<CampusData>(graphJson.text);
        if (data == null || data.nodes == null) return false;

        foreach (var n in data.nodes)
            if (n != null) localById[n.id] = n.local;

        cachedHash = h;
        return localById.Count > 0;
    }

    // Pasang graf agar titik 'nodeId' berada tepat di lantai bawah kamera,
    // dan arah 'localFacing' (koordinat gedung) sama dengan arah hadap kamera.
    public bool Calibrate(Camera cam, string nodeId, Vector3 localFacing)
    {
        if (cam == null) { Debug.LogWarning("Kamera tidak ditemukan."); return false; }
        if (!Load()) { Debug.LogWarning("Data graf belum bisa dimuat."); return false; }
        if (!localById.TryGetValue(nodeId, out Vector3 p))
        {
            Debug.LogWarning("Titik kalibrasi tidak ditemukan: " + nodeId);
            return false;
        }

        // arah hadap kamera pada bidang datar
        Vector3 f = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up);
        if (f.sqrMagnitude < 0.0001f)
        {
            Debug.LogWarning("Arahkan kamera mendatar (jangan menunduk atau menengadah penuh).");
            return false;
        }
        f.Normalize();

        Vector3 lf = new Vector3(localFacing.x, 0f, localFacing.z);
        if (lf.sqrMagnitude < 0.0001f) { Debug.LogWarning("Arah hadap lokal tidak valid."); return false; }
        lf.Normalize();

        // putaran pada sumbu tegak saja
        float yaw = Vector3.SignedAngle(lf, f, Vector3.up);
        Quaternion q = Quaternion.AngleAxis(yaw, Vector3.up);

        Vector3 camPos = cam.transform.position;
        Vector3 floorPoint = new Vector3(camPos.x, camPos.y - eyeHeight, camPos.z);

        transform.SetPositionAndRotation(floorPoint - q * p, q);
        IsCalibrated = true;
        return true;
    }

    [ContextMenu("Kalibrasi di posisi kamera sekarang")]
    void CalibrateNow()
    {
        bool ok = Calibrate(Camera.main, calibrationNodeId, facingLocal);
        Debug.Log(ok
            ? $"Kalibrasi: {calibrationNodeId} dipasang di bawah kamera, posisi graf {transform.position}, putaran {transform.eulerAngles.y:0}°"
            : "Kalibrasi gagal (lihat peringatan di atas).");
    }

    [ContextMenu("Reset posisi graf")]
    void ResetPose()
    {
        transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        IsCalibrated = false;
    }
}