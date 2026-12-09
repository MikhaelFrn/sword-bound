using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Écran de fin : « Victoire » ou « Défaite ». Un seul prefab (Assets/Prefabs/UI/EcranFin), placé dans chaque niveau.
///
/// - Défaite : affichée quand la vie du joueur tombe à zéro (événement Mort du joueur).
///   Boutons : Réessayer (recharge le niveau en cours) et Menu principal.
/// - Victoire : affichée quand le niveau est terminé (boss mort), seulement si « Victoire Quand Niveau Termine »
///   est coché (dernier niveau). Boutons : Rejouer (retour au niveau 1) et Menu principal.
/// - Pendant l'affichage : temps figé (Time.timeScale = 0), curseur libre, menu pause bloqué.
///   En quittant l'écran, le temps repart (SceneLoader) et le curseur est reverrouillé pour le niveau suivant.
/// </summary>
public class EcranFin : MonoBehaviour
{
    [Header("Éléments de l'écran")]
    [Tooltip("Panneau affiché à la fin (enfant du Canvas). Caché au démarrage.")]
    [SerializeField] private GameObject menuRoot;
    [SerializeField] private Text titre;
    [SerializeField] private Text message;
    [Tooltip("Rejouer (victoire) ou Réessayer (défaite).")]
    [SerializeField] private Button boutonPrincipal;
    [SerializeField] private Text texteBoutonPrincipal;
    [SerializeField] private Button boutonMenuPrincipal;

    [Header("Déclenchement")]
    [Tooltip("Coché dans le dernier niveau : la fin du niveau (boss mort) affiche la victoire.")]
    [SerializeField] private bool victoireQuandNiveauTermine = false;
    [Tooltip("Temps réel (s) avant l'écran de victoire, pour voir le boss tomber.")]
    [SerializeField, Min(0f)] private float delaiVictoire = 2.5f;
    [Tooltip("Temps réel (s) avant l'écran de défaite, pour voir la mort du joueur.")]
    [SerializeField, Min(0f)] private float delaiDefaite = 1.5f;

    [Header("Textes")]
    [SerializeField] private string titreVictoire = "V I C T O I R E";
    [SerializeField, TextArea] private string messageVictoire = "Le gardien de la tour est vaincu.\nMerci d'avoir joué à Sword Bound !";
    [SerializeField] private string titreDefaite = "D É F A I T E";
    [SerializeField, TextArea] private string messageDefaite = "Votre héros est tombé au combat.";
    [SerializeField] private string texteRejouer = "Rejouer";
    [SerializeField] private string texteReessayer = "Réessayer";

    [Header("Sons (2D)")]
    [SerializeField] private AudioClip sonFin;
    [SerializeField, Range(0f, 1f)] private float volumeSonFin = 0.5f;
    [Tooltip("Hauteur du son de défaite (plus grave que la victoire).")]
    [SerializeField, Range(0.5f, 1.5f)] private float hauteurDefaite = 0.7f;

    private LevelProgress progression;
    private ControleurRobot3D joueur;
    private Coroutine enAttente;

    /// <summary>Vrai pendant que l'écran est visible.</summary>
    public bool EstAffiche { get; private set; }

    /// <summary>Vrai si l'écran affiché (ou en attente) est celui de la victoire.</summary>
    public bool EstVictoire { get; private set; }

    private void Awake()
    {
        MenuUtility.EnsureEventSystem();
        if (menuRoot != null) menuRoot.SetActive(false);
        if (boutonPrincipal != null) boutonPrincipal.onClick.AddListener(BoutonPrincipal);
        if (boutonMenuPrincipal != null) boutonMenuPrincipal.onClick.AddListener(MenuPrincipal);
    }

    private void Start()
    {
        joueur = FindFirstObjectByType<ControleurRobot3D>();
        if (joueur != null) joueur.Mort += AfficherDefaite;

        if (victoireQuandNiveauTermine)
        {
            progression = FindFirstObjectByType<LevelProgress>();
            if (progression != null) progression.OnObjectiveCompleted += AfficherVictoire;
            else Debug.LogWarning("[EcranFin] Aucun LevelProgress dans la scène : la victoire ne pourra pas s'afficher.", this);
        }
    }

    private void OnDestroy()
    {
        if (joueur != null) joueur.Mort -= AfficherDefaite;
        if (progression != null) progression.OnObjectiveCompleted -= AfficherVictoire;

        // Changement de scène pendant l'affichage : on ne laisse pas le jeu figé.
        if (EstAffiche) Time.timeScale = 1f;
    }

    // ---------------------------------------------------------------- Affichage

    public void AfficherVictoire() => Programmer(true, delaiVictoire);

    public void AfficherDefaite() => Programmer(false, delaiDefaite);

    private void Programmer(bool victoire, float delai)
    {
        // Une seule fin par partie : la première qui arrive l'emporte.
        if (EstAffiche || enAttente != null) return;
        EstVictoire = victoire;
        PauseMenu.PauseAllowed = false;
        enAttente = StartCoroutine(AfficherApres(delai));
    }

    private IEnumerator AfficherApres(float delai)
    {
        if (delai > 0f) yield return new WaitForSecondsRealtime(delai);
        enAttente = null;

        // Si le menu pause est ouvert, on le referme proprement avant d'afficher la fin.
        if (PauseMenu.IsPaused)
        {
            PauseMenu menuPause = FindFirstObjectByType<PauseMenu>();
            if (menuPause != null) menuPause.Resume();
        }

        if (titre != null) titre.text = EstVictoire ? titreVictoire : titreDefaite;
        if (message != null) message.text = EstVictoire ? messageVictoire : messageDefaite;
        if (texteBoutonPrincipal != null) texteBoutonPrincipal.text = EstVictoire ? texteRejouer : texteReessayer;

        EstAffiche = true;
        Time.timeScale = 0f;
        MenuUtility.FreeCursor();
        if (menuRoot != null) menuRoot.SetActive(true);
        AudioManager.Jouer(sonFin, volumeSonFin, EstVictoire ? 1f : hauteurDefaite);
        if (boutonPrincipal != null) MenuUtility.Select(boutonPrincipal.gameObject);
    }

    // ---------------------------------------------------------------- Boutons

    /// <summary>Rejouer (victoire : retour au niveau 1) ou Réessayer (défaite : même niveau).</summary>
    public void BoutonPrincipal()
    {
        Fermer();
        VerrouillerCurseur();
        if (EstVictoire) SceneLoader.LoadFirstLevel();
        else SceneLoader.ReloadCurrent();
    }

    /// <summary>Retour à l'écran titre (le menu principal libère lui-même le curseur).</summary>
    public void MenuPrincipal()
    {
        Fermer();
        SceneLoader.LoadMainMenu();
    }

    private void Fermer()
    {
        EstAffiche = false;
        Time.timeScale = 1f;
        if (menuRoot != null) menuRoot.SetActive(false);
    }

    private static void VerrouillerCurseur()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }
}
