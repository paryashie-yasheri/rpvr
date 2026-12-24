using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public sealed class SodaCupAssembly : MonoBehaviour
{
    public Transform lidAnchor;
    public Transform fillAnchor;
    [Min(0.01f)] public float snapDistance = 0.12f;
    public bool IsClosed => attachedLid;
    internal bool IsSealing => assembling;
    public SodaCupLid AttachedLid => attachedLid;
    public GameObject PreviewObject => preview;
    public bool CanAcceptLid
    {
        get
        {
            var fillable = GetComponent<SodaFillable>();
            return !IsClosed && !IsSealing && (!fillable || fillable.IsReady);
        }
    }

    private SodaCupLid attachedLid;
    private SodaCupLid candidate;
    private XRGrabInteractable candidateGrab;
    private GameObject preview;
    private Material previewMaterial;
    private bool assembling;

    private void Update()
    {
        if (assembling || !CanAcceptLid || !lidAnchor)
        {
            ClearPreview();
            return;
        }
        if (candidate && candidateGrab && !candidateGrab.isSelected)
        {
            var released = candidate;
            bool inRange = InRange(released);
            ClearPreview();
            if (inRange && !released.Assembly) StartCoroutine(Attach(released));
            return;
        }
        SodaCupLid best = null;
        float bestDistance = float.PositiveInfinity;
        foreach (var lid in FindObjectsByType<SodaCupLid>())
        {
            if (lid.Assembly || !InRange(lid)) continue;
            var grab = lid.GetComponent<XRGrabInteractable>();
            if (!grab || !grab.isSelected) continue;
            float distance = Vector3.Distance(lid.transform.position, lidAnchor.position);
            if (distance < bestDistance) { best = lid; bestDistance = distance; }
        }
        if (candidate != best)
        {
            ClearPreview();
            if (best) CreatePreview(best);
        }
        if (preview) preview.transform.SetPositionAndRotation(lidAnchor.position, lidAnchor.rotation);
    }

    private bool InRange(SodaCupLid lid) => Vector3.Distance(lid.transform.position, lidAnchor.position) <= snapDistance;

    private void CreatePreview(SodaCupLid lid)
    {
        candidate = lid;
        candidateGrab = lid.GetComponent<XRGrabInteractable>();
        if (!previewMaterial)
        {
            previewMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            previewMaterial.SetFloat("_Surface", 1f);
            previewMaterial.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            previewMaterial.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            previewMaterial.SetInt("_ZWrite", 0);
            previewMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            previewMaterial.renderQueue = (int)RenderQueue.Transparent;
            previewMaterial.SetColor("_BaseColor", new Color(1f, 1f, 1f, 0.5f));
        }
        preview = new GameObject("Lid snap preview");
        foreach (var source in lid.GetComponentsInChildren<MeshFilter>())
        {
            var sourceRenderer = source.GetComponent<MeshRenderer>();
            if (!sourceRenderer || !sourceRenderer.enabled || !source.sharedMesh || source.GetComponent<OutlineGeometry>()) continue;
            var visual = new GameObject(source.name + " preview");
            visual.transform.SetParent(preview.transform, false);
            visual.transform.localPosition = lid.transform.InverseTransformPoint(source.transform.position);
            visual.transform.localRotation = Quaternion.Inverse(lid.transform.rotation) * source.transform.rotation;
            visual.transform.localScale = source.transform.lossyScale;
            visual.AddComponent<MeshFilter>().sharedMesh = source.sharedMesh;
            var renderer = visual.AddComponent<MeshRenderer>();
            var materials = new Material[sourceRenderer.sharedMaterials.Length];
            for (int index = 0; index < materials.Length; index++) materials[index] = previewMaterial;
            renderer.sharedMaterials = materials;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }
    }

    private IEnumerator Attach(SodaCupLid lid)
    {
        assembling = true;
        lid.Assembly = this;
        var lidGrab = lid.GetComponent<XRGrabInteractable>();
        var lidBody = lid.GetComponent<Rigidbody>();
        float mass = lidBody.mass;
        lidGrab.enabled = false;
        lidBody.isKinematic = true;
        lidBody.detectCollisions = false;
        Destroy(lidGrab);
        yield return null;
        Destroy(lidBody);
        yield return null;
        lid.transform.SetParent(transform, true);
        lid.transform.SetPositionAndRotation(lidAnchor.position, lidAnchor.rotation);
        var grab = GetComponent<XRGrabInteractable>();
        grab.enabled = false;
        grab.colliders.Clear();
        foreach (var shape in GetComponentsInChildren<Collider>())
            if (!shape.isTrigger) grab.colliders.Add(shape);
        GetComponent<Rigidbody>().mass += mass;
        grab.enabled = true;
        attachedLid = lid;
        assembling = false;
    }

    private void ClearPreview()
    {
        if (preview) Destroy(preview);
        preview = null;
        candidate = null;
        candidateGrab = null;
    }

    private void OnDisable() => ClearPreview();

    private void OnDestroy()
    {
        ClearPreview();
        if (previewMaterial) Destroy(previewMaterial);
    }
}
