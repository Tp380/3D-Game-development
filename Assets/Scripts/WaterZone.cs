using System.Collections.Generic;
using UnityEngine;

public class WaterZone : MonoBehaviour
{
    [Range(0.2f, 1f)]
    public float waterSpeedMultiplier = 0.6f;

    [Header("Water Particle Effects")]
    public bool enableWaterVFX = true;
    public int entrySplashCount = 55;
    public float maxWheelTrailRate = 65f;
    public Color waterTint = new Color(0.82f, 0.94f, 1f, 0.85f);
    public Material customParticleMaterial;

    private class CarWaterState
    {
        public int overlapCount;
        public Vector3 lastPosition;
        public CarController player;
        public AICarController aiCar;
        public List<WheelTrail> wheelTrails;
    }

    private struct WheelTrail
    {
        public ParticleSystem system;
        public float weight;
    }

    private readonly Dictionary<Transform, CarWaterState> activeCars = new Dictionary<Transform, CarWaterState>();
    private readonly List<Transform> staleKeys = new List<Transform>();

    private Material runtimeMaterial;
    private Texture2D runtimeTexture;

    private void OnTriggerEnter(Collider other)
    {
        CarController player = other.GetComponentInParent<CarController>();
        AICarController aiCar = player == null ? other.GetComponentInParent<AICarController>() : null;

        if (player == null && aiCar == null)
            return;

        Transform carRoot = player != null ? player.transform : aiCar.transform;

        if (!activeCars.TryGetValue(carRoot, out CarWaterState state))
        {
            state = new CarWaterState
            {
                overlapCount = 0,
                lastPosition = carRoot.position,
                player = player,
                aiCar = aiCar
            };
            activeCars[carRoot] = state;
        }

        state.overlapCount++;

        if (player != null)
            player.speedMultiplier = waterSpeedMultiplier;
        if (aiCar != null)
            aiCar.speedMultiplier = waterSpeedMultiplier;

        if (state.overlapCount == 1 && enableWaterVFX)
        {
            state.lastPosition = carRoot.position;
            SpawnEntrySplash(carRoot.position + Vector3.up * 0.2f);
            EnsureWheelTrails(carRoot, state);
            StartWheelTrails(state);
        }
    }

    private void Update()
    {
        if (!enableWaterVFX || activeCars.Count == 0)
            return;

        float dt = Time.deltaTime;
        if (dt <= 0.0001f)
            return;

        staleKeys.Clear();

        foreach (KeyValuePair<Transform, CarWaterState> kvp in activeCars)
        {
            Transform carRoot = kvp.Key;
            CarWaterState state = kvp.Value;

            if (carRoot == null)
            {
                staleKeys.Add(carRoot);
                continue;
            }

            if (state.overlapCount <= 0 || state.wheelTrails == null)
                continue;

            Vector3 delta = carRoot.position - state.lastPosition;
            delta.y = 0f;
            float speed = delta.magnitude / dt;
            state.lastPosition = carRoot.position;

            float referenceMaxSpeed = state.player != null
                ? Mathf.Max(1f, state.player.maxSpeed * waterSpeedMultiplier)
                : (state.aiCar != null ? Mathf.Max(1f, state.aiCar.maxSpeed * waterSpeedMultiplier) : 25f);

            float speedFactor = speed < 0.8f ? 0f : Mathf.Clamp01(speed / referenceMaxSpeed);

            for (int i = 0; i < state.wheelTrails.Count; i++)
            {
                WheelTrail trail = state.wheelTrails[i];
                if (trail.system == null)
                    continue;

                var emission = trail.system.emission;
                emission.rateOverTime = maxWheelTrailRate * trail.weight * speedFactor;
            }
        }

        for (int i = 0; i < staleKeys.Count; i++)
            activeCars.Remove(staleKeys[i]);
    }

    private void OnTriggerExit(Collider other)
    {
        CarController player = other.GetComponentInParent<CarController>();
        AICarController aiCar = player == null ? other.GetComponentInParent<AICarController>() : null;

        if (player == null && aiCar == null)
            return;

        Transform carRoot = player != null ? player.transform : aiCar.transform;
        if (!activeCars.TryGetValue(carRoot, out CarWaterState state))
            return;

        state.overlapCount = Mathf.Max(0, state.overlapCount - 1);

        if (state.overlapCount == 0)
        {
            if (state.player != null)
                state.player.speedMultiplier = 1f;
            if (state.aiCar != null)
                state.aiCar.speedMultiplier = 1f;

            StopWheelTrails(state);
        }
    }

    private void SpawnEntrySplash(Vector3 worldPosition)
    {
        GameObject splashObj = new GameObject("WaterEntrySplash");
        splashObj.transform.position = worldPosition;

        ParticleSystem ps = splashObj.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.duration = 1f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.95f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(4f, 9f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.65f);
        main.startColor = waterTint;
        main.gravityModifier = 1.8f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = Mathf.Max(entrySplashCount, 64);

        var emission = ps.emission;
        emission.enabled = true;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[]
        {
            new ParticleSystem.Burst(0f, (short)Mathf.Max(1, entrySplashCount))
        });

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Hemisphere;
        shape.radius = 1.4f;
        shape.rotation = new Vector3(-90f, 0f, 0f);

        ConfigureSizeAndColorFade(ps);
        ConfigureRenderer(ps);

        ps.Play();
        Destroy(splashObj, 1.6f);
    }

    private void EnsureWheelTrails(Transform carRoot, CarWaterState state)
    {
        if (state.wheelTrails != null)
            return;

        state.wheelTrails = new List<WheelTrail>(4);

        Transform fl = null, fr = null, rl = null, rr = null;
        if (state.player != null)
        {
            fl = state.player.frontLeftWheel;
            fr = state.player.frontRightWheel;
            rl = state.player.rearLeftWheel;
            rr = state.player.rearRightWheel;
        }
        else
        {
            WheelAnimation wheelAnim = carRoot.GetComponent<WheelAnimation>();
            if (wheelAnim != null && wheelAnim.wheelMeshes != null && wheelAnim.wheelMeshes.Length >= 4)
            {
                fl = wheelAnim.wheelMeshes[0];
                fr = wheelAnim.wheelMeshes[1];
                rl = wheelAnim.wheelMeshes[2];
                rr = wheelAnim.wheelMeshes[3];
            }
        }

        AddWheelTrail(carRoot, state.wheelTrails, "WaterTrail_FL", fl, new Vector3(-0.85f, 0.2f, 1.35f), 0.6f);
        AddWheelTrail(carRoot, state.wheelTrails, "WaterTrail_FR", fr, new Vector3(0.85f, 0.2f, 1.35f), 0.6f);
        AddWheelTrail(carRoot, state.wheelTrails, "WaterTrail_RL", rl, new Vector3(-0.85f, 0.2f, -1.35f), 1.0f);
        AddWheelTrail(carRoot, state.wheelTrails, "WaterTrail_RR", rr, new Vector3(0.85f, 0.2f, -1.35f), 1.0f);
    }

    private void AddWheelTrail(Transform carRoot, List<WheelTrail> list, string name, Transform wheelAnchor, Vector3 fallbackLocalPos, float weight)
    {
        Transform existing = carRoot.Find(name);
        ParticleSystem ps;

        if (existing != null)
        {
            ps = existing.GetComponent<ParticleSystem>();
            if (ps != null)
            {
                list.Add(new WheelTrail { system = ps, weight = weight });
                return;
            }
        }

        GameObject trailObj = new GameObject(name);
        trailObj.transform.SetParent(carRoot, false);

        if (wheelAnchor != null)
        {
            Vector3 localPos = carRoot.InverseTransformPoint(wheelAnchor.position);
            localPos.y = Mathf.Max(0.15f, localPos.y - 0.15f);
            trailObj.transform.localPosition = localPos;
        }
        else
        {
            trailObj.transform.localPosition = fallbackLocalPos;
        }

        // Point local +Z backward and slightly upward so the cone sprays behind the spinning wheel
        trailObj.transform.localRotation = Quaternion.Euler(-22f, 180f, 0f);

        ps = trailObj.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.duration = 1f;
        main.loop = true;
        main.playOnAwake = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.65f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(3.5f, 7f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.2f, 0.45f);
        main.startColor = waterTint;
        main.gravityModifier = 1.6f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 200;

        var emission = ps.emission;
        emission.enabled = true;
        emission.rateOverTime = 0f;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 22f;
        shape.radius = 0.22f;

        ConfigureSizeAndColorFade(ps);
        ConfigureRenderer(ps);

        list.Add(new WheelTrail { system = ps, weight = weight });
    }

    private void StartWheelTrails(CarWaterState state)
    {
        if (state.wheelTrails == null)
            return;

        for (int i = 0; i < state.wheelTrails.Count; i++)
        {
            ParticleSystem ps = state.wheelTrails[i].system;
            if (ps != null && !ps.isPlaying)
                ps.Play();
        }
    }

    private void StopWheelTrails(CarWaterState state)
    {
        if (state.wheelTrails == null)
            return;

        for (int i = 0; i < state.wheelTrails.Count; i++)
        {
            ParticleSystem ps = state.wheelTrails[i].system;
            if (ps != null)
            {
                var emission = ps.emission;
                emission.rateOverTime = 0f;
                ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }
    }

    private void ConfigureSizeAndColorFade(ParticleSystem ps)
    {
        var colorOverLifetime = ps.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient grad = new Gradient();
        grad.SetKeys(
            new[]
            {
                new GradientColorKey(Color.white, 0f),
                new GradientColorKey(new Color(0.85f, 0.96f, 1f), 1f)
            },
            new[]
            {
                new GradientAlphaKey(0.95f, 0f),
                new GradientAlphaKey(0.65f, 0.45f),
                new GradientAlphaKey(0f, 1f)
            }
        );
        colorOverLifetime.color = new ParticleSystem.MinMaxGradient(grad);

        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        AnimationCurve curve = new AnimationCurve(
            new Keyframe(0f, 0.6f),
            new Keyframe(0.25f, 1f),
            new Keyframe(1f, 0.2f)
        );
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, curve);
    }

    private void ConfigureRenderer(ParticleSystem ps)
    {
        ParticleSystemRenderer renderer = ps.GetComponent<ParticleSystemRenderer>();
        if (renderer == null)
            return;

        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.sharedMaterial = GetParticleMaterial();
    }

    private Material GetParticleMaterial()
    {
        if (customParticleMaterial != null)
            return customParticleMaterial;

        if (runtimeMaterial != null)
            return runtimeMaterial;

        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null)
            shader = Shader.Find("Sprites/Default");

        runtimeTexture = CreateDropletTexture(64);
        runtimeMaterial = new Material(shader)
        {
            name = "WaterZone_ParticleMat"
        };

        if (runtimeMaterial.HasProperty("_BaseMap"))
            runtimeMaterial.SetTexture("_BaseMap", runtimeTexture);
        if (runtimeMaterial.HasProperty("_MainTex"))
            runtimeMaterial.SetTexture("_MainTex", runtimeTexture);
        if (runtimeMaterial.HasProperty("_BaseColor"))
            runtimeMaterial.SetColor("_BaseColor", Color.white);
        if (runtimeMaterial.HasProperty("_Color"))
            runtimeMaterial.SetColor("_Color", Color.white);

        // Configure URP Particles/Unlit for alpha-blended transparency
        if (runtimeMaterial.HasProperty("_Surface"))
        {
            runtimeMaterial.SetFloat("_Surface", 1f);
            runtimeMaterial.SetFloat("_Blend", 0f);
            runtimeMaterial.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            runtimeMaterial.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            runtimeMaterial.SetFloat("_ZWrite", 0f);
            runtimeMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            runtimeMaterial.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        }

        return runtimeMaterial;
    }

    private static Texture2D CreateDropletTexture(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };

        float half = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = Mathf.Clamp01(1f - dist);
                alpha = alpha * alpha;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        tex.Apply();
        return tex;
    }

    private void OnDestroy()
    {
        if (runtimeMaterial != null)
        {
            Destroy(runtimeMaterial);
            runtimeMaterial = null;
        }
        if (runtimeTexture != null)
        {
            Destroy(runtimeTexture);
            runtimeTexture = null;
        }
    }
}
