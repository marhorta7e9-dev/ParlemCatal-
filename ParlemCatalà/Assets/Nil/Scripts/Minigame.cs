using UnityEngine;

public class Minigame : MonoBehaviour
{
    [SerializeField] private GameObject canvas;

    private void Start()
    {
        if (canvas != null)
            canvas.SetActive(false);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player") && canvas != null)
            canvas.SetActive(true);
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player") && canvas != null)
            canvas.SetActive(false);
    }
}
