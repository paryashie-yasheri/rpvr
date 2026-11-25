using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>Fixed-view Editor A/B measurement. Results include Editor overhead, never phone FPS.</summary>
public static class CafePerformanceProbe
{
    [Serializable] public sealed class Sample
    {
        public string label, gpu, resolution;
        public int frames;
        public double meanFrameMs, p95FrameMs, meanMainThreadMs, meanDrawCalls, meanSetPass, meanTriangles;
        public int validCpuSamples;
        public long editorAllocatedBytes;
    }

    static readonly List<double> Times = new List<double>(360);
    static readonly FrameTiming[] Timing = new FrameTiming[1];
    static Sample sample;
    static int lastFrame, warmup;
    static double previous;
    static string output;
    static Camera camera;
    static Vector3 cameraPosition;
    static Quaternion cameraRotation;
    static UnityEngine.InputSystem.XR.TrackedPoseDriver tracking;
    static bool trackingEnabled;

    public static string Start(string label)
    {
        if (!EditorApplication.isPlaying) throw new InvalidOperationException("Enter Play Mode first.");
        if (sample != null) throw new InvalidOperationException("Probe already running.");
        camera = Camera.main;
        cameraPosition = camera.transform.position;
        cameraRotation = camera.transform.rotation;
        tracking = camera.GetComponent<UnityEngine.InputSystem.XR.TrackedPoseDriver>();
        trackingEnabled = tracking && tracking.enabled;
        if (tracking) tracking.enabled = false;
        camera.transform.SetPositionAndRotation(new Vector3(0, 1.6f, -0.45f), Quaternion.Euler(18, 0, 0));
        sample = new Sample { label = label, gpu = SystemInfo.graphicsDeviceName, resolution = Screen.width + "x" + Screen.height };
        Times.Clear();
        lastFrame = -1;
        warmup = 90;
        previous = EditorApplication.timeSinceStartup;
        output = Path.GetFullPath(Path.Combine(Application.dataPath, "../.utmp/performance-" + label + ".json"));
        EditorApplication.update += Tick;
        EditorApplication.update += EditorApplication.QueuePlayerLoopUpdate;
        EditorApplication.update += UnityEditorInternal.InternalEditorUtility.RepaintAllViews;
        EditorApplication.playModeStateChanged += OnPlayState;
        return output;
    }

    public static string Status() => sample == null ? "Idle; last output: " + output : sample.label + ": " + sample.frames + "/360 frames (warmup " + Math.Max(0, warmup) + ")";

    static void Tick()
    {
        if (Time.frameCount == lastFrame) return;
        lastFrame = Time.frameCount;
        double now = EditorApplication.timeSinceStartup;
        double delta = (now - previous) * 1000;
        previous = now;
        FrameTimingManager.CaptureFrameTimings();
        if (warmup-- > 0) return;
        Times.Add(delta);
        sample.frames++;
        sample.meanFrameMs += delta;
        sample.meanDrawCalls += UnityStats.drawCalls;
        sample.meanSetPass += UnityStats.setPassCalls;
        sample.meanTriangles += UnityStats.triangles;
        if (FrameTimingManager.GetLatestTimings(1, Timing) > 0 && Timing[0].cpuMainThreadFrameTime > 0)
        {
            sample.meanMainThreadMs += Timing[0].cpuMainThreadFrameTime;
            sample.validCpuSamples++;
        }
        if (sample.frames < 360) return;
        Times.Sort();
        sample.meanFrameMs /= sample.frames;
        sample.p95FrameMs = Times[(int)Math.Ceiling(Times.Count * 0.95) - 1];
        sample.meanDrawCalls /= sample.frames;
        sample.meanSetPass /= sample.frames;
        sample.meanTriangles /= sample.frames;
        if (sample.validCpuSamples > 0) sample.meanMainThreadMs /= sample.validCpuSamples;
        sample.editorAllocatedBytes = UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong();
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        File.WriteAllText(output, JsonUtility.ToJson(sample, true));
        Debug.Log("Cafe performance probe complete: " + output);
        Stop();
    }

    static void OnPlayState(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.ExitingPlayMode) Stop();
    }

    static void Stop()
    {
        EditorApplication.update -= Tick;
        EditorApplication.update -= EditorApplication.QueuePlayerLoopUpdate;
        EditorApplication.update -= UnityEditorInternal.InternalEditorUtility.RepaintAllViews;
        EditorApplication.playModeStateChanged -= OnPlayState;
        if (camera) camera.transform.SetPositionAndRotation(cameraPosition, cameraRotation);
        if (tracking) tracking.enabled = trackingEnabled;
        sample = null;
    }
}
