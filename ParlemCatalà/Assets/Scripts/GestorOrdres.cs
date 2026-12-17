
using UnityEngine;
using TMPro;
using System.Collections.Generic;

[System.Serializable]
public class OrdreCuina
{
    public string descripcio;

    public List<TipusObjecte> objectesNecessaris;
}

public class GestorOrdres : MonoBehaviour
{
    [Header("Ordres")]
    public List<OrdreCuina> ordres;

    [Header("UI")]
    public TMP_Text textOrdre;
    public TMP_Text textTemps;

    [Header("Temps")]
    public float tempsTotal = 60f;

    private float tempsRestant;
    private int ordreActual = 0;

    private List<TipusObjecte> objectesSeleccionats =
        new List<TipusObjecte>();

    private bool jocActiu = false;

    void Start()
    {
        tempsRestant = tempsTotal;
        jocActiu = true;

        MostrarOrdre();
    }

    void Update()
    {
        if (!jocActiu) return;

        tempsRestant -= Time.deltaTime;

        textTemps.text = Mathf.Ceil(tempsRestant).ToString();

        if (tempsRestant <= 0)
        {
            Perdre();
        }
    }

    public void SeleccionarObjecte(TipusObjecte tipus)
    {
        if (!jocActiu) return;

        if (objectesSeleccionats.Contains(tipus))
            return;

        OrdreCuina ordre = ordres[ordreActual];

        if (ordre.objectesNecessaris.Contains(tipus))
        {
            objectesSeleccionats.Add(tipus);

            Debug.Log("Objecte correcte: " + tipus);

            if (objectesSeleccionats.Count ==
                ordre.objectesNecessaris.Count)
            {
                SeguentOrdre();
            }
        }
        else
        {
            Debug.Log("Objecte incorrecte!");
        }
    }

    void MostrarOrdre()
    {
        objectesSeleccionats.Clear();

        textOrdre.text = ordres[ordreActual].descripcio;
    }

    void SeguentOrdre()
    {
        ordreActual++;

        if (ordreActual >= ordres.Count)
        {
            Guanyar();
        }
        else
        {
            MostrarOrdre();
        }
    }

    void Guanyar()
    {
        jocActiu = false;
        textOrdre.text = "Recepta completada!";
        Debug.Log("HAS GUANYAT!");
    }

    void Perdre()
    {
        jocActiu = false;
        textOrdre.text = "S'ha acabat el temps!";
        Debug.Log("HAS PERDUT!");
    }
}
