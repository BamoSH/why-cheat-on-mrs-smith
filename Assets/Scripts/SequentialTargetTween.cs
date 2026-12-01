using DG.Tweening;
using UnityEngine;

public class SequentialTargetTween : MonoBehaviour
{
    private const int TargetCount = 4;

    [Header("目标设置（按数组顺序播放）")]
    [SerializeField] private Transform[] targets = new Transform[TargetCount];
    [SerializeField] private Transform[] targetPoints = new Transform[TargetCount];

    [Header("动画设置")]
    [SerializeField, Min(0.01f)] private float moveDuration = 0.5f;
    [SerializeField, Min(0.01f)] private float returnDuration = 0.5f;
    [SerializeField] private Ease moveEase = Ease.InOutSine;
    [SerializeField] private Ease returnEase = Ease.InOutSine;
    [SerializeField] private bool loop = true;
    [SerializeField, Min(0f)] private float loopInterval = 0f;
    [SerializeField] private bool playOnStart = true;

    private Sequence activeSequence;
    private Vector3[] originalPositions;
    private bool hasOriginalPositions;

    private void Start()
    {
        if (playOnStart)
        {
            PlaySequence();
        }
    }
    
    [ContextMenu("Play Sequence")]
    public void PlaySequence()
    {
        if (!HasValidSetup())
        {
            return;
        }

        StopAndReset();
        CaptureOriginalPositions();

        activeSequence = DOTween.Sequence();

        for (int i = 0; i < TargetCount; i++)
        {
            Transform currentTarget = targets[i];
            Vector3 destination = targetPoints[i].position;
            Vector3 origin = originalPositions[i];
            
            activeSequence.Append(
                currentTarget.DOMove(destination, moveDuration).SetEase(moveEase));
            activeSequence.Append(
                currentTarget.DOMove(origin, returnDuration).SetEase(returnEase));
        }

        if (loop)
        {
            if (loopInterval > 0f)
            {
                activeSequence.AppendInterval(loopInterval);
            }

            activeSequence.SetLoops(-1, LoopType.Restart);
        }

        activeSequence.OnComplete(() =>
        {
            activeSequence = null;
            hasOriginalPositions = false;
        });
    }
    

    public void StopAndReset()
    {
        if (activeSequence != null && activeSequence.IsActive())
        {
            activeSequence.Kill();
        }

        activeSequence = null;

        if (!hasOriginalPositions || originalPositions == null)
        {
            return;
        }

        int count = Mathf.Min(TargetCount, targets.Length, originalPositions.Length);
        for (int i = 0; i < count; i++)
        {
            if (targets[i] != null)
            {
                targets[i].position = originalPositions[i];
            }
        }

        hasOriginalPositions = false;
    }

    private void CaptureOriginalPositions()
    {
        originalPositions = new Vector3[TargetCount];
        for (int i = 0; i < TargetCount; i++)
        {
            originalPositions[i] = targets[i].position;
        }

        hasOriginalPositions = true;
    }

    private bool HasValidSetup()
    {
        if (targets == null || targets.Length != TargetCount ||
            targetPoints == null || targetPoints.Length != TargetCount)
        {
            Debug.LogError(
                $"[{nameof(SequentialTargetTween)}] Targets 和 Target Points 都必须正好设置 {TargetCount} 个元素。",
                this);
            return false;
        }

        for (int i = 0; i < TargetCount; i++)
        {
            if (targets[i] == null || targetPoints[i] == null)
            {
                Debug.LogError(
                    $"[{nameof(SequentialTargetTween)}] 第 {i + 1} 个目标或目标点尚未设置。",
                    this);
                return false;
            }
        }

        return true;
    }

    private void OnDisable()
    {
        StopAndReset();
    }
}
