using DG.Tweening;
using UnityEngine;

public class ChalkSpawner : MonoBehaviour
{
    public AudioClip chalkThrowSound;
    // tween animation 
    public Ease ani;
    [SerializeField] private Rigidbody chalk;
    [Header("Parabola variables")]
    [SerializeField] private Transform startPos;
    [SerializeField] private Transform[] endPos = new Transform[3];
    [SerializeField] private float duration = 1f;
    [Tooltip("unused temporarily")]
    [SerializeField] private float peak = 2f;
    private Rigidbody chalkRigidbody;

    private void Awake()
    {
    }

    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        // Launch(SelectDirection.Left);
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void Launch(SelectDirection direction)
    {
        AudioManager.Instance.PlaySFX(chalkThrowSound);
        int index = (int)direction;
        Vector3 start = startPos.position;
        Vector3 target = endPos[index].position;
        Vector3 targetDirection = target - start;
        Quaternion spawnRotation = targetDirection.sqrMagnitude > Mathf.Epsilon
            ? Quaternion.LookRotation(targetDirection, Vector3.up)
            : chalk.rotation;
        Vector3 velocity = CalculateVelocity(start, target, duration);
        Rigidbody newChalk = Instantiate(chalk, start, spawnRotation, transform);
        newChalk.linearVelocity = velocity;
    }

    private Vector3 CalculateVelocity(Vector3 start, Vector3 target, float time)
    {
        // calculate real velocity through physical formula
        Vector3 displacement = target - start;
        Vector3 gravity = Physics.gravity;
        Vector3 velocity = displacement / time - 0.5f * gravity * time;
        return velocity;
    }
    // use tween animation directly
    // public void Throw(Vector3 target)
    // {
    //     Vector3 start = startPos.position;
    //     Vector3 middle = Vector3.Lerp(start, target, 0.5f);
    //     Vector3 peak = middle + Vector3.up * this.peak;
    //     rb.isKinematic = true;
    //     rb.useGravity = false;
    //     Vector3[] path = new[] { peak, target };
    //     transform
    //         .DOPath(path, duration, PathType.CatmullRom)
    //         .SetEase(ani)
    //         .OnComplete(() =>
    //         {
    //         });
    // }
}
