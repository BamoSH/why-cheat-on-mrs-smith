using System;
using UnityEngine;
using UnityEngine.InputSystem;
using DG.Tweening;
using Unity.VisualScripting;
using Sequence = DG.Tweening.Sequence;

// controller binding on camera components
public class TeacherController : MonoBehaviour
{
    public AudioClip standSound;
    // start game variables
    private InputSystem_Actions input;
    [SerializeField] private Transform playerTransform;
    public bool isStand;

    // event
    public event Action OnChalkThrow;
    public event Action OnChalkThrowRejected;
    public event Action<int> OnChalkCountChanged;
    public event Action<bool> OnPostureChanged;
    [Header("slide")] 
    [SerializeField] private  TeacherTest teacherTest;
    private bool inputEnabled;
    // Shared LT/RT Slide value, scaled to 0-100.
    [field: SerializeField, Range(0f, 100f)]
    public float SlideValue { get; private set; }
    // move tween
    [Header("move")]
    private Sequence postureTween;
    private float cameraStandY;
    private float cameraSitY;
    private float playerStandY;
    private float playerSitY;
    [SerializeField]private bool isThrow = false;
    [SerializeField] private float moveDistance = 1.5f;
    [SerializeField] private float moveDuration = 0.5f;
    [SerializeField] private Ease moveEase = Ease.OutQuad;
    // throw chalk
    [Header("throw chalk")]
    // initial chalk number should be 0, max chalk number should be 5
    public int chalkCount;
    [SerializeField]private int maxChalkCount = 5;
    [SerializeField] private ChalkSpawner chalkSpawner;

    public int ChalkCount => chalkCount;
    public int MaxChalkCount => maxChalkCount;
    public bool HasThrown => isThrow;
    public bool IsStanding => isStand;
    
    private void Awake()
    {
        input = new InputSystem_Actions();
        if (playerTransform == null)
        {
            Debug.Log("Bind player transform in controller!");
            return;
        }
        
        InitPlayerTween();
    }

    private void Update()
    {
        if (!inputEnabled || isStand)
            return;

        UpdateSlideValue();
        teacherTest.Tick(SlideValue, Time.unscaledDeltaTime);
    }

    private void UpdateSlideValue()
    {
        SlideValue =
            Mathf.Clamp01(input.Teacher.Slide.ReadValue<float>()) * 100f;
    }

    private void InitPlayerTween()
    {
        // The scene starts in the seated pose.
        cameraStandY = transform.position.y;
        playerStandY = playerTransform.position.y;

        cameraSitY = cameraStandY - moveDistance;
        playerSitY = playerStandY - moveDistance;
        // Progress 0 is seated; progress 1 is standing.
        isStand = true;

        postureTween = DOTween.Sequence();

        postureTween.Join(
            transform.DOMoveY(cameraSitY, moveDuration)
                .SetEase(moveEase)
        );

        postureTween.Join(
            playerTransform.DOMoveY(playerSitY, moveDuration)
                .SetEase(moveEase)
        );

        postureTween.SetAutoKill(false);
        postureTween.Pause();
    }

    private void OnEnable()
    {
        //subscribe add chalk funcion
        teacherTest.OnChalkEarned += AddChalk;
        
        input.Teacher.StandUp.canceled += OnStandUp;
        input.Teacher.StandUp.started += OnStandUp;
        input.Teacher.SelectRight.performed += OnSelectRight;
        input.Teacher.SelectLeft.performed += OnSelectLeft;
        input.Teacher.SelectMid.performed += OnSelectMid;
    }



    private void OnDisable()
    {
        DisableInput();
        teacherTest.OnChalkEarned -= AddChalk;
        
        input.Teacher.StandUp.canceled -= OnStandUp;
        input.Teacher.StandUp.started -= OnStandUp;
        input.Teacher.SelectRight.performed -= OnSelectRight;
        input.Teacher.SelectLeft.performed -= OnSelectLeft;
        input.Teacher.SelectMid.performed -= OnSelectMid;
    }
    
    // Game Manager controls input enable or not
    public void EnableInput()
    {
        input.Teacher.StandUp.wantsInitialStateCheck = true;
        inputEnabled = true;
        input.Teacher.Enable();

        if (!isStand &&
            teacherTest.State == TeacherTest.SlideState.Idle)
        {
            teacherTest.Begin();
        }
    }
    
    public void DisableInput()
    {
        inputEnabled = false;
        input.Teacher.Disable();
        SlideValue = 0f;
    }
    
    private void OnStandUp(InputAction.CallbackContext obj)
    {
        if (!inputEnabled)
            return;
        if (obj.started) // sit
        {
            SetSitting(true);
        }
        else if (obj.canceled) // stand
        {
            SetSitting(false);
        }
    }

    private void OnDestroy()
    {
        postureTween?.Kill();
        input?.Dispose();
    }

    private void OnSelectRight(InputAction.CallbackContext obj) => Select(SelectDirection.Right);
    private void OnSelectLeft(InputAction.CallbackContext obj) => Select(SelectDirection.Left);
    private void OnSelectMid(InputAction.CallbackContext obj) => Select(SelectDirection.Mid);

    private void Select(SelectDirection select)
    {
        if (!inputEnabled || !isStand)
            return;

        if (chalkCount <= 0 || isThrow)
        {
            OnChalkThrowRejected?.Invoke();
            return;
        }

        ThrowChalk(select);
    }

    private void ThrowChalk(SelectDirection direction)
    {
        chalkSpawner.Launch(direction);
        chalkCount--;
        isThrow = true;
        OnChalkCountChanged?.Invoke(chalkCount);
        OnChalkThrow?.Invoke();
    }

    public void SetSitting(bool sitting)
    {
        if (isStand == !sitting)
            return;
        
        isStand = !sitting;

        if (sitting)
        {
            // stand to sit
            isThrow = false;
            postureTween?.PlayForward();
            
            
            if (inputEnabled)
                teacherTest.Begin();
        }
        else
        {
            teacherTest.Stop();
            SlideValue = 0f;
            
            // sit to stand
            AudioManager.Instance.PlaySFX(standSound);
            postureTween?.PlayBackwards();
        }

        OnPostureChanged?.Invoke(isStand);
    }
    
    private void AddChalk()
    {
        int previousCount = chalkCount;
        chalkCount = Mathf.Min(chalkCount + 1, maxChalkCount);

        if (chalkCount != previousCount)
            OnChalkCountChanged?.Invoke(chalkCount);
        
        Debug.Log(
            $"[TeacherController] Chalk added: " +
            $"{previousCount} -> {chalkCount}"
        );
    }
}
