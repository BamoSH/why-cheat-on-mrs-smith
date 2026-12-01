using UnityEngine;


public class StudentAvatar : MonoBehaviour
{
    [Header("Source of truth")]
    [SerializeField] private StudentController student;

    [Tooltip("The classroom body to drive. ClassroomManager overwrites this when it " +
             "randomises which desk the player sits at.")]
    [SerializeField] private StudentPosture posture;

    /// <summary>Which body this avatar currently drives.</summary>
    public StudentPosture BoundPosture => posture;

    /// <summary>True while the player's classroom body is out of its chair.</summary>
    public bool IsStanding => posture != null && posture.IsStanding;

    private void OnEnable()
    {
        if (student != null) student.OnPostureChanged += OnPostureChanged;
    }

    private void OnDisable()
    {
        if (student != null) student.OnPostureChanged -= OnPostureChanged;
    }

    /// <summary>Called by ClassroomManager once the player's desk has been picked.</summary>
    public void BindPosture(StudentPosture newPosture)
    {
        if (posture == newPosture) return;

        // Whatever body we were driving must not be left standing.
        posture?.SnapSeated();
        posture = newPosture;

        // Adopt the player's current posture immediately, so a rebind never desyncs.
        if (posture != null && student != null) posture.SetStanding(student.IsStanding);
    }

    public void BindSeat(StudentPosture newPosture, Transform cameraInitialAnchor)
    {
        BindPosture(newPosture);
        student?.SetInitialCameraAnchor(cameraInitialAnchor);
    }

    private void OnPostureChanged(bool standing)
    {
        posture?.SetStanding(standing);
    }
}