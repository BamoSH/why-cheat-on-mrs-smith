using System;
using UnityEngine;
using Random = UnityEngine.Random;

public class ChooseStudentManager : MonoBehaviour
{
    public AudioClip invalid;
    public AudioClip valid;
    public AudioClip bgm;
    [SerializeField] private HitStudent[] students;
    
    [SerializeField] private ClassroomManager classroom;

    public HitStudent validStudent;

    public event Action<HitStudent, bool> OnStudentHitResolved;
    public StudentGameManager gameManager;
    public void StartGame()
    {
        if (gameManager != null)
        {
            gameManager.hitCount = 0;
        }
        else
        {
            Debug.LogError("[ChooseStudent] StudentGameManager is not assigned; hit count cannot be reset.", this);
        }

        SelectPlayerStudent();
    }

    private void Start()
    {
        StartGame();
        AudioManager.Instance.PlayBGM(bgm);
    }
    
    private void SelectPlayerStudent()
    {
        if (students == null || students.Length == 0)
        {
            Debug.Log("No students assigned");
            return;
        }

        validStudent = students[Random.Range(0, students.Length)];
        Debug.Log($"Valid Student: {validStudent.Direction}");

        if (classroom != null)
        {
            classroom.ResolvePlayerSeat(validStudent);
        }
        else
        {
            Debug.LogWarning("[ChooseStudent] No ClassroomManager assigned - the player's seat " +
                             "will never be marked, so their own body will keep running NPC " +
                             "(decoy) behaviour too and can randomly stand up on its own.");
        }
    }

    public void IsHitStudentValid(HitStudent student)
    {
        bool correct = student == validStudent;
        if (correct)
        {
            if (gameManager != null)
            {
                gameManager.hitCount++;
            }
            else
            {
                Debug.LogError("[ChooseStudent] StudentGameManager is not assigned; hit count cannot be increased.", this);
            }
        }

        OnStudentHitResolved?.Invoke(student, correct);

        if (correct)
        {
            AudioManager.Instance.PlaySFX(valid);
            Debug.Log("Student is valid");
        }
        else
        {
            AudioManager.Instance.PlaySFX(invalid);
            Debug.Log("Student is invalid");
        }
    }
}

