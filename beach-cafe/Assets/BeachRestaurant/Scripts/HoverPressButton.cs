using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

[RequireComponent(typeof(XRSimpleInteractable))]
[RequireComponent(typeof(InteractableOutline))]
public sealed class HoverPressButton : MonoBehaviour, IXRSelectFilter
{
    [Tooltip("Invoked in order, once for each press. Configure actions in the Inspector.")]
    public List<UnityEvent> onPressed = new List<UnityEvent> { new UnityEvent() };
    public Transform pressVisual;
    [Min(0f)] public float pressDepth = 0.004f;
    [Min(0.01f)] public float pressDuration = 0.16f;

    public XRSimpleInteractable Interaction { get; private set; }
    public bool IsHighlighted => outline && outline.IsHighlighted;
    public bool canProcess => isActiveAndEnabled;
    public event Action Pressed;

    private InteractableOutline outline;
    private CafeMenuController menu;
    private Vector3 visualRestPosition;
    private float visualDepression;
    private bool isHeld;
    private bool initialized;

    private void Awake()
    {
        menu = FindAnyObjectByType<CafeMenuController>();
        Interaction = GetComponent<XRSimpleInteractable>();
        outline = GetComponent<InteractableOutline>();
        if (pressVisual) visualRestPosition = pressVisual.localPosition;
        initialized = true;
    }

    private void OnEnable()
    {
        Interaction.selectEntered.AddListener(OnSelectEntered);
        Interaction.selectExited.AddListener(OnSelectExited);
        Interaction.selectFilters.Add(this);
    }

    public bool Process(IXRSelectInteractor interactor, IXRSelectInteractable interactable)
    {
        if (CafeMenuController.GameplayInputBlocked || !(interactor is XRBaseInputInteractor)) return false;
        foreach (var selected in interactor.interactablesSelected)
            if (!ReferenceEquals(selected, Interaction)) return false;
        return true;
    }

    private void OnSelectEntered(SelectEnterEventArgs args)
    {
        Debug.Log($"Button '{name}' selected by {args.interactorObject.transform.name}.", this);
        Press();
    }

    private void OnSelectExited(SelectExitEventArgs args) => Release();

    public void Press()
    {
        if (!isActiveAndEnabled || CafeMenuController.GameplayInputBlocked || isHeld) return;
        isHeld = true;
        menu?.PlayButtonSound(true);
        Pressed?.Invoke();
        foreach (var action in onPressed) action?.Invoke();
    }

    public void Release()
    {
        if (!isHeld) return;
        isHeld = false;
        menu?.PlayButtonSound(false);
    }

    private void Update()
    {
        float duration = Mathf.Max(0.01f, pressDuration);
        float direction = isHeld ? 1f : 0f;
        visualDepression = Mathf.MoveTowards(visualDepression, direction, Time.unscaledDeltaTime / duration);
        if (pressVisual)
        {
            Vector3 offset = pressVisual.parent.InverseTransformVector(-transform.up * pressDepth * visualDepression);
            pressVisual.localPosition = visualRestPosition + offset;
        }
    }

    private void OnDisable()
    {
        isHeld = false;
        visualDepression = 0f;
        if (initialized && pressVisual) pressVisual.localPosition = visualRestPosition;
        if (!Interaction) return;
        Interaction.selectEntered.RemoveListener(OnSelectEntered);
        Interaction.selectExited.RemoveListener(OnSelectExited);
        Interaction.selectFilters.Remove(this);
    }
}
