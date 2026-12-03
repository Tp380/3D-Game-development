using System.Collections.Generic;
using UnityEngine;

public class AIRacerProgress : MonoBehaviour
{
    [HideInInspector] public int currentLap = 1;
    [HideInInspector] public int nextCheckpoint = 0;

    private List<Collider> checkpoints;

    public void Init(List<Collider> trackCheckpoints)
    {
        checkpoints = trackCheckpoints;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (checkpoints == null || checkpoints.Count == 0) return;

        if (nextCheckpoint < checkpoints.Count && other == checkpoints[nextCheckpoint])
        {
            nextCheckpoint++;
        }
        else if (other.CompareTag("FinishLine") && nextCheckpoint >= checkpoints.Count)
        {
            nextCheckpoint = 0;
            currentLap++;
        }
    }

    public float GetProgressScore(Transform finishLine)
    {
        if (checkpoints == null || checkpoints.Count == 0) return 0f;

        int completedGates = (currentLap - 1) * (checkpoints.Count + 1) + nextCheckpoint;
        Transform target = (nextCheckpoint < checkpoints.Count)
            ? checkpoints[nextCheckpoint].transform
            : finishLine;

        float dist = target != null ? Vector3.Distance(transform.position, target.position) : 0f;
        return completedGates * 100000f - dist;
    }
}