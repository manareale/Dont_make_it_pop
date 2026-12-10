using UnityEngine;
[DefaultExecutionOrder(100)]
public class BrouillardHorreur : MonoBehaviour
{
    [SerializeField] private Camera cameraJoueur;
    [SerializeField] private Transform joueur;
    [SerializeField] private Light lumiereDirectionnelle;
    [SerializeField] private Color couleurBrouillard = new Color(0.16f, 0.17f, 0.13f);
    [SerializeField] private float distanceNette = 6f; // Plus la valeur est petite, plus le joueur voit court.
    [SerializeField] private float epaisseurBrume = 8f; // Plus la valeur est petite, plus le mur de brume est brutal.
    [SerializeField] private Color lumiereAmbiante = new Color(0.05f, 0.05f, 0.06f);
    [SerializeField] private float intensiteLumiereDirectionnelle = 0.15f;
    [SerializeField] private Color couleurLumiereDirectionnelle = new Color(0.6f, 0.7f, 1f); // Clair de lune
    [SerializeField] private bool creerLampeJoueur = true; // Elle éclaire le maïs proche et laisse le reste dans le noir.
    [SerializeField] private Color couleurLampe = new Color(1f, 0.82f, 0.55f);
    [SerializeField] private float porteeLampe = 9f; // Rayon d'éclairage de la lampe, en mètres.
    [SerializeField] private float intensiteLampe = 2f;
    [SerializeField] private Vector3 positionLampe = new Vector3(0f, 1f, 0f); // Position de la lampe par rapport au joueur (si elle n'est pas sur la caméra).

    [Header("Ciel")]
    [SerializeField] private bool afficherCiel = true; // Garde le skybox de la scène : le brouillard cache le labyrinthe, pas le ciel.
    [SerializeField] private Material ciel; // Vide = le skybox de Window > Rendering > Lighting. Sinon glissez ici "Starfield Skybox/Skybox".
    [SerializeField] private bool brumeSurHorizon = true; // Le bas du ciel prend la couleur du brouillard (on ne voit plus le ciel "à travers" la brume).
    [SerializeField, Range(-1f, 1f)] private float brumeTotaleSous = 0f;  // En dessous de cette hauteur (0 = horizon) : que de la brume.
    [SerializeField, Range(-1f, 1f)] private float cielNetAuDessus = 0.4f; // Au-dessus : étoiles nettes. Plus grand = brume plus haute.

    [Header("Lampe sur la caméra")]
    // La lampe suit la caméra : on voit toujours le côté éclairé (plus de visage noir
    // ni de cheveux brûlés par une lumière posée juste au-dessus de la tête).
    [SerializeField] private bool lampeSurCamera = true;
    [SerializeField] private Vector3 decalageLampeCamera = new Vector3(0f, 0.3f, 0f);

    private Light lampeJoueur;
    private bool initialise;
    private Material cielDeLaScene;

    private void Awake() {
        cielDeLaScene = ciel != null ? ciel : RenderSettings.skybox; // à garder avant de modifier les réglages
        if (afficherCiel) {
            if (cielDeLaScene != null) Debug.Log("[Brouillard] Ciel affiché : " + cielDeLaScene.name, this);
            else Debug.LogWarning("[Brouillard] Aucun skybox : glissez un matériau de ciel dans le champ 'Ciel' de MBIANCE_BROUILLARD.", this);
        }
        if (cameraJoueur == null) {
            cameraJoueur = Camera.main;
        }
        if (joueur == null) {
            GameObject objetJoueur = GameObject.FindGameObjectWithTag("Player");

            if (objetJoueur != null) {
                joueur = objetJoueur.transform;
            }
        }
        if (lumiereDirectionnelle == null) {
            Light[] lumieres = FindObjectsByType<Light>(FindObjectsSortMode.None);
            foreach (Light lumiere in lumieres) {
                if (lumiere.type == LightType.Directional) {
                    lumiereDirectionnelle = lumiere;
                    break;
                }
            }
        }
        CreerLampe();
        Appliquer();
        initialise = true;
    }
    private void LateUpdate() {
        MettreAJourDistancesBrouillard();
    }

    private void OnValidate() {
        distanceNette = Mathf.Max(0f, distanceNette);
        epaisseurBrume = Mathf.Max(0.1f, epaisseurBrume);

        // Seulement apres Awake : quand Unity recharge la scene pendant le jeu (Recommencer),
        // OnValidate est appele AVANT Awake, et toucher aux Transforms donne une erreur.
        if (Application.isPlaying && initialise) {
            Appliquer();
        }
    }

    private void CreerLampe() {
        if (!creerLampeJoueur || joueur == null) {
            return;
        }
        GameObject objetLampe = new GameObject("Lampe_Joueur");
        PlacerLampe(objetLampe.transform);

        lampeJoueur = objetLampe.AddComponent<Light>();
        lampeJoueur.type = LightType.Point;
        lampeJoueur.shadows = LightShadows.None;
    }

    private void Appliquer() {
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = couleurBrouillard;

        // Le brouillard de Unity ne s'applique pas au skybox : le ciel reste visible
        // au-dessus du maïs, et le labyrinthe disparaît dans la brume.
        bool ciel = afficherCiel && cielDeLaScene != null;
        RenderSettings.skybox = ciel ? PreparerCiel(cielDeLaScene) : null;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = lumiereAmbiante;

        if (cameraJoueur != null) {
            cameraJoueur.clearFlags = ciel ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
            cameraJoueur.backgroundColor = couleurBrouillard;
        }

        if (lumiereDirectionnelle != null) {
            lumiereDirectionnelle.intensity = intensiteLumiereDirectionnelle;
            lumiereDirectionnelle.color = couleurLumiereDirectionnelle;
        }
        if (lampeJoueur != null) {
            lampeJoueur.color = couleurLampe;
            lampeJoueur.range = porteeLampe;
            lampeJoueur.intensity = intensiteLampe;
            PlacerLampe(lampeJoueur.transform);
        }
        MettreAJourDistancesBrouillard();
    }

    // Copie du ciel avec le shader "Skybox/6 Sided Brume" (Assets/Resources/SkyboxBrume.shader).
    // Le matériau d'origine n'est pas modifié.
    private Material cielBrume;

    private Material PreparerCiel(Material source) {
        if (!brumeSurHorizon || !source.HasProperty("_FrontTex")) {
            return source; // pas un ciel 6 faces : on le garde tel quel
        }
        if (cielBrume == null) {
            Shader shaderBrume = Shader.Find("Skybox/6 Sided Brume");
            if (shaderBrume == null) {
                Debug.LogWarning("[Brouillard] Shader 'Skybox/6 Sided Brume' introuvable (Assets/Resources/SkyboxBrume.shader).", this);
                return source;
            }
            cielBrume = new Material(shaderBrume) { name = source.name + " (brume)" };
        }
        foreach (string nom in new[] { "_FrontTex", "_BackTex", "_LeftTex", "_RightTex", "_UpTex", "_DownTex" }) {
            if (source.HasProperty(nom)) cielBrume.SetTexture(nom, source.GetTexture(nom));
        }
        if (source.HasProperty("_Tint")) cielBrume.SetColor("_Tint", source.GetColor("_Tint"));
        if (source.HasProperty("_Exposure")) cielBrume.SetFloat("_Exposure", source.GetFloat("_Exposure"));
        if (source.HasProperty("_Rotation")) cielBrume.SetFloat("_Rotation", source.GetFloat("_Rotation"));
        cielBrume.SetColor("_CouleurBrume", couleurBrouillard);
        cielBrume.SetFloat("_BasBrume", brumeTotaleSous);
        cielBrume.SetFloat("_HautBrume", Mathf.Max(cielNetAuDessus, brumeTotaleSous + 0.01f));
        return cielBrume;
    }

    private void OnDestroy() {
        if (cielBrume != null) Destroy(cielBrume);
    }

    private void PlacerLampe(Transform lampe) {
        if (lampeSurCamera && cameraJoueur != null) {
            lampe.SetParent(cameraJoueur.transform, false);
            lampe.localPosition = decalageLampeCamera;
        }
        else if (joueur != null) {
            lampe.SetParent(joueur, false);
            lampe.localPosition = positionLampe;
        }
    }

    private void MettreAJourDistancesBrouillard() {
        float distanceCameraJoueur = 0f;

        if (cameraJoueur != null && joueur != null) {
            distanceCameraJoueur = Vector3.Distance(
                cameraJoueur.transform.position,
                joueur.position
            );
        }
        RenderSettings.fogStartDistance = distanceCameraJoueur + distanceNette;
        RenderSettings.fogEndDistance = distanceCameraJoueur + distanceNette + epaisseurBrume;

        // Lampe sur la caméra : en 3e personne la caméra est derrière la joueuse,
        // on allonge la portée pour éclairer aussi loin devant elle.
        if (lampeJoueur != null && lampeSurCamera) {
            lampeJoueur.range = porteeLampe + distanceCameraJoueur;
        }
    }
}