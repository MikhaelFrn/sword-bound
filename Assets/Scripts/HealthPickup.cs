using UnityEngine;

/// <summary>
/// Objet de soin laissé par un ennemi. Tourne et flotte sur place, soigne le joueur au contact
/// (seulement s'il n'est pas déjà à pleine vie) et disparaît tout seul après un moment.
/// Le collider de cet objet est mis en Trigger automatiquement.
/// </summary>
[RequireComponent(typeof(Collider))]
public class HealthPickup : MonoBehaviour
{
    [SerializeField, Min(1)] private int pointsDeVie = 25;
    [Tooltip("Disparaît après ce délai (s). 0 = reste indéfiniment.")]
    [SerializeField, Min(0f)] private float dureeDeVie = 25f;

    [Header("Apparence")]
    [SerializeField] private float vitesseRotation = 90f;
    [SerializeField] private float amplitudeFlottement = 0.15f;
    [SerializeField] private float vitesseFlottement = 2f;
    [SerializeField] private GameObject effetRamassage;

    [Header("Son")]
    [SerializeField] private AudioClip sonRamassage;

    private Vector3 positionDepart;
    private float decalage;
    private bool ramasse;

    private void Awake()
    {
        GetComponent<Collider>().isTrigger = true;
        positionDepart = transform.position;
        decalage = Random.value * 10f; // les objets ne flottent pas tous en même temps
    }

    private void Start()
    {
        if (dureeDeVie > 0f) Destroy(gameObject, dureeDeVie);
    }

    private void Update()
    {
        transform.Rotate(0f, vitesseRotation * Time.deltaTime, 0f, Space.World);
        float h = Mathf.Sin((Time.time + decalage) * vitesseFlottement) * amplitudeFlottement;
        transform.position = positionDepart + Vector3.up * h;
    }

    private void OnTriggerEnter(Collider other) => Essayer(other);

    // Stay : si le joueur est à pleine vie à l'arrivée, il peut ramasser l'objet plus tard sans ressortir.
    private void OnTriggerStay(Collider other) => Essayer(other);

    private void Essayer(Collider other)
    {
        if (ramasse) return;

        ControleurRobot3D joueur = other.GetComponentInParent<ControleurRobot3D>();
        if (joueur == null || joueur.EstMort || joueur.PointsDeVie >= joueur.PointsDeVieMax) return;

        ramasse = true;
        joueur.Soigner(pointsDeVie);

        if (sonRamassage != null && AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX(sonRamassage);
        }
        if (effetRamassage != null)
        {
            Instantiate(effetRamassage, transform.position, Quaternion.identity);
        }

        Destroy(gameObject);
    }
}
