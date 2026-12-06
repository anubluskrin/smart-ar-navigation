using UnityEngine;

// Membuat objek selalu menghadap kamera (dipakai untuk label nama ruangan).
public class Billboard : MonoBehaviour
{
    Camera cam;

    void LateUpdate()
    {
        if (cam == null) cam = Camera.main;
        if (cam == null) return;
        Vector3 direction = transform.position - cam.transform.position;
        if (direction.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.LookRotation(direction);
    }
}
