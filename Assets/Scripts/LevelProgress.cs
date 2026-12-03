using System;
using UnityEngine;
using SwordBound.Enemies;

/// <summary>
/// Compte les ennemis tués du niveau. Quand ils le sont tous, ouvre le portail.
/// Les ennemis s'enregistrent via Register (appelé par EnemySpawner), donc le total
/// correspond toujours au nombre d'ennemis réellement créés.
/// </summary>
public class LevelProgress : MonoBehaviour
{
    [Header("Portail")]
    [SerializeField] private Portal portail;
    [Tooltip("Coché : le joueur est téléporté tout seul peu après la dernière mort. Décoché : il doit entrer dans le portail.")]
    [SerializeField] private bool teleportAutomatique = false;
    [SerializeField, Min(0f)] private float delaiTeleport = 2f;

    private int total;
    private int tues;
    private bool termine;

    public int Tues => tues;
    public int Total => total;
    public bool Termine => termine;

    /// <summary>(tués, total) à chaque changement. Utile pour le HUD.</summary>
    public event Action<int, int> OnProgressChanged;

    /// <summary>Appelé une seule fois, quand tous les ennemis sont morts.</summary>
    public event Action OnObjectiveCompleted;

    public void Register(EnemyHealth ennemi)
    {
        if (ennemi == null) return;
        total++;
        ennemi.OnDied += QuandEnnemiMeurt;
        OnProgressChanged?.Invoke(tues, total);
    }

    private void QuandEnnemiMeurt(EnemyHealth ennemi)
    {
        ennemi.OnDied -= QuandEnnemiMeurt;
        tues++;
        OnProgressChanged?.Invoke(tues, total);

        if (!termine && total > 0 && tues >= total)
        {
            Terminer();
        }
    }

    private void Terminer()
    {
        termine = true;
        OnObjectiveCompleted?.Invoke();

        if (portail == null)
        {
            Debug.LogWarning("[LevelProgress] Tous les ennemis sont morts, mais aucun portail n'est assigné.", this);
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
