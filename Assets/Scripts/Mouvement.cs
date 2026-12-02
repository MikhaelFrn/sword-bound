using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(CapsuleCollider))]
public class ControleurRobot3D : MonoBehaviour
{
    [Header("Déplacement")]
    [SerializeField] private float vitesse = 5f;
    [SerializeField] private float multiplicateurSprint = 1.6f;
    [SerializeField] private float multiplicateurAccroupi = 0.5f;

    [Header("Saut")]
    [SerializeField] private float hauteurSaut = 1.2f;
    [SerializeField] private float tempsCoyote = 0.12f;
    [SerializeField] private float tamponSaut = 0.15f;

    [Header("Accroupi")]
    [SerializeField] private KeyCode toucheAccroupi = KeyCode.LeftControl;
    [SerializeField] private float hauteurAccroupie = 1.0f;
    [SerializeField] private float vitesseTransition = 10f;
    [Tooltip("Le PlayerCameraRig (enfant du Player).")]
    [SerializeField] private Transform rigCamera;

    [Header("Animation")]
    [Tooltip("Laisser vide : cherché automatiquement dans le Player et ses enfants.")]
    [SerializeField] private Animator animator;
    [SerializeField] private float lissageAnimation = 0.1f;

    // Paramètres de l'Animator (hashés une seule fois, plus rapide que des strings)
    private static readonly int AnimMoveX = Animator.StringToHash("MoveX");
    private static readonly int AnimMoveY = Animator.StringToHash("MoveY");
    private static readonly int AnimVitesse = Animator.StringToHash("Vitesse");
    private static readonly int AnimAccroupi = Animator.StringToHash("Accroupi");
    private static readonly int AnimAuSol = Animator.StringToHash("AuSol");
    private static readonly int AnimSaut = Animator.StringToHash("Saut");

    private Rigidbody corps;
    private CapsuleCollider capsule;
    private Vector3 direction;
    private Vector2 entree;
    private bool sprint;
    private bool auSol;
    private float tempsDepuisSol = 999f;
    private float tempsDepuisAppui = 999f;
    private bool sautDeclenche;

    // Accroupi
    private bool accroupi;
    private float hauteurDebout;
    private float basCapsule;
    private float camYDebout;
    private float camYAccroupi;
    private readonly Collider[] tampon = new Collider[8];

    /// <summary>Vrai quand le joueur est accroupi (utile pour le script de combat).</summary>
    public bool EstAccroupi => accroupi;
    public bool EstAuSol => tempsDepuisSol <= 0.2f;
    public bool EstEnSprint => sprint;

    private void Awake()
    {
        corps = GetComponent<Rigidbody>();
        capsule = GetComponent<CapsuleCollider>();
        if (animator == null) animator = GetComponentInChildren<Animator>();

        hauteurDebout = capsule.height;
        basCapsule = capsule.center.y - capsule.height / 2f;

        if (rigCamera != null)
        {
            camYDebout = rigCamera.localPosition.y;
            camYAccroupi = camYDebout - (hauteurDebout - hauteurAccroupie);
        }
    }

    private void Update()
    {
        entree = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));

        direction = Vector3.ClampMagnitude(
            transform.right * entree.x + transform.forward * entree.y,
            1f
        );

        bool veutAccroupi = Input.GetKey(toucheAccroupi);
        if (veutAccroupi)
        {
            accroupi = true;
        }
        else if (accroupi && PeutSeLever())
        {
            accroupi = false;
        }

        sprint = Input.GetKey(KeyCode.LeftShift) && !accroupi;

        if (Input.GetKeyDown(KeyCode.Space))
        {
            tempsDepuisAppui = 0f;
        }

        MettreAJourHitboxEtCamera();
        MettreAJourAnimator();
    }

    private void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;

        Vector3 pieds = transform.position + Vector3.up * (basCapsule + capsule.radius);
        bool toucheSol = Physics.SphereCast(
            pieds, capsule.radius * 0.9f, Vector3.down, out _,
            0.25f, ~0, QueryTriggerInteraction.Ignore);
        // (ignore notre propre collider : voir la note ci-dessous)

        if (toucheSol) tempsDepuisSol = 0f;
        else tempsDepuisSol += dt;

        float vitesseActuelle = vitesse;
        if (accroupi) vitesseActuelle *= multiplicateurAccroupi;
        else if (sprint) vitesseActuelle *= multiplicateurSprint;

        Vector3 v = corps.linearVelocity;
        v.x = direction.x * vitesseActuelle;
        v.z = direction.z * vitesseActuelle;

        if (!accroupi && tempsDepuisAppui <= tamponSaut && tempsDepuisSol <= tempsCoyote)
        {
            v.y = Mathf.Sqrt(2f * -Physics.gravity.y * hauteurSaut);
            tempsDepuisAppui = 999f;
            tempsDepuisSol = 999f;
            sautDeclenche = true; // lu dans Update pour déclencher l'animation
        }

        corps.linearVelocity = v;
    }


    // ------------------------------------------------------------ Animation

    private void MettreAJourAnimator()
    {
        if (animator == null) return;

        // 1 = marche, 2 = course. Le blend tree interpole entre les deux.
        float echelle = sprint ? 2f : 1f;
        float moveX = entree.x * echelle;
        float moveY = entree.y * echelle;

        animator.SetFloat(AnimMoveX, moveX, lissageAnimation, Time.deltaTime);
        animator.SetFloat(AnimMoveY, moveY, lissageAnimation, Time.deltaTime);

        // Pour le blend tree accroupi (1D) : 0 = immobile, 1 = en mouvement
        animator.SetFloat(AnimVitesse, entree.magnitude > 0.01f ? 1f : 0f, lissageAnimation, Time.deltaTime);

        animator.SetBool(AnimAccroupi, accroupi);
        animator.SetBool(AnimAuSol, EstAuSol);

        if (sautDeclenche)
        {
            animator.SetTrigger(AnimSaut);
            sautDeclenche = false;
        }
    }

    // ------------------------------------------------------------ Accroupi

    private void MettreAJourHitboxEtCamera()
    {
        float hauteurCible = accroupi ? hauteurAccroupie : hauteurDebout;
        float t = 1f - Mathf.Exp(-vitesseTransition * Time.deltaTime);

        float h = Mathf.Lerp(capsule.height, hauteurCible, t);
        if (Mathf.Abs(h - hauteurCible) < 0.001f) h = hauteurCible;
        capsule.height = h;
        capsule.center = new Vector3(capsule.center.x, basCapsule + h / 2f, capsule.center.z);

        if (rigCamera != null)
        {
            Vector3 p = rigCamera.localPosition;
            p.y = Mathf.Lerp(p.y, accroupi ? camYAccroupi : camYDebout, t);
            rigCamera.localPosition = p;
        }
    }

    private bool PeutSeLever()
    {
        float rayon = capsule.radius * 0.95f;
        Vector3 pieds = transform.position + Vector3.up * basCapsule;
        Vector3 p1 = pieds + Vector3.up * capsule.radius;
        Vector3 p2 = pieds + Vector3.up * (hauteurDebout - capsule.radius);

        int n = Physics.OverlapCapsuleNonAlloc(p1, p2, rayon, tampon, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            if (!tampon[i].transform.IsChildOf(transform))
            {
                return false;
            }
        }
        return true;
    }
}