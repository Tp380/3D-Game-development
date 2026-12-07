using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class CarController : MonoBehaviour
{
    [Header("Car Settings")]
    public float maxSpeed = 40f;
    public float acceleration = 10f;
    public float deceleration = 10f;
    public float turnSpeed = 100f;
    [HideInInspector] public float speedMultiplier = 1f;

    [Header("Wheel Visuals")]
    public Transform frontLeftWheel;
    public Transform frontRightWheel;
    public Transform rearLeftWheel;
    public Transform rearRightWheel;
    public float wheelRadius = 0.35f;
    public float maxSteerAngle = 25f;

    [Header("Collision Settings")]
    public LayerMask wallLayer;
    public LayerMask groundLayer;

    [Header("Lap & Checkpoint UI")]
    public int totalLaps = 3;
    public bool skipCountdown = false;
    public bool playIntroCutscene = true;
    public List<Collider> checkpoints = new List<Collider>();
    public Transform finishLine;
    public TextMeshProUGUI lapText;
    public TextMeshProUGUI positionText;
    public TextMeshProUGUI timerText;
    public TextMeshProUGUI splitText;
    public TextMeshProUGUI countdownText;
    public GameObject finishText;

    private float currentSpeed;
    public float CurrentSpeed => currentSpeed;
    private float moveInput;
    private float turnInput;
    private float wheelSpinAngle = 0f;
    private Rigidbody rb;
    private BoxCollider boxCol;

    private int currentLap = 1;
    private int nextCheckpoint = 0;
    private bool raceStarted = false;
    private bool raceFinished = false;
    private AIRacerProgress[] aiRacers;
    private AICarController[] aiControllers;

    private float raceTimer = 0f;
    private float lapStartTime = 0f;
    private List<string> lapSplits = new List<string>();

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        boxCol = GetComponent<BoxCollider>();

        if (rb != null)
        {
            rb.isKinematic = true;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
        }

        // Clean out any empty or deleted checkpoint references
        checkpoints.RemoveAll(cp => cp == null);

        if (finishLine == null)
        {
            GameObject finishObj = GameObject.FindGameObjectWithTag("FinishLine");
            if (finishObj != null) finishLine = finishObj.transform;
        }

        aiRacers = FindObjectsByType<AIRacerProgress>(FindObjectsSortMode.None);
        foreach (AIRacerProgress ai in aiRacers)
        {
            if (ai != null)
                ai.Init(checkpoints);
        }

        aiControllers = FindObjectsByType<AICarController>(FindObjectsSortMode.None);

        if (lapText != null)
            lapText.text = $"Lap: {currentLap} / {totalLaps}";

        if (timerText != null)
            timerText.text = "Time: 00:00.00";

        if (splitText != null)
            splitText.text = "";

        if (finishText != null)
            finishText.SetActive(false);

        UpdateRacePosition();

        if (playIntroCutscene)
        {
            raceStarted = false;
            SetAIActive(false);
            if (countdownText != null)
                countdownText.gameObject.SetActive(false);
        }
        else
        {
            BeginRaceCountdown();
        }

        CarEngineAudio engineAudio = GetComponent<CarEngineAudio>();
        if (engineAudio == null)
            engineAudio = gameObject.AddComponent<CarEngineAudio>();
        engineAudio.Configure(true);
    }

    public void BeginRaceCountdown()
    {
        if (skipCountdown)
        {
            raceStarted = true;
            SetAIActive(true);
            if (countdownText != null)
                countdownText.gameObject.SetActive(false);
        }
        else
        {
            StartCoroutine(StartCountdown());
        }
    }

    private IEnumerator StartCountdown()
    {
        raceStarted = false;
        SetAIActive(false);

        if (countdownText != null)
        {
            countdownText.gameObject.SetActive(true);

            countdownText.text = "3";
            yield return new WaitForSeconds(1f);

            countdownText.text = "2";
            yield return new WaitForSeconds(1f);

            countdownText.text = "1";
            yield return new WaitForSeconds(1f);

            countdownText.text = "GO!";
        }
        else
        {
            yield return new WaitForSeconds(3f);
        }

        raceStarted = true;
        SetAIActive(true);

        if (countdownText != null)
        {
            yield return new WaitForSeconds(1f);
            countdownText.gameObject.SetActive(false);
        }
    }

    private void SetAIActive(bool isActive)
    {
        if (aiControllers == null) return;
        foreach (AICarController ai in aiControllers)
        {
            if (ai != null)
                ai.enabled = isActive;
        }
    }

    void Update()
    {
        if (!raceStarted)
        {
            moveInput = 0f;
            turnInput = 0f;
            currentSpeed = 0f;
            return;
        }

        moveInput = Input.GetAxis("Vertical");
        turnInput = Input.GetAxis("Horizontal");

        float targetSpeed = moveInput * maxSpeed * speedMultiplier;

        if (Mathf.Abs(moveInput) > 0.01f)
            currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, acceleration * Time.deltaTime);
        else
            currentSpeed = Mathf.MoveTowards(currentSpeed, 0f, deceleration * Time.deltaTime);

        if (!raceFinished)
        {
            raceTimer += Time.deltaTime;
            if (timerText != null)
                timerText.text = $"Time: {FormatTime(raceTimer)}";

            UpdateRacePosition();
        }

        RotateWheels();
    }

    private void RotateWheels()
    {
        float circumference = 2f * Mathf.PI * Mathf.Max(wheelRadius, 0.05f);
        float spinDegrees = (currentSpeed * Time.deltaTime / circumference) * 360f;
        wheelSpinAngle = (wheelSpinAngle + spinDegrees) % 360f;

        float steerAngle = turnInput * maxSteerAngle;

        if (frontLeftWheel != null)
            frontLeftWheel.localRotation = Quaternion.Euler(wheelSpinAngle, steerAngle, 0f);
        if (frontRightWheel != null)
            frontRightWheel.localRotation = Quaternion.Euler(wheelSpinAngle, steerAngle, 0f);
        if (rearLeftWheel != null)
            rearLeftWheel.localRotation = Quaternion.Euler(wheelSpinAngle, 0f, 0f);
        if (rearRightWheel != null)
            rearRightWheel.localRotation = Quaternion.Euler(wheelSpinAngle, 0f, 0f);
    }

    void FixedUpdate()
    {
        if (!raceStarted || rb == null) return;

        float moveDistance = currentSpeed * Time.fixedDeltaTime;
        Vector3 moveVector = transform.forward * moveDistance;
        Vector3 nextPosition = rb.position;
        float buffer = 0.25f;

        // 1. Move forward/backward with wall sliding
        if (Mathf.Abs(moveDistance) > 0.001f)
        {
            Vector3 direction = moveVector.normalized;

            if (rb.SweepTest(direction, out RaycastHit hit, Mathf.Abs(moveDistance) + buffer, QueryTriggerInteraction.Ignore) &&
                ((1 << hit.collider.gameObject.layer) & wallLayer) != 0)
            {
                Vector3 normal = new Vector3(hit.normal.x, 0f, hit.normal.z).normalized;
                Vector3 slideMove = Vector3.ProjectOnPlane(moveVector, normal);

                float headOnFactor = Mathf.Abs(Vector3.Dot(direction, normal));
                currentSpeed *= (1f - headOnFactor * 0.08f);

                if (slideMove.magnitude > 0.001f &&
                    !rb.SweepTest(slideMove.normalized, out _, slideMove.magnitude + buffer, QueryTriggerInteraction.Ignore))
                {
                    nextPosition += slideMove;
                }
            }
            else
            {
                nextPosition += moveVector;
            }
        }

        // 2. Rotate safely without clipping into walls
        Quaternion nextRotation = rb.rotation;
        if (Mathf.Abs(currentSpeed) > 0.1f)
        {
            float turn = turnInput * turnSpeed * Time.fixedDeltaTime;
            Quaternion candidateRotation = rb.rotation * Quaternion.Euler(0f, turn, 0f);

            if (boxCol != null)
            {
                Vector3 worldCenter = nextPosition + candidateRotation * Vector3.Scale(boxCol.center, transform.lossyScale);
                Vector3 halfExtents = Vector3.Scale(boxCol.size * 0.5f, transform.lossyScale);

                if (!Physics.CheckBox(worldCenter, halfExtents, candidateRotation, wallLayer, QueryTriggerInteraction.Ignore))
                {
                    nextRotation = candidateRotation;
                }
            }
            else
            {
                nextRotation = candidateRotation;
            }
        }

        // 3. Smooth 360-degree collision separation against AI cars
        if (boxCol != null)
        {
            Vector3 worldCenter = nextPosition + nextRotation * Vector3.Scale(boxCol.center, transform.lossyScale);
            Vector3 halfExtents = Vector3.Scale(boxCol.size * 0.5f, transform.lossyScale);

            Collider[] overlaps = Physics.OverlapBox(worldCenter, halfExtents, nextRotation, ~0, QueryTriggerInteraction.Ignore);
            foreach (Collider other in overlaps)
            {
                if (other == boxCol || other.GetComponentInParent<AICarController>() == null)
                    continue;

                if (Physics.ComputePenetration(
                    boxCol, nextPosition, nextRotation,
                    other, other.transform.position, other.transform.rotation,
                    out Vector3 pushDir, out float pushDist))
                {
                    pushDir.y = 0f;
                    if (pushDir.sqrMagnitude > 0.0001f)
                    {
                        nextPosition += pushDir.normalized * pushDist;
                        currentSpeed *= 0.98f;
                    }
                }
            }
        }

        // 4. Follow bridge/terrain elevation and slope using front & rear axle probes
        float axleOffset = boxCol != null ? boxCol.size.z * transform.lossyScale.z * 0.4f : 1.5f;
        Vector3 forwardFlat = Vector3.ProjectOnPlane(nextRotation * Vector3.forward, Vector3.up).normalized;

        Vector3 frontOrigin = nextPosition + forwardFlat * axleOffset + Vector3.up * 2.5f;
        Vector3 rearOrigin = nextPosition - forwardFlat * axleOffset + Vector3.up * 2.5f;

        bool hitFront = Physics.Raycast(frontOrigin, Vector3.down, out RaycastHit frontHit, 6f, groundLayer, QueryTriggerInteraction.Ignore);
        bool hitRear = Physics.Raycast(rearOrigin, Vector3.down, out RaycastHit rearHit, 6f, groundLayer, QueryTriggerInteraction.Ignore);

        if (hitFront && hitRear)
        {
            float midY = (frontHit.point.y + rearHit.point.y) * 0.5f;
            nextPosition.y = midY;

            Vector3 slopeForward = (frontHit.point - rearHit.point).normalized;
            Vector3 avgNormal = (frontHit.normal + rearHit.normal).normalized;
            Quaternion slopeRotation = Quaternion.LookRotation(slopeForward, avgNormal);
            nextRotation = Quaternion.Slerp(nextRotation, slopeRotation, 20f * Time.fixedDeltaTime);
        }
        else if (hitFront || hitRear)
        {
            RaycastHit singleHit = hitFront ? frontHit : rearHit;
            nextPosition.y = singleHit.point.y;
        }

        rb.MovePosition(nextPosition);
        rb.MoveRotation(nextRotation);
    }

    private string FormatTime(float timeInSeconds)
    {
        int minutes = Mathf.FloorToInt(timeInSeconds / 60f);
        int seconds = Mathf.FloorToInt(timeInSeconds % 60f);
        int hundredths = Mathf.FloorToInt((timeInSeconds * 100f) % 100f);
        return $"{minutes:00}:{seconds:00}.{hundredths:00}";
    }

    private void RecordLapSplit(int completedLap)
    {
        float lapDuration = raceTimer - lapStartTime;
        lapStartTime = raceTimer;

        lapSplits.Add($"Lap {completedLap}: {FormatTime(lapDuration)}");

        if (splitText != null)
            splitText.text = string.Join("\n", lapSplits);
    }

    private void UpdateRacePosition()
    {
        if (positionText == null || checkpoints.Count == 0) return;

        int completedGates = (currentLap - 1) * (checkpoints.Count + 1) + nextCheckpoint;
        Transform target = (nextCheckpoint < checkpoints.Count && checkpoints[nextCheckpoint] != null)
            ? checkpoints[nextCheckpoint].transform
            : finishLine;

        float dist = target != null ? Vector3.Distance(transform.position, target.position) : 0f;
        float playerScore = completedGates * 100000f - dist;

        int rank = 1;
        if (aiRacers != null)
        {
            foreach (AIRacerProgress ai in aiRacers)
            {
                if (ai != null && ai.GetProgressScore(finishLine) > playerScore)
                    rank++;
            }
        }

        int totalRacers = 1 + (aiRacers != null ? aiRacers.Length : 0);
        positionText.text = $"Pos: {GetOrdinal(rank)} / {totalRacers}";
    }

    private string GetOrdinal(int rank)
    {
        return rank switch
        {
            1 => "1st",
            2 => "2nd",
            3 => "3rd",
            _ => $"{rank}th"
        };
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!raceStarted || raceFinished) return;

        if (nextCheckpoint < checkpoints.Count && other == checkpoints[nextCheckpoint])
        {
            nextCheckpoint++;
        }
        else if (other.CompareTag("FinishLine") && nextCheckpoint >= checkpoints.Count)
        {
            RecordLapSplit(currentLap);
            nextCheckpoint = 0;
            currentLap++;

            if (currentLap > totalLaps)
            {
                raceFinished = true;
                if (lapText != null)
                    lapText.text = $"Lap: {totalLaps} / {totalLaps}";
                if (finishText != null)
                    finishText.SetActive(true);
                StartCoroutine(EndGameAfterDelay());
            }
            else if (lapText != null)
            {
                lapText.text = $"Lap: {currentLap} / {totalLaps}";
            }
        }
    }

    private IEnumerator EndGameAfterDelay()
    {
        yield return new WaitForSeconds(5f);
        SceneManager.LoadScene("MainMenu");
    }
}