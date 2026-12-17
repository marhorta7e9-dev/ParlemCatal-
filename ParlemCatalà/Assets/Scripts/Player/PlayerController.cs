using UnityEngine;

public class PlayerController : MonoBehaviour
{
    private GameObject productoCercano;
    private GameObject productoEnMano;
    private Transform estanteCercano;
    private Transform puntoColocacionCercano;

    private void Update()
    {
        if (!Input.GetKeyDown(KeyCode.E))
        {
            return;
        }

        if (productoEnMano != null && estanteCercano != null && puntoColocacionCercano != null)
        {
            productoEnMano.transform.SetParent(null);
            productoEnMano.transform.SetPositionAndRotation(
                puntoColocacionCercano.position,
                puntoColocacionCercano.rotation);
            productoEnMano = null;
            Debug.Log("Has colocado el producto en el estante.");
            
        }
        else if (productoEnMano != null && estanteCercano != null)
        {
            Debug.LogWarning("El estante necesita un hijo llamado PuntoColocacion.");
        }
        else if (productoEnMano == null && productoCercano != null)
        {
            productoEnMano = productoCercano;
            productoEnMano.transform.SetParent(transform);
            productoCercano = null;
            Debug.Log("Has recogido el producto.");
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Productos"))
        {
            productoCercano = other.gameObject;
            Debug.Log("El jugador ha tocado el producto.");
        }
        else if (other.CompareTag("Estante"))
        {
            estanteCercano = other.transform;
            puntoColocacionCercano = estanteCercano.Find("PuntoColocacion");
            Debug.Log("El jugador ha tocado el estante.");
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (productoCercano == other.gameObject)
        {
            productoCercano = null;
        }

        if (estanteCercano == other.transform)
        {
            estanteCercano = null;
            puntoColocacionCercano = null;
        }
    }
}
