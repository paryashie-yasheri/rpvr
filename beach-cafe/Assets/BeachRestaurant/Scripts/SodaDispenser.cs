using System.Collections.Generic;
using UnityEngine;

public sealed class SodaDispenser : MonoBehaviour
{
    public Transform spout;
    public ParticleSystem stream;
    [Min(0.001f)] public float alignmentRadius = .035f;
    [Min(0.01f)] public float maximumDrop = .25f;
    [Range(0f, 1f)] public float minimumUprightDot = .9f;
    public SodaFillable FillingCup { get; private set; }
    private readonly HashSet<SodaFillable> contacts = new HashSet<SodaFillable>();
    private readonly List<SodaFillable> removed = new List<SodaFillable>();
    private readonly ParticleSystem.Particle[] particles = new ParticleSystem.Particle[128];

    public bool CanFill(SodaFillable cup)
    {
        if (!isActiveAndEnabled || !spout || !cup || !cup.isActiveAndEnabled) return false;
        var assembly = cup.GetComponent<SodaCupAssembly>();
        if (!assembly || assembly.IsClosed || !assembly.lidAnchor) return false;
        if (Vector3.Dot(cup.transform.up, Vector3.up) < minimumUprightDot) return false;
        var offset = spout.position - assembly.lidAnchor.position;
        return offset.y > .005f && offset.y <= maximumDrop &&
               new Vector2(offset.x, offset.z).sqrMagnitude <= alignmentRadius * alignmentRadius;
    }

    private void Update()
    {
        SodaFillable target = null;
        foreach (var cup in FindObjectsByType<SodaFillable>())
            if (CanFill(cup) && (!target || cup.transform.position.y > target.transform.position.y)) target = cup;
        removed.Clear();
        foreach (var cup in contacts)
            if (cup != target) removed.Add(cup);
        foreach (var cup in removed)
        {
            contacts.Remove(cup);
            if (cup) cup.ExitDispenser(this);
        }
        if (target)
        {
            contacts.Add(target);
            target.EnterDispenser(this);
        }
        FillingCup = target && !target.IsReady ? target : null;
        if (!stream) return;
        if (!FillingCup)
        {
            StopStream();
            return;
        }
        var surface = FillingCup.transform.TransformPoint(Vector3.up * FillingCup.SurfaceHeight);
        stream.gameObject.SetActive(true);
        stream.transform.SetPositionAndRotation(spout.position, Quaternion.LookRotation(Vector3.down));
        stream.transform.localScale = Vector3.one;
        var main = stream.main;
        float drop = Mathf.Max(.001f, spout.position.y - surface.y);
        float speed = main.startSpeed.constant;
        float gravity = Mathf.Max(.01f, -Physics.gravity.y * main.gravityModifier.constant);
        main.startLifetime = (Mathf.Sqrt(speed * speed + 2f * gravity * drop) - speed) / gravity;
        if (!stream.isPlaying) stream.Play();
        int count = stream.GetParticles(particles);
        for (int index = 0; index < count; index++)
            if (particles[index].position.y <= surface.y) particles[index].remainingLifetime = 0;
        stream.SetParticles(particles, count);
    }

    private void StopStream()
    {
        if (!stream) return;
        stream.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        stream.gameObject.SetActive(false);
    }

    private void OnDisable()
    {
        foreach (var cup in contacts)
            if (cup) cup.ExitDispenser(this);
        contacts.Clear();
        FillingCup = null;
        StopStream();
    }
}
