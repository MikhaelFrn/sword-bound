using UnityEngine;
using SwordBound.Enemies;

/// <summary>À mettre sur tout ce qui peut être frappé (ennemis, mannequin de test...).</summary>
public interface IDegats
{
    void RecevoirDegats(float degats, Vector3 origine);
}

public class CombatJoueur : MonoBehaviour
{
    [Header("Attaque")]
    [Tooltip("Le PlayerCameraRig : le coup part de là, vers l'avant.")]
    [SerializeField] private Transform origine;
    [SerializeField] private float degats = 20f;
    [SerializeField] private float portee = 2.2f;
    [SerializeField] private float rayon = 0.5f;
    [Tooltip("Délai entre le clic et le moment où le coup touche (à caler sur l'animation).")]
    [SerializeField] private float delaiImpact = 0.3f;
    [SerializeField] private float dureeAttaque = 0.8f;
    [SerializeField] private LayerMask couchesCibles = ~0;

    [Header("Animation")]
    [SerializeField] private Animator animator;

    [Header("Sons")]
    [SerializeField] private AudioClip sonCoupVide;
    [SerializeField] private AudioClip sonCoupTouche;
    [SerializeField, Range(0f, 1f)] private float volumeSons = 0.35f;

    private static readonly int AnimAttaque = Animator.StringToHash("Attaque");
    private static readonly int AnimBloque = Animator.StringToHash("Bloque");

    private float tempsAttaque = -1f;   // -1 = pas en train d'attaquer
    private bool impactFait;

    public bool EstEnAttaque => tempsAttaque >= 0f;
    public bool EstBloque { get; private set; }

    private void Awake()
    {
        if (animator == null) animator = GetComponentInChildren<Animator>();
    }

    private void Update()
    {
        if (Time.timeScale <= 0f) return;

        // Bloquer : clic droit maintenu, impossible pendant une attaque
        EstBloque = Input.GetMouseButton(1) && !EstEnAttaque;
        if (animator != null) animator.SetBool(AnimBloque, EstBloque);

        // Attaquer : clic gauche
        if (Input.GetMouseButtonDown(0) && !EstEnAttaque && !EstBloque)
        {
            tempsAttaque = 0f;
            impactFait = false;
            if (animator != null) animator.SetTrigger(AnimAttaque);
        }

        if (EstEnAttaque)
        {
            tempsAttaque += Time.deltaTime;

            if (!impactFait && tempsAttaque >= delaiImpact)
            {
                impactFait = true;
                Frapper();
            }

            if (tempsAttaque >= dureeAttaque) tempsAttaque = -1f;
        }
    }

    private void Frapper()
    {
        Transform o = origine != null ? origine : transform;
        RaycastHit[] touches = Physics.SphereCastAll(
            o.position, rayon, o.forward, portee, couchesCibles, QueryTriggerInteraction.Ignore);

        var dejaTouches = new System.Collections.Generic.HashSet<Component>();
        bool aTouche = false;

        foreach (RaycastHit h in touches)
        {
            if (h.collider.transform.IsChildOf(transform)) continue;

            IDamageable cible = h.collider.GetComponentInParent<IDamageable>();
            if (cible is Component c && !cible.IsDead && dejaTouches.Add(c))
            {
                cible.TakeDamage(Mathf.RoundToInt(degats));
                aTouche = true;
            }
        }

        AudioManager.Jouer(aTouche ? sonCoupTouche : sonCoupVide, volumeSons);
    }

    private void OnDrawGizmosSelected()
    {
        Transform o = origine != null ? origine : transform;
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(o.position + o.forward * portee, rayon);
    }
}