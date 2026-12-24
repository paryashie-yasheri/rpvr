using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SodaFillingSceneSetup
{
    private const string MaterialPath = "Assets/BeachRestaurant/Materials/BR_SodaLiquid.mat";

    [MenuItem("Beach Restaurant/Setup Soda Filling")]
    public static void Setup()
    {
        if (Application.isPlaying) throw new System.InvalidOperationException("Stop Play Mode first.");
        var cup = GameObject.Find("Cup");
        if (!cup || !cup.GetComponent<SodaCupAssembly>())
            throw new System.InvalidOperationException("Run the separate cup and lid setup first.");
        ConfigureCup(cup);
        ConfigureDispenser();
        CounterModelsSetup.SavePrefab(cup, "Assets/BeachRestaurant/Models/SodaCup/Soda Cup.prefab");
        var lid = GameObject.Find("Cup Lid");
        if (lid)
        {
            SodaCupPartsSetup.ConfigureLidCollider(lid);
            CounterModelsSetup.SavePrefab(lid, "Assets/BeachRestaurant/Models/SodaCup/Soda Cup Lid.prefab");
        }
        EditorSceneManager.MarkSceneDirty(cup.scene);
        EditorSceneManager.SaveOpenScenes();
        AssetDatabase.SaveAssets();
    }

    public static void ConfigureCup(GameObject cup)
    {
        SodaCupPartsSetup.ConfigureCupCollider(cup);
        var fillable = cup.GetComponent<SodaFillable>();
        if (!fillable) fillable = cup.AddComponent<SodaFillable>();
        var liquid = cup.transform.Find("Soda Surface");
        if (!liquid)
        {
            var surface = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            surface.name = "Soda Surface";
            surface.transform.SetParent(cup.transform, false);
            Object.DestroyImmediate(surface.GetComponent<Collider>());
            liquid = surface.transform;
        }
        liquid.GetComponent<MeshRenderer>().sharedMaterial = SodaMaterial();
        liquid.localPosition = Vector3.up * fillable.bottomHeight;
        liquid.localScale = new Vector3(fillable.bottomRadius * 2, .001f, fillable.bottomRadius * 2);
        liquid.gameObject.SetActive(fillable.fillProgress > 0);
        fillable.liquidSurface = liquid;
        var assembly = cup.GetComponent<SodaCupAssembly>();
        if (assembly.fillAnchor) fillable.fullHeight = assembly.fillAnchor.localPosition.y;
        var progress = cup.GetComponent<CookingProgressBar>();
        if (!progress) progress = cup.AddComponent<CookingProgressBar>();
        progress.worldOffset = new Vector3(0, .26f, .08f);
        EditorUtility.SetDirty(fillable);
        EditorUtility.SetDirty(progress);
    }

    public static void ConfigureDispenser()
    {
        var station = GameObject.Find("Drinks Station");
        var nozzle = GameObject.Find("Drink Nozzle");
        if (!station || !nozzle) throw new System.InvalidOperationException("Drinks station or nozzle is missing.");
        var body = GameObject.Find("Drink Dispenser Body");
        var face = GameObject.Find("Drink Dispenser Face");
        var counter = GameObject.Find("Cook Ring Counter 5");
        if (!body || !face || !counter) throw new System.InvalidOperationException("Drinks station layout is incomplete.");
        var position = station.transform.position;
        position.z = counter.transform.position.z - .09f;
        station.transform.position = position;
        body.transform.localPosition = Vector3.zero;
        body.transform.localScale = new Vector3(.38f, .64f, .26f);
        face.transform.localPosition = new Vector3(0, -.09f, -.1475f);
        face.transform.localScale = new Vector3(.28f, .25f, .035f);
        nozzle.transform.localPosition = new Vector3(0, -.03f, -.22f);
        nozzle.transform.localScale = new Vector3(.055f, .035f, .14f);
        foreach (var decoration in new[] { face, nozzle })
            foreach (var shape in decoration.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(shape);
        var bodyCollider = body.GetComponent<BoxCollider>();
        if (!bodyCollider) bodyCollider = body.AddComponent<BoxCollider>();
        bodyCollider.center = Vector3.zero;
        bodyCollider.size = new Vector3(.94f, 1f, .9f);
        bodyCollider.contactOffset = .002f;
        var dispenser = station.GetComponent<SodaDispenser>();
        if (!dispenser) dispenser = station.AddComponent<SodaDispenser>();
        var spout = station.transform.Find("Soda Outlet");
        if (!spout)
        {
            spout = new GameObject("Soda Outlet").transform;
            spout.SetParent(station.transform, false);
        }
        var nozzleSize = nozzle.GetComponent<Renderer>().bounds.size;
        spout.position = nozzle.transform.position - Vector3.up * (nozzleSize.y * .5f) - station.transform.forward * (nozzleSize.z * .4f);
        dispenser.spout = spout;
        var stream = station.transform.Find("Soda Stream");
        if (stream) Object.DestroyImmediate(stream.gameObject);
        var visual = new GameObject("Soda Stream");
        visual.transform.SetParent(station.transform, false);
        visual.transform.position = spout.position;
        visual.transform.rotation = Quaternion.LookRotation(Vector3.down);
        var particles = visual.AddComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = particles.main;
        main.playOnAwake = false;
        main.loop = true;
        main.duration = 1f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startSpeed = .8f;
        main.gravityModifier = 1f;
        main.startSize = new ParticleSystem.MinMaxCurve(.003f, .005f);
        main.startColor = new Color(.10f, .045f, .022f, .95f);
        main.startLifetime = .2f;
        main.maxParticles = 128;
        var emission = particles.emission;
        emission.rateOverTime = 220f;
        var shapeModule = particles.shape;
        shapeModule.enabled = true;
        shapeModule.shapeType = ParticleSystemShapeType.Cone;
        shapeModule.angle = 1f;
        shapeModule.radius = .0015f;
        var collisionModule = particles.collision;
        collisionModule.enabled = false;
        var renderer = particles.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Stretch;
        renderer.lengthScale = 1.5f;
        renderer.velocityScale = .02f;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.sharedMaterial = PourMaterial();
        visual.SetActive(false);
        dispenser.stream = particles;
        EditorUtility.SetDirty(dispenser);
    }

    private static Material PourMaterial()
    {
        const string texturePath = "Assets/BeachRestaurant/Materials/BR_SodaPourParticleTexture.asset";
        const string materialPath = "Assets/BeachRestaurant/Materials/BR_SodaPourParticles.mat";
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
        if (!texture)
        {
            const int size = 32;
            texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.name = "Soft pour droplet";
            for (int vertical = 0; vertical < size; vertical++)
                for (int horizontal = 0; horizontal < size; horizontal++)
                {
                    var point = new Vector2((horizontal + .5f) / size, (vertical + .5f) / size) * 2f - Vector2.one;
                    float alpha = Mathf.Pow(Mathf.Clamp01(1f - point.sqrMagnitude), 2f);
                    texture.SetPixel(horizontal, vertical, new Color(1f, 1f, 1f, alpha));
                }
            texture.Apply();
            AssetDatabase.CreateAsset(texture, texturePath);
        }
        var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (!material)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            AssetDatabase.CreateAsset(material, materialPath);
        }
        material.SetTexture("_BaseMap", texture);
        material.SetTexture("_MainTex", texture);
        material.SetColor("_BaseColor", Color.white);
        material.SetFloat("_Surface", 1f);
        material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        material.SetInt("_ZWrite", 0);
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        EditorUtility.SetDirty(material);
        return material;
    }

    private static Material SodaMaterial()
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (!material)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, MaterialPath);
        }
        material.SetColor("_BaseColor", new Color(.055f, .022f, .01f));
        material.SetFloat("_Smoothness", .8f);
        EditorUtility.SetDirty(material);
        return material;
    }
}
