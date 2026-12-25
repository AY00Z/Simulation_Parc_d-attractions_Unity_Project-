using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// A park visitor: picks a POI, walks to the end of its queue, follows the
/// visitor ahead until reaching the entrance, visits, comes out through the
/// exit, then picks another POI.
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
public class Visitor : MonoBehaviour
{
    private enum State { Idle, Walking, Queuing, Visiting }

    [Tooltip("Distance to the entrance at which the first visitor in line can enter (meters).")]
    [SerializeField] private float arrivalDistance = 1.5f;

    [Tooltip("The path is only recomputed when the target moved more than this (meters). Saves CPU with many agents.")]
    [SerializeField] private float repathThreshold = 0.3f;

    private NavMeshAgent agent;
    private Renderer[] renderers;
    private Collider[] colliders;

    private State state = State.Idle;
    private POI target;
    private POI lastVisited;
    private float visitEndTime;
    private Vector3 currentDestination;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        renderers = GetComponentsInChildren<Renderer>();
        colliders = GetComponentsInChildren<Collider>();
    }

    private void Start() => GoToNextPOI();

    private void OnDisable()
    {
        // If the visitor is removed, free its spot in the queue or inside the POI.
        if (target == null) return;
        target.LeaveQueue(this);
        target.Leave(this);
    }

    private void Update()
    {
        // The POI may have been deleted while we were heading to it.
        if (state != State.Idle && target == null)
        {
            state = State.Idle;
        }

        switch (state)
        {
            case State.Idle:
                GoToNextPOI(); // retries until a POI exists
                break;

            case State.Walking:
                UpdateWalking();
                break;

            case State.Queuing:
                UpdateQueuing();
                break;

            case State.Visiting:
                if (Time.time >= visitEndTime) ExitPOI();
                break;
        }
    }

    private void GoToNextPOI()
    {
        target = PickRandomPOI();
        if (target == null)
        {
            state = State.Idle;
            return;
        }

        MoveTo(target.QueueTailPosition, force: true);
        state = State.Walking;
    }

    // Random POI, avoiding the one just visited when there is a choice.
    private POI PickRandomPOI()
    {
        int count = POI.All.Count;
        if (count == 0) return null;
        if (count == 1) return POI.All[0];

        POI choice;
        do { choice = POI.All[Random.Range(0, count)]; }
        while (choice == lastVisited);
        return choice;
    }

    // Head for the end of the queue (it moves as people join and leave), join it once close enough.
    private void UpdateWalking()
    {
        Vector3 tail = target.QueueTailPosition;
        MoveTo(tail);

        if (FlatDistance(transform.position, tail) <= target.joinDistance)
        {
            target.JoinQueue(this);
            state = State.Queuing;
        }
    }

    private void UpdateQueuing()
    {
        Visitor ahead = target.GetVisitorAhead(this);

        if (ahead == null)
        {
            // First in line: go to the entrance and enter as soon as there is room.
            MoveTo(target.EntrancePosition);
            if (FlatDistance(transform.position, target.EntrancePosition) <= arrivalDistance && target.TryEnter(this))
            {
                EnterPOI();
            }
        }
        else
        {
            // Otherwise: stand one step behind the visitor ahead.
            MoveTo(SpotBehind(ahead));
        }
    }

    // The spot one queueSpacing behind the visitor ahead, on the side we are coming from.
    // Each visitor only follows the one in front, so the line bends and snakes on its own.
    private Vector3 SpotBehind(Visitor ahead)
    {
        Vector3 aheadPosition = ahead.transform.position;
        Vector3 direction = transform.position - aheadPosition;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.0001f) direction = -transform.forward;

        return aheadPosition + direction.normalized * target.queueSpacing;
    }

    private void MoveTo(Vector3 destination, bool force = false)
    {
        if (!force && FlatDistance(destination, currentDestination) < repathThreshold) return;

        currentDestination = destination;
        agent.SetDestination(destination);
    }

    private void EnterPOI()
    {
        // The visitor is "inside": hidden and removed from navigation so it doesn't block others.
        agent.enabled = false;
        SetPresent(false);
        visitEndTime = Time.time + target.visitTime;
        state = State.Visiting;
    }

    private void ExitPOI()
    {
        target.Leave(this);

        // Come out at the closest walkable point to the exit.
        Vector3 exitPosition = target.ExitPosition;
        if (NavMesh.SamplePosition(exitPosition, out NavMeshHit hit, 5f, NavMesh.AllAreas))
        {
            exitPosition = hit.position;
        }

        transform.position = exitPosition;
        agent.enabled = true;
        agent.Warp(exitPosition);
        SetPresent(true);

        lastVisited = target;
        GoToNextPOI();
    }

    private void SetPresent(bool present)
    {
        foreach (Renderer r in renderers) r.enabled = present;
        foreach (Collider c in colliders) c.enabled = present;
    }

    // Distance on the ground, ignoring height (the agent's pivot is above the ground).
    private static float FlatDistance(Vector3 a, Vector3 b)
    {
        a.y = 0f;
        b.y = 0f;
        return Vector3.Distance(a, b);
    }
}