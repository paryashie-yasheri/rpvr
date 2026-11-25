using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Unions the eight overlapping counter footprints for rendering, preserving their colliders.</summary>
public static class CookCounterSurfaceRepair
{
    const string Folder = "Assets/BeachRestaurant/Models/CookCounter";
    const string MeshPath = Folder + "/CookCounterSurface.asset";
    const float Epsilon = 0.00001f;

    struct Edge
    {
        public Vector2 a, b;
        public Edge(Vector2 a, Vector2 b) { this.a = a; this.b = b; }
    }

    [MenuItem("RPVR/Repair Overlapping Counter Surfaces")]
    public static void Apply() => Rebuild(true);

    public static void Rebuild(bool saveScene)
    {
        if (Application.isPlaying) throw new InvalidOperationException("Stop Play Mode before repairing the counter.");
        var counters = new GameObject[8];
        var rectangles = new List<List<Vector2>>();
        float bottom = 0, top = 0;
        for (int i = 0; i < counters.Length; i++)
        {
            counters[i] = GameObject.Find("Cook Ring Counter " + (i + 1));
            if (!counters[i]) throw new InvalidOperationException("Missing counter segment " + (i + 1));
            var box = counters[i].GetComponent<BoxCollider>();
            if (!box || Vector3.Dot(box.transform.up, Vector3.up) < 0.9999f)
                throw new InvalidOperationException("Expected horizontal box colliders on the counter.");
            var min = box.center - box.size * 0.5f;
            var max = box.center + box.size * 0.5f;
            float y0 = box.transform.TransformPoint(min).y, y1 = box.transform.TransformPoint(max).y;
            if (i == 0) { bottom = y0; top = y1; }
            if (Mathf.Abs(bottom - y0) > Epsilon || Mathf.Abs(top - y1) > Epsilon)
                throw new InvalidOperationException("Counter segments must share top and bottom heights.");
            var footprint = new List<Vector2>();
            foreach (var corner in new[] { new Vector3(min.x, 0, min.z), new Vector3(max.x, 0, min.z), new Vector3(max.x, 0, max.z), new Vector3(min.x, 0, max.z) })
            {
                var p = box.transform.TransformPoint(corner);
                footprint.Add(new Vector2(p.x, p.z));
            }
            rectangles.Add(footprint);
        }

        // Assign each overlapping area to the first rectangle that covers it. Every resulting
        // polygon is convex, so its top/bottom can be triangulated with a simple fan.
        var pieces = new List<List<Vector2>>();
        for (int i = 0; i < rectangles.Count; i++)
        {
            var remaining = new List<List<Vector2>> { rectangles[i] };
            for (int j = 0; j < i; j++)
            {
                var next = new List<List<Vector2>>();
                foreach (var polygon in remaining) next.AddRange(Subtract(polygon, rectangles[j]));
                remaining = next;
            }
            pieces.AddRange(remaining);
        }
        ValidatePartition(rectangles, pieces);

        var vertices = new List<Vector3>();
        var uv = new List<Vector2>();
        var triangles = new List<int>();
        var edges = new List<Edge>();
        var points = new List<Vector2>();
        Transform owner = counters[0].transform;
        foreach (var polygon in pieces)
        {
            AddFace(polygon, top, true, owner, vertices, uv, triangles);
            AddFace(polygon, bottom, false, owner, vertices, uv, triangles);
            for (int i = 0; i < polygon.Count; i++) edges.Add(new Edge(polygon[i], polygon[(i + 1) % polygon.Count]));
            points.AddRange(polygon);
        }

        // Split collinear edges at all intersections, then cancel interior pairs. Only the union's
        // outer edge and centre opening get side walls; there are no buried competing faces.
        var boundary = new Dictionary<string, Edge>();
        foreach (var edge in edges)
        {
            var delta = edge.b - edge.a;
            var cuts = new List<float> { 0, 1 };
            foreach (var p in points)
            {
                float t = Vector2.Dot(p - edge.a, delta) / delta.sqrMagnitude;
                if (t > Epsilon && t < 1 - Epsilon && Mathf.Abs(Cross(delta, p - edge.a)) < Epsilon * delta.magnitude)
                    cuts.Add(t);
            }
            cuts.Sort();
            for (int i = 1; i < cuts.Count; i++)
            {
                var a = Vector2.Lerp(edge.a, edge.b, cuts[i - 1]);
                var b = Vector2.Lerp(edge.a, edge.b, cuts[i]);
                if ((b - a).sqrMagnitude < Epsilon * Epsilon) continue;
                string ka = Key(a), kb = Key(b);
                string key = string.CompareOrdinal(ka, kb) < 0 ? ka + "/" + kb : kb + "/" + ka;
                if (boundary.ContainsKey(key)) boundary.Remove(key);
                else boundary.Add(key, new Edge(a, b));
            }
        }
        foreach (var edge in boundary.Values)
        {
            int start = vertices.Count;
            foreach (var p in new[] { new Vector3(edge.a.x, bottom, edge.a.y), new Vector3(edge.b.x, bottom, edge.b.y), new Vector3(edge.b.x, top, edge.b.y), new Vector3(edge.a.x, top, edge.a.y) })
                vertices.Add(owner.InverseTransformPoint(p));
            float width = Vector2.Distance(edge.a, edge.b);
            uv.AddRange(new[] { Vector2.zero, new Vector2(width, 0), new Vector2(width, top - bottom), new Vector2(0, top - bottom) });
            triangles.AddRange(new[] { start, start + 2, start + 1, start, start + 3, start + 2 });
        }

        var mesh = new Mesh { name = "Continuous Cook Counter Surface" };
        mesh.SetVertices(vertices); mesh.SetUVs(0, uv); mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        System.IO.Directory.CreateDirectory(Folder);
        AssetDatabase.Refresh();
        var asset = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
        if (asset) { EditorUtility.CopySerialized(mesh, asset); UnityEngine.Object.DestroyImmediate(mesh); EditorUtility.SetDirty(asset); }
        else { AssetDatabase.CreateAsset(mesh, MeshPath); asset = mesh; }
        Undo.RecordObject(counters[0].GetComponent<MeshFilter>(), "Repair counter surface");
        counters[0].GetComponent<MeshFilter>().sharedMesh = asset;
        for (int i = 0; i < counters.Length; i++)
        {
            var renderer = counters[i].GetComponent<MeshRenderer>();
            Undo.RecordObject(renderer, "Remove overlapping counter renderers");
            renderer.enabled = i == 0;
            EditorUtility.SetDirty(renderer);
        }
        EditorUtility.SetDirty(counters[0].GetComponent<MeshFilter>());
        EditorSceneManager.MarkSceneDirty(counters[0].scene);
        AssetDatabase.SaveAssets();
        if (saveScene) EditorSceneManager.SaveOpenScenes();
        Debug.Log($"Counter repaired: {pieces.Count} disjoint top polygons, {asset.triangles.Length / 3} triangles, one renderer, eight unchanged box colliders.");
    }

    static List<List<Vector2>> Subtract(List<Vector2> polygon, List<Vector2> rectangle)
    {
        var result = new List<List<Vector2>>();
        var remainder = polygon;
        for (int i = 0; i < rectangle.Count && remainder.Count >= 3; i++)
        {
            var a = rectangle[i]; var b = rectangle[(i + 1) % rectangle.Count];
            var outside = Clip(remainder, a, b, false);
            if (Area(outside) > Epsilon * Epsilon) result.Add(outside);
            remainder = Clip(remainder, a, b, true);
        }
        return result;
    }

    static List<Vector2> Clip(List<Vector2> polygon, Vector2 a, Vector2 b, bool inside)
    {
        var result = new List<Vector2>();
        if (polygon.Count == 0) return result;
        var previous = polygon[polygon.Count - 1];
        float previousDistance = Cross(b - a, previous - a);
        bool wasKept = inside ? previousDistance >= 0 : previousDistance <= 0;
        foreach (var current in polygon)
        {
            float distance = Cross(b - a, current - a);
            bool keep = inside ? distance >= 0 : distance <= 0;
            if (keep != wasKept) Append(result, Vector2.Lerp(previous, current, previousDistance / (previousDistance - distance)));
            if (keep) Append(result, current);
            previous = current; previousDistance = distance; wasKept = keep;
        }
        if (result.Count > 1 && (result[0] - result[result.Count - 1]).sqrMagnitude < Epsilon * Epsilon) result.RemoveAt(result.Count - 1);
        return result;
    }

    static void Append(List<Vector2> polygon, Vector2 p)
    {
        if (polygon.Count == 0 || (polygon[polygon.Count - 1] - p).sqrMagnitude >= Epsilon * Epsilon) polygon.Add(p);
    }

    static void AddFace(List<Vector2> polygon, float y, bool top, Transform owner, List<Vector3> vertices, List<Vector2> uv, List<int> triangles)
    {
        int start = vertices.Count;
        foreach (var p in polygon)
        {
            vertices.Add(owner.InverseTransformPoint(new Vector3(p.x, y, p.y)));
            uv.Add(new Vector2(p.x, p.y));
        }
        for (int i = 1; i < polygon.Count - 1; i++)
            triangles.AddRange(top ? new[] { start, start + i + 1, start + i } : new[] { start, start + i, start + i + 1 });
    }

    static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
    static string Key(Vector2 p) => Mathf.RoundToInt(p.x / Epsilon) + "," + Mathf.RoundToInt(p.y / Epsilon);
    static float Area(List<Vector2> polygon)
    {
        float area = 0;
        for (int i = 0; i < polygon.Count; i++) area += Cross(polygon[i], polygon[(i + 1) % polygon.Count]);
        return Mathf.Abs(area) * 0.5f;
    }

    static void ValidatePartition(List<List<Vector2>> rectangles, List<List<Vector2>> pieces)
    {
        for (int i = 0; i < pieces.Count; i++)
        for (int j = 0; j < i; j++)
        {
            var overlap = pieces[i];
            for (int edge = 0; edge < pieces[j].Count; edge++) overlap = Clip(overlap, pieces[j][edge], pieces[j][(edge + 1) % pieces[j].Count], true);
            if (Area(overlap) > 0.000001f) throw new InvalidOperationException("Counter surface partition still overlaps.");
        }
        // Compare coverage of the union and partition independently on a dense grid, including the serving ledge.
        for (float x = -1; x <= 1; x += 0.013f)
        for (float z = -1.5f; z <= 0.5f; z += 0.013f)
        {
            var p = new Vector2(x, z);
            bool original = rectangles.Exists(poly => Contains(poly, p));
            bool repaired = pieces.Exists(poly => Contains(poly, p));
            if (original != repaired) throw new InvalidOperationException("Counter surface coverage changed.");
        }
    }

    static bool Contains(List<Vector2> polygon, Vector2 p)
    {
        for (int i = 0; i < polygon.Count; i++) if (Cross(polygon[(i + 1) % polygon.Count] - polygon[i], p - polygon[i]) < -0.000001f) return false;
        return polygon.Count >= 3;
    }
}
