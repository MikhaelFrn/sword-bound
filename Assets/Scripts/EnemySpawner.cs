using System.Collections.Generic;
using UnityEngine;
using SwordBound.Enemies;

/// <summary>
/// À mettre sur un objet vide du niveau. Au chargement, fait apparaître un nombre fixe d'ennemis
/// à des endroits aléatoires (sur le terrain, loin du joueur, sans obstacle), les enregistre auprès
/// de LevelProgress et gère le butin laissé à leur mort.
/// Ce script doit rester dans le dossier Scripts principal (pas dans le dossier de l'asmdef des ennemis).
/// </summary>
public class EnemySpawner : MonoBehaviour
{
    [Header("Ennemis")]
    [Tooltip("Prefabs possibles : chaque ennemi en reçoit un au hasard.")]
    [SerializeField] private GameObject[] prefabsEnnemis;
    [SerializeField, Min(1)] private int nombreEnnemis = 10;
    [Tooltip("Pour ajuster la difficulté d'un niveau (1 = valeurs du prefab).")]
    [SerializeField, Min(0.1f)] private float multiplicateurVie = 1f;
    [SerializeField, Min(0.1f)] private float multiplicateurDegats = 1f;

    [Header("Zone d'apparition")]
    [Tooltip("Optionnel : points de départ possibles. Vide = tirage dans un cercle autour de cet objet.")]
    [SerializeField] private Transform[] pointsApparition;
    [Tooltip("Rayon du cercle autour de cet objet (utilisé si aucun point n'est fourni).")]
    [SerializeField, Min(1f)] private float rayonZone = 60f;
    [Tooltip("Dispersion autour de chaque point d'apparition.")]
    [SerializeField, Min(0f)] private float rayonAutourDesPoints = 4f;
    [Tooltip("Aucun ennemi n'apparaît plus près que ça du joueur.")]
    [SerializeField, Min(0f)] private float distanceMinJoueur = 15f;
    [SerializeField, Min(0f)] private float distanceMinEntreEnnemis = 4f;
    [Tooltip("Optionnel : le joueur. Vide = cherché avec le tag Player.")]
    [SerializeField] private Transform joueur;

    [Header("Placement")]
    [Tooltip("Couches sur lesquelles on cherche le sol (idéalement une couche 'Ground' pour le terrain).")]
    [SerializeField] private LayerMask couchesSol = ~0;
    [Tooltip("Hauteur au-dessus du point d'où part le rayon qui cherche le sol. 300 = terrain en plein air. " +
             "Dans un intérieur avec plafonds, mettre 2 : le rayon part juste au-dessus du sol et ne touche pas le plafond.")]
    [SerializeField, Min(0.5f)] private float hauteurDepartRayon = 300f;
    [Tooltip("Accepte seulement le Terrain (évite d'apparaître sur un rocher ou un toit).")]
    [SerializeField] private bool seulementSurTerrain = true;
    [Tooltip("Pente maximale (1 = plat, 0.75 = environ 40 degrés).")]
    [SerializeField, Range(0.3f, 1f)] private float penteMinNormaleY = 0.75f;
    [Tooltip("Couches qui comptent comme obstacles (arbres, rochers, bâtiments...).")]
    [SerializeField] private LayerMask couchesObstacles = ~0;
    [Tooltip("Espace libre exigé autour de l'ennemi.")]
    [SerializeField, Min(0.1f)] private float rayonLibre = 0.6f;
    [SerializeField, Min(1)] private int essaisParEnnemi = 40;

    [Header("Patrouille")]
    [Tooltip("0 = les ennemis restent sur place jusqu'à voir le joueur.")]
    [SerializeField, Min(0)] private int pointsPatrouilleParEnnemi = 3;
    [SerializeField, Min(1f)] private float rayonPatrouille = 8f;

    [Header("Butin")]
    [Tooltip("Objet qui peut tomber à la mort d'un ennemi (ex. : potion de soin).")]
    [SerializeField] private GameObject prefabButin;
    [SerializeField, Range(0f, 1f)] private float chanceButin = 0.3f;
    [SerializeField, Min(0f)] private float hauteurButin = 0.6f;

    [Header("Liens")]
    [Tooltip("Compte les ennemis tués et ouvre le portail.")]
    [SerializeField] private LevelProgress progression;

    private Transform conteneurEnnemis;
    private Transform conteneurPatrouille;

    public int NombreCrees { get; private set; }

    private void Start()
    {
        if (prefabsEnnemis == null || prefabsEnnemis.Length == 0)
        {
            Debug.LogWarning("[EnemySpawner] Aucun prefab d'ennemi assigné.", this);
            return;
        }

        if (joueur == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) joueur = p.transform;
        }

        conteneurEnnemis = new GameObject("Ennemis").transform;
        conteneurPatrouille = new GameObject("PointsPatrouille").transform;

        var positions = new List<Vector3>();
        for (int i = 0; i < nombreEnnemis; i++)
        {
            if (!TrouverPosition(positions, out Vector3 pos)) continue;
            if (Creer(pos))
            {
                positions.Add(pos);
                NombreCrees++;
            }
        }

        if (NombreCrees < nombreEnnemis)
        {
            Debug.LogWarning("[EnemySpawner] " + NombreCrees + "/" + nombreEnnemis +
                             " ennemis créés : pas assez de place valide. Agrandis la zone ou réduis les distances minimales.", this);
        }
    }

    // ------------------------------------------------------------ Création

    private bool Creer(Vector3 pos)
    {
        GameObject prefab = prefabsEnnemis[Random.Range(0, prefabsEnnemis.Length)];
        if (prefab == null) return false;

        Quaternion rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        GameObject go = Instantiate(prefab, pos + Vector3.up * 0.05f, rotation, conteneurEnnemis);

        go.TryGetComponent(out EnemyHealth sante);
        go.TryGetComponent(out EnemyAI ia);

        if (sante != null && !Mathf.Approximately(multiplicateurVie, 1f))
        {
            // Changer les PV déclenche OnHealthChanged, que l'IA prend pour un coup reçu (poursuite immédiate).
            // On la désactive donc le temps du réglage : elle se désabonne, puis se réabonne.
            bool iaActive = ia != null && ia.enabled;
            if (ia != null) ia.enabled = false;
            sante.ScaleMaxHealth(multiplicateurVie);
            if (ia != null) ia.enabled = iaActive;
        }

        if (ia != null)
        {
            if (!Mathf.Approximately(multiplicateurDegats, 1f)) ia.ScaleAttackDamage(multiplicateurDegats);
            if (joueur != null) ia.SetTarget(joueur);

            if (pointsPatrouilleParEnnemi > 0)
            {
                Transform[] points = CreerPatrouille(pos);
                if (points.Length > 0) ia.SetPatrolPoints(points);
            }
        }

        if (sante != null)
        {
            sante.OnDied += QuandEnnemiMeurt;
            if (progression != null) progression.Register(sante);
        }

        return true;
    }

    private Transform[] CreerPatrouille(Vector3 centre)
    {
        var liste = new List<Transform>();
        for (int i = 0; i < pointsPatrouilleParEnnemi; i++)
        {
            for (int essai = 0; essai < 10; essai++)
            {
                Vector2 d = Random.insideUnitCircle * rayonPatrouille;
                Vector3 candidat = centre + new Vector3(d.x, 0f, d.y);
                if (!ProjeterSurSol(candidat, out Vector3 sol)) continue;
                if (EstBloque(sol)) continue;

                Transform p = new GameObject("PointPatrouille").transform;
                p.SetParent(conteneurPatrouille);
                p.position = sol;
                liste.Add(p);
                break;
            }
        }
        return liste.ToArray();
    }

    // -------------------------------------------------------------- Butin

    private void QuandEnnemiMeurt(EnemyHealth sante)
    {
        if (prefabButin == null || Random.value >= chanceButin) return;

        Vector3 pos = sante.transform.position;
        if (Physics.Raycast(pos + Vector3.up * 2f, Vector3.down, out RaycastHit hit, 10f, couchesSol, QueryTriggerInteraction.Ignore))
        {
            pos = hit.point;
        }
        Instantiate(prefabButin, pos + Vector3.up * hauteurButin, Quaternion.identity);
    }

    // ---------------------------------------------------------- Placement

    private bool TrouverPosition(List<Vector3> deja, out Vector3 resultat)
    {
        for (int essai = 0; essai < essaisParEnnemi; essai++)
        {
            Vector3 candidat = TirerPoint();
            if (!ProjeterSurSol(candidat, out Vector3 sol)) continue;
            if (joueur != null && Plat(sol - joueur.position).magnitude < distanceMinJoueur) continue;
            if (TropProche(sol, deja)) continue;
            if (EstBloque(sol)) continue;

            resultat = sol;
            return true;
        }

        resultat = Vector3.zero;
        return false;
    }

    private Vector3 TirerPoint()
    {
        if (pointsApparition != null && pointsApparition.Length > 0)
        {
            Transform p = pointsApparition[Random.Range(0, pointsApparition.Length)];
            Vector3 centre = p != null ? p.position : transform.position;
            Vector2 d = Random.insideUnitCircle * rayonAutourDesPoints;
            return centre + new Vector3(d.x, 0f, d.y);
        }

        Vector2 c = Random.insideUnitCircle * rayonZone;
        return transform.position + new Vector3(c.x, 0f, c.y);
    }

    private bool ProjeterSurSol(Vector3 p, out Vector3 sol)
    {
        Vector3 depart = new Vector3(p.x, p.y + hauteurDepartRayon, p.z);
        if (Physics.Raycast(depart, Vector3.down, out RaycastHit hit, hauteurDepartRayon + 400f, couchesSol, QueryTriggerInteraction.Ignore))
        {
            bool terrainOk = !seulementSurTerrain || hit.collider is TerrainCollider;
            if (terrainOk && hit.normal.y >= penteMinNormaleY)
            {
                sol = hit.point;
                return true;
            }
        }

        sol = Vector3.zero;
        return false;
    }

    // Vrai si un obstacle occupe l'espace où l'ennemi se tiendrait.
    private bool EstBloque(Vector3 sol)
    {
        Vector3 centre = sol + Vector3.up * (rayonLibre + 0.4f);
        return Physics.CheckSphere(centre, rayonLibre, couchesObstacles, QueryTriggerInteraction.Ignore);
    }

    private bool TropProche(Vector3 pos, List<Vector3> autres)
    {
        foreach (Vector3 a in autres)
        {
            if (Plat(pos - a).magnitude < distanceMinEntreEnnemis) return true;
        }
        return false;
    }

    private static Vector3 Plat(Vector3 v)
    {
        v.y = 0f;
        return v;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.3f, 0.3f, 0.8f);
        if (pointsApparition != null && pointsApparition.Length > 0)
        {
            foreach (Transform p in pointsApparition)
            {
                if (p != null) Gizmos.DrawWireSphere(p.position, rayonAutourDesPoints);
            }
        }
        else
        {
            Gizmos.DrawWireSphere(transform.position, rayonZone);
        }
    }
}