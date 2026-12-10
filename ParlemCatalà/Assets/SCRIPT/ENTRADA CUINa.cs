using UnityEngine;
using UnityEngine.SceneManagement;

public class ENTRADACUINa : MonoBehaviour
{

void OnTriggerEnter(Collider other)
{
    if (other.CompareTag("Player"))
    {
        if (SceneManager.GetActiveScene().buildIndex == 0)
        {
            SceneManager.LoadScene(1);
        }
        else
        {
            SceneManager.LoadScene(0);
        }
    }
}
}
