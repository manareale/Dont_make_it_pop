using UnityEngine;
using UnityEngine.UI;

// Interface des objectifs, creee automatiquement par GestionnaireJeu3D.
//
// 1. Panneau en haut a gauche : "Corn collected : 0/3"
//    -> le compteur augmente (avec une petite pulsation) a chaque batterie.
//    -> quand tout est collecte : "Find the exit!"
// 2. Bandeau au centre : "THE DOOR IS OPEN!" qui apparait
//    quelques secondes quand la 3e batterie est ramassee.
//
// Tout est cache pendant les menus (demarrage, pause, fin).
// Les textes et couleurs sont modifiables dans l'Inspector.
public class InterfaceObjectifs : MonoBehaviour
{
    [Header("Textes")]
    [SerializeField] private string titreObjectifs = "OBJECTIVES";
    [Tooltip("{0} = collectees, {1} = objectif")]
    [SerializeField] private string formatCompteur = "Corn collected : {0}/{1}";
    [SerializeField] private string texteSortie = "Find the exit!";
    [SerializeField] private string texteBandeau = "THE DOOR IS OPEN!";
    [SerializeField] private string sousTitreBandeau = "All the corn has been collected. Escape!";

    [Header("Couleurs")]
    [SerializeField] private Color couleurFond = new Color(0f, 0f, 0f, 0.6f);
    [SerializeField] private Color couleurTexte = new Color(0.92f, 0.88f, 0.78f);
    [SerializeField] private Color couleurAccent = new Color(1f, 0.82f, 0.25f);   // jaune mais
    [SerializeField] private Color couleurTermine = new Color(0.45f, 0.95f, 0.45f);
    [SerializeField] private Color couleurBandeau = new Color(0.85f, 0.1f, 0.1f);

    [Header("Bandeau")]
    [SerializeField] private float dureeBandeau = 3.5f;
    [SerializeField] private float dureeFondu = 0.4f;

    private GestionnaireJeu3D gestionnaire;
    private Canvas canvas;
    private RectTransform panneau;
    private Text texteCompteur;
    private CanvasGroup groupeBandeau;
    private RectTransform rectBandeau;

    private float tempsPulsation = 1f;   // 0 -> 1 pendant la pulsation
    private float tempsBandeau = -1f;    // < 0 : bandeau inactif

    private void Start()
    {
        gestionnaire = GetComponent<GestionnaireJeu3D>();
        if (gestionnaire == null) gestionnaire = FindFirstObjectByType<GestionnaireJeu3D>();

        ConstruireInterface();

        if (gestionnaire != null)
        {
            gestionnaire.BatteriesChangees += SurBatteriesChangees;
            gestionnaire.ObjectifAtteint += SurObjectifAtteint;
        }
        MettreAJourTexte(false);
    }

    private void OnDestroy()
    {
        if (gestionnaire != null)
        {
            gestionnaire.BatteriesChangees -= SurBatteriesChangees;
            gestionnaire.ObjectifAtteint -= SurObjectifAtteint;
        }
        if (canvas != null) Destroy(canvas.gameObject);
    }

    private void SurBatteriesChangees(int collectees, int objectif)
    {
        tempsPulsation = 0f;
        MettreAJourTexte(true);
    }

    private void SurObjectifAtteint()
    {
        MettreAJourTexte(true);
        tempsBandeau = 0f;
    }

    private void MettreAJourTexte(bool pulser)
    {
        if (texteCompteur == null) return;
        int n = gestionnaire != null ? gestionnaire.BatteriesCollectees : 0;
        int obj = gestionnaire != null ? gestionnaire.Objectif : 3;
        bool fini = gestionnaire != null && gestionnaire.ObjectifTermine;

        string compteur = string.Format(formatCompteur, Mathf.Min(n, obj), obj);
        string c1 = ColorUtility.ToHtmlStringRGB(fini ? couleurTermine : couleurTexte);
        texteCompteur.text = fini
            ? $"<color=#{c1}>✓ {compteur}</color>\n<color=#{ColorUtility.ToHtmlStringRGB(couleurAccent)}>▶ {texteSortie}</color>"
            : $"<color=#{c1}>□ {compteur}</color>";

        // agrandir le panneau pour la 2e ligne
        if (panneau != null) panneau.sizeDelta = new Vector2(430f, fini ? 125f : 90f);
        if (!pulser) tempsPulsation = 1f;
    }

    private void Update()
    {
        if (canvas == null) return;

        bool visible = GameManagerM.JeuActif && Time.timeScale > 0f;
        if (canvas.enabled != visible) canvas.enabled = visible;
        if (!visible) return;

        float dt = Time.unscaledDeltaTime;

        // Pulsation du panneau quand le compteur change
        if (tempsPulsation < 1f)
        {
            tempsPulsation = Mathf.Min(1f, tempsPulsation + dt / 0.35f);
            float s = 1f + 0.18f * Mathf.Sin(tempsPulsation * Mathf.PI);
            panneau.localScale = new Vector3(s, s, 1f);
            texteCompteur.color = Color.Lerp(couleurAccent, Color.white, tempsPulsation);
        }
        else
        {
            panneau.localScale = Vector3.one;
        }

        // Bandeau "la porte est ouverte"
        if (tempsBandeau >= 0f)
        {
            tempsBandeau += dt;
            float alpha;
            if (tempsBandeau < dureeFondu) alpha = tempsBandeau / dureeFondu;
            else if (tempsBandeau < dureeBandeau - dureeFondu) alpha = 1f;
            else alpha = Mathf.Clamp01((dureeBandeau - tempsBandeau) / dureeFondu);

            groupeBandeau.alpha = alpha;
            float zoom = Mathf.Lerp(1.3f, 1f, Mathf.Clamp01(tempsBandeau / dureeFondu));
            rectBandeau.localScale = new Vector3(zoom, zoom, 1f);

            if (tempsBandeau >= dureeBandeau)
            {
                tempsBandeau = -1f;
                groupeBandeau.alpha = 0f;
            }
        }
    }

    // ---------- Construction de l'interface ----------

    private void ConstruireInterface()
    {
        var go = new GameObject("Canvas_Objectifs");
        canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 380; // sous les coeurs (400) et l'indicateur de degats (500)
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        Font police = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        // --- Panneau des objectifs (haut gauche) ---
        panneau = CreerImage("PanneauObjectifs", go.transform, couleurFond);
        panneau.anchorMin = panneau.anchorMax = new Vector2(0f, 1f);
        panneau.pivot = new Vector2(0f, 1f);
        panneau.anchoredPosition = new Vector2(30f, -30f);
        panneau.sizeDelta = new Vector2(430f, 90f);

        var barre = CreerImage("Barre", panneau, couleurAccent);
        barre.anchorMin = new Vector2(0f, 0f);
        barre.anchorMax = new Vector2(0f, 1f);
        barre.pivot = new Vector2(0f, 0.5f);
        barre.sizeDelta = new Vector2(6f, 0f);
        barre.anchoredPosition = Vector2.zero;

        var titre = CreerTexte("Titre", panneau, police, 22, FontStyle.Bold, TextAnchor.UpperLeft);
        titre.text = titreObjectifs;
        titre.color = couleurAccent;
        var rt = titre.rectTransform;
        rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.offsetMin = new Vector2(22f, -38f); rt.offsetMax = new Vector2(-12f, -8f);

        texteCompteur = CreerTexte("Compteur", panneau, police, 28, FontStyle.Normal, TextAnchor.UpperLeft);
        texteCompteur.supportRichText = true;
        texteCompteur.color = Color.white;
        rt = texteCompteur.rectTransform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(22f, 8f); rt.offsetMax = new Vector2(-12f, -40f);

        // --- Bandeau central ---
        rectBandeau = CreerImage("BandeauPorte", go.transform, new Color(0f, 0f, 0f, 0.75f));
        rectBandeau.anchorMin = rectBandeau.anchorMax = new Vector2(0.5f, 0.68f);
        rectBandeau.sizeDelta = new Vector2(900f, 160f);
        groupeBandeau = rectBandeau.gameObject.AddComponent<CanvasGroup>();
        groupeBandeau.alpha = 0f;
        groupeBandeau.blocksRaycasts = false;
        groupeBandeau.interactable = false;

        var ligneHaut = CreerImage("LigneHaut", rectBandeau, couleurBandeau);
        ligneHaut.anchorMin = new Vector2(0f, 1f); ligneHaut.anchorMax = new Vector2(1f, 1f);
        ligneHaut.pivot = new Vector2(0.5f, 1f); ligneHaut.sizeDelta = new Vector2(0f, 4f);
        ligneHaut.anchoredPosition = Vector2.zero;
        var ligneBas = CreerImage("LigneBas", rectBandeau, couleurBandeau);
        ligneBas.anchorMin = Vector2.zero; ligneBas.anchorMax = new Vector2(1f, 0f);
        ligneBas.pivot = new Vector2(0.5f, 0f); ligneBas.sizeDelta = new Vector2(0f, 4f);
        ligneBas.anchoredPosition = Vector2.zero;

        var grand = CreerTexte("Titre", rectBandeau, police, 64, FontStyle.Bold, TextAnchor.MiddleCenter);
        grand.text = texteBandeau;
        grand.color = couleurBandeau;
        rt = grand.rectTransform;
        rt.anchorMin = new Vector2(0f, 0.35f); rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;

        var petit = CreerTexte("SousTitre", rectBandeau, police, 26, FontStyle.Italic, TextAnchor.MiddleCenter);
        petit.text = sousTitreBandeau;
        petit.color = couleurTexte;
        rt = petit.rectTransform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = new Vector2(1f, 0.38f);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    private static RectTransform CreerImage(string nom, Transform parent, Color couleur)
    {
        var go = new GameObject(nom, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.color = couleur;
        img.raycastTarget = false;
        return go.GetComponent<RectTransform>();
    }

    private static Text CreerTexte(string nom, Transform parent, Font police, int taille,
                                   FontStyle style, TextAnchor alignement)
    {
        var go = new GameObject(nom, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<Text>();
        t.font = police;
        t.fontSize = taille;
        t.fontStyle = style;
        t.alignment = alignement;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        var o = go.AddComponent<Outline>();
        o.effectColor = new Color(0f, 0f, 0f, 0.9f);
        o.effectDistance = new Vector2(2f, -2f);
        return t;
    }
}
