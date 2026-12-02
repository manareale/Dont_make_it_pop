
using UnityEngine;

public class HealthPackCollectable : MonoBehaviour
{
    [Header("Configuration du Health Pack")]
    [SerializeField] private int viesRendues = 1;

    private bool collecteEffectuee = false;
    private bool joueurDetecte = false;

    private void OnTriggerEnter(Collider autre)
    {
        EssayerSoigner(autre);
    }

    private void OnTriggerStay(Collider autre)
    {
        EssayerSoigner(autre);
    }

    private void OnTriggerExit(Collider autre)
    {
        if (autre.GetComponentInParent<VieJoueuse>() != null)
        {
            joueurDetecte = false;
        }
    }

    private void EssayerSoigner(Collider autre)
    {
        if (collecteEffectuee)
            return;

        // Rechercher le système de vie sur la joueuse.
        VieJoueuse vie =
            autre.GetComponentInParent<VieJoueuse>();

        if (vie == null)
            return;

        if (!joueurDetecte)
        {
            Debug.Log("Health Pack : joueuse détectée !");
            joueurDetecte = true;
        }

        // Afficher la vie actuelle pour le diagnostic.
        Debug.Log(
            $"Health Pack : vie actuelle = {vie.ViesActuelles}"
        );

        // Essayer de récupérer des points de vie.
        if (vie.RecupererVie(viesRendues))
        {
            collecteEffectuee = true;

            Debug.Log("Health Pack : soin réussi !");

            // Faire disparaître la trousse.
            Destroy(gameObject);
        }
    }
}
