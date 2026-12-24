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

    private ParticleSystem overflowSplash;

    public bool CanFill(SodaFillable cup)
    {
        if (!isActiveAndEnabled || !spout || !cup || !cup.isActiveAndEnabled || !cup.IsHeld) return false;
        var assembly = cup.GetComponent<SodaCupAssembly>();
        if (!assembly || assembly.IsClosed || assembly.IsSealing || !assembly.lidAnchor) return false;
        if (Vector3.Dot(cup.transform.up, Vector3.up) < minimumUprightDot) return false;
        var offset = spout.position - assembly.lidAnchor.position;
        return offset.y > .005f && offset.y <= maximumDrop &&
               new Vector2(offset.x, offset.z).sqrMagnitude <= alignmentRadius * alignmentRadius;
    }

    private void LateUpdate()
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
        FillingCup = target;
        UpdateOverflowSplash();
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

    private void UpdateOverflowSplash()
    {
        if (!stream || !FillingCup || !FillingCup.IsOvercooked)
        {
            if (overflowSplash && overflowSplash.isEmitting)
                overflowSplash.Stop(false, ParticleSystemStopBehavior.StopEmitting);
            return;
        }

        if (!overflowSplash)
        {
            overflowSplash = Instantiate(stream, transform);
            overflowSplash.name = "Soda Overflow Splash";
            overflowSplash.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = overflowSplash.main;
            main.startSize = new ParticleSystem.MinMaxCurve(.007f, .013f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.55f, 1.15f);
            main.startLifetime = new ParticleSystem.MinMaxCurve(.2f, .38f);
            var emission = overflowSplash.emission;
            emission.rateOverTime = 65f;
            var shape = overflowSplash.shape;
            shape.angle = 70f;
            shape.radius = .025f;
        }

        var surface = FillingCup.transform.TransformPoint(Vector3.up * FillingCup.SurfaceHeight);
        overflowSplash.transform.SetPositionAndRotation(surface, Quaternion.LookRotation(Vector3.up, Vector3.forward));
        overflowSplash.gameObject.SetActive(true);
        if (!overflowSplash.isEmitting) overflowSplash.Play(false);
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
        if (overflowSplash) overflowSplash.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
    }
}
