using System.Collections.Generic;
using UnityEngine;

public class WaypointPath : MonoBehaviour
{
    public List<Transform> nodes = new List<Transform>();

    // Draws cyan spheres and lines in the Scene view so you can see the path
    private void OnDrawGizmos()
    {
        Gizmos.color = Color.cyan;
        nodes.Clear();

        foreach (Transform child in transform)
        {
            nodes.Add(child);
        }

        for (int i = 0; i < nodes.Count; i++)
        {
            Vector3 currentNode = nodes[i].position;
            Vector3 previousNode = (i > 0) ? nodes[i - 1].position : nodes[nodes.Count - 1].position;

            Gizmos.DrawLine(previousNode, currentNode);
            Gizmos.DrawWireSphere(currentNode, 1.5f);
        }
    }
}