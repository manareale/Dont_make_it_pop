
using UnityEngine;

public class AudioManager : MonoBehaviour
{
    [Header("Music")]
    public AudioSource musicSource;
    public AudioClip menuMusic;

    [Header("Music Buttons")]
    public GameObject musicOnButton;
    public GameObject musicOffButton;

    private bool soundEnabled = true;

    private void Start()
    {
        // Attribuer la musique au lecteur
        musicSource.clip = menuMusic;

        // Démarrer la musique du menu
        musicSource.Play();

        // Afficher le bon bouton
        UpdateSoundButtons();
    }

    public void ToggleSound()
    {
        soundEnabled = !soundEnabled;

        // Couper ou réactiver le son
        AudioListener.volume = soundEnabled ? 1f : 0f;

        // Changer le bouton visible
        UpdateSoundButtons();
    }

    private void UpdateSoundButtons()
    {
        musicOnButton.SetActive(soundEnabled);
        musicOffButton.SetActive(!soundEnabled);
    }

    public void StartGame()
    {
        // Arrêter la musique du menu
        musicSource.Stop();
    }
}
