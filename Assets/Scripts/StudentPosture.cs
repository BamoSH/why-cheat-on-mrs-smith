using DG.Tweening;
using Unity.Jobs;
using UnityEngine;

public class StudentPosture : MonoBehaviour
{
    public AudioClip npcStandingSound;
    [Header("Mode A - Animator (preferred if you have a stand-up clip)")]
    [Tooltip("Leave empty to use the anchor/offset modes below.")]
    [SerializeField] private Animator animator;
    [SerializeField] private string standingBoolParameter = "Standing";

    [Header("Mode B / C - transform movement")]
    [Tooltip("The mesh/body that moves. Leave empty to move this object itself.")]
    [SerializeField] private Transform bodyTransform;
    [Tooltip("Optional. Authored pose while seated.")]
    [SerializeField] private Transform sitAnchor;
    [Tooltip("Optional. Authored pose while standing.")]
    [SerializeField] private Transform standAnchor;
    [Tooltip("Mode C only (both anchors empty): how far the body rises from its start pose.")]
    [SerializeField] private float standOffset = 0.6f;
    [SerializeField] private bool applyRotation = false;
    [SerializeField] private float moveDuration = 0.3f;
    [SerializeField] private Ease moveEase = Ease.OutQuad;

    private Tween postureTween;
    private float postureProgress;      // 0 = seated, 1 = standing
    private Vector3 seatedPosition;
    private Quaternion seatedRotation;
    private int standingHash;
    private bool useAnimator;
    private bool useAnchors;

    /// <summary>True while this body is out of its chair.</summary>
    public bool IsStanding { get; private set; }

    /// <summary>True while fully seated AND not mid-transition. This is what an "everyone is
    /// seated" gate should read, so the round cannot start on a half-played sit-down.</summary>
    public bool IsFullySeated => !IsStanding && (useAnimator || postureProgress <= 0.001f);

    private void Awake()
    {
        if (bodyTransform == null) bodyTransform = transform;

        useAnimator = animator != null && !string.IsNullOrEmpty(standingBoolParameter);
        if (useAnimator) standingHash = Animator.StringToHash(standingBoolParameter);

        useAnchors = sitAnchor != null && standAnchor != null;

        // Author the body in the SEATED pose in the scene - that is the baseline.
        seatedPosition = bodyTransform.position;
        seatedRotation = bodyTransform.rotation;

        IsStanding = false;
        postureProgress = 0f;
        ApplyPosture();
    }

    private void OnDestroy()
    {
        postureTween?.Kill();
    }

    /// <summary>Animated stand or sit.</summary>
    public void SetStanding(bool standing)
    {
        if (IsStanding == standing) return;
        if (!IsStanding)
        {
            AudioManager.Instance.PlaySFX(npcStandingSound);
        }
        IsStanding = standing;
        if (useAnimator)
        {
            animator.SetBool(standingHash, standing);
            return;
        }

        postureTween?.Kill();
        postureTween = DOTween
            .To(() => postureProgress, value => { postureProgress = value; ApplyPosture(); },
                standing ? 1f : 0f, moveDuration)
            .SetEase(moveEase);
    }

    /// <summary>
    /// Snap to the seated pose with no animation. Used when the round is being set up and
    /// everybody has to be down NOW, regardless of what they were doing.
    /// </summary>
    public void SnapSeated()
    {
        postureTween?.Kill();
        IsStanding = false;
        postureProgress = 0f;

        if (useAnimator)
        {
            animator.SetBool(standingHash, false);
            return;
        }

        ApplyPosture();
    }

    private void ApplyPosture()
    {
        if (useAnimator || bodyTransform == null) return;

        if (useAnchors)
        {
            bodyTransform.position = Vector3.Lerp(sitAnchor.position, standAnchor.position, postureProgress);
            if (applyRotation)
            {
                bodyTransform.rotation = Quaternion.Slerp(sitAnchor.rotation, standAnchor.rotation, postureProgress);
            }
            return;
        }

        bodyTransform.position = seatedPosition + Vector3.up * (standOffset * postureProgress);
        if (applyRotation) bodyTransform.rotation = seatedRotation;
    }
}