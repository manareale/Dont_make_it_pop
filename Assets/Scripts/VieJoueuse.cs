
using UnityEngine;
using UnityEngine.SceneManagement;

public class VieJoueuse : MonoBehaviour
{
    [Header("Points de vie")]
    [SerializeField] private int viesMax = 3;

    [Header("Interface Game Over")]
    [SerializeField] private GameObject panneauDefaite;

    [Header("Tests")]
    [SerializeField] private bool testerSoinAuDemarrage = false;

    public int ViesActuelles { get; private set; }

    private bool partieTerminee = false;
    private ControleurJoueuse controleur;

    private void Awake()
    {
        // Initialiser les vies au début de la partie.
        viesMax = Mathf.Max(1, viesMax);
        ViesActuelles = viesMax;
        partieTerminee = false;

        // Récupérer le contrôleur de déplacement.
        controleur = GetComponent<ControleurJoueuse>();

        // Cacher le panneau au démarrage.
        if (panneauDefaite != null)
        {
            panneauDefaite.SetActive(false);
        }

        AfficherVies();
    }

    private void Start()
    {
        // Option temporaire pour tester les soins.
        if (testerSoinAuDemarrage)
        {
            SubirDegats();
        }
    }

    // Appelée lorsque le clown attrape la joueuse.
    public void SubirDegats()
    {
        if (partieTerminee || ViesActuelles <= 0)
        {
            return;
        }

        ViesActuelles--;

        Debug.Log("Vie perdue !");
        AfficherVies();

        if (ViesActuelles <= 0)
        {
            DeclencherDefaite();
        }
    }

    // Appelée lorsqu'un Health Pack est ramassé.
    public bool RecupererVie(int quantite)
    {
        if (partieTerminee ||
            ViesActuelles <= 0 ||
            ViesActuelles >= viesMax ||
            quantite <= 0)
        {
            return false;
        }

        ViesActuelles = Mathf.Min(
            ViesActuelles + quantite,
            viesMax
        );

        Debug.Log("Health Pack collecté !");
        AfficherVies();

        return true;
    }

    private void DeclencherDefaite()
    {
        partieTerminee = true;

        Debug.Log("GAME OVER !");

        // Si aucun panneau n'existe, ne pas bloquer
        // le jeu sans possibilité de recommencer.
        if (panneauDefaite == null)
        {
            Debug.LogWarning(
                "Aucun PanneauDefaite assigné."
            );
            return;
        }

        // Arrêter les déplacements de la joueuse.
        if (controleur != null)
        {
            controleur.enabled = false;
        }

        // Afficher le panneau de défaite.
        panneauDefaite.SetActive(true);

        // Libérer la souris pour cliquer.
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // Mettre la partie en pause.
        Time.timeScale = 0f;
    }

    // Fonction appelée par le bouton RECOMMENCER.
    public void Recommencer()
    {
        // Réactiver le temps avant le rechargement.
        Time.timeScale = 1f;

        // Recharger la scène actuellement ouverte.
        SceneManager.LoadScene(
            SceneManager.GetActiveScene().name
        );
    }

    private void AfficherVies()
    {
        Debug.Log(
            $"Points de vie : {ViesActuelles}/{viesMax}"
        );
    }

    private void OnDestroy()
    {
        // Sécurité : éviter de laisser le temps figé
        // si cet objet est détruit lors d'un changement
        // de scène après une défaite.
        if (partieTerminee && Time.timeScale == 0f)
        {
            Time.timeScale = 1f;
        }
    }
}
