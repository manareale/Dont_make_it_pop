using System.Collections;
using UnityEngine;

// Musique du menu + boutons son on/off (menu de depart ET menu pause).
// - La musique du menu s'arrete toute seule quand la partie commence
//   (plus besoin de relier ButtonPlay -> StartGame, mais ca marche encore).
// - Apres "Recommencer" (scene rechargee, partie directement), la musique du menu ne repart pas.
// - Le bouton son coupe TOUT le son du jeu (AudioListener.volume), et l'etat est garde
//   apres un rechargement de la scene.
public class AudioManager : MonoBehaviour
{
    [Header("Music")]
    public AudioSource musicSource;
    public AudioClip menuMusic;

    [Header("Music Buttons (menu de depart)")]
    public GameObject musicOnButton;
    public GameObject musicOffButton;

    [Header("Music Buttons (menu pause)")]
    public GameObject musicOnButtonPause;
    public GameObject musicOffButtonPause;

    private bool soundEnabled = true;
    private bool menuTermine;

    private IEnumerator Start()
    {
        // Le son a peut-etre ete coupe avant un rechargement de la scene.
        soundEnabled = AudioListener.volume > 0f;
        UpdateSoundButtons();

        if (musicSource == null) yield break;
        musicSource.clip = menuMusic;
        musicSource.loop = true;

        // Attendre une image : GameManagerM decide dans son Start si on affiche le menu
        // ou si la partie reprend directement (apres "Recommencer").
        yield return null;
        if (!PartieEnCours()) musicSource.Play();
    }

    private void Update()
    {
        // La partie a commence (bouton Jouer, Continuer...) : fin de la musique du menu.
        if (!menuTermine && PartieEnCours()) StartGame();
    }

    private static bool PartieEnCours()
    {
        return GameManagerM.Instance != null && GameManagerM.Instance.EnJeu;
    }

    public void ToggleSound()
    {
        soundEnabled = !soundEnabled;

        // Couper ou reactiver le son
        AudioListener.volume = soundEnabled ? 1f : 0f;

        // Changer les boutons visibles
        UpdateSoundButtons();
    }

    private void UpdateSoundButtons()
    {
        if (musicOnButton) musicOnButton.SetActive(soundEnabled);
        if (musicOffButton) musicOffButton.SetActive(!soundEnabled);
        if (musicOnButtonPause) musicOnButtonPause.SetActive(soundEnabled);
        if (musicOffButtonPause) musicOffButtonPause.SetActive(!soundEnabled);
    }

    public void StartGame()
    {
        // Arreter la musique du menu
        menuTermine = true;
        if (musicSource) musicSource.Stop();
    }
}
