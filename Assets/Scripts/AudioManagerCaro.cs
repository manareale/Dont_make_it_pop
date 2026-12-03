using UnityEngine;

// Musique du jeu et effets sonores (Caro).
// Le nom de la classe doit etre le meme que celui du fichier : AudioManagerCaro.
// Ne pas confondre avec AudioManager (musique du menu, Manzo).
//
// Volumes : reglables dans l'Inspector (curseurs de 0 a 1), meme pendant le jeu.
// - Volume General : tout ce que joue AudioManagerCaro.
// - Volume Musique / Volume Effets : chaque groupe.
// - Un curseur par son pour ajuster un son trop fort par rapport aux autres.
public class AudioManagerCaro : MonoBehaviour
{
    // null s'il n'y a pas d'AudioManagerCaro dans la scene :
    // appelez-le avec  AudioManagerCaro.Instance?.JouerDegat();
    public static AudioManagerCaro Instance { get; private set; }

    [Header("Sources")]
    [SerializeField] private AudioSource sourceMusique;
    [SerializeField] private AudioSource sourceEffets;

    [Header("Sons")]
    [SerializeField] private AudioClip musiqueJeu;
    [SerializeField] private AudioClip musiqueFin;
    [SerializeField] private AudioClip sonCollectable;
    [SerializeField] private AudioClip sonDegat;
    [SerializeField] private AudioClip sonGameOver;

    [Header("Volumes (0 = muet, 1 = plein volume)")]
    [SerializeField, Range(0f, 1f)] private float volumeGeneral = 1f;
    [SerializeField, Range(0f, 1f)] private float volumeMusique = 0.6f;
    [SerializeField, Range(0f, 1f)] private float volumeEffets = 0.8f;

    [Header("Volume de chaque son (en plus des volumes ci-dessus)")]
    [SerializeField, Range(0f, 1f)] private float volumeMusiqueJeu = 1f;
    [SerializeField, Range(0f, 1f)] private float volumeMusiqueFin = 1f;
    [SerializeField, Range(0f, 1f)] private float volumeCollectable = 1f;
    [SerializeField, Range(0f, 1f)] private float volumeDegat = 1f;
    [SerializeField, Range(0f, 1f)] private float volumeGameOver = 1f;

    // Volume propre a la musique en cours (musique du jeu ou de fin).
    private float volumeMorceauActuel = 1f;

    // Lecture / changement depuis d'autres scripts (ex. un curseur dans le menu des options).
    public float VolumeGeneral { get => volumeGeneral; set { volumeGeneral = Mathf.Clamp01(value); AppliquerVolumes(); } }
    public float VolumeMusique { get => volumeMusique; set { volumeMusique = Mathf.Clamp01(value); AppliquerVolumes(); } }
    public float VolumeEffets  { get => volumeEffets;  set { volumeEffets  = Mathf.Clamp01(value); AppliquerVolumes(); } }

    void Awake()
    {
        Instance = this;
        AppliquerVolumes();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // Appele par Unity quand on bouge un curseur dans l'Inspector (aussi pendant le jeu).
    void OnValidate()
    {
        AppliquerVolumes();
    }

    private void AppliquerVolumes()
    {
        if (sourceMusique) sourceMusique.volume = volumeGeneral * volumeMusique * volumeMorceauActuel;
        // Les effets utilisent PlayOneShot avec leur propre volume, multiplie par celui de la source.
        if (sourceEffets) sourceEffets.volume = volumeGeneral * volumeEffets;
    }

    //void Start()
    //{
    //    JouerMusiqueJeu();
    //}

    public void JouerMusiqueJeu()
    {
        JouerMusique(musiqueJeu, true, volumeMusiqueJeu);
    }

    public void JouerMusiqueFin()
    {
        JouerMusique(musiqueFin, false, volumeMusiqueFin);
    }

    public void JouerCollectable()
    {
        JouerEffet(sonCollectable, volumeCollectable);
    }

    public void JouerDegat()
    {
        JouerEffet(sonDegat, volumeDegat);
    }

    public void JouerGameOver()
    {
        JouerEffet(sonGameOver, volumeGameOver);
    }

    public void PauseMusique()
    {
        if (sourceMusique) sourceMusique.Pause();
    }

    public void ReprendreMusique()
    {
        if (sourceMusique) sourceMusique.UnPause();
    }

    private void JouerEffet(AudioClip clip, float volumeDuSon)
    {
        if (!sourceEffets || !clip) return;
        AppliquerVolumes();
        sourceEffets.PlayOneShot(clip, volumeDuSon);
    }

    private void JouerMusique(AudioClip clip, bool boucle, float volumeDuMorceau)
    {
        if (!sourceMusique || !clip) return;
        volumeMorceauActuel = volumeDuMorceau;
        sourceMusique.Stop();
        sourceMusique.clip = clip;
        sourceMusique.loop = boucle;
        AppliquerVolumes();
        sourceMusique.Play();
    }
}
