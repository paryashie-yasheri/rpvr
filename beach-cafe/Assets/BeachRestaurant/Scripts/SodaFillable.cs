using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[RequireComponent(typeof(SodaCupAssembly), typeof(XRGrabInteractable))]
public sealed class SodaFillable : MonoBehaviour, IPreparationProgress
{
    [Min(0.01f)] public float secondsToFill = 5f;
    [Min(0.01f)] public float overflowGraceSeconds = 3f;
    [Min(0f)] public float fillProgress;
    public Transform liquidSurface;
    public float bottomHeight = .004f;
    public float fullHeight = .169f;
    public float bottomRadius = .041f;
    public float fullRadius = .056f;
    public float rimHeight = .1825f;
    public float rimRadius = .0585f;
    public float Progress => fillProgress;
    public float ReadyStart => 1f;
    public bool IsPreparing => dispensers.Count > 0 && assembly && !assembly.IsClosed;
    public bool IsReady => fillProgress >= ReadyStart && !IsOvercooked;
    public bool IsOvercooked => fillProgress >= OverflowThreshold;
    internal bool IsHeld => grab && grab.isSelected;
    private float OverflowThreshold => ReadyStart + overflowGraceSeconds / secondsToFill;
    public string ActivityLabel => "FILLING";
    public string ReadyLabel => "FULL";
    public string OverdoneLabel => "OVERFLOW";
    public float SurfaceHeight => fillProgress < ReadyStart
        ? Mathf.Lerp(bottomHeight, fullHeight, fillProgress / ReadyStart)
        : Mathf.Lerp(fullHeight, rimHeight, OverflowProgress);
    private float OverflowProgress => Mathf.InverseLerp(ReadyStart, OverflowThreshold, fillProgress);
    public event Action<float> ProgressChanged;
    public event Action Ready;

    private SodaCupAssembly assembly;
    private XRGrabInteractable grab;
    private readonly HashSet<SodaDispenser> dispensers = new HashSet<SodaDispenser>();

    private void Awake()
    {
        assembly = GetComponent<SodaCupAssembly>();
        grab = GetComponent<XRGrabInteractable>();
        RefreshLiquid();
    }

    internal void EnterDispenser(SodaDispenser dispenser) => dispensers.Add(dispenser);
    internal void ExitDispenser(SodaDispenser dispenser) => dispensers.Remove(dispenser);

    private void Update()
    {
        dispensers.RemoveWhere(dispenser => !dispenser || !dispenser.CanFill(this));
        if (IsPreparing && !IsOvercooked && secondsToFill > 0f)
        {
            float previous = fillProgress;
            fillProgress = Mathf.Min(OverflowThreshold, fillProgress + Time.deltaTime / secondsToFill);
            ProgressChanged?.Invoke(fillProgress);
            if (previous < ReadyStart && fillProgress >= ReadyStart) Ready?.Invoke();
        }
        RefreshLiquid();
    }

    private void RefreshLiquid()
    {
        if (!liquidSurface) return;
        liquidSurface.gameObject.SetActive(fillProgress > 0f);
        liquidSurface.localPosition = Vector3.up * SurfaceHeight;
        float radius = fillProgress < ReadyStart
            ? Mathf.Lerp(bottomRadius, fullRadius, fillProgress / ReadyStart)
            : Mathf.Lerp(fullRadius, rimRadius, OverflowProgress);
        float diameter = 2f * radius;
        liquidSurface.localScale = new Vector3(diameter, .001f, diameter);
    }

    private void OnDisable() => dispensers.Clear();
}
