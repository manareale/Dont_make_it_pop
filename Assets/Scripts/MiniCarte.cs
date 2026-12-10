using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Mini-carte qui se dessine pendant l'exploration (brouillard de guerre).
//
// - Au debut elle est vide : seules les zones que la joueuse a VUES apparaissent
//   (les murs de mais bloquent la vue, on ne voit pas a travers).
// - Une trace claire montre le chemin deja parcouru.
// - Une fleche montre la joueuse et la direction de son regard (nord en haut).
// - La porte de sortie apparait en vert une fois decouverte.
// - Touche M : grande carte / petite carte.
// - Cachee dans les menus (jeu en pause : Time.timeScale = 0).
//
// La carte est construite a partir des colliders de la scene (murs de mais, murs, porte...),
// donc elle marche aussi si le labyrinthe est regenere.
// S'ajoute TOUTE SEULE au lancement si la scene contient "Sol_Labyrinthe".
// Pour la retirer : ajoutez le composant a un objet et decochez-le.
public class MiniCarte : MonoBehaviour
{
    [Header("Carte")]
    [Tooltip("Taille d'un pixel de la carte, en metres.")]
    [SerializeField, Range(0.25f, 1f)] private float metresParPixel = 0.5f;
    [Tooltip("Distance a laquelle la joueuse decouvre la carte autour d'elle.")]
    [SerializeField, Min(1f)] private float rayonDecouverte = 6f;
    [Tooltip("Vide = Sol_Labyrinthe.")]
    [SerializeField] private Collider sol;

    [Header("Affichage")]
    [Tooltip("Hauteur de la petite carte (pixels, ecran 1080p).")]
    [SerializeField, Min(100f)] private float taillePetite = 280f;
    [Tooltip("Hauteur de la grande carte (touche M).")]
    [SerializeField, Min(200f)] private float tailleGrande = 760f;
    [SerializeField] private KeyCode toucheCarte = KeyCode.M;
    [SerializeField] private bool afficherTrace = true;

    [Header("Couleurs")]
    [SerializeField] private Color couleurSol = new Color(0.13f, 0.12f, 0.10f, 0.92f);
    [SerializeField] private Color couleurMur = new Color(0.30f, 0.42f, 0.14f, 0.95f);
    [SerializeField] private Color couleurTrace = new Color(0.85f, 0.72f, 0.45f, 0.95f);
    [SerializeField] private Color couleurSortie = new Color(0.25f, 0.95f, 0.45f, 1f);
    [SerializeField] private Color couleurJoueuse = new Color(1f, 0.25f, 0.2f, 1f);

    // Donnees de la carte.
    private int largeur, hauteur;
    private Vector3 origine;              // coin (x min, z min) de la carte, dans le monde
    private float hautDuSol;
    private bool[] mur;
    private bool[] vu;
    private bool[] trace;
    private int pixelSortie = -1;
    private Color32[] pixels;
    private Texture2D texture;
    private bool aChange;

    // Interface.
    private GameObject racine;
    private RectTransform cadre;
    private RawImage image;
    private RectTransform fleche;
    private RectTransform marqueurSortie;
    private bool grande;

    private Transform joueuse;
    private Camera cam;
    private float prochaineDecouverte;
    private bool pret;

    // ------------------------------------------------------------------
    // Ajout automatique (aussi apres un rechargement de scene).

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Installer()
    {
        SceneManager.sceneLoaded -= SceneChargee;
        SceneManager.sceneLoaded += SceneChargee;
        AjouterSiAbsent();
    }

    private static void SceneChargee(Scene s, LoadSceneMode m) => AjouterSiAbsent();

    private static void AjouterSiAbsent()
    {
        if (FindFirstObjectByType<MiniCarte>(FindObjectsInactive.Include) != null) return;
        if (GameObject.Find("Sol_Labyrinthe") == null) return; // pas une scene de labyrinthe
        new GameObject("MINI_CARTE").AddComponent<MiniCarte>();
    }

    // ------------------------------------------------------------------
    private System.Collections.IEnumerator Start()
    {
        // Attendre une image : la porte et le champ de force finissent de se configurer.
        yield return null;
        Physics.SyncTransforms();

        var j = GameObject.FindGameObjectWithTag("Player");
        if (j) joueuse = j.transform;
        cam = Camera.main;

        if (!sol)
        {
            var go = GameObject.Find("Sol_Labyrinthe");
            if (go) sol = go.GetComponent<Collider>();
        }
        if (!sol || !joueuse)
        {
            Debug.LogWarning("[Mini-carte] Sol_Labyrinthe ou joueuse (tag Player) introuvable.", this);
            yield break;
        }

        float debut = Time.realtimeSinceStartup;
        ConstruireCarte();
        ConstruireInterface();
        pret = true;
        Debug.Log($"[Mini-carte] {largeur} x {hauteur} pixels construite en {(Time.realtimeSinceStartup - debut) * 1000f:F0} ms.", this);
    }

    private void OnDestroy()
    {
        if (racine) Destroy(racine);
        if (texture) Destroy(texture);
    }

    // ------------------------------------------------------------------
    // Construction : chaque pixel = mur ou passage, d'apres les colliders.

    private void ConstruireCarte()
    {
        Bounds b = sol.bounds;
        hautDuSol = b.max.y;
        origine = new Vector3(b.min.x, 0f, b.min.z);
        largeur = Mathf.Max(8, Mathf.CeilToInt(b.size.x / metresParPixel));
        hauteur = Mathf.Max(8, Mathf.CeilToInt(b.size.z / metresParPixel));
        int n = largeur * hauteur;
        mur = new bool[n]; vu = new bool[n]; trace = new bool[n];
        pixels = new Color32[n];

        var tampon = new Collider[8];
        var demi = new Vector3(metresParPixel * 0.45f, 0.6f, metresParPixel * 0.45f);
        for (int y = 0; y < hauteur; y++)
            for (int x = 0; x < largeur; x++)
            {
                Vector3 centre = PixelVersMonde(x, y) + Vector3.up * (hautDuSol + 1.2f);
                int k = Physics.OverlapBoxNonAlloc(centre, demi, tampon, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < k; i++)
                {
                    // Les objets qui bougent (joueuse, clown...) ne sont pas des murs.
                    if (tampon[i].attachedRigidbody != null) continue;
                    // Le relief du Terrain n'est pas un mur du labyrinthe.
                    if (tampon[i] is TerrainCollider) continue;
                    mur[y * largeur + x] = true;
                    break;
                }
            }

        // Porte de sortie.
        var porte = FindFirstObjectByType<PorteSortie3D>();
        if (porte)
        {
            Transform battant = porte.transform.Find("Battant");
            Vector3 p = battant ? battant.position : porte.transform.position;
            if (MondeVersPixel(p, out int px, out int py)) pixelSortie = py * largeur + px;
        }

        texture = new Texture2D(largeur, hauteur, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            name = "Mini_Carte"
        };
        for (int i = 0; i < n; i++) pixels[i] = new Color32(0, 0, 0, 0);
        texture.SetPixels32(pixels);
        texture.Apply(false);
    }

    private Vector3 PixelVersMonde(int x, int y)
    {
        return new Vector3(origine.x + (x + 0.5f) * metresParPixel, 0f, origine.z + (y + 0.5f) * metresParPixel);
    }

    private bool MondeVersPixel(Vector3 p, out int x, out int y)
    {
        x = Mathf.FloorToInt((p.x - origine.x) / metresParPixel);
        y = Mathf.FloorToInt((p.z - origine.z) / metresParPixel);
        return x >= 0 && y >= 0 && x < largeur && y < hauteur;
    }

    // ------------------------------------------------------------------
    // Decouverte : rayons depuis la joueuse, arretes par les murs.

    private void Decouvrir()
    {
        if (!MondeVersPixel(joueuse.position, out int jx, out int jy)) return;

        if (afficherTrace && !trace[jy * largeur + jx])
        {
            // Trace un peu epaisse (3 x 3) pour qu'elle se voie.
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int x = jx + dx, y = jy + dy;
                    if (x < 0 || y < 0 || x >= largeur || y >= hauteur || mur[y * largeur + x]) continue;
                    int i = y * largeur + x;
                    if (!trace[i]) { trace[i] = true; vu[i] = true; Peindre(i); }
                }
        }

        int r = Mathf.CeilToInt(rayonDecouverte / metresParPixel);
        int rayons = Mathf.Max(32, r * 8);
        for (int a = 0; a < rayons; a++)
        {
            float angle = a * Mathf.PI * 2f / rayons;
            float dx = Mathf.Cos(angle), dy = Mathf.Sin(angle);
            float fx = jx + 0.5f, fy = jy + 0.5f;
            for (int pas = 0; pas <= r; pas++)
            {
                int x = (int)fx, y = (int)fy;
                if (x < 0 || y < 0 || x >= largeur || y >= hauteur) break;
                int i = y * largeur + x;
                if (!vu[i]) { vu[i] = true; Peindre(i); }
                if (mur[i]) break; // on voit le bord du mur, pas derriere
                fx += dx; fy += dy;
            }
        }
    }

    private void Peindre(int i)
    {
        Color c;
        if (i == pixelSortie) c = couleurSortie;
        else if (mur[i]) c = couleurMur;
        else if (trace[i]) c = couleurTrace;
        else c = couleurSol;
        pixels[i] = c;
        aChange = true;
    }

    // ------------------------------------------------------------------
    private void Update()
    {
        if (!pret || !joueuse) return;

        // Cachee dans les menus (depart, pause, fin) : le jeu y est fige.
        bool visible = Time.timeScale > 0f;
        if (racine.activeSelf != visible) racine.SetActive(visible);
        if (!visible) return;

        if (Input.GetKeyDown(toucheCarte)) { grande = !grande; AppliquerTaille(); }

        if (Time.time >= prochaineDecouverte)
        {
            prochaineDecouverte = Time.time + 0.1f;
            Decouvrir();
            if (aChange) { texture.SetPixels32(pixels); texture.Apply(false); aChange = false; }
        }

        // Fleche de la joueuse.
        Vector2 taille = image.rectTransform.rect.size;
        Vector3 p = joueuse.position;
        float u = (p.x - origine.x) / (largeur * metresParPixel);
        float v = (p.z - origine.z) / (hauteur * metresParPixel);
        fleche.anchoredPosition = new Vector2((u - 0.5f) * taille.x, (v - 0.5f) * taille.y);
        Vector3 regard = cam ? cam.transform.forward : joueuse.forward;
        float lacet = Mathf.Atan2(regard.x, regard.z) * Mathf.Rad2Deg;
        fleche.localEulerAngles = new Vector3(0f, 0f, -lacet);

        // Marqueur de la sortie (une fois decouverte).
        if (marqueurSortie)
        {
            bool sortieVue = pixelSortie >= 0 && vu[pixelSortie];
            marqueurSortie.gameObject.SetActive(sortieVue);
            if (sortieVue)
            {
                int sx = pixelSortie % largeur, sy = pixelSortie / largeur;
                marqueurSortie.anchoredPosition = new Vector2(((sx + 0.5f) / largeur - 0.5f) * taille.x, ((sy + 0.5f) / hauteur - 0.5f) * taille.y);
                float s = 1f + 0.25f * Mathf.Sin(Time.time * 4f);
                marqueurSortie.localScale = new Vector3(s, s, 1f);
            }
        }
    }

    // ------------------------------------------------------------------
    // Interface (Canvas en haut a droite, cree par code).

    private void ConstruireInterface()
    {
        racine = new GameObject("INTERFACE_MINI_CARTE", typeof(Canvas), typeof(CanvasScaler));
        var canvas = racine.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 350; // sous les coeurs et l'indicateur de degats
        var scaler = racine.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        // Cadre sombre.
        var cadreGo = new GameObject("Cadre", typeof(RectTransform), typeof(Image), typeof(Outline));
        cadreGo.transform.SetParent(racine.transform, false);
        cadre = (RectTransform)cadreGo.transform;
        var fond = cadreGo.GetComponent<Image>();
        fond.color = new Color(0.02f, 0.02f, 0.02f, 0.75f);
        fond.raycastTarget = false;
        var bord = cadreGo.GetComponent<Outline>();
        bord.effectColor = new Color(0.55f, 0.1f, 0.08f, 0.8f);
        bord.effectDistance = new Vector2(3f, -3f);

        // Image de la carte.
        var imgGo = new GameObject("Carte", typeof(RectTransform), typeof(RawImage));
        imgGo.transform.SetParent(cadre, false);
        image = imgGo.GetComponent<RawImage>();
        image.texture = texture;
        image.raycastTarget = false;
        var ri = image.rectTransform;
        ri.anchorMin = Vector2.zero; ri.anchorMax = Vector2.one;
        ri.offsetMin = new Vector2(8f, 8f); ri.offsetMax = new Vector2(-8f, -8f);

        // Sortie.
        marqueurSortie = Icone("Sortie", CreerSpriteLosange(), couleurSortie, 18f);
        marqueurSortie.gameObject.SetActive(false);
        // Joueuse.
        fleche = Icone("Joueuse", CreerSpriteFleche(), couleurJoueuse, 22f);

        // Legende sous la carte.
        var texteGo = new GameObject("Legende", typeof(RectTransform), typeof(Text));
        texteGo.transform.SetParent(cadre, false);
        var t = texteGo.GetComponent<Text>();
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = 18;
        t.alignment = TextAnchor.UpperRight;
        t.color = new Color(0.8f, 0.78f, 0.7f, 0.8f);
        t.text = "[" + toucheCarte + "] carte";
        t.raycastTarget = false;
        var rt = t.rectTransform;
        rt.anchorMin = new Vector2(0f, 0f); rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(0f, -4f);
        rt.sizeDelta = new Vector2(0f, 24f);

        AppliquerTaille();
    }

    private RectTransform Icone(string nom, Sprite sprite, Color couleur, float taille)
    {
        var go = new GameObject(nom, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(image.rectTransform, false);
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.color = couleur;
        img.raycastTarget = false;
        var r = img.rectTransform;
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
        r.sizeDelta = new Vector2(taille, taille);
        return r;
    }

    private void AppliquerTaille()
    {
        float h = grande ? tailleGrande : taillePetite;
        float l = h * largeur / Mathf.Max(1f, hauteur);
        if (grande)
        {
            cadre.anchorMin = cadre.anchorMax = cadre.pivot = new Vector2(0.5f, 0.5f);
            cadre.anchoredPosition = Vector2.zero;
        }
        else
        {
            cadre.anchorMin = cadre.anchorMax = cadre.pivot = new Vector2(1f, 1f);
            cadre.anchoredPosition = new Vector2(-30f, -30f);
        }
        cadre.sizeDelta = new Vector2(l + 16f, h + 16f);
    }

    // Fleche (triangle pointant vers le haut, avec une encoche).
    private static Sprite CreerSpriteFleche()
    {
        const int n = 64;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, name = "Fleche_Carte" };
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                // Dedans si sous les deux bords du haut et au-dessus de l'encoche du bas.
                bool dedans = v < 0.95f - 2.1f * Mathf.Abs(u) && v > -0.85f + 0.9f * Mathf.Abs(u);
                px[y * n + x] = dedans ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 0);
            }
        tex.SetPixels32(px);
        tex.Apply(false);
        return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
    }

    private static Sprite CreerSpriteLosange()
    {
        const int n = 32;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "Sortie_Carte" };
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = Mathf.Abs((x + 0.5f) / n * 2f - 1f), v = Mathf.Abs((y + 0.5f) / n * 2f - 1f);
                px[y * n + x] = new Color32(255, 255, 255, (byte)(u + v <= 0.9f ? 255 : 0));
            }
        tex.SetPixels32(px);
        tex.Apply(false);
        return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
    }
}
