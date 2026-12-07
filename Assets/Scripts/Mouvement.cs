using System.Collections.Generic;
using UnityEngine;
using SwordBound.Enemies;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(CapsuleCollider))]
public class ControleurRobot3D : MonoBehaviour, IDegats, IDamageable
{
    [Header("Déplacement")]
    [SerializeField] private float vitesse = 5f;
    [SerializeField] private float multiplicateurSprint = 1.6f;
    [SerializeField] private float multiplicateurAccroupi = 0.5f;

    [Header("Saut")]
    [SerializeField] private float hauteurSaut = 1.2f;
    [SerializeField] private float tempsCoyote = 0.12f;
    [SerializeField] private float tamponSaut = 0.15f;

    [Header("Marches")]
    [Tooltip("Hauteur maximale (m) d'une marche ou d'un rebord franchi en marchant, sans sauter.")]
    [SerializeField, Range(0f, 0.5f)] private float hauteurMarche = 0.35f;

    [Header("Accroupi")]
    [SerializeField] private KeyCode toucheAccroupi = KeyCode.LeftControl;
    [SerializeField] private float hauteurAccroupie = 1.0f;
    [SerializeField] private float vitesseTransition = 10f;
    [Tooltip("Le PlayerCameraRig (enfant du Player).")]
    [SerializeField] private Transform rigCamera;

    [Header("Vie")]
    [SerializeField] private int pointsDeVieMax = 100;
    [Tooltip("Part des dégâts gardée quand on bloque de face (0.2 = 80 % de réduction).")]
    [SerializeField, Range(0f, 1f)] private float degatsEnBlocage = 0.2f;
    [Tooltip("Angle (degrés) devant le joueur dans lequel le bouclier protège.")]
    [SerializeField] private float angleBlocage = 100f;
    [Tooltip("Délai (s) entre la mort et le rechargement du niveau. 0 = pas de rechargement automatique.")]
    [SerializeField, Min(0f)] private float delaiRedemarrage = 3f;
    [Tooltip("Laisser vide : cherché automatiquement.")]
    [SerializeField] private CombatJoueur combat;
    [Tooltip("Laisser vide : cherché automatiquement dans les enfants.")]
    [SerializeField] private CameraLook cameraLook;

    [Header("HUD")]
    [Tooltip("Laisser vide : cherché automatiquement dans la scène.")]
    [SerializeField] private HUDController hud;

    [Header("Sons")]
    [SerializeField] private AudioClip sonTouche;
    [SerializeField] private AudioClip sonBlocage;
    [SerializeField] private AudioClip sonMort;
    [SerializeField] private AudioClip sonRamassage;
    [SerializeField, Range(0f, 1f)] private float volumeSons = 0.45f;

    [Header("Ramassage")]
    [SerializeField] private KeyCode toucheRamasser = KeyCode.E;
    [SerializeField] private float porteeRamassage = 1.5f;
    [SerializeField] private string tagRamassable = "Ramassable";

    [Header("Animation")]
    [Tooltip("Laisser vide : cherché automatiquement dans le Player et ses enfants.")]
    [SerializeField] private Animator animator;
    [SerializeField] private float lissageAnimation = 0.1f;

    // Paramètres de l'Animator
    private static readonly int AnimMoveX = Animator.StringToHash("MoveX");
    private static readonly int AnimMoveY = Animator.StringToHash("MoveY");
    private static readonly int AnimVitesse = Animator.StringToHash("Vitesse");
    private static readonly int AnimAccroupi = Animator.StringToHash("Accroupi");
    private static readonly int AnimAuSol = Animator.StringToHash("AuSol");
    private static readonly int AnimSaut = Animator.StringToHash("Saut");
    private static readonly int AnimMort = Animator.StringToHash("Mort");

    private Rigidbody corps;
    private CapsuleCollider capsule;
    private Vector3 direction;
    private Vector2 entree;
    private bool sprint;
    private float tempsDepuisSol = 999f;
    private float tempsDepuisAppui = 999f;
    private bool sautDeclenche;

    // Accroupi
    private bool accroupi;
    private bool accroupiAffiche;
    private float hauteurDebout;
    private float basCapsule;
    private float camYDebout;
    private float camYAccroupi;
    private readonly Collider[] tampon = new Collider[8];
    private readonly RaycastHit[] rayons = new RaycastHit[8];

    // Vie
    private int pointsDeVie;
    private bool estMort;

    // Inventaire
    private readonly List<GameObject> inventaire = new List<GameObject>();

    public bool EstAccroupi => accroupi;
    public bool EstAuSol => tempsDepuisSol <= 0.2f;
    public bool EstEnSprint => sprint;
    public bool EstMort => estMort;

    /// <summary>Appelé une fois, quand la vie du joueur tombe à zéro (écran de défaite).</summary>
    public event System.Action Mort;
    public int PointsDeVie => pointsDeVie;
    public int PointsDeVieMax => pointsDeVieMax;
    public IReadOnlyList<GameObject> Inventaire => inventaire;

    // IDamageable : appelé par EnemyAI
    public bool IsDead => estMort;
    public void TakeDamage(int amount) => RecevoirDegats(amount, transform.position);

    private void Awake()
    {
        corps = GetComponent<Rigidbody>();
        capsule = GetComponent<CapsuleCollider>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (combat == null) combat = GetComponent<CombatJoueur>();
        if (cameraLook == null) cameraLook = GetComponentInChildren<CameraLook>();
        if (hud == null) hud = FindFirstObjectByType<HUDController>();

        hauteurDebout = capsule.height;
        basCapsule = capsule.center.y - capsule.height / 2f;

        if (rigCamera != null)
        {
            camYDebout = rigCamera.localPosition.y;
            camYAccroupi = camYDebout - (hauteurDebout - hauteurAccroupie);
        }

        // Commence avec la vie pleine
        pointsDeVie = pointsDeVieMax;
    }

    private void Start()
    {
        // Premier affichage du HUD (barre pleine, 0 objet, debout)
        MettreAJourVieHud();
        if (hud != null)
        {
            hud.SetItemCount(inventaire.Count);
            hud.SetCrouching(false);
        }
    }

    private void Update()
    {
        // Ignore les touches si le joueur est mort ou si le jeu est en pause
        if (estMort || PauseMenu.IsPaused) return;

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

        // Prévient le HUD seulement quand l'état change
        if (accroupi != accroupiAffiche)
        {
            accroupiAffiche = accroupi;
            if (hud != null) hud.SetCrouching(accroupi);
        }

        sprint = Input.GetKey(KeyCode.LeftShift) && !accroupi;

        if (Input.GetKeyDown(KeyCode.Space))
        {
            tempsDepuisAppui = 0f;
        }

        // Ramasse un objet avec la touche E
        if (Input.GetKeyDown(toucheRamasser))
        {
            Ramasser();
        }

        MettreAJourHitboxEtCamera();
        MettreAJourAnimator();
    }

    private void FixedUpdate()
    {
        // Arrête le joueur s'il est mort (la gravité continue de s'appliquer)
        if (estMort)
        {
            Vector3 vMort = corps.linearVelocity;
            corps.linearVelocity = new Vector3(0f, vMort.y, 0f);
            return;
        }

        float dt = Time.fixedDeltaTime;

        // Détection du sol : petit sphere cast sous les pieds
        Vector3 pieds = transform.position + Vector3.up * (basCapsule + capsule.radius);
        bool toucheSol = Physics.SphereCast(
            pieds, capsule.radius * 0.9f, Vector3.down, out _,
            0.25f, ~0, QueryTriggerInteraction.Ignore);

        if (toucheSol) tempsDepuisSol = 0f;
        else tempsDepuisSol += dt;
        tempsDepuisAppui += dt;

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

        // Monte les petites marches (escaliers, rebords) au lieu de buter dessus
        if (toucheSol && v.y <= 0.01f) MonterMarche(new Vector3(v.x, 0f, v.z) * dt);

        corps.linearVelocity = v;
    }

    // ------------------------------------------------------------- Marches

    /// <summary>
    /// Si un rebord bas (au plus hauteurMarche) bloque les pieds et que l'espace au-dessus est libre,
    /// soulève le joueur sur la marche. Les pentes (normale proche de la verticale) ne sont pas des marches.
    /// </summary>
    private void MonterMarche(Vector3 deplacement)
    {
        if (hauteurMarche <= 0f || deplacement.sqrMagnitude < 0.000001f) return;

        Vector3 dir = deplacement.normalized;
        float piedsY = transform.position.y + basCapsule;
        float portee = capsule.radius + 0.1f + deplacement.magnitude;

        // 1. Un obstacle raide devant les pieds ?
        Vector3 bas = new Vector3(transform.position.x, piedsY + 0.03f, transform.position.z);
        if (!Rayon(bas, dir, portee, out RaycastHit mur) || mur.normal.y > 0.7f) return;

        // 2. Libre à hauteur de marche ?
        Vector3 haut = new Vector3(bas.x, piedsY + hauteurMarche + 0.02f, bas.z);
        if (Rayon(haut, dir, portee, out _)) return;

        // 3. Dessus de la marche, juste après le rebord
        Vector3 dessus = haut + dir * (mur.distance + 0.05f);
        if (!Rayon(dessus, Vector3.down, hauteurMarche + 0.02f, out RaycastHit sol) || sol.normal.y < 0.7f) return;

        float montee = sol.point.y - piedsY;
        if (montee <= 0.01f || montee > hauteurMarche) return;

        corps.position += Vector3.up * (montee + 0.005f);
    }

    /// <summary>Raycast qui ignore le joueur lui-même (et ses armes) et les triggers.</summary>
    private bool Rayon(Vector3 origine, Vector3 direction, float distance, out RaycastHit plusProche)
    {
        plusProche = default;
        int n = Physics.RaycastNonAlloc(origine, direction, rayons, distance, ~0, QueryTriggerInteraction.Ignore);
        bool trouve = false;
        for (int i = 0; i < n; i++)
        {
            if (rayons[i].collider.transform.IsChildOf(transform)) continue;
            if (!trouve || rayons[i].distance < plusProche.distance)
            {
                plusProche = rayons[i];
                trouve = true;
            }
        }
        return trouve;
    }

    // ----------------------------------------------------------------- Vie

    /// <summary>Appelé par les ennemis (via IDamageable). Le bouclier réduit les coups reçus de face.</summary>
    public void RecevoirDegats(float degats, Vector3 origine)
    {
        if (estMort) return;

        bool bloque = false;
        if (combat != null && combat.EstBloque)
        {
            Vector3 versSource = origine - transform.position;
            versSource.y = 0f;
            if (versSource.sqrMagnitude < 0.0001f ||
                Vector3.Angle(transform.forward, versSource) <= angleBlocage * 0.5f)
            {
                degats *= degatsEnBlocage;
                bloque = true;
            }
        }
        AudioManager.Jouer(bloque ? sonBlocage : sonTouche, volumeSons);

        pointsDeVie = Mathf.Max(0, pointsDeVie - Mathf.CeilToInt(degats));
        MettreAJourVieHud();

        if (pointsDeVie <= 0)
        {
            Mourir();
        }
    }

    public void Soigner(int quantite)
    {
        if (estMort) return;
        pointsDeVie = Mathf.Min(pointsDeVieMax, pointsDeVie + quantite);
        MettreAJourVieHud();
    }

    private void MettreAJourVieHud()
    {
        if (hud != null) hud.SetHealth(pointsDeVie, pointsDeVieMax);
    }

    private void Mourir()
    {
        // Bloque les contrôles
        estMort = true;
        direction = Vector3.zero;
        entree = Vector2.zero;
        sprint = false;

        if (animator != null) animator.SetTrigger(AnimMort);
        AudioManager.Jouer(sonMort, volumeSons);
        if (combat != null) combat.enabled = false;               // plus d'attaque ni de blocage
        if (cameraLook != null) cameraLook.LookEnabled = false;   // libère aussi le curseur

        PauseMenu.PauseAllowed = false;                           // pas de pause par-dessus la mort
        // Un écran de défaite abonné à Mort remplace le rechargement automatique.
        if (Mort != null) Mort.Invoke();
        else if (delaiRedemarrage > 0f) Invoke(nameof(Redemarrer), delaiRedemarrage);

        Debug.Log("Le joueur est mort !");
    }

    private void Redemarrer()
    {
        SceneLoader.ReloadCurrent();
    }

    // ------------------------------------------------------------ Ramassage

    private void Ramasser()
    {
        // Centre du corps du joueur
        Vector3 centre = transform.TransformPoint(capsule.center);
        Collider[] proches = Physics.OverlapSphere(centre, porteeRamassage);

        GameObject plusProche = null;
        float distanceMin = float.MaxValue;

        // Cherche l'objet ramassable le plus proche
        foreach (Collider c in proches)
        {
            if (!c.CompareTag(tagRamassable)) continue;

            float distance = Vector3.Distance(centre, c.transform.position);
            if (distance < distanceMin)
            {
                distanceMin = distance;
                plusProche = c.gameObject;
            }
        }

        if (plusProche != null)
        {
            inventaire.Add(plusProche);
            plusProche.SetActive(false);
            AudioManager.Jouer(sonRamassage, volumeSons);
            if (hud != null) hud.SetItemCount(inventaire.Count);
            Debug.Log("Objet ramassé : " + plusProche.name);
        }
    }

    // ------------------------------------------------------------ Animation

    private void MettreAJourAnimator()
    {
        if (animator == null) return;

        // 1 = marche, 2 = course. Le blend tree interpole entre les deux.
        float echelle = sprint ? 2f : 1f;
        animator.SetFloat(AnimMoveX, entree.x * echelle, lissageAnimation, Time.deltaTime);
        animator.SetFloat(AnimMoveY, entree.y * echelle, lissageAnimation, Time.deltaTime);

        // Blend tree accroupi (1D) : 0 = immobile, 1 = en mouvement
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
