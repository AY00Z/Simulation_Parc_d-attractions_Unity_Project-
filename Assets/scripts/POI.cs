using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Point of Interest (attraction). Visitors queue up at the entrance,
/// stay inside for visitTime seconds, then leave through the exit.
/// </summary>
public class POI : MonoBehaviour
{
    /// <summary>Every active POI in the scene, so visitors can pick one without searching.</summary>
    public static readonly List<POI> All = new List<POI>();

    [Header("Visit")]
    [Tooltip("Time in seconds a visitor spends inside the attraction.")]
    [Min(0f)] public float visitTime = 5f;

    [Tooltip("Maximum number of visitors inside at the same time.")]
    [Min(1)] public int maxVisitors = 3;

    [Header("Access points")]
    [Tooltip("Where visitors enter. The queue starts here.")]
    public Transform entrance;

    [Tooltip("Where visitors come out after the visit.")]
    public Transform exit;

    [Header("Queue")]
    [Tooltip("Distance between two visitors in the queue (meters).")]
    [Min(0.3f)] public float queueSpacing = 1f;

    [Tooltip("A visitor joins the queue when it gets this close to the end of the queue (meters).")]
    [Min(1f)] public float joinDistance = 6f;

    private readonly HashSet<Visitor> visitorsInside = new HashSet<Visitor>();
    private readonly List<Visitor> queue = new List<Visitor>(); // queue[0] is the first in line

    public int VisitorsInside => visitorsInside.Count;
    public int QueueLength => queue.Count;
    public bool IsFull => visitorsInside.Count >= maxVisitors;

    public Vector3 EntrancePosition => entrance != null ? entrance.position : transform.position;
    public Vector3 ExitPosition => exit != null ? exit.position : transform.position;

    /// <summary>Where a newcomer should head: the last visitor in line, or the entrance if nobody waits.</summary>
    public Vector3 QueueTailPosition =>
        queue.Count > 0 ? queue[queue.Count - 1].transform.position : EntrancePosition;

    private void OnEnable() => All.Add(this);
    private void OnDisable() => All.Remove(this);

    public void JoinQueue(Visitor visitor)
    {
        if (!queue.Contains(visitor)) queue.Add(visitor);
    }

    public void LeaveQueue(Visitor visitor) => queue.Remove(visitor);

    /// <summary>The visitor standing just ahead in the queue, or null if this visitor is first.</summary>
    public Visitor GetVisitorAhead(Visitor visitor)
    {
        int index = queue.IndexOf(visitor);
        return index > 0 ? queue[index - 1] : null;
    }

    /// <summary>Only the first visitor in line may enter, and only if there is room inside.</summary>
    public bool TryEnter(Visitor visitor)
    {
        if (IsFull || queue.Count == 0 || queue[0] != visitor) return false;

        queue.RemoveAt(0);
        visitorsInside.Add(visitor);
        return true;
    }

    public void Leave(Visitor visitor) => visitorsInside.Remove(visitor);

    // Scene view helpers for the level designer.
    private void OnDrawGizmos()
    {
        if (entrance != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawSphere(entrance.position, 0.5f);
            Gizmos.DrawLine(transform.position, entrance.position);
        }

        if (exit != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawSphere(exit.position, 0.5f);
            Gizmos.DrawLine(transform.position, exit.position);
        }

        // In Play mode: a yellow line links the visitors of the queue, from the entrance to the last one.
        if (queue.Count > 0)
        {
            Gizmos.color = Color.yellow;
            Vector3 previous = EntrancePosition;
            foreach (Visitor visitor in queue)
            {
                if (visitor == null) continue;
                Gizmos.DrawLine(previous, visitor.transform.position);
                previous = visitor.transform.position;
            }
        }
    }

    // When the POI is selected: the zone where newcomers join an empty queue.
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 1f, 0f, 0.5f);
        Gizmos.DrawWireSphere(EntrancePosition, joinDistance);
    }
}