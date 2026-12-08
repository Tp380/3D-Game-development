using UnityEngine;

public class CarEngineAudio : MonoBehaviour
{
    [Header("Engine Audio Settings")]
    public AudioClip customEngineClip;
    public bool isPlayer = true;
    public float minPitch = 0.68f;
    public float maxPitch = 1.42f;
    public float minVolume = 0.30f;
    public float maxVolume = 0.58f;
    public float pitchSmoothSpeed = 5f;
    public int gearCount = 4;
    public float gearLengthGrowth = 1.35f;
    [Range(0.5f, 1f)] public float topGearMaxRpm = 0.78f;

    private AudioSource audioSource;
    private CarController playerCar;
    private AICarController aiCar;
    private float aiPitchOffset;
    private bool initialized;

    private static AudioClip sharedEngineClip;

    void Awake()
    {
        playerCar = GetComponent<CarController>();
        aiCar = GetComponent<AICarController>();
    }

    void Start()
    {
        if (!initialized)
            Configure(playerCar != null);
    }

    public void Configure(bool playerMode)
    {
        isPlayer = playerMode;

        if (playerCar == null) playerCar = GetComponent<CarController>();
        if (aiCar == null) aiCar = GetComponent<AICarController>();

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();

        audioSource.clip = customEngineClip != null ? customEngineClip : GetOrCreateEngineClip();
        audioSource.loop = true;
        audioSource.playOnAwake = false;

        if (isPlayer)
        {
            audioSource.spatialBlend = 0f;
            audioSource.dopplerLevel = 0f;
            aiPitchOffset = 0f;
            EnsureCameraAudioListener();
        }
        else
        {
            audioSource.spatialBlend = 1f;
            audioSource.rolloffMode = AudioRolloffMode.Logarithmic;
            audioSource.minDistance = 8f;
            audioSource.maxDistance = 85f;
            audioSource.dopplerLevel = 0.35f;
            minVolume = 0.20f;
            maxVolume = 0.40f;
            aiPitchOffset = (Mathf.Abs(GetInstanceID()) & 7) * 0.012f;
        }

        audioSource.pitch = minPitch + aiPitchOffset;
        audioSource.volume = minVolume;

        if (!audioSource.isPlaying)
        {
            audioSource.time = Random.Range(0f, audioSource.clip.length * 0.9f);
            audioSource.Play();
        }

        initialized = true;
    }

    void Update()
    {
        if (audioSource == null || !audioSource.isPlaying)
            return;

        float speed = 0f;
        float topSpeed = 40f;

        if (playerCar != null)
        {
            speed = Mathf.Abs(playerCar.CurrentSpeed);
            topSpeed = Mathf.Max(1f, playerCar.maxSpeed);
        }
        else if (aiCar != null)
        {
            speed = Mathf.Abs(aiCar.CurrentSpeed);
            topSpeed = Mathf.Max(1f, aiCar.maxSpeed);
        }

        float normalizedSpeed = Mathf.Clamp01(speed / topSpeed);
        int gears = Mathf.Max(1, gearCount);
        float growth = Mathf.Max(1f, gearLengthGrowth);

        // Progressive elongated gear-shift RPM curve across gears
        float totalWeight = 0f;
        for (int g = 0; g < gears; g++)
            totalWeight += Mathf.Pow(growth, g);

        int currentGear = gears - 1;
        float gearProgress = 1f;
        float gearStart = 0f;

        for (int g = 0; g < gears; g++)
        {
            float span = Mathf.Pow(growth, g) / Mathf.Max(0.0001f, totalWeight);
            float gearEnd = gearStart + span;
            if (normalizedSpeed <= gearEnd || g == gears - 1)
            {
                currentGear = g;
                gearProgress = Mathf.Clamp01((normalizedSpeed - gearStart) / Mathf.Max(0.0001f, span));
                break;
            }
            gearStart = gearEnd;
        }

        // Higher gears reach slightly higher base RPM while capping top gear at cruise/overdrive
        float gearFloor = Mathf.Lerp(0.05f, 0.26f, (float)currentGear / Mathf.Max(1, gears - 1));
        float gearCeiling = (currentGear == gears - 1) ? Mathf.Clamp(topGearMaxRpm, gearFloor + 0.1f, 1f) : 1f;
        float rpmFactor = normalizedSpeed < 0.01f
            ? 0f
            : Mathf.Clamp01(Mathf.Lerp(gearFloor, gearCeiling, gearProgress));

        float targetPitch = Mathf.Lerp(minPitch, maxPitch, rpmFactor) + aiPitchOffset;
        float targetVolume = Mathf.Lerp(minVolume, maxVolume, Mathf.Clamp01(normalizedSpeed * 0.7f + rpmFactor * 0.3f));

        audioSource.pitch = Mathf.Lerp(audioSource.pitch, targetPitch, pitchSmoothSpeed * Time.deltaTime);
        audioSource.volume = Mathf.Lerp(audioSource.volume, targetVolume, pitchSmoothSpeed * Time.deltaTime);
    }

    private static void EnsureCameraAudioListener()
    {
        CameraFollow chaseCam = FindFirstObjectByType<CameraFollow>();
        if (chaseCam == null)
            return;

        AudioListener chaseListener = chaseCam.GetComponent<AudioListener>();
        if (chaseListener == null)
            chaseListener = chaseCam.gameObject.AddComponent<AudioListener>();
        chaseListener.enabled = true;

        AudioListener[] allListeners = FindObjectsByType<AudioListener>(FindObjectsSortMode.None);
        for (int i = 0; i < allListeners.Length; i++)
        {
            if (allListeners[i] != chaseListener)
                allListeners[i].enabled = false;
        }
    }

    private static AudioClip GetOrCreateEngineClip()
    {
        if (sharedEngineClip != null)
            return sharedEngineClip;

        const int sampleRate = 44100;
        const float durationSeconds = 2.0f;
        const int sampleCount = (int)(sampleRate * durationSeconds);
        const float baseFreq = 48f; // 96 exact cycles in 2.0s for seamless looping

        float[] raw = new float[sampleCount];
        float twoPi = Mathf.PI * 2f;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float phase = twoPi * baseFreq * t;

            // Layered warm low-mid firing-order harmonics (all exact multiples of 0.5 Hz for seamless 2.0s loop)
            float s = Mathf.Sin(phase * 0.5f) * 0.22f
                    + Mathf.Sin(phase) * 0.50f
                    + Mathf.Sin(phase * 1.5f) * 0.30f
                    + Mathf.Sin(phase * 2.0f) * 0.28f
                    + Mathf.Sin(phase * 3.0f) * 0.11f
                    + Mathf.Sin(phase * 4.0f) * 0.04f;

            // Subtle cylinder-pulse amplitude modulation (12 Hz = 24 exact cycles in 2.0s)
            float pulse = 0.90f + 0.10f * Mathf.Sin(twoPi * 12f * t);
            s *= pulse;

            // Gentle soft-clipping for warm engine growl without harsh upper harmonics
            s = (s * 1.15f) / (1f + Mathf.Abs(s * 1.15f));
            raw[i] = s;
        }

        // 2-stage cascaded 1-pole low-pass filter with warm-up passes so loop boundary has zero discontinuity
        const float alpha = 0.08f;
        float[] stage1 = new float[sampleCount];
        float lp1 = raw[sampleCount - 1];
        for (int i = 0; i < sampleCount; i++)
            lp1 += alpha * (raw[i] - lp1);
        for (int i = 0; i < sampleCount; i++)
        {
            lp1 += alpha * (raw[i] - lp1);
            stage1[i] = lp1;
        }

        float[] filtered = new float[sampleCount];
        float lp2 = stage1[sampleCount - 1];
        for (int i = 0; i < sampleCount; i++)
            lp2 += alpha * (stage1[i] - lp2);

        float maxAmp = 0.001f;
        for (int i = 0; i < sampleCount; i++)
        {
            lp2 += alpha * (stage1[i] - lp2);
            filtered[i] = lp2;
            float abs = Mathf.Abs(lp2);
            if (abs > maxAmp) maxAmp = abs;
        }

        float norm = 0.85f / maxAmp;
        for (int i = 0; i < sampleCount; i++)
            filtered[i] *= norm;

        sharedEngineClip = AudioClip.Create("ProceduralEngineLoop", sampleCount, 1, sampleRate, false);
        sharedEngineClip.SetData(filtered, 0);
        return sharedEngineClip;
    }
}
