using UnityEngine;

namespace SwordBound.Enemies
{
    /// <summary>
    /// Sons 3D d'un ennemi : coup reçu, mort et début d'attaque. Le son vient de l'ennemi
    /// (plus faible quand il est loin). Sur le boss, « hauteur » est plus basse : sons plus graves.
    /// Aucun lien avec les scripts du joueur ni avec l'AudioManager (assembly séparé).
    /// </summary>
    [RequireComponent(typeof(EnemyHealth))]
    public class EnemyAudio : MonoBehaviour
    {
        [SerializeField] private AudioClip sonTouche;
        [SerializeField] private AudioClip sonMort;
        [SerializeField] private AudioClip sonAttaque;
        [SerializeField, Range(0f, 1f)] private float volume = 0.45f;
        [Tooltip("1 = normal, moins de 1 = plus grave (boss).")]
        [SerializeField, Range(0.5f, 1.5f)] private float hauteur = 1f;
        [SerializeField, Range(0f, 0.3f)] private float variationHauteur = 0.08f;
        [SerializeField, Min(0.1f)] private float distanceMin = 2f;
        [SerializeField, Min(1f)] private float distanceMax = 25f;

        private EnemyHealth health;
        private EnemyAI ai;
        private AudioSource source;

        /// <summary>Dernier clip joué (utile pour les tests).</summary>
        public AudioClip DernierSon { get; private set; }

        private void Awake()
        {
            health = GetComponent<EnemyHealth>();
            ai = GetComponent<EnemyAI>();
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = distanceMin;
            source.maxDistance = distanceMax;
            source.dopplerLevel = 0f;
        }

        private void OnEnable()
        {
            health.OnHealthChanged += SurVie;
            health.OnDied += SurMort;
            if (ai != null) ai.OnAttackStarted += SurAttaque;
        }

        private void OnDisable()
        {
            health.OnHealthChanged -= SurVie;
            health.OnDied -= SurMort;
            if (ai != null) ai.OnAttackStarted -= SurAttaque;
        }

        private void SurVie(int courants, int max)
        {
            // SetMaxHealth remet les PV au max (pas de son) ; un coup non mortel laisse 0 < PV < max.
            if (courants > 0 && courants < max) Jouer(sonTouche);
        }

        private void SurMort(EnemyHealth _) => Jouer(sonMort);

        private void SurAttaque() => Jouer(sonAttaque);

        private void Jouer(AudioClip clip)
        {
            if (clip == null) return;
            source.pitch = hauteur * (1f + Random.Range(-variationHauteur, variationHauteur));
            source.PlayOneShot(clip, volume);
            DernierSon = clip;
        }
    }
}
