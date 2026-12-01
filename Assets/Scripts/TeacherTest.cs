using System;
using UnityEngine;
using Random = UnityEngine.Random;

public class TeacherTest : MonoBehaviour
{
    public enum SlideState
    {
        Idle,
        WaitForZero,
        ZeroConfirmed,
        WaitForTarget,
        WaitForReturn
    }

    [SerializeField] private float[] targetValues = new float[] { 30, 60, 75, 100 };
    [SerializeField] private float tolerance = 3f;
    [SerializeField]private float feedbackDuration = 0.3f;
    private float feedbackTime = 0f;
    [SerializeField] private int targetsPerChalk = 1;
    private float currentTargetValue;
    public float TargetValue => currentTargetValue;
    public int RequiredCount => targetsPerChalk;
    public float Tolerance => tolerance;
    public float FeedbackDuration => feedbackDuration;

    public event Action OnChalkEarned;
    public SlideState State {get; private set;}
    public int CompletedCount {get; private set;}

    public void Begin()
    {
        if (!IsConfigurationValid())
        {
            Debug.LogError("[TeacherTest] Invalid teacher test configuration.");
            State = SlideState.Idle;
            return;
        }
        SelectRandomTarget();
        feedbackTime = 0f;
        State = SlideState.WaitForZero;
    }
    
    public void Stop()
    {
        State = SlideState.Idle;
        feedbackTime = 0f;
    }

    // Hold at zero, touch the target, then return to zero, matching the intro.
    public void Tick(float slideValue, float deltaTime)
    {
        switch (State)
        {
            case SlideState.WaitForZero:
                if (slideValue <= tolerance)
                    ConfirmZero();
                break;

            case SlideState.ZeroConfirmed:
                if (slideValue > tolerance)
                {
                    feedbackTime = 0f;
                    break;
                }

                feedbackTime += deltaTime;

                if (feedbackTime >= feedbackDuration)
                {
                    State = SlideState.WaitForTarget;
                    
                }
                break;

            case SlideState.WaitForTarget:
                if (Mathf.Abs(slideValue - TargetValue) <= tolerance)
                {
                    State = SlideState.WaitForReturn;
                }
                break;
            case SlideState.WaitForReturn:
                if (slideValue <= tolerance)
                {
                    CompletedCount++;
                    
                    if (CompletedCount >= targetsPerChalk)
                    {
                        CompletedCount = 0;
                        
                        OnChalkEarned?.Invoke();
                    }
                    SelectRandomTarget();
                    ConfirmZero();
                }
                break;
        }
    }

    private void SelectRandomTarget()
    {
        int index = Random.Range(0, targetValues.Length);
        currentTargetValue = targetValues[index];
    }
    
    // Reset teacher grading progress
    public void ResetProgress()
    {
        CompletedCount = 0;
        feedbackTime = 0f;
        State = SlideState.Idle;
    }
    
    private void ConfirmZero()
    {
        feedbackTime = 0f;
        State = SlideState.ZeroConfirmed;
    }
    
    private bool IsConfigurationValid()
    {
        if (targetValues == null ||
            targetValues.Length == 0 ||
            targetsPerChalk < 1)
        {
            return false;
        }

        if (tolerance < 0f || feedbackDuration <= 0f)
        {
            return false;
        }

        foreach (float target in targetValues)
        {
            if (float.IsNaN(target) ||
                float.IsInfinity(target) ||
                target > 100f ||
                target <= tolerance * 2f)
            {
                return false;
            }
        }

        return true;
    }
}
