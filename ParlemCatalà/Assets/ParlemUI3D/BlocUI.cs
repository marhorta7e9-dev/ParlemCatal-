using System;
using UnityEngine;
using UnityEngine.UI;

namespace Parlem.UI3D
{
    // Todas las referencias son internas al prefab de cada nivel.
    public class BlocUI : MonoBehaviour
    {
        [Serializable] public class Panel
        {
            public string id;
            public GameObject root;
            public Button[] buttons;
            public string[] actions;
        }
        public string first;
        public Panel[] panels;
    }
}
