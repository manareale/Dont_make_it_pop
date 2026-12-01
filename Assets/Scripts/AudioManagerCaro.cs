using UnityEngine;

// Musique du jeu et effets sonores (Caro).
// Le nom de la classe doit etre le meme que celui du fichier : AudioManagerCaro.
// Ne pas confondre avec AudioManager (musique du menu, Manzo).
public class AudioManagerCaro : MonoBehaviour
{
    // null s'il n'y a pas d'AudioManagerCaro dans la scene :
    // appelez-le avec  AudioManagerCaro.Instance?.JouerDegat();
    public static AudioManagerCaro Instance { get; private set; }
    [SerializeField] private AudioSource sourceMusique;
    [SerializeField] private AudioSource sourceEffets;

    [SerializeField] private AudioClip musiqueJeu;
    [SerializeField] private AudioClip musiqueFin;
    [SerializeField] private AudioClip sonCollectable;
    [SerializeField] private AudioClip sonDegat;
    [SerializeField] private AudioClip sonGameOver;

    void Awake()
    {
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    //void Start()
    //{
    //    JouerMusiqueJeu();
    //}

    public void JouerMusiqueJeu()
    {
        JouerMusique(musiqueJeu, true);
    }

    public void JouerMusiqueFin()
    {
        JouerMusique(musiqueFin, false);
    }

    public void JouerCollectable()
    {
        if (sourceEffets && sonCollectable) sourceEffets.PlayOneShot(sonCollectable);
    }

    public void JouerDegat()
    {
        if (sourceEffets && sonDegat) sourceEffets.PlayOneShot(sonDegat);
    }

    public void JouerGameOver()
    {
        if (sourceEffets && sonGameOver) sourceEffets.PlayOneShot(sonGameOver);
    }

    public void PauseMusique()
    {
        if (sourceMusique) sourceMusique.Pause();
    }

    public void ReprendreMusique()
    {
        if (sourceMusique) sourceMusique.UnPause();
    }

    private void JouerMusique(AudioClip clip, bool boucle)
    {
        if (!sourceMusique || !clip) return;
        sourceMusique.Stop();
        sourceMusique.clip = clip;
        sourceMusique.loop = boucle;
        sourceMusique.Play();
    }
}