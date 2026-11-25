using System;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(SodaCupAssembly))]
public sealed class SodaFillable : MonoBehaviour, IPreparationProgress
{
    [Min(0.01f)] public float secondsToFill = 5f;
    [Range(0f, 1f)] public float fillProgress;
    public Transform liquidSurface;
    public float bottomHeight = .004f;
    public float fullHeight = .169f;
    public float bottomRadius = .041f;
    public float fullRadius = .056f;
    public float Progress => fillProgress;
    public float ReadyStart => 1f;
    public bool IsPreparing => dispensers.Count > 0 && assembly && !assembly.IsClosed;
    public bool IsReady => fillProgress >= 1f;
    public bool IsOvercooked => false;
    public string ActivityLabel => "FILLING";
    public string ReadyLabel => "FULL";
    public string OverdoneLabel => "FULL";
    public float SurfaceHeight => Mathf.Lerp(bottomHeight, fullHeight, Mathf.Clamp01(fillProgress));
    public event Action<float> ProgressChanged;
    public event Action Ready;

    private SodaCupAssembly assembly;
    private readonly HashSet<SodaDispenser> dispensers = new HashSet<SodaDispenser>();

    private void Awake()
    {
        assembly = GetComponent<SodaCupAssembly>();
        RefreshLiquid();
    }

    internal void EnterDispenser(SodaDispenser dispenser) => dispensers.Add(dispenser);
    internal void ExitDispenser(SodaDispenser dispenser) => dispensers.Remove(dispenser);

    private void Update()
    {
        dispensers.RemoveWhere(dispenser => !dispenser || !dispenser.CanFill(this));
        if (IsPreparing && !IsReady && secondsToFill > 0f)
        {
            float previous = fillProgress;
            fillProgress = Mathf.Clamp01(fillProgress + Time.deltaTime / secondsToFill);
            ProgressChanged?.Invoke(fillProgress);
            if (previous < 1f && IsReady) Ready?.Invoke();
        }
        RefreshLiquid();
    }

    private void RefreshLiquid()
    {
        if (!liquidSurface) return;
        liquidSurface.gameObject.SetActive(fillProgress > 0f);
        liquidSurface.localPosition = Vector3.up * SurfaceHeight;
        float diameter = 2f * Mathf.Lerp(bottomRadius, fullRadius, Mathf.Clamp01(fillProgress));
        liquidSurface.localScale = new Vector3(diameter, .001f, diameter);
    }

    private void OnDisable() => dispensers.Clear();
}
