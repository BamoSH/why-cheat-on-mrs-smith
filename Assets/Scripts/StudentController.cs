using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;

public class StudentController : MonoBehaviour
{
    public AudioClip standSound;
    public AudioClip writeSound;
    [Header("Camera posture - independent from the classroom avatar")]
    [SerializeField] private Transform cameraRig;
    [SerializeField] private Transform standAnchor;
    [SerializeField] private Transform sitAnchor;
    [SerializeField] private bool applyRotation = true;

    [SerializeField] private float moveDuration = 0.35f;
    [SerializeField] private Ease moveEase = Ease.OutQuad;
    
    [SerializeField] private float fallbackSitDrop = 1f;

    [Header("Input")]
    [SerializeField] private bool holdToStand = false;

    [Header("Exam")]
    [SerializeField] private ExamManager exam;

    [Header("Debug")]
    [SerializeField] private bool logInput = true;

    private InputSystem_Actions input;
    private Tween postureTween;
    
    private float postureProgress;

    private Transform generatedStandAnchor;
    private Transform generatedSitAnchor;
    
    public bool IsStanding { get; private set; }
    private bool initialCameraPositionApplied;

    public event Action<bool> OnPostureChanged;

    private void Awake()
    {
        input = new InputSystem_Actions();

        if (cameraRig == null) cameraRig = transform;

        EnsureAnchors();
        WarnAboutParentedAnchors();
        
        IsStanding = false;
        postureProgress = 1f; 
        ApplyPosture();
    }
    
    private void EnsureAnchors()
    {
        if (standAnchor == null)
        {
            generatedStandAnchor = new GameObject("[auto] Camera Stand Anchor").transform;
            generatedStandAnchor.SetPositionAndRotation(cameraRig.position, cameraRig.rotation);
            standAnchor = generatedStandAnchor;
            Debug.LogWarning("[Student] No standAnchor assigned - generated one from the camera's " +
                             "current pose. Place a real anchor for proper control.");
        }

        if (sitAnchor == null)
        {
            generatedSitAnchor = new GameObject("[auto] Camera Sit Anchor").transform;
            generatedSitAnchor.SetPositionAndRotation(
                standAnchor.position + Vector3.down * fallbackSitDrop, standAnchor.rotation);
            sitAnchor = generatedSitAnchor;
            Debug.LogWarning("[Student] No sitAnchor assigned - generated one below the stand pose. " +
                             "Place a real anchor for proper control.");
        }
    }


    private void WarnAboutParentedAnchors()
    {
        if (standAnchor != null && standAnchor.IsChildOf(cameraRig))
        {
            Debug.LogError("[Student] standAnchor is a child of the camera rig it drives. " +
                           "Move it outside the rig or the camera will drift.");
        }
        if (sitAnchor != null && sitAnchor.IsChildOf(cameraRig))
        {
            Debug.LogError("[Student] sitAnchor is a child of the camera rig it drives. " +
                           "Move it outside the rig or the camera will drift.");
        }
    }

    private void Start()
    {
        // SetSitting short-circuits when nothing changes, so push the initial state once.
        if (exam != null) exam.CanPeek = IsStanding;
        OnPostureChanged?.Invoke(IsStanding);
    }

    private void OnEnable()
    {
        input.Student.StandUp.started += OnStandUp;
        input.Student.StandUp.canceled += OnStandUp;
        input.Student.SelectLeft.performed += OnSelectLeft;
        input.Student.SelectMid.performed += OnSelectMid;
        input.Student.SelectRight.performed += OnSelectRight;
    }

    private void OnDisable()
    {
        input.Student.Disable();

        input.Student.StandUp.started -= OnStandUp;
        input.Student.StandUp.canceled -= OnStandUp;
        input.Student.SelectLeft.performed -= OnSelectLeft;
        input.Student.SelectMid.performed -= OnSelectMid;
        input.Student.SelectRight.performed -= OnSelectRight;
    }

    private void OnDestroy()
    {
        postureTween?.Kill();
        input?.Dispose();

        if (generatedStandAnchor != null) Destroy(generatedStandAnchor.gameObject);
        if (generatedSitAnchor != null) Destroy(generatedSitAnchor.gameObject);
    }

    public void EnableInput()
    {
        input.Student.StandUp.wantsInitialStateCheck = true;
        input.Student.Enable();
    }
    

    public void DisableInput()
    {
        input.Student.Disable();
    }

    private void SyncPostureFromInput()
    {
        bool pressed = input.Student.StandUp.IsPressed();
        SetSitting(holdToStand ? !pressed : pressed);
    }

    // ---- input callbacks ----

    private void OnStandUp(InputAction.CallbackContext context)
    {
        if (context.started) SetSitting(!holdToStand);
        else if (context.canceled) SetSitting(holdToStand);
    }

    private void OnSelectLeft(InputAction.CallbackContext context) => TryAnswer(0);   // A -> symbol 0
    private void OnSelectMid(InputAction.CallbackContext context) => TryAnswer(1);    // X -> symbol 1
    private void OnSelectRight(InputAction.CallbackContext context) => TryAnswer(2);  // B -> symbol 2

    private void TryAnswer(int symbolId)
    {
        if (IsStanding)
        {
            // You cannot write on a paper you are not sitting in front of.
            if (logInput) Debug.Log("[Student] cannot write while standing");
            return;
        }

        if (exam == null)
        {
            Debug.LogWarning("[Student] No ExamManager assigned.");
            return;
        }
        AudioManager.Instance.PlaySFX(writeSound);
        exam.TryFill(symbolId);
    }
    
    public void SetSitting(bool sitting)
    {
        bool standing = !sitting;
        if (IsStanding == standing) return;

        IsStanding = standing;

        if (IsStanding)
        {
            AudioManager.Instance.PlaySFX(standSound);
        }
        postureTween?.Kill();
        postureTween = DOTween
            .To(() => postureProgress, value => { postureProgress = value; ApplyPosture(); },
                sitting ? 1f : 0f, moveDuration)
            .SetEase(moveEase);

        if (exam != null) exam.CanPeek = standing;
        OnPostureChanged?.Invoke(standing);
        
    }
    
    public void SetInitialCameraAnchor(Transform anchor)
    {   
        if (initialCameraPositionApplied) return;

        if (anchor == null)
        {
            Debug.LogWarning("[Student] Selected seat has no camera initial anchor.");
            return;
        }

        if (cameraRig == null)
        {
            Debug.LogWarning("[Student] Camera Rig is missing.");
            return;
        }

        initialCameraPositionApplied = true;
        sitAnchor = anchor;
        postureProgress = 1f;
        ApplyPosture();

        Debug.Log($"[Student] Camera initialized at '{anchor.name}'.");
    }
    
    private void ApplyPosture()
    {
        if (cameraRig == null || standAnchor == null || sitAnchor == null)
        {
            Debug.Log($"[Student] ApplyPosture skipped - cameraRig={(cameraRig != null)} " +
                     $"standAnchor={(standAnchor != null)} sitAnchor={(sitAnchor != null)}");
            return;
        }

        cameraRig.position = Vector3.Lerp(standAnchor.position, sitAnchor.position, postureProgress);

        if (applyRotation)
        {
            cameraRig.rotation = Quaternion.Slerp(standAnchor.rotation, sitAnchor.rotation, postureProgress);
        }
    }
}

