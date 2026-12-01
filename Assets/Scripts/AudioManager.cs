using System;
using UnityEngine;

public class AudioManager : MonoBehaviour
{
    // todo stand audio too slow
    public static AudioManager Instance { get; private set; }

    [SerializeField] private AudioSource bgmSource;
    [SerializeField] private AudioSource sfxSource;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }
    
    public void PlaySFX(AudioClip clip, float volume = 1f)
    {
        if (clip == null)
            return;

        sfxSource.PlayOneShot(clip, volume);
    }
    
    public void PlayBGM(AudioClip clip, float volume = 1f)
    {
        if (clip == null)
            return;

        if (bgmSource.clip == clip && bgmSource.isPlaying)
            return;

        bgmSource.Stop();
        bgmSource.clip = clip;
        bgmSource.volume = 0.1f;
        bgmSource.loop = true;
        bgmSource.Play();
    }
    
    public void StopBGM()
    {
        bgmSource.Stop();
    }
}
