using UnityEngine;

public class CarEngineAudio : MonoBehaviour
{
    [Header("Engine Audio Settings")]
    public AudioClip customEngineClip;
    public bool isPlayer = true;
    public float minPitch = 0.72f;
    public float maxPitch = 2.15f;
    public float minVolume = 0.22f;
    public float maxVolume = 0.48f;
    public float pitchSmoothSpeed = 8f;
    public int gearCount = 5;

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
            minVolume = 0.16f;
            maxVolume = 0.38f;
            aiPitchOffset = (Mathf.Abs(GetInstanceID()) & 7) * 0.018f;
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

        // Simulated gear-shift RPM curve across gears
        float scaled = normalizedSpeed * gears;
        int currentGear = Mathf.Min(gears - 1, Mathf.FloorToInt(scaled));
        float gearProgress = scaled - currentGear;

        // Higher gears reach slightly higher base RPM while still dropping on each upshift
        float gearFloor = Mathf.Lerp(0.05f, 0.32f, (float)currentGear / Mathf.Max(1, gears - 1));
        float rpmFactor = normalizedSpeed < 0.01f
            ? 0f
            : Mathf.Clamp01(Mathf.Lerp(gearFloor, 1f, gearProgress));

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
        const float baseFreq = 64f; // 128 exact cycles in 2.0s for seamless looping

        float[] raw = new float[sampleCount];
        float twoPi = Mathf.PI * 2f;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float phase = twoPi * baseFreq * t;

            // Layered firing-order harmonics
            float s = Mathf.Sin(phase) * 0.45f
                    + Mathf.Sin(phase * 1.5f) * 0.25f
                    + Mathf.Sin(phase * 2.0f) * 0.32f
                    + Mathf.Sin(phase * 3.0f) * 0.20f
                    + Mathf.Sin(phase * 4.0f) * 0.12f
                    + Mathf.Sin(phase * 6.0f) * 0.06f;

            // Subtle cylinder-pulse amplitude modulation (16 Hz = 32 exact cycles in 2.0s)
            float pulse = 0.88f + 0.12f * Mathf.Sin(twoPi * 16f * t);
            s *= pulse;

            // Gentle soft-clipping for warm engine growl
            s = (s * 1.6f) / (1f + Mathf.Abs(s * 1.6f));
            raw[i] = s;
        }

        // 1-pole low-pass filter with warm-up pass so loop boundary has zero discontinuity
        float lp = raw[sampleCount - 1];
        const float alpha = 0.22f;
        for (int i = 0; i < sampleCount; i++)
            lp += alpha * (raw[i] - lp);

        float[] filtered = new float[sampleCount];
        float maxAmp = 0.001f;
        for (int i = 0; i < sampleCount; i++)
        {
            lp += alpha * (raw[i] - lp);
            filtered[i] = lp;
            float abs = Mathf.Abs(lp);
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
