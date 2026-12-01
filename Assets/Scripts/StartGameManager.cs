using System;
using System.Collections;
using UnityEngine;

public class StartGameManager : MonoBehaviour
{
    public AudioClip startSound;

    [SerializeField] private StudentController student;
    [SerializeField] private TeacherController teacher;
    [SerializeField] private StudentGameManager studentGameManager;
    [SerializeField] private DualDisplayIntroManager introManager;
    [SerializeField] private float pressTime = 3f;

    private float currentPressTime;
    private bool starting;
    private bool gameStart;

    public bool Gamestart => gameStart;
    public float HoldProgress => Mathf.Clamp01(currentPressTime / pressTime);

    public event Action OnGameStarted;

    private IEnumerator Start()
    {
        student.DisableInput();
        teacher.DisableInput();

        yield return null;

        if (GameEndManager.RestartRequested)
        {
            GameEndManager.ClearRestartRequest();
            introManager.BeginIntro();
        }
    }

    private void LateUpdate()
    {
        if (starting || gameStart) return;

        if (introManager.BothReadyAndHolding)
        {
            currentPressTime += Time.deltaTime;

            if (currentPressTime >= pressTime)
            {
                starting = true;
                currentPressTime = pressTime;
                StartCoroutine(StartGame());
            }
        }
        else
        {
            currentPressTime = 0f;
        }
    }

    private IEnumerator StartGame()
    {
        yield return introManager.ExitIntro();

        gameStart = true;

        if (startSound != null)
            AudioManager.Instance.PlaySFX(startSound);

        teacher.EnableInput();
        studentGameManager.BeginRound();

        OnGameStarted?.Invoke();
    }
}