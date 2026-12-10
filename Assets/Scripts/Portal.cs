using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Portail vers le niveau suivant. Fermé au départ ; LevelProgress l'ouvre quand tous les ennemis sont morts.
/// Deux détections du joueur, pour que le portail fonctionne même si le trigger est mal réglé :
///   1. le trigger du collider de cet objet ;
///   2. une détection de secours par distance (voir "Détection de secours").
/// </summary>
[RequireComponent(typeof(Collider))]
public class Portal : MonoBehaviour
{
    [Header("Destination")]
    [Tooltip("Nom de la scène suivante. Vide = la scène suivante dans les Build Settings.")]
    [SerializeField] private string sceneSuivante = "";

    [Header("État")]
    [SerializeField] private bool ouvertAuDepart = false;
    [Tooltip("Objets (particules, lumière, mesh du portail) visibles seulement quand le portail est ouvert.")]
    [SerializeField] private GameObject[] objetsVisiblesQuandOuvert;

    [Header("Détection de secours")]
    [Tooltip("Portail ouvert : le joueur entre dès qu'il est à cette distance (m) du centre du portail, " +
             "même si le trigger ne se déclenche pas. 0 = désactivé. Le cercle cyan dans la vue Scene montre la zone.")]
    [SerializeField, Min(0f)] private float distanceEntree = 2.5f;
    [Tooltip("Optionnel : le centre visible du portail. Vide = centre du collider, sinon la position de cet objet.")]
    [SerializeField] private Transform centrePortail;

    [Header("Sons")]
    [SerializeField] private AudioClip sonOuverture;
    [SerializeField] private AudioClip sonEntree;

    private bool ouvert;
    private bool enChargement;
    private Transform joueur;

    public bool EstOuvert => ouvert;

    private void Awake()
    {
        // Tous les colliders de cet objet deviennent des triggers
        // (un Mesh Collider non convexe ne peut pas l'être : on l'ignore et on le signale).
        foreach (Collider c in GetComponents<Collider>())
        {
            if (c is MeshCollider mesh && !mesh.convex)
            {
                Debug.LogWarning("[Portal] Mesh Collider non convexe ignoré : coche Convex ou remplace-le par un Box Collider.", this);
                continue;
            }
            c.isTrigger = true;
        }

        // Aide au diagnostic : ce que le portail voit au démarrage
        foreach (Collider c in GetComponents<Collider>())
        {
            Debug.Log("[Portal] Collider " + c.GetType().Name + " | trigger = " + c.isTrigger +
                      " | activé = " + c.enabled + " | centre = " + c.bounds.center +
                      " | taille = " + c.bounds.size, this);
        }
        Debug.Log("[Portal] Position = " + transform.position + " | couche = " + LayerMask.LayerToName(gameObject.layer), this);

        ouvert = ouvertAuDepart;
        AppliquerVisuel();
    }

    /// <summary>Ouvre le portail (appelé par LevelProgress).</summary>
    public void Debloquer()
    {
        if (ouvert) return;
        ouvert = true;
        Debug.Log("[Portal] Portail ouvert.");
        AppliquerVisuel();
        Jouer(sonOuverture);
    }

    /// <summary>Charge le niveau suivant. Ne fait rien si le portail est fermé.</summary>
    public void Entrer()
    {
        if (!ouvert || enChargement) return;
        enChargement = true;
        Debug.Log("[Portal] Chargement de la scène suivante.");
        Jouer(sonEntree);

        if (!string.IsNullOrEmpty(sceneSuivante))
        {
            SceneManager.LoadScene(sceneSuivante);
            return;
        }

        int suivante = SceneManager.GetActiveScene().buildIndex + 1;
        if (suivante < SceneManager.sceneCountInBuildSettings)
        {
            SceneManager.LoadScene(suivante);
        }
        else
        {
            Debug.LogWarning("[Portal] Pas de scène suivante : ajoute-la dans les Build Settings ou renseigne son nom.", this);
            enChargement = false;
        }
    }

    // ------------------------------------------------------ Détection

    private void OnTriggerEnter(Collider other)
    {
        Debug.Log("[Portal] Trigger touché par : " + other.name + " (ouvert = " + ouvert + ")");
        EssayerEntrer(other);
    }

    // Stay : couvre le cas où le joueur est déjà dans le portail au moment où il s'ouvre.
    private void OnTriggerStay(Collider other) => EssayerEntrer(other);

    private void EssayerEntrer(Collider other)
    {
        if (!ouvert || enChargement) return;
        if (other.GetComponentInParent<ControleurRobot3D>() != null)
        {
            Entrer();
        }
    }

    // Détection de secours : indépendante de la physique (triggers, couches, type de collider).
    private void Update()
    {
        if (!ouvert || enChargement || distanceEntree <= 0f) return;

        if (joueur == null)
        {
            ControleurRobot3D j = FindFirstObjectByType<ControleurRobot3D>();
            if (j == null) return;
            joueur = j.transform;
        }

        Vector3 pointJoueur = joueur.position + Vector3.up * 0.9f;
        if ((pointJoueur - Centre()).sqrMagnitude <= distanceEntree * distanceEntree)
        {
            Debug.Log("[Portal] Joueur détecté par la distance de secours.");
            Entrer();
        }
    }

    private Vector3 Centre()
    {
        if (centrePortail != null) return centrePortail.position;

        foreach (Collider c in GetComponents<Collider>())
        {
            if (c.enabled && c.bounds.size.sqrMagnitude > 0.0001f) return c.bounds.center;
        }
        return transform.position;
    }

    private void AppliquerVisuel()
    {
        if (objetsVisiblesQuandOuvert == null) return;
        foreach (GameObject o in objetsVisiblesQuandOuvert)
        {
            if (o != null) o.SetActive(ouvert);
        }
    }

    private static void Jouer(AudioClip clip)
    {
        if (clip != null && AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX(clip);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(Centre(), distanceEntree);
    }
}
