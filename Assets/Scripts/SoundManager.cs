using UnityEngine;
using UnityEngine.UI;

public class SoundManager : MonoBehaviour
{
    public static SoundManager instance;
    public AudioSource audioSource;

    [Header("Audio Clips")]
    public AudioClip selectLetterClip;
    public AudioClip correctWordClip;
    public AudioClip wrongWordClip;
    public AudioClip winLevelClip;

    [Header("Mute Settings")]
    public bool isMuted = false;
    public Sprite soundOnIcon;
    public Sprite soundOffIcon;
    public Image soundButtonImage;

    void Awake()
    {
        // Khởi tạo người chỉ huy mới nhất mỗi khi load màn
        instance = this;
        isMuted = PlayerPrefs.GetInt("IsMuted", 0) == 1;
    }

    void Start()
    {
        UpdateSoundIcon();
    }

    public void ToggleSound()
    {
        isMuted = !isMuted;
        PlayerPrefs.SetInt("IsMuted", isMuted ? 1 : 0);
        PlayerPrefs.Save();
        UpdateSoundIcon();
    }

    void UpdateSoundIcon()
    {
        if (soundButtonImage != null)
        {
            soundButtonImage.sprite = isMuted ? soundOffIcon : soundOnIcon;
        }
    }

    public void PlaySelect() { if (!isMuted && selectLetterClip != null) audioSource.PlayOneShot(selectLetterClip); }
    public void PlayCorrect() { if (!isMuted && correctWordClip != null) audioSource.PlayOneShot(correctWordClip); }
    public void PlayWrong() { if (!isMuted && wrongWordClip != null) audioSource.PlayOneShot(wrongWordClip); }
    public void PlayWin() { if (!isMuted && winLevelClip != null) audioSource.PlayOneShot(winLevelClip); }
}