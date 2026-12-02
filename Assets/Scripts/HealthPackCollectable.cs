
using UnityEngine;

// Trousse de soin : rend des vies a la joueuse quand elle passe dessus.
// Marche avec SanteJoueuse (les coeurs, scene finale) ou VieJoueuse (scene d'Alben).
// Si la joueuse a deja toutes ses vies, la trousse reste par terre pour plus tard.
public class HealthPackCollectable : MonoBehaviour
{
    [Header("Configuration du Health Pack")]
    [SerializeField] private int viesRendues = 1;

    private bool collecteEffectuee = false;

    private void OnTriggerEnter(Collider autre)
    {
        EssayerSoigner(autre);
    }

    // Si la joueuse attend sur la trousse et se fait toucher, elle la ramasse a ce moment-la.
    private void OnTriggerStay(Collider autre)
    {
        EssayerSoigner(autre);
    }

    private void EssayerSoigner(Collider autre)
    {
        if (collecteEffectuee)
            return;

        bool soignee = false;

        // Systeme des coeurs (SanteJoueuse) en priorite.
        SanteJoueuse sante = autre.GetComponentInParent<SanteJoueuse>();
        if (sante != null)
        {
            soignee = sante.RecupererVie(viesRendues);
        }
        else
        {
            VieJoueuse vie = autre.GetComponentInParent<VieJoueuse>();
            if (vie == null)
                return;
            soignee = vie.RecupererVie(viesRendues);
        }

        if (soignee)
        {
            collecteEffectuee = true;
            AudioManagerCaro.Instance?.JouerCollectable();
            Debug.Log("Health Pack : soin reussi !");

            // Faire disparaitre la trousse.
            Destroy(gameObject);
        }
    }
}
