using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.ARFoundation;
using Unity.XR.CoreUtils;
using UnityEngine.EventSystems;

/// <summary>Converts the included AR template scene into the runnable Kos MVP scene.</summary>
public static class KosMvpSetup
{
    const string ScenePath = "Assets/Scenes/KosDemo.unity";
    const string MaterialsPath = "Assets/Materials";

    [MenuItem("Smart AR/Setup Kos MVP Scene")]
    public static void CreateScene()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (!Application.isBatchMode && AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null &&
            !EditorUtility.DisplayDialog("Smart AR", "Buat ulang KosDemo dari SampleScene? Perubahan yang sudah dibuat di KosDemo akan diganti.", "Buat Ulang", "Batal"))
            return;

        var source = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/SampleScene.unity");
        if (source == null)
        {
            Notify("SampleScene.unity tidak ditemukan.");
            return;
        }

        var scene = EditorSceneManager.OpenScene(AssetDatabase.GetAssetPath(source), OpenSceneMode.Single);
        var roots = scene.GetRootGameObjects();
        var sessionRoot = roots.FirstOrDefault(root => root.GetComponentInChildren<ARSession>(true) != null);
        var origin = roots.SelectMany(root => root.GetComponentsInChildren<XROrigin>(true)).FirstOrDefault();
        var cameraManager = roots.SelectMany(root => root.GetComponentsInChildren<ARCameraManager>(true)).FirstOrDefault();
        var eventSystem = roots.SelectMany(root => root.GetComponentsInChildren<EventSystem>(true)).FirstOrDefault();

        if (sessionRoot == null || origin == null || cameraManager == null)
        {
            Notify("Template tidak memiliki AR Session, XR Origin, atau AR Camera. Scene tidak diubah.");
            return;
        }

        foreach (var root in roots)
        {
            bool keep = root == sessionRoot || root == origin.transform.root.gameObject ||
                        (eventSystem != null && root == eventSystem.transform.root.gameObject);
            if (!keep)
            {
                UnityEngine.Object.DestroyImmediate(root);
                continue;
            }

            foreach (var canvas in root.GetComponentsInChildren<Canvas>(true)) canvas.enabled = false;
            foreach (var behaviour in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (behaviour == null) continue;
                string typeName = behaviour.GetType().Name;
                if (typeName.Contains("ObjectSpawner") || typeName.Contains("ARTemplateMenuManager") ||
                    typeName.Contains("Onboarding") || typeName.Contains("Coaching"))
                    behaviour.enabled = false;
            }
        }

        if (origin.GetComponentInChildren<ARPlaneManager>(true) == null) origin.gameObject.AddComponent<ARPlaneManager>();
        if (origin.GetComponentInChildren<ARRaycastManager>(true) == null) origin.gameObject.AddComponent<ARRaycastManager>();

        EnsureFolder("Assets", "Materials");
        var lineMaterial = CreateMaterial("MatGuideLine", new Color32(0, 229, 255, 255));
        var destinationMaterial = CreateMaterial("MatDestination", new Color32(255, 214, 0, 255));
        var roomMaterial = CreateMaterial("MatRoomMarker", new Color32(0, 200, 83, 255));

        var demo = new GameObject("Demo");
        var rooms = demo.AddComponent<RoomManager>();
        demo.AddComponent<PlacementController>();
        var guidance = demo.AddComponent<GuidanceController>();
        demo.AddComponent<DemoUI>();
        Assign(rooms, "roomMarkerMaterial", roomMaterial);
        Assign(guidance, "lineMaterial", lineMaterial);
        Assign(guidance, "destinationMaterial", destinationMaterial);
        EditorUtility.SetDirty(demo);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Selection.activeGameObject = demo;
        Notify("Scene KosDemo siap. Pastikan XR Origin memiliki AR Plane Manager, AR Raycast Manager, dan AR Camera Manager sebelum build Android.");
    }

    static void Notify(string message)
    {
        if (Application.isBatchMode) Debug.Log("[Smart AR] " + message);
        else EditorUtility.DisplayDialog("Smart AR", message, "OK");
    }

    static void EnsureFolder(string parent, string child)
    {
        string path = parent + "/" + child;
        if (!AssetDatabase.IsValidFolder(path)) AssetDatabase.CreateFolder(parent, child);
    }

    static Material CreateMaterial(string name, Color color)
    {
        string path = MaterialsPath + "/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
        }
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        else if (material.HasProperty("_Color")) material.SetColor("_Color", color);
        if (material.HasProperty("_Cull")) material.SetFloat("_Cull", 0f);
        EditorUtility.SetDirty(material);
        return material;
    }

    static void Assign(UnityEngine.Object target, string property, Material material)
    {
        var serialized = new SerializedObject(target);
        serialized.FindProperty(property).objectReferenceValue = material;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }
}
