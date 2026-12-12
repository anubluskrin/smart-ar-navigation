using UnityEngine;

// Memuat file JSON graf kampus dan mencatat ringkasannya di Console.
public class CampusGraphLoader : MonoBehaviour
{
    [SerializeField] TextAsset graphJson;

    public CampusData Data { get; private set; }

    void Awake()
    {
        if (graphJson == null)
        {
            Debug.LogError("File JSON graf belum dipasang di Inspector.", this);
            return;
        }

        Data = JsonUtility.FromJson<CampusData>(graphJson.text);
        Debug.Log($"Graf dimuat: {Data.nodes.Count} node, {Data.edges.Count} edge, {Data.locations.Count} lokasi");
    }
}