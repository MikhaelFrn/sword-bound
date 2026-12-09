using UnityEngine;

public class MusiqueMenu : MonoBehaviour
{
    [SerializeField] private AudioClip musique;

    private void Start()
    {
        AudioListener.pause = false;

        Debug.Log("[MusiqueMenu] listeners: " +
                  FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Length +
                  " | AudioListener.volume: " + AudioListener.volume +
                  " | AudioManager: " + (AudioManager.Instance != null));

        if (AudioManager.Instance == null) return;
        if (musique != null) AudioManager.Instance.PlayMusic(musique);
        else AudioManager.Instance.StopMusic();
    }
}