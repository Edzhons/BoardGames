using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class PopulateCircusScene
{
    const string MaterialFolder = "Assets/Materials/CircusScene";

    [MenuItem("Tools/Circus/Populate Circus Scene")]
    public static void Populate()
    {
        Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/Circus.unity", OpenSceneMode.Single);
        GameObject oldEnvironment = GameObject.Find("Circus Environment");
        if (oldEnvironment != null)
            Object.DestroyImmediate(oldEnvironment);

        EnsureFolder("Assets", "Materials");
        EnsureFolder("Assets/Materials", "CircusScene");

        Material crimson = GetMaterial("Crimson", new Color32(177, 43, 62, 255));
        Material cream = GetMaterial("Canvas Cream", new Color32(247, 220, 166, 255));
        Material gold = GetMaterial("Marquee Gold", new Color32(238, 174, 68, 255));
        Material teal = GetMaterial("Deep Teal", new Color32(28, 104, 111, 255));
        Material navy = GetMaterial("Night Navy", new Color32(31, 43, 67, 255));

        GameObject environment = new GameObject("Circus Environment");
        SceneManager.MoveGameObjectToScene(environment, scene);

        Add(environment, "Round Big Top Stage", PrimitiveType.Cylinder,
            new Vector3(0f, 0.12f, 0f), new Vector3(21f, 0.32f, 21f), crimson);
        Add(environment, "Gold Stage Trim", PrimitiveType.Cylinder,
            new Vector3(0f, 0.30f, 0f), new Vector3(19.5f, 0.08f, 19.5f), gold);
        Add(environment, "Dark Stage Surface", PrimitiveType.Cylinder,
            new Vector3(0f, 0.38f, 0f), new Vector3(18.5f, 0.08f, 18.5f), navy);

        Vector3 tentCenter = new Vector3(0f, 0f, 9f);
        Add(environment, "Big Top Fabric", PrimitiveType.Cylinder,
            tentCenter + new Vector3(0f, 2.2f, 0f), new Vector3(10f, 2.2f, 10f), crimson);
        Add(environment, "Cream Canopy", PrimitiveType.Sphere,
            tentCenter + new Vector3(0f, 4.5f, 0f), new Vector3(11f, 3.8f, 11f), cream);
        Add(environment, "Canopy Band", PrimitiveType.Cylinder,
            tentCenter + new Vector3(0f, 4.05f, 0f), new Vector3(10.2f, 0.18f, 10.2f), gold);

        for (int i = 0; i < 10; i++)
        {
            float angle = Mathf.PI * 2f * i / 10f;
            Vector3 stripe = tentCenter + new Vector3(Mathf.Cos(angle) * 4.92f, 2.25f,
                Mathf.Sin(angle) * 4.92f);
            Add(environment, "Tent Stripe " + (i + 1), PrimitiveType.Cylinder,
                stripe, new Vector3(0.22f, 2.25f, 0.22f), i % 2 == 0 ? cream : gold);
        }

        Add(environment, "Flag Pole", PrimitiveType.Cylinder,
            tentCenter + new Vector3(0f, 7.25f, 0f), new Vector3(0.16f, 2.6f, 0.16f), gold);
        Add(environment, "Big Top Finial", PrimitiveType.Sphere,
            tentCenter + new Vector3(0f, 8.65f, 0f), Vector3.one * 0.7f, crimson);

        for (int side = -1; side <= 1; side += 2)
        {
            Add(environment, "Entrance Column " + side, PrimitiveType.Cylinder,
                new Vector3(side * 4.25f, 2.6f, 3.4f), new Vector3(0.55f, 2.6f, 0.55f), gold);
            Add(environment, "Entrance Bulb " + side, PrimitiveType.Sphere,
                new Vector3(side * 4.25f, 5.35f, 3.4f), Vector3.one * 0.72f, cream);
        }
        Add(environment, "Entrance Marquee", PrimitiveType.Cube,
            new Vector3(0f, 5.2f, 3.4f), new Vector3(8.9f, 0.75f, 0.55f), crimson);

        for (int side = -1; side <= 1; side += 2)
        {
            for (int row = 0; row < 4; row++)
            {
                Add(environment, "Audience Bench " + side + " " + row, PrimitiveType.Cube,
                    new Vector3(side * (11.2f + row * 0.65f), 0.65f + row * 0.34f, 1.2f),
                    new Vector3(0.9f, 0.55f + row * 0.25f, 8.5f), row % 2 == 0 ? teal : crimson);
            }
        }

        for (int i = 0; i < 12; i++)
        {
            float angle = Mathf.PI * 2f * i / 12f;
            Vector3 position = new Vector3(Mathf.Cos(angle) * 8.5f, 1.1f,
                Mathf.Sin(angle) * 8.5f);
            Add(environment, "Carnival Lamp " + (i + 1), PrimitiveType.Sphere,
                position, Vector3.one * 0.7f, i % 4 == 0 ? gold : i % 4 == 1 ? cream : i % 4 == 2 ? teal : crimson);
        }

        Camera mainCamera = Object.FindFirstObjectByType<Camera>();
        if (mainCamera != null)
        {
            mainCamera.transform.SetPositionAndRotation(new Vector3(0f, 13f, -22f),
                Quaternion.Euler(25f, 0f, 0f));
            mainCamera.fieldOfView = 52f;
            mainCamera.orthographic = false;
            mainCamera.clearFlags = CameraClearFlags.SolidColor;
            mainCamera.backgroundColor = new Color32(18, 28, 48, 255);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("Circus scene populated with a big top, ring stage, audience benches, lights, and an angled camera.");
    }

    static void EnsureFolder(string parent, string name)
    {
        string path = parent + "/" + name;
        if (!AssetDatabase.IsValidFolder(path))
            AssetDatabase.CreateFolder(parent, name);
    }

    static Material GetMaterial(string name, Color color)
    {
        string path = MaterialFolder + "/" + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null)
            return material;

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            shader = Shader.Find("Standard");
        material = new Material(shader) { name = name, color = color };
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    static GameObject Add(GameObject parent, string name, PrimitiveType type,
        Vector3 position, Vector3 scale, Material material)
    {
        GameObject item = GameObject.CreatePrimitive(type);
        item.name = name;
        item.transform.SetParent(parent.transform, false);
        item.transform.position = position;
        item.transform.localScale = scale;
        Collider collider = item.GetComponent<Collider>();
        if (collider != null)
            Object.DestroyImmediate(collider);
        item.GetComponent<MeshRenderer>().sharedMaterial = material;
        return item;
    }
}
