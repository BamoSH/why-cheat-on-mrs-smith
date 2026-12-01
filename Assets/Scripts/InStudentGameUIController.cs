using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class InStudentGameUIController : MonoBehaviour
{
    private const int HitCountSpriteCount = 6;

    [Header("Game References")]
    [SerializeField] private TeacherController teacher;
    [SerializeField] private ClassroomManager classroom;
    [SerializeField] private StartGameManager startGameManager;
    [SerializeField] private StudentGameManager roundManager;
    [SerializeField] private ChooseStudentManager chooseStudentManager;

    [Header("Visibility")]
    [SerializeField] private GameObject studentInGameRoot;

    [Header("Posture Images")]
    [SerializeField] private Image teacherPostureImage;
    [SerializeField] private Image npcPostureImage;

    [Header("Teacher Posture Sprites")]
    [SerializeField] private Sprite teacherStandingSprite;
    [SerializeField] private Sprite teacherSeatedSprite;

    [Header("NPC Posture Sprites")]
    [SerializeField] private Sprite npcStandingSprite;
    [SerializeField] private Sprite npcSeatedSprite;

    [Header("Student Hit Count")]
    [SerializeField] private Image hitCountImage;
    [Tooltip("Assign remain_chalk_00 through remain_chalk_05 in numeric order.")]
    [SerializeField] private Sprite[] hitCountSprites = new Sprite[HitCountSpriteCount];

    private bool hasLoggedConfigurationError;

    private void OnEnable()
    {
        ValidateConfiguration();

        if (teacher != null)
            teacher.OnPostureChanged += RefreshTeacherPosture;

        if (classroom != null)
            classroom.OnAnyNpcPostureChanged += RefreshNpcPosture;

        if (startGameManager != null)
            startGameManager.OnGameStarted += OnGameStarted;

        if (roundManager != null)
            roundManager.OnRoundOver += OnRoundOver;

        if (chooseStudentManager != null)
            chooseStudentManager.OnStudentHitResolved += OnStudentHitResolved;

        RefreshPostures();
        RefreshHitCount();
        RefreshInGameVisibility();
    }

    private void OnDisable()
    {
        if (teacher != null)
            teacher.OnPostureChanged -= RefreshTeacherPosture;

        if (classroom != null)
            classroom.OnAnyNpcPostureChanged -= RefreshNpcPosture;

        if (startGameManager != null)
            startGameManager.OnGameStarted -= OnGameStarted;

        if (roundManager != null)
            roundManager.OnRoundOver -= OnRoundOver;

        if (chooseStudentManager != null)
            chooseStudentManager.OnStudentHitResolved -= OnStudentHitResolved;
    }

    private void OnGameStarted()
    {
        RefreshPostures();
        RefreshHitCount();
        RefreshInGameVisibility();
    }

    private void OnRoundOver(RoundResult result, ExamScore score)
    {
        RefreshPostures();
        RefreshHitCount();
        RefreshInGameVisibility();
    }

    private void OnStudentHitResolved(HitStudent student, bool correct)
    {
        if (correct)
            RefreshHitCount();
    }

    private void RefreshPostures()
    {
        RefreshTeacherPosture(teacher != null && teacher.IsStanding);
        RefreshNpcPosture(classroom != null && classroom.AnyNpcStanding);
        
    }

    private void RefreshTeacherPosture(bool standing)
    {
        SetPostureSprite(
            teacherPostureImage,
            standing ? teacherStandingSprite : teacherSeatedSprite
        );
    }

    private void RefreshNpcPosture(bool standing)
    {
        SetPostureSprite(
            npcPostureImage,
            standing ? npcStandingSprite : npcSeatedSprite
        );
    }

    private static void SetPostureSprite(Image image, Sprite sprite)
    {
        if (image == null) return;

        image.sprite = sprite;
        image.enabled = sprite != null;
    }

    private void RefreshHitCount()
    {
        if (hitCountImage == null || roundManager == null)
            return;

        if (hitCountSprites == null || hitCountSprites.Length != HitCountSpriteCount)
        {
            LogConfigurationErrorOnce(
                $"Hit Count Sprites must contain exactly {HitCountSpriteCount} sprites " +
                "(remain_chalk_00 through remain_chalk_05)."
            );
            hitCountImage.enabled = false;
            return;
        }

        int spriteIndex = Mathf.Clamp(roundManager.hitCount, 0, HitCountSpriteCount - 1);
        Sprite sprite = hitCountSprites[spriteIndex];

        hitCountImage.sprite = sprite;
        hitCountImage.enabled = sprite != null;

        if (sprite == null)
        {
            LogConfigurationErrorOnce(
                $"Hit Count Sprites element {spriteIndex} is not assigned. " +
                $"Bind remain_chalk_{spriteIndex:00}."
            );
        }
    }

    private void RefreshInGameVisibility()
    {
        if (studentInGameRoot == null || studentInGameRoot == gameObject) return;

        bool shouldShow =
            startGameManager != null &&
            roundManager != null &&
            startGameManager.Gamestart &&
            !roundManager.IsOver;

        studentInGameRoot.SetActive(shouldShow);
    }

    private void ValidateConfiguration()
    {
        if (hasLoggedConfigurationError)
            return;

        List<string> missing = new List<string>();

        if (teacher == null) missing.Add(nameof(teacher));
        if (classroom == null) missing.Add(nameof(classroom));
        if (startGameManager == null) missing.Add(nameof(startGameManager));
        if (roundManager == null) missing.Add(nameof(roundManager));
        if (chooseStudentManager == null) missing.Add(nameof(chooseStudentManager));
        if (studentInGameRoot == null) missing.Add(nameof(studentInGameRoot));
        if (hitCountImage == null) missing.Add(nameof(hitCountImage));

        if (hitCountSprites == null || hitCountSprites.Length != HitCountSpriteCount)
        {
            missing.Add($"{nameof(hitCountSprites)} (exactly {HitCountSpriteCount} elements required)");
        }
        else
        {
            for (int i = 0; i < hitCountSprites.Length; i++)
            {
                if (hitCountSprites[i] == null)
                    missing.Add($"{nameof(hitCountSprites)}[{i}]");
            }
        }

        if (missing.Count > 0)
        {
            LogConfigurationErrorOnce("Missing Inspector references: " + string.Join(", ", missing) + ".");
        }
    }

    private void LogConfigurationErrorOnce(string message)
    {
        if (hasLoggedConfigurationError)
            return;

        hasLoggedConfigurationError = true;
        Debug.LogError($"[InStudentGameUIController] {message}", this);
    }

    private void OnValidate()
    {
        if (hitCountSprites == null)
        {
            hitCountSprites = new Sprite[HitCountSpriteCount];
        }
        else if (hitCountSprites.Length != HitCountSpriteCount)
        {
            System.Array.Resize(ref hitCountSprites, HitCountSpriteCount);
        }
    }
}
