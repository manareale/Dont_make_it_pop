using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameManagerM : MonoBehaviour
{
    [Header("Panneaux")]
    [SerializeField] private GameObject panneauDemarrage;   // StartPrincipalPanel
    [SerializeField] private GameObject panneauControles;   // ControlsPanel
    [SerializeField] private GameObject panneauPause;       // PauseMenuPanel
    [SerializeField] private GameObject panneauFin;         // EndMenuPanel
    [SerializeField] private GameObject panneauSon;         // SoundPanel (plus tard)

    [Header("Boutons")]
    [SerializeField] private Button boutonJouer;            // ButtonPlay
    [SerializeField] private Button boutonControles;        // ControlsButton
    [SerializeField] private Button boutonRetourControles;  // "Button" (retour), optionnel
    [SerializeField] private Button boutonContinuer;        // ContinueButton
    [SerializeField] private Button boutonRecommencer;      // RestartButton
    [SerializeField] private Button boutonQuitter;          // ExitButton
    [SerializeField] private Button boutonRejouer;          // ReplayButton

    [Header("Joueur")]
    [SerializeField] private ControleurJoueuse controleurJoueuse;
    [Tooltip("Le Rigidbody de la joueuse, pour la remettre au départ.")]
    [SerializeField] private Rigidbody corpsJoueuse;

    private enum Etat { Demarrage, Jeu, Pause, Fin }
    private Etat etat;

    // Accès depuis les autres scripts (barre de vie, bouton de vue, sortie...).
    public static GameManagerM Instance { get; private set; }
    public bool EnJeu => etat == Etat.Jeu;
    public bool EnPause => etat == Etat.Pause;

    // Vrai pendant la partie, ou s'il n'y a pas de GameManagerM dans la scène.
    public static bool JeuActif => Instance == null || Instance.EnJeu;

    // Après "Recommencer", la scène est rechargée et le jeu reprend sans le menu de départ.
    private static bool sauterDemarrage;


    private void Awake()
    {
        Instance = this;

        // Si les champs Joueur sont vides : trouver la joueuse automatiquement.
        if (!controleurJoueuse) controleurJoueuse = FindFirstObjectByType<ControleurJoueuse>();
        if (!corpsJoueuse && controleurJoueuse) corpsJoueuse = controleurJoueuse.GetComponent<Rigidbody>();

        // Le bouton Rejouer était relié au même bouton que Recommencer : éviter le double appel.
        if (boutonRejouer == boutonRecommencer) boutonRejouer = null;

        if (boutonJouer) boutonJouer.onClick.AddListener(Jouer);
        if (boutonControles) boutonControles.onClick.AddListener(OuvrirControles);
        if (boutonRetourControles) boutonRetourControles.onClick.AddListener(FermerControles);
        if (boutonContinuer) boutonContinuer.onClick.AddListener(Continuer);
        if (boutonRecommencer) boutonRecommencer.onClick.AddListener(Recommencer);
        if (boutonQuitter) boutonQuitter.onClick.AddListener(Quitter);
        if (boutonRejouer) boutonRejouer.onClick.AddListener(Recommencer);

    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Start()
    {
        if (sauterDemarrage)
        {
            sauterDemarrage = false;
            DemarrerJeu();
            AudioManagerCaro.Instance?.JouerMusiqueJeu();
        }
        else AfficherDemarrage();
    }

    private void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Escape)) return;

        // Pas de pause pendant l'écran de mort.
        if (corpsJoueuse && corpsJoueuse.TryGetComponent(out SanteJoueuse sante) && sante.EstMorte) return;

        if (etat == Etat.Jeu) Pause();
        else if (etat == Etat.Pause) Continuer();
        else if (etat == Etat.Demarrage && panneauControles && panneauControles.activeSelf)
            FermerControles();
    }

    // ---------- États ----------

    private void AfficherDemarrage()
    {
        etat = Etat.Demarrage;
        MontrerSeulement(panneauDemarrage);
        if (panneauControles) panneauControles.SetActive(false);
        if (panneauSon) panneauSon.SetActive(false);
        Figer(true);
    }

    private void DemarrerJeu()
    {
        etat = Etat.Jeu;
        MontrerSeulement(null);
        Figer(false);
    }

    private void Pause()
    {
        etat = Etat.Pause;
        MontrerSeulement(panneauPause);
        Figer(true);
        //AudioManagerCaro.Instance?.PauseMusique();
    }

    // À appeler quand le joueur gagne :
    // FindFirstObjectByType<GestionnaireUI>().AfficherVictoire();
    public void AfficherVictoire()
    {
        etat = Etat.Fin;
        MontrerSeulement(panneauFin);
        Figer(true);
        AudioManagerCaro.Instance?.JouerMusiqueFin();
    }

    // ---------- Boutons ----------

    public void Jouer()
    {
        DemarrerJeu();
        AudioManagerCaro.Instance?.JouerMusiqueJeu();
    }

    public void Continuer()
    {
        DemarrerJeu();
        //AudioManagerCaro.Instance?.ReprendreMusique();
    }

    public void OuvrirControles()
    {
        if (panneauControles) panneauControles.SetActive(true);
    }

    public void FermerControles()
    {
        if (panneauControles) panneauControles.SetActive(false);
    }

    // Recharge la scène : batteries, porte, clown, poupées et vies reviennent à zéro.
    // Le menu de départ est sauté, la partie recommence directement.
    public void Recommencer()
    {
        RechargerNiveau();
    }

    // Statique : marche meme si GameManagerM.Instance n'est pas (encore) trouve,
    // par exemple depuis le bouton Recommencer du Game Over.
    public static void RechargerNiveau()
    {
        sauterDemarrage = true;
        Time.timeScale = 1f;
        Scene scene = SceneManager.GetActiveScene();
        Debug.Log("[Partie] Recommencer : rechargement de " + scene.name);
#if UNITY_EDITOR
        // Dans l'éditeur : marche même si la scène n'est pas dans File > Build Profiles.
        UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
            scene.path, new LoadSceneParameters(LoadSceneMode.Single));
#else
        // Dans le jeu compilé : la scène doit être dans la liste des scènes du build.
        SceneManager.LoadScene(scene.buildIndex);
#endif
    }

    public void Quitter()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // ---------- Utilitaires ----------

    private void MontrerSeulement(GameObject panneau)
    {
        if (panneauDemarrage) panneauDemarrage.SetActive(panneau == panneauDemarrage);
        if (panneauPause) panneauPause.SetActive(panneau == panneauPause);
        if (panneauFin) panneauFin.SetActive(panneau == panneauFin);
    }

    private void Figer(bool figer)
    {
        Time.timeScale = figer ? 0f : 1f;

        if (controleurJoueuse)
            controleurJoueuse.enabled = !figer;

        if (figer)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}