using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;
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
        sourceEffets.PlayOneShot(sonCollectable);
    }

    public void JouerDegat()
    {
        sourceEffets.PlayOneShot(sonDegat);
    }

    public void JouerGameOver()
    {
        sourceEffets.PlayOneShot(sonGameOver);
    }

    public void PauseMusique()
    {
        sourceMusique.Pause();
    }

    public void ReprendreMusique()
    {
        sourceMusique.UnPause();
    }

    private void JouerMusique(AudioClip clip, bool boucle)
    {
        sourceMusique.Stop();
        sourceMusique.clip = clip;
        sourceMusique.loop = boucle;
        sourceMusique.Play();
    }
}