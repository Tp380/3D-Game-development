using System.Collections;
using UnityEngine;

public class RaceIntroCutscene : MonoBehaviour
{
    [System.Serializable]
    public class CameraShot
    {
        public Transform point;
        [Tooltip("Seconds to pause and hold on this camera angle before moving on")]
        public float holdDuration = 0f;
        [Tooltip("Seconds it takes to glide from this point to the next point")]
        public float travelToNextDuration = 1.8f;
    }

    [Header("References")]
    public CarController playerCar;
    public Camera mainCamera;
    public Camera cutsceneCamera;
    [Tooltip("Optional: Drag your Race HUD Canvas here to hide UI during the flyover")]
    public GameObject raceHUD;

    [Header("Camera Path")]
    [Tooltip("Add your CamPoints in order; make the final point match your Main Camera's starting position")]
    public CameraShot[] cameraShots;
    public bool allowSkip = true;

    private bool isPlaying = false;

    void Start()
    {
        if (playerCar == null)
            playerCar = FindFirstObjectByType<CarController>();

        if (playerCar != null && !playerCar.playIntroCutscene)
        {
            if (cutsceneCamera != null) cutsceneCamera.gameObject.SetActive(false);
            return;
        }

        if (cameraShots == null || cameraShots.Length == 0 || cutsceneCamera == null || mainCamera == null)
        {
            FinishCutscene();
            return;
        }

        StartCoroutine(PlayCameraSweep());
    }

    void Update()
    {
        if (isPlaying && allowSkip && (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)))
        {
            StopAllCoroutines();
            FinishCutscene();
        }
    }

    private IEnumerator PlayCameraSweep()
    {
        isPlaying = true;

        mainCamera.gameObject.SetActive(false);
        cutsceneCamera.gameObject.SetActive(true);
        if (raceHUD != null) raceHUD.SetActive(false);

        if (cameraShots[0].point != null)
            cutsceneCamera.transform.SetPositionAndRotation(cameraShots[0].point.position, cameraShots[0].point.rotation);

        for (int i = 0; i < cameraShots.Length; i++)
        {
            CameraShot current = cameraShots[i];
            if (current.point == null) continue;

            // 1. Linger on the current camera angle if Hold Duration > 0
            if (current.holdDuration > 0f)
            {
                cutsceneCamera.transform.SetPositionAndRotation(current.point.position, current.point.rotation);
                yield return new WaitForSeconds(current.holdDuration);
            }

            // 2. Glide smoothly to the next camera angle
            if (i < cameraShots.Length - 1 && cameraShots[i + 1].point != null)
            {
                Transform nextPoint = cameraShots[i + 1].point;
                float travelTime = Mathf.Max(0.01f, current.travelToNextDuration);
                float elapsed = 0f;

                while (elapsed < travelTime)
                {
                    elapsed += Time.deltaTime;
                    float smoothT = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / travelTime));

                    cutsceneCamera.transform.position = Vector3.Lerp(current.point.position, nextPoint.position, smoothT);
                    cutsceneCamera.transform.rotation = Quaternion.Slerp(current.point.rotation, nextPoint.rotation, smoothT);

                    yield return null;
                }
            }
        }

        FinishCutscene();
    }

    private void FinishCutscene()
    {
        isPlaying = false;

        if (cutsceneCamera != null) cutsceneCamera.gameObject.SetActive(false);
        if (mainCamera != null) mainCamera.gameObject.SetActive(true);
        if (raceHUD != null) raceHUD.SetActive(true);

        if (playerCar != null)
            playerCar.BeginRaceCountdown();
    }
}