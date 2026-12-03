using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Portail vers le niveau suivant. Fermé au départ ; LevelProgress l'ouvre quand tous les ennemis sont morts.
/// Le collider de cet objet est mis en Trigger automatiquement.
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

    [Header("Sons")]
    [SerializeField] private AudioClip sonOuverture;
    [SerializeField] private AudioClip sonEntree;

    private bool ouvert;
    private bool enChargement;

    public bool EstOuvert => ouvert;

    private void Awake()
    {
        GetComponent<Collider>().isTrigger = true;
        ouvert = ouvertAuDepart;
        AppliquerVisuel();
    }

    /// <summary>Ouvre le portail (appelé par LevelProgress).</summary>
    public void Debloquer()
    {
        if (ouvert) return;
        ouvert = true;
        AppliquerVisuel();
        Jouer(sonOuverture);
    }

    /// <summary>Charge le niveau suivant. Ne fait rien si le portail est fermé.</summary>
    public void Entrer()
    {
        if (!ouvert || enChargement) return;
        enChargement = true;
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

    private void OnTriggerEnter(Collider other) => EssayerEntrer(other);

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
}
