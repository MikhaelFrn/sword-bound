using System;
using UnityEngine;
using SwordBound.Enemies;

/// <summary>
/// Compte les ennemis tués du niveau. Quand ils le sont tous (et le boss, s'il y en a un), ouvre le portail.
/// Les ennemis s'enregistrent via Register (appelé par EnemySpawner), donc le total
/// correspond toujours au nombre d'ennemis réellement créés.
/// </summary>
public class LevelProgress : MonoBehaviour
{
    [Header("Boss (optionnel)")]
    [Tooltip("Le Boss placé dans la scène. Glisser l'objet de la Hiérarchie, pas le prefab du dossier Project.")]
    [SerializeField] private EnemyHealth boss;
    [Tooltip("Coché : le boss est caché et apparaît quand tous les ennemis sont morts ; le portail s'ouvre à sa mort. " +
             "Décoché : le boss est présent dès le début et compte comme un ennemi de plus.")]
    [SerializeField] private bool bossApresLesEnnemis = true;

    [Header("Portail")]
    [SerializeField] private Portal portail;
    [Tooltip("Coché : le joueur est téléporté tout seul peu après la fin. Décoché : il doit entrer dans le portail.")]
    [SerializeField] private bool teleportAutomatique = false;
    [SerializeField, Min(0f)] private float delaiTeleport = 2f;

    private int total;
    private int tues;
    private bool termine;
    private bool bossApparu;

    /// <summary>Ennemis normaux tués / total (le boss en finale n'est pas compté).</summary>
    public int Tues => tues;
    public int Total => total;
    public bool Termine => termine;
    public bool BossApparu => bossApparu;

    /// <summary>(tués, total) à chaque changement. Utile pour le HUD.</summary>
    public event Action<int, int> OnProgressChanged;

    /// <summary>Appelé quand le boss apparaît (mode finale). Utile pour un message ou une musique.</summary>
    public event Action OnBossAppeared;

    /// <summary>Appelé une seule fois, quand le niveau est terminé.</summary>
    public event Action OnObjectiveCompleted;

    private void Start()
    {
        if (boss == null) return;

        if (bossApresLesEnnemis)
        {
            boss.OnDied += QuandBossMeurt;
            boss.gameObject.SetActive(false);
        }
        else
        {
            Register(boss);
        }
    }

    public void Register(EnemyHealth ennemi)
    {
        if (ennemi == null) return;
        total++;
        Debug.Log("[LevelProgress] Ennemi enregistré. Total : " + total);
        ennemi.OnDied += QuandEnnemiMeurt;
        OnProgressChanged?.Invoke(tues, total);
    }

    private void QuandEnnemiMeurt(EnemyHealth ennemi)
    {
        ennemi.OnDied -= QuandEnnemiMeurt;
        tues++;
        Debug.Log("[LevelProgress] Ennemis tués : " + tues + "/" + total);
        OnProgressChanged?.Invoke(tues, total);

        if (termine || total == 0 || tues < total) return;

        if (boss != null && bossApresLesEnnemis && !bossApparu)
        {
            FaireApparaitreBoss();
        }
        else
        {
            Terminer();
        }
    }

    private void FaireApparaitreBoss()
    {
        bossApparu = true;
        boss.gameObject.SetActive(true);
        OnBossAppeared?.Invoke();
    }

    private void QuandBossMeurt(EnemyHealth b)
    {
        b.OnDied -= QuandBossMeurt;
        if (!termine) Terminer();
    }

    private void Terminer()
    {
        termine = true;
        Debug.Log("[LevelProgress] Niveau terminé : ouverture du portail.");
        OnObjectiveCompleted?.Invoke();

        if (portail == null)
        {
            Debug.LogWarning("[LevelProgress] Niveau terminé, mais aucun portail n'est assigné.", this);
            return;
        }

        portail.Debloquer();
        if (teleportAutomatique)
        {
            Invoke(nameof(TeleporterAuto), delaiTeleport);
        }
    }

    private void TeleporterAuto()
    {
        if (portail != null) portail.Entrer();
    }
}
