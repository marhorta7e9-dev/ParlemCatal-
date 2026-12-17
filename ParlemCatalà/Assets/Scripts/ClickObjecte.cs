
using UnityEngine;

public class ClickObjecte : MonoBehaviour
{
    public ObjecteCuina objecte;
    public GestorOrdres gestor;

    void OnMouseDown()
    {
        gestor.SeleccionarObjecte(objecte.tipusObjecte);
    }
}
