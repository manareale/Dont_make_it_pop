using UnityEngine;

// Victoire quand la joueuse passe la porte de sortie.
//
// Ajoute automatiquement sur Porte_Sortie par PorteSortie3D. Le script cree tout seul
// une zone invisible (BoxCollider trigger) juste DERRIERE la porte (du cote oppose au labyrinthe).
// Quand la joueuse y entre et que la porte est ouverte (3 batteries) :
// GameManagerM affiche l'ecran de fin (EndMenuPanel).
[RequireComponent(typeof(PorteSortie3D))]
public class SortieVictoire : MonoBehaviour
{
    [Tooltip("La victoire ne compte que si la porte est ouverte (toutes les batteries ramassees).")]
    [SerializeField] private bool exigerPorteOuverte = true;
    [Tooltip("Distance entre la porte et la zone de victoire, de l'autre cote.")]
    [SerializeField, Min(0.2f)] private float distanceDerriere = 1.5f;
    [Tooltip("Profondeur de la zone de victoire.")]
    [SerializeField, Min(0.2f)] private float profondeurZone = 2f;

    private PorteSortie3D porte;
    private BoxCollider zone;
    private bool gagne;

    private void Start()
    {
        porte = GetComponent<PorteSortie3D>();
        Transform battant = porte.Battant;
        if (!battant)
        {
            Debug.LogWarning("[Sortie] PorteSortie3D n'a pas de battant : impossible de placer la zone de victoire.", this);
            enabled = false;
            return;
        }

        // Le battant est un cube : sa face "avant" (axe Z) est perpendiculaire au passage.
        Vector3 normale = battant.forward; normale.y = 0f; normale.Normalize();

        // "Dehors" = le cote le plus eloigne du centre du labyrinthe.
        Vector3 centre = CentreDuLabyrinthe();
        Vector3 versPorte = battant.position - centre; versPorte.y = 0f;
        if (Vector3.Dot(normale, versPorte) < 0f) normale = -normale;

        float largeur = Mathf.Max(1.5f, battant.lossyScale.x + 1f);
        Vector3 centreZone = battant.position + normale * (distanceDerriere + profondeurZone * 0.5f);

        // La zone est un BoxCollider (trigger) sur Porte_Sortie : OnTriggerEnter arrive ici.
        Vector3 normaleLocale = transform.InverseTransformDirection(normale);
        bool selonX = Mathf.Abs(normaleLocale.x) > Mathf.Abs(normaleLocale.z);
        zone = gameObject.AddComponent<BoxCollider>();
        zone.isTrigger = true;
        zone.center = transform.InverseTransformPoint(centreZone);
        zone.size = selonX ? new Vector3(profondeurZone, 4f, largeur) : new Vector3(largeur, 4f, profondeurZone);
    }

    private static Vector3 CentreDuLabyrinthe()
    {
        var sol = GameObject.Find("Sol_Labyrinthe");
        if (sol && sol.TryGetComponent(out Collider c)) return c.bounds.center;
        var laby = GameObject.Find("LABYRINTHE_MAIS");
        return laby ? laby.transform.position : Vector3.zero;
    }

    internal void JoueuseEntree()
    {
        if (gagne) return;
        if (exigerPorteOuverte && !porte.EstOuverte) return;
        gagne = true;

        if (GameManagerM.Instance) GameManagerM.Instance.AfficherVictoire();
        else Debug.Log("[Sortie] Victoire ! (aucun GameManagerM dans la scene pour afficher l'ecran de fin)", this);
    }

    private void OnTriggerEnter(Collider autre) => Verifier(autre);
    private void OnTriggerStay(Collider autre) => Verifier(autre); // si la porte s'ouvre pendant qu'elle y est

    private void Verifier(Collider autre)
    {
        bool joueuse = autre.CompareTag("Player") || (autre.attachedRigidbody && autre.attachedRigidbody.CompareTag("Player"));
        if (joueuse) JoueuseEntree();
    }

    private void OnDrawGizmosSelected()
    {
        if (!zone) return;
        Gizmos.color = new Color(0.2f, 1f, 0.3f, 0.35f);
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawCube(zone.center, zone.size);
    }
}
