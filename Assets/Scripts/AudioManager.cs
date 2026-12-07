using System.Collections;
using UnityEngine;
using UnityEngine.Audio;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Musique")]
    [SerializeField] private AudioMixerGroup groupeMusique;
    [SerializeField, Range(0f, 1f)] private float volumeMusique = 0.6f;
    [SerializeField] private float dureeFondu = 1.5f;

    [Header("Effets sonores")]
    [SerializeField] private AudioMixerGroup groupeSFX;
    [SerializeField, Range(0f, 1f)] private float volumeSFX = 1f;
    [Tooltip("Variation aléatoire de la hauteur, pour que les sons répétés ne sonnent pas identiques.")]
    [SerializeField, Range(0f, 0.3f)] private float variationPitch = 0.08f;

    private AudioSource musiqueA;
    private AudioSource musiqueB;
    private AudioSource musiqueActive;
    private AudioSource sfx;
    private Coroutine fondu;

    private void Awake()
    {
        // Singleton : si un AudioManager existe déjà (retour sur une scène), on détruit le doublon
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        musiqueA = CreerSourceMusique();
        musiqueB = CreerSourceMusique();
        musiqueActive = musiqueA;

        sfx = gameObject.AddComponent<AudioSource>();
        sfx.playOnAwake = false;
        sfx.outputAudioMixerGroup = groupeSFX;
        sfx.ignoreListenerPause = true; // les boutons des menus restent audibles pendant la pause
    }

    private AudioSource CreerSourceMusique()
    {
        AudioSource s = gameObject.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.loop = true;
        s.volume = 0f;
        s.outputAudioMixerGroup = groupeMusique;
        return s;
    }

    // ------------------------------------------------------------- Musique

    /// <summary>Joue une musique en boucle avec un fondu enchaîné. Ne fait rien si elle joue déjà.</summary>
    public void PlayMusic(AudioClip clip)
    {
        if (clip == null) return;
        if (musiqueActive.clip == clip && musiqueActive.isPlaying) return;

        AudioSource ancienne = musiqueActive;
        AudioSource nouvelle = (ancienne == musiqueA) ? musiqueB : musiqueA;

        nouvelle.clip = clip;
        nouvelle.volume = 0f;
        nouvelle.Play();
        musiqueActive = nouvelle;

        if (fondu != null) StopCoroutine(fondu);
        fondu = StartCoroutine(Fondu(ancienne, nouvelle));
    }

    public void StopMusic()
    {
        if (fondu != null) StopCoroutine(fondu);
        fondu = StartCoroutine(Fondu(musiqueActive, null));
    }

    private IEnumerator Fondu(AudioSource sortante, AudioSource entrante)
    {
        float debutSortante = sortante.volume;
        float t = 0f;

        while (t < dureeFondu)
        {
            // unscaledDeltaTime : le fondu continue même si le jeu est en pause (Time.timeScale = 0)
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / dureeFondu);
            sortante.volume = Mathf.Lerp(debutSortante, 0f, k);
            if (entrante != null) entrante.volume = Mathf.Lerp(0f, volumeMusique, k);
            yield return null;
        }

        sortante.Stop();
        sortante.volume = 0f;
        if (entrante != null) entrante.volume = volumeMusique;
        fondu = null;
    }

    // ------------------------------------------------------------------ SFX

    /// <summary>Joue un son une fois (2D), avec une légère variation de hauteur. hauteur &lt; 1 = plus grave.</summary>
    public void PlaySFX(AudioClip clip, float volume = 1f, float hauteur = 1f)
    {
        if (clip == null) return;
        sfx.pitch = hauteur * (1f + Random.Range(-variationPitch, variationPitch));
        sfx.PlayOneShot(clip, volume * volumeSFX);
    }

    /// <summary>Raccourci sans risque : ne fait rien s'il n'y a pas d'AudioManager ou pas de clip.</summary>
    public static void Jouer(AudioClip clip, float volume = 1f, float hauteur = 1f)
    {
        if (clip != null && Instance != null) Instance.PlaySFX(clip, volume, hauteur);
    }

    /// <summary>Joue un son au hasard parmi plusieurs (pas, coups, grognements...).</summary>
    public void PlaySFX(AudioClip[] clips, float volume = 1f)
    {
        if (clips == null || clips.Length == 0) return;
        PlaySFX(clips[Random.Range(0, clips.Length)], volume);
    }

    /// <summary>Son 3D à une position (ennemis : grognements, coups).</summary>
    public void PlaySFXAt(AudioClip clip, Vector3 position, float volume = 1f)
    {
        if (clip == null) return;
        AudioSource.PlayClipAtPoint(clip, position, volume * volumeSFX);
    }
}