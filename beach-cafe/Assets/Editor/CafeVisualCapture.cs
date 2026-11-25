using System.IO;
using UnityEditor;
using UnityEngine;

public static class CafeVisualCapture
{
    public static string Capture(string label, bool overview = true)
    {
        if (EditorApplication.isPlaying) throw new System.InvalidOperationException("Stop Play Mode before taking comparison images.");
        var camera = Camera.main;
        var position = camera.transform.position;
        var rotation = camera.transform.rotation;
        var target = camera.targetTexture;
        var active = RenderTexture.active;
        var output = new RenderTexture(1280, 720, 24);
        var pixels = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        string path = Path.GetFullPath(Path.Combine(Application.dataPath, "../.utmp/" + label + ".png"));
        try
        {
            if (overview)
            {
                camera.transform.position = new Vector3(3.5f, 2.35f, -4.5f);
                camera.transform.LookAt(new Vector3(0, 1.1f, 0));
            }
            else camera.transform.SetPositionAndRotation(new Vector3(0, 1.6f, -0.45f), Quaternion.Euler(24, 60, 0));
            camera.targetTexture = output;
            camera.Render();
            RenderTexture.active = output;
            pixels.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            pixels.Apply();
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, pixels.EncodeToPNG());
        }
        finally
        {
            camera.targetTexture = target;
            camera.transform.SetPositionAndRotation(position, rotation);
            RenderTexture.active = active;
            Object.DestroyImmediate(output);
            Object.DestroyImmediate(pixels);
        }
        return path;
    }
}
