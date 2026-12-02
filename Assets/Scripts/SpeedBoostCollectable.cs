
using UnityEngine;

public class SpeedBoostCollectable : MonoBehaviour
{
    [Header("Configuration du boost")]
    [SerializeField] private float multiplicateur = 1.6f;

    private bool collecteEffectuee = false;

    private void OnTriggerEnter(Collider autre)
    {
        if (collecteEffectuee)
            return;

        ControleurJoueuse joueur =
            autre.GetComponentInParent<ControleurJoueuse>();

        if (joueur == null || !joueur.enabled)
            return;

        VieJoueuse vie =
            joueur.GetComponent<VieJoueuse>();

        if (vie != null && vie.ViesActuelles <= 0)
            return;

        collecteEffectuee = true;

        joueur.ActiverBoost(multiplicateur);

        Debug.Log("Speed Boost permanent collecté !");

        Destroy(gameObject);
    }
}
