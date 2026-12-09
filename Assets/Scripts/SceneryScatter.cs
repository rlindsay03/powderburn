using UnityEngine;

public class SceneryScatter : MonoBehaviour
{
    public CourseBuilder course;

    [Header("Prefabs (from Synty PolygonSnow/Prefabs)")]
    public GameObject[] trees;
    public GameObject[] rocks;
    public GameObject[] mountains;

    [Header("Snow Banks")]
    public bool buildBanks = true;
    public float bankWidth = 60f;
    public float bankTilt = 10f;
    [Header("Ground Fill")]
    public bool buildGround = true;
    public float floorDepth = 35f;
    public float floorExtraWidth = 300f;
    public Material cliffMat;

    [Header("Trees & Rocks")]
    public float treeSpacing = 10f;
    public int treeRows = 2;
    public float minEdgeDistance = 4f;
    [Range(0f, 1f)] public float treeChance = 0.7f;
    [Range(0f, 1f)] public float rockChance = 0.15f;
    public Vector2 treeScale = new Vector2(0.8f, 1.5f);
    public Vector2 rockScale = new Vector2(1f, 3f);

    [Header("Mountains")]
    public float mountainSpacing = 300f;
    public Vector2 mountainDistance = new Vector2(250f, 500f);
    public Vector2 mountainScale = new Vector2(3f, 6f);
    [Tooltip("How far below the course height mountains are planted")]
    public float mountainSink = 40f;
    public int backdropCount = 5;

    [Header("Other")]
    public int seed = 12345;
    public bool stripColliders = true;

    System.Random rng;

    [ContextMenu("Scatter Scenery")]
    public void Scatter()
    {
        Clear();
        if (course == null) { Debug.LogWarning("SceneryScatter: assign the Course."); return; }

        rng = new System.Random(seed);
        float tanTilt = buildBanks ? Mathf.Tan(bankTilt * Mathf.Deg2Rad) : 0f;
        Vector3 p = Vector3.zero;
        float traveled = 0f, nextMountain = 0f;

        for (int i = 0; i < course.segments.Count; i++)
        {
            CourseBuilder.Segment s = course.segments[i];
            if (i > 0) p += new Vector3(0f, -s.dropBefore, s.gapBefore);
            Quaternion rot = Quaternion.Euler(s.angle, 0f, 0f);

            Transform seg = new GameObject($"{i:00}_{s.name}").transform;
            seg.SetParent(transform, false);
            if (buildGround) BuildGround(seg, p, rot, s);

            if (!s.noWalls)
            {
                if (buildBanks) BuildBanks(seg, p, rot, s);

                float rowDepth = (bankWidth - minEdgeDistance) / Mathf.Max(1, treeRows);
                for (float a = 0f; a < s.length; a += treeSpacing)
                {
                    for (int side = -1; side <= 1; side += 2)
                    {
                        for (int row = 0; row < treeRows; row++)
                        {
                            float d = minEdgeDistance + (row + R01()) * rowDepth;
                            float along = Mathf.Clamp(a + R(-0.4f, 0.4f) * treeSpacing, 0f, s.length);
                            Vector3 pos = Local(p, rot, along, side * (s.width * 0.5f + d), d * tanTilt - 0.3f);

                            float roll = R01();
                            if (roll < rockChance) Place(rocks, seg, pos, rockScale);
                            else if (roll < rockChance + treeChance) Place(trees, seg, pos, treeScale);
                        }
                    }
                }
            }

            while (nextMountain < traveled + s.length)
            {
                Vector3 center = Local(p, rot, nextMountain - traveled, 0f, 0f);
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 pos = center + Vector3.right * side * R(mountainDistance.x, mountainDistance.y)
                                         + Vector3.down * mountainSink
                                         + Vector3.forward * R(-60f, 60f);
                    Place(mountains, seg, pos, mountainScale);
                }
                nextMountain += mountainSpacing;
            }

            traveled += s.length;
            p += rot * Vector3.forward * s.length;
        }

        Transform backdrop = new GameObject("Backdrop").transform;
        backdrop.SetParent(transform, false);
        for (int k = 0; k < backdropCount; k++)
        {
            Vector3 pos = p + new Vector3(R(-450f, 450f), -mountainSink, R(300f, 650f));
            Place(mountains, backdrop, pos, mountainScale * 1.3f);
        }

#if UNITY_EDITOR
        if (!Application.isPlaying)
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
#endif
    }

    [ContextMenu("Clear Scenery")]
    public void Clear()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
            DestroyImmediate(transform.GetChild(i).gameObject);
    }

    void BuildGround(Transform parent, Vector3 p, Quaternion rot, CourseBuilder.Segment s)
    {
        float totalWidth = s.width + (buildBanks ? 2f * bankWidth : 0f);

        if (!s.noWalls)
        {
            GameObject fill = GameObject.CreatePrimitive(PrimitiveType.Cube);
            fill.name = "CliffFill";
            fill.transform.SetParent(parent, false);
            fill.transform.SetPositionAndRotation(Local(p, rot, s.length * 0.5f, 0f, -1f - floorDepth * 0.5f), rot);
            fill.transform.localScale = new Vector3(totalWidth, floorDepth, s.length);
            Material m = cliffMat != null ? cliffMat : course.snowMat;
            if (m != null) fill.GetComponent<Renderer>().sharedMaterial = m;
            fill.isStatic = true;
        }

        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        DestroyImmediate(floor.GetComponent<Collider>());
        floor.name = "ValleyFloor";
        floor.transform.SetParent(parent, false);
        float floorLen = s.length + s.gapBefore + 20f;
        floor.transform.SetPositionAndRotation(
            Local(p, rot, (s.length - s.gapBefore) * 0.5f, 0f, -floorDepth), rot);
        floor.transform.localScale = new Vector3(totalWidth + floorExtraWidth, 1f, floorLen);
        if (course.snowMat != null) floor.GetComponent<Renderer>().sharedMaterial = course.snowMat;
        floor.isStatic = true;
    }

    void BuildBanks(Transform parent, Vector3 p, Quaternion rot, CourseBuilder.Segment s)
    {
        float t = bankTilt * Mathf.Deg2Rad;
        for (int side = -1; side <= 1; side += 2)
        {
            GameObject bank = GameObject.CreatePrimitive(PrimitiveType.Cube);
            DestroyImmediate(bank.GetComponent<Collider>());
            bank.name = side < 0 ? "BankL" : "BankR";
            bank.transform.SetParent(parent, false);
            if (course.snowMat != null) bank.GetComponent<Renderer>().sharedMaterial = course.snowMat;

            float cx = side * (s.width * 0.5f + bankWidth * 0.5f * Mathf.Cos(t));
            float cy = bankWidth * 0.5f * Mathf.Sin(t) - 0.5f * Mathf.Cos(t);
            bank.transform.SetPositionAndRotation(Local(p, rot, s.length * 0.5f, cx, cy),
                rot * Quaternion.Euler(0f, 0f, side * bankTilt));
            bank.transform.localScale = new Vector3(bankWidth, 1f, s.length);
            bank.isStatic = true;
        }
    }

    void Place(GameObject[] set, Transform parent, Vector3 pos, Vector2 scaleRange)
    {
        if (set == null || set.Length == 0) return;
        GameObject prefab = set[rng.Next(set.Length)];
        if (prefab == null) return;

        GameObject go;
#if UNITY_EDITOR
        go = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(prefab, parent);
        if (stripColliders)
            UnityEditor.PrefabUtility.UnpackPrefabInstance(go, UnityEditor.PrefabUnpackMode.Completely,
                UnityEditor.InteractionMode.AutomatedAction);
#else
        go = Instantiate(prefab, parent);
#endif
        go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, R(0f, 360f), 0f));
        go.transform.localScale = prefab.transform.localScale * R(scaleRange.x, scaleRange.y);

        if (stripColliders)
            foreach (Collider c in go.GetComponentsInChildren<Collider>())
                DestroyImmediate(c);

        go.isStatic = true;
    }

    float R01() => (float)rng.NextDouble();
    float R(float min, float max) => min + (max - min) * R01();

    static Vector3 Local(Vector3 p, Quaternion rot, float along, float x, float height)
    {
        return p + rot * new Vector3(x, height, along);
    }
}