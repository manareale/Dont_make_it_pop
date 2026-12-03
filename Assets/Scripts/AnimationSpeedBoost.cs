
using UnityEngine;

public class AnimationSpeedBoost : MonoBehaviour
{
    [Header("Animation du collectable")]
    [SerializeField] private float vitesseRotation = 60f;
    [SerializeField] private float amplitude = 0.08f;
    [SerializeField] private float frequence = 2f;

    private Vector3 positionInitiale;

    private void Start()
    {
        positionInitiale = transform.localPosition;
    }

    private void Update()
    {
        transform.Rotate(
            0f,
            vitesseRotation * Time.deltaTime,
            0f
        );

        float mouvement =
            Mathf.Sin(Time.time * frequence) * amplitude;

        transform.localPosition =
            positionInitiale + Vector3.up * mouvement;
    }
}
