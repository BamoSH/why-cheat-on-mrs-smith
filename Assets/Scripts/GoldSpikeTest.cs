using UnityEngine;

public class GoldSpikeTest : MonoBehaviour
{
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private float speed;

    private Rigidbody rb;
    public AudioClip testSoundClip;
    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        rb = gameObject.GetComponent<Rigidbody>();
    }

    // Update is called once per frame
    void Update()
    {
        if (Input.anyKeyDown)
        {
            rb.AddForce(Vector3.up * speed, ForceMode.Impulse);
            if (testSoundClip != null)
            {
                audioSource.PlayOneShot(testSoundClip);
            }
        }
        
    }
}
