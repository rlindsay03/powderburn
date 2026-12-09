using System;
using System.Collections.Generic;
using UnityEngine;

public class CourseBuilder : MonoBehaviour
{
    public enum FeatureType { Kicker, BigKicker, MegaKicker, Ring, Rock, Finish }

    [Serializable]
    public class Feature
    {
        public FeatureType type;
        public float along;
        public float x;
        public float height = 1.5f;

        public Feature() { }
        public Feature(FeatureType type, float along, float x = 0f, float height = 1.5f)
        {
            this.type = type; this.along = along; this.x = x; this.height = height;
        }
    }

    [Serializable]
    public class Segment
    {
        public string name = "Segment";
        public float length = 150f;
        public float angle = 15f;
        public float width = 40f;
        public float gapBefore;
        public float dropBefore;
        public bool checkpoint = true;
        public bool noWalls;
        public bool mainEventStart;
        [TextArea(2, 4)] public string prompt = "";
        public List<Feature> features = new List<Feature>();
    }

    [Header("references")]
    public Transform player;
    public RunManager runManager;

    [Header("materials")]
    public Material snowMat;
    public Material kickerMat;
    public Material ringMat;

    [Header("obstacle rocks")]
    public GameObject[] rockPrefabs;
    public float rockVisualScale = 1f;

    [Header("course")]
    public List<Segment> segments = new List<Segment>();
    public float killZoneDepth = 25f;
    public float wallHeight = 60f;

    void Reset()
    {
        LoadDefaultCourse();
    }

    [ContextMenu("Add Finale Segments")]
    public void AddFinaleSegments()
    {
        int finish = segments.FindIndex(x => x.name == "Finish");
        if (finish < 0) { Debug.LogWarning("CourseBuilder: no Finish segment found."); return; }
        if (segments.Exists(x => x.name == "KickerSlalom")) { Debug.LogWarning("CourseBuilder: finale already added."); return; }

        segments.InsertRange(finish, new List<Segment>
        {
            Seg("KickerSlalom", 260, 20, 44,
                "<b>KICKER SLALOM</b>\nCarve to line up each kicker!",
                F(FeatureType.Kicker, 40, -12), F(FeatureType.Rock, 70, 0),
                F(FeatureType.Kicker, 100, 12), F(FeatureType.Rock, 130, 0),
                F(FeatureType.Kicker, 160, -12), F(FeatureType.Rock, 190, 0),
                F(FeatureType.BigKicker, 225, 12)),

            Seg("BoostRun", 200, 15, 40,
                "<b>FINAL GAP</b>\nGrab the rings for boost, then send it!",
                F(FeatureType.Ring, 40, -6), F(FeatureType.Ring, 75, 6), F(FeatureType.Ring, 110, 0),
                F(FeatureType.BigKicker, 175)),

            Gap(Seg("FinalDrop", 160, 20, 44, "",
                F(FeatureType.Ring, 60, 0, 4f), F(FeatureType.Ring, 110, 0)), 28, 8),
        });

#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this);
#endif
    }

    [ContextMenu("Build Course")]
    public void Build()
    {
        Clear();

        Vector3 p = Vector3.zero;
        Transform mainStart = null;
        bool placedPlayer = false;
        bool inMainEvent = false;

        for (int i = 0; i < segments.Count; i++)
        {
            Segment s = segments[i];
            if (i > 0) p += new Vector3(0f, -s.dropBefore, s.gapBefore);

            if (s.mainEventStart) inMainEvent = true;
            Quaternion rot = Quaternion.Euler(s.angle, 0f, 0f);
            Transform seg = new GameObject($"{i:00}_{s.name}").transform;
            seg.SetParent(transform, false);

            Transform slope = Prim(PrimitiveType.Cube, "Slope", seg, snowMat);
            slope.SetPositionAndRotation(Local(p, rot, s.length * 0.5f, 0f, -0.5f), rot);
            slope.localScale = new Vector3(s.width, 1f, s.length);

            float kzLen = s.length + s.gapBefore + 40f;
            float kzCenter = (s.length - s.gapBefore) * 0.5f;
            Transform kz = Trigger("KillZone", seg, Local(p, rot, kzCenter, 0f, -killZoneDepth), rot,
                new Vector3(s.width + 600f, 2f, kzLen));
            kz.gameObject.AddComponent<KillZone>();

            if (!s.noWalls)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    Transform wall = new GameObject(side < 0 ? "WallL" : "WallR").transform;
                    wall.SetParent(seg, false);
                    wall.SetPositionAndRotation(
                        Local(p, rot, s.length * 0.5f, side * (s.width * 0.5f + 0.5f), wallHeight * 0.5f - 1f), rot);
                    wall.gameObject.AddComponent<BoxCollider>().size = new Vector3(1f, wallHeight, s.length);
                }
            }

            Vector3 spawn = Local(p, rot, 3f, 0f, 1.2f);
            if (s.checkpoint)
            {
                Transform cp = Trigger("Checkpoint", seg, spawn, Quaternion.identity, new Vector3(s.width, 10f, 2f));
                cp.gameObject.AddComponent<Checkpoint>();
            }

            if (s.mainEventStart)
            {
                mainStart = new GameObject("MainEventStart").transform;
                mainStart.SetParent(seg, false);
                mainStart.SetPositionAndRotation(spawn, Quaternion.identity);
                Transform gate = Trigger("MainEventGate", seg, Local(p, rot, 5f, 0f, 1f), rot, new Vector3(s.width, 12f, 2f));
                gate.gameObject.AddComponent<MainEventGate>();
            }

            if (!placedPlayer && player != null)
            {
                player.SetPositionAndRotation(spawn, Quaternion.identity);
                placedPlayer = true;
            }

            if (!string.IsNullOrEmpty(s.prompt))
            {
                Transform tp = Trigger("Prompt", seg, Local(p, rot, 6f, 0f, 1f), rot, new Vector3(s.width, 10f, 2f));
                tp.gameObject.AddComponent<TutorialPrompt>().message = s.prompt;
            }

            foreach (Feature f in s.features)
            {
                switch (f.type)
                {
                    case FeatureType.Kicker: BuildKicker(seg, p, rot, f, 6f, 25f, 8f); break;
                    case FeatureType.BigKicker: BuildKicker(seg, p, rot, f, 10f, 30f, 10f); break;
                    case FeatureType.MegaKicker: BuildKicker(seg, p, rot, f, 16f, 32f, 14f); break;
                    case FeatureType.Ring: BuildRing(seg, p, rot, f, inMainEvent); break;
                    case FeatureType.Rock: BuildRock(seg, p, rot, f); break;
                    case FeatureType.Finish:
                        Transform fin = Trigger("Finish", seg, Local(p, rot, f.along, 0f, 1f), rot,
                            new Vector3(s.width, 12f, 2f));
                        fin.gameObject.AddComponent<FinishLine>();
                        break;
                }
            }

            p += rot * Vector3.forward * s.length;
        }

        if (runManager != null) runManager.mainEventStart = mainStart;

#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            UnityEditor.EditorUtility.SetDirty(this);
            if (runManager != null) UnityEditor.EditorUtility.SetDirty(runManager);
            if (player != null) UnityEditor.EditorUtility.SetDirty(player);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
        }
#endif
    }

    [ContextMenu("Clear Course")]
    public void Clear()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
            DestroyImmediate(transform.GetChild(i).gameObject);
    }

    void BuildKicker(Transform parent, Vector3 p, Quaternion rot, Feature f, float len, float lipAngle, float width)
    {
        float k = lipAngle * Mathf.Deg2Rad;
        float cy = len * 0.5f * Mathf.Sin(k) - 0.5f * Mathf.Cos(k) - 0.05f;
        Transform t = Prim(PrimitiveType.Cube, f.type.ToString(), parent, kickerMat);
        t.SetPositionAndRotation(Local(p, rot, f.along, f.x, cy), rot * Quaternion.Euler(-lipAngle, 0f, 0f));
        t.localScale = new Vector3(width, 1f, len);
    }

    void BuildRing(Transform parent, Vector3 p, Quaternion rot, Feature f, bool countsForScore)
    {
        const float radius = 2.5f;
        const int pieces = 12;
        Transform ring = new GameObject("Ring").transform;
        ring.SetParent(parent, false);
        ring.SetPositionAndRotation(Local(p, rot, f.along, f.x, f.height), rot);

        float pieceLen = 2f * Mathf.PI * radius / pieces * 1.1f;
        for (int i = 0; i < pieces; i++)
        {
            float a = i * 360f / pieces;
            float r = a * Mathf.Deg2Rad;
            Transform piece = Prim(PrimitiveType.Cube, "Piece", ring, ringMat);
            DestroyImmediate(piece.GetComponent<Collider>());
            piece.localPosition = new Vector3(Mathf.Cos(r) * radius, Mathf.Sin(r) * radius, 0f);
            piece.localRotation = Quaternion.Euler(0f, 0f, a);
            piece.localScale = new Vector3(0.35f, pieceLen, 0.35f);
        }

        BoxCollider bc = ring.gameObject.AddComponent<BoxCollider>();
        bc.isTrigger = true;
        bc.size = new Vector3(radius * 2f, radius * 2f, 1.5f);
        ring.gameObject.AddComponent<Ring>().countsForScore = countsForScore;
    }

    void BuildRock(Transform parent, Vector3 p, Quaternion rot, Feature f)
    {
        if (rockPrefabs == null || rockPrefabs.Length == 0) { Debug.LogWarning("CourseBuilder: no rock prefabs assigned."); return; }

        Vector3 pos = Local(p, rot, f.along, f.x, 0.9f);
        Quaternion r = rot * Quaternion.Euler(0f, (f.along * 37f) % 90f, 0f);

        Transform rock = new GameObject("Rock").transform;
        rock.SetParent(parent, false);
        rock.SetPositionAndRotation(pos, r);
        rock.gameObject.AddComponent<BoxCollider>().size = new Vector3(3f, 2.5f, 3f);
        rock.gameObject.AddComponent<Obstacle>();

        int idx = Mathf.Abs(Mathf.RoundToInt(f.along * 7f + f.x * 13f)) % rockPrefabs.Length;
        GameObject prefab = rockPrefabs[idx];
        if (prefab == null) return;

        GameObject vis;
#if UNITY_EDITOR
        vis = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(prefab, rock);
        UnityEditor.PrefabUtility.UnpackPrefabInstance(vis, UnityEditor.PrefabUnpackMode.Completely,
            UnityEditor.InteractionMode.AutomatedAction);
#else
        vis = Instantiate(prefab, rock);
#endif
        vis.transform.localPosition = new Vector3(0f, -1.25f, 0f);
        vis.transform.localRotation = Quaternion.identity;
        vis.transform.localScale = prefab.transform.localScale * rockVisualScale;
        foreach (Collider c in vis.GetComponentsInChildren<Collider>()) DestroyImmediate(c);
    }

    Transform Prim(PrimitiveType type, string objName, Transform parent, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = objName;
        go.transform.SetParent(parent, false);
        if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
        return go.transform;
    }

    Transform Trigger(string objName, Transform parent, Vector3 pos, Quaternion rot, Vector3 size)
    {
        GameObject go = new GameObject(objName);
        go.transform.SetParent(parent, false);
        go.transform.SetPositionAndRotation(pos, rot);
        BoxCollider bc = go.AddComponent<BoxCollider>();
        bc.isTrigger = true;
        bc.size = size;
        return go.transform;
    }

    static Vector3 Local(Vector3 p, Quaternion rot, float along, float x, float height)
    {
        return p + rot * new Vector3(x, height, along);
    }

    [ContextMenu("Load Default Course")]
    public void LoadDefaultCourse()
    {
        segments = new List<Segment>
        {
            // ===== TUTORIAL: one mechanic per section =====
            Seg("Tut_Carve", 160, 10, 30,
                "<b>A / D</b> to carve.  <b>W</b> to tuck for speed,  <b>S</b> to brake.\nSteer through the rings!",
                F(FeatureType.Ring, 50, -6), F(FeatureType.Ring, 85, 6), F(FeatureType.Ring, 120, -6)),

            Seg("Tut_Jump", 130, 10, 30,
                "Hold <b>SPACE</b> to crouch, release to jump.\nRelease right at the lip for big air!",
                F(FeatureType.Kicker, 70)),

            Seg("Tut_Spin", 130, 12, 30,
                "In the air, hold <b>A / D</b> to spin.\nLet go near a full turn to land clean!",
                F(FeatureType.Kicker, 70)),

            Seg("Tut_Flip", 140, 12, 30,
                "In the air, hold <b>W / S</b> to flip.\nLand upright or you'll wipe out!",
                F(FeatureType.BigKicker, 70)),

            Seg("Tut_Grab", 140, 12, 30,
                "In the air, hold <b>J, K or L</b> to grab.\n<b>LET GO</b> before you land!",
                F(FeatureType.BigKicker, 70)),

            Seg("Tut_Boost", 160, 10, 30,
                "Tricks and rings fill your <b>BOOST</b> bar.\nHold <b>SHIFT</b> to boost over the gap!",
                F(FeatureType.Ring, 40, -5), F(FeatureType.Ring, 70, 5), F(FeatureType.Ring, 100, 0)),

            // ===== MAIN EVENT: same mechanics, used in new ways =====
            Gap(Seg("DropIn", 220, 20, 40,
                "<b>THE MAIN EVENT</b>\nScore and clock start NOW! Chain tricks for a multiplier!",
                F(FeatureType.Kicker, 60, -8), F(FeatureType.Ring, 80, -8, 5f),
                F(FeatureType.Kicker, 130, 8), F(FeatureType.Ring, 150, 8, 5f),
                F(FeatureType.Ring, 190, 0)), 16, 6, mainEvent: true),

            Seg("KickerLine", 260, 18, 40,
                "Keep the combo alive! Mix up your tricks - repeats don't build your multiplier.",
                F(FeatureType.Kicker, 40), F(FeatureType.Kicker, 100),
                F(FeatureType.BigKicker, 160), F(FeatureType.BigKicker, 220)),

            Seg("Gaps_1", 80, 14, 34,
                "<b>GAP SERIES</b>\nNo kickers - pop with <b>SPACE</b> right at the edge!"),
            Gap(Seg("Gaps_2", 70, 14, 34, ""), 10, 3),
            Gap(Seg("Gaps_3", 70, 14, 34, ""), 12, 3),
            Gap(Seg("Gaps_Land", 90, 16, 34, "", F(FeatureType.Ring, 50)), 14, 4),

            Seg("RockGarden", 240, 22, 44,
                "Rocks ahead! Carve hard through the gaps.",
                F(FeatureType.Rock, 40, -10), F(FeatureType.Rock, 60, 8), F(FeatureType.Rock, 85, -3),
                F(FeatureType.Rock, 110, 12), F(FeatureType.Rock, 130, -12), F(FeatureType.Rock, 150, 4),
                F(FeatureType.Rock, 175, -6), F(FeatureType.Rock, 200, 10),
                F(FeatureType.Ring, 95, 6), F(FeatureType.Ring, 165, -2)),

            Seg("Slalom", 240, 16, 40,
                "<b>SLALOM</b>\nWeave through the rings to refill your boost!",
                F(FeatureType.Ring, 30, -10), F(FeatureType.Rock, 50, 0),
                F(FeatureType.Ring, 70, 10), F(FeatureType.Rock, 90, 0),
                F(FeatureType.Ring, 110, -10), F(FeatureType.Rock, 130, 0),
                F(FeatureType.Ring, 150, 10), F(FeatureType.Rock, 170, 0),
                F(FeatureType.Ring, 190, -10), F(FeatureType.Ring, 220, 0)),

            Seg("Ridge", 160, 16, 9,
                "Narrow ridge! Stay on line.",
                F(FeatureType.Ring, 50), F(FeatureType.Ring, 110)),

            Seg("Uphill", 90, -6, 36,
                "<b>UPHILL!</b>\nYou'll lose speed - <b>BOOST</b> to make the gap at the top!"),
            Gap(Seg("CrestDrop", 200, 26, 40, "",
                F(FeatureType.Ring, 80, -6), F(FeatureType.Kicker, 130), F(FeatureType.Ring, 170, 6)), 26, 15),

            Seg("Canyon", 180, 15, 40,
                "Huge gap ahead!\nBoost, then pop off the kicker!",
                F(FeatureType.BigKicker, 155)),

            Gap(Seg("MegaAir", 260, 24, 50,
                "<b>MEGA KICKER</b>\nSpin + flip + grab for a monster combo!",
                F(FeatureType.Ring, 40), F(FeatureType.MegaKicker, 130), F(FeatureType.Ring, 160, 0, 14f)), 35, 10),

            Seg("RingLadder", 300, 22, 44,
                "<b>RING LADDER</b>\nAim your jumps through the high rings!",
                F(FeatureType.BigKicker, 40, -8), F(FeatureType.Ring, 60, -8, 6f),
                F(FeatureType.BigKicker, 120, 8), F(FeatureType.Ring, 140, 8, 7f),
                F(FeatureType.MegaKicker, 210), F(FeatureType.Ring, 235, 0, 10f)),

            Seg("FinalRidge", 200, 14, 12,
                "<b>FINAL RIDGE</b>\nRocks on the ridge - thread the needle!",
                F(FeatureType.Rock, 50, -3), F(FeatureType.Rock, 90, 3),
                F(FeatureType.Rock, 130, -3), F(FeatureType.Ring, 165)),

            Seg("Finish", 160, 8, 40, "",
                F(FeatureType.Ring, 30, -6), F(FeatureType.Ring, 60, 6), F(FeatureType.Finish, 100)),

            Seg("Runout", 80, 2, 40, ""),
        };
        segments[segments.Count - 1].checkpoint = false;
        segments.Find(x => x.name == "Ridge").noWalls = true;
        segments.Find(x => x.name == "FinalRidge").noWalls = true;
    }

    static Feature F(FeatureType t, float along, float x = 0f, float height = 1.5f)
    {
        return new Feature(t, along, x, height);
    }

    static Segment Seg(string name, float length, float angle, float width, string prompt, params Feature[] features)
    {
        return new Segment
        {
            name = name, length = length, angle = angle, width = width,
            prompt = prompt, features = new List<Feature>(features)
        };
    }

    static Segment Gap(Segment s, float gap, float drop, bool mainEvent = false)
    {
        s.gapBefore = gap;
        s.dropBefore = drop;
        s.mainEventStart = mainEvent;
        return s;
    }
}