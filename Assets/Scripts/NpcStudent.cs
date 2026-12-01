using UnityEngine;

/// <summary>
/// A decoy classmate. Stands up and sits down on its own timer so the teacher cannot
/// simply shoot the only thing that moves - they have to actually watch who is doing what.
///
/// It is INERT until BeginWandering() is called. That matters for the start sequence:
/// while the two players are holding their confirm buttons, every NPC must be sitting
/// still, and nothing here will move them until the round actually begins.
/// </summary>
[RequireComponent(typeof(StudentPosture))]
public class NpcStudent : MonoBehaviour
{
    [Header("Timing (seconds, random between min and max)")]
    [Tooltip("How long it stays seated before it may pop up.")]
    [SerializeField] private Vector2 sitDuration = new Vector2(2f, 5f);

    [Tooltip("How long it stays standing before sitting back down.")]
    [SerializeField] private Vector2 standDuration = new Vector2(0.6f, 1.8f);

    [Tooltip("Extra wait at the very start of the round, so all NPCs do not pop up together.")]
    [SerializeField] private Vector2 startupDelay = new Vector2(0.5f, 3f);

    [Tooltip("Retry wait when the classroom refuses the stand because too many are already up.")]
    [SerializeField] private float blockedRetryDelay = 0.4f;

    [Header("Debug")]
    [SerializeField] private bool logStateChanges = false;

    private StudentPosture posture;
    private ClassroomManager classroom;
    private float timer;
    private bool wandering;

    public StudentPosture Posture => posture;
    public bool IsStanding => posture != null && posture.IsStanding;
    public bool IsWandering => wandering;

    private void Awake()
    {
        posture = GetComponent<StudentPosture>();
    }

    /// <summary>ClassroomManager hands itself over so this NPC can ask permission to stand.</summary>
    public void Bind(ClassroomManager manager)
    {
        classroom = manager;
    }

    /// <summary>Start the random behaviour. Called when the round begins, never before.</summary>
    public void BeginWandering()
    {
        wandering = true;
        timer = Random.Range(startupDelay.x, startupDelay.y);
        if (logStateChanges) Debug.Log($"[NPC] {name} will first stand in {timer:0.0}s");
    }

    /// <summary>Stop the behaviour and sit down immediately. Safe to call at any time.</summary>
    public void StopAndSit()
    {
        wandering = false;
        timer = 0f;

        if (posture != null && posture.IsStanding)
        {
            posture.SetStanding(false);
            classroom?.ReleaseStand(this);
        }
    }

    /// <summary>
    /// Stop and snap to seated with no animation - the hard reset used while the round
    /// is being set up and the start gate is checking that everybody is down.
    /// </summary>
    public void SnapSeated()
    {
        wandering = false;
        timer = 0f;
        classroom?.ReleaseStand(this);
        posture?.SnapSeated();
    }

    private void Update()
    {
        if (!wandering || posture == null) return;

        timer -= Time.deltaTime;
        if (timer > 0f) return;

        if (posture.IsStanding) SitDown();
        else TryStandUp();
    }

    private void TryStandUp()
    {
        // The classroom caps how many decoys can be up at once, otherwise the teacher's
        // view turns into noise and picking a target stops being a decision.
        if (classroom != null && !classroom.TryReserveStand(this))
        {
            timer = blockedRetryDelay;
            return;
        }

        posture.SetStanding(true);
        timer = Random.Range(standDuration.x, standDuration.y);
        if (logStateChanges) Debug.Log($"[NPC] {name} stood up for {timer:0.0}s");
    }

    private void SitDown()
    {
        posture.SetStanding(false);
        classroom?.ReleaseStand(this);
        timer = Random.Range(sitDuration.x, sitDuration.y);
        if (logStateChanges) Debug.Log($"[NPC] {name} sat down for {timer:0.0}s");
    }
}