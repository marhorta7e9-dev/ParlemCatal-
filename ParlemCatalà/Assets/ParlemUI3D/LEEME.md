# Parlem Català · Interfaz para Unity 3D

Este paquete genera seis prefabs de Canvas y una escena independiente con 28 pantallas de ejemplo. La interfaz está en catalán. La demo usa una plaza en tercera persona e interiores en primera persona. El objetivo es que puedas revisar la legibilidad, las posiciones y las acciones con objetos 3D antes del merge.

## Instalar y probar

1. Trabaja en tu rama y guarda las escenas abiertas. Elige un formato de instalación.
   - Si descargaste **ParlemUI3D.unitypackage**, abre **Assets > Import Package > Custom Package** y pulsa **Import**.
   - Si descargaste **ParlemUI3D.zip**, descomprímelo fuera de Unity y copia **Assets/ParlemUI3D** dentro de **Assets**.
2. Espera a que termine la compilación. Comprueba que tienes instalado **Unity UI (uGUI)** en Package Manager. El código está pensado para Unity 2022.3 LTS o Unity 6 con el renderizador estándar o URP. Usa el módulo de entrada activo del proyecto y la fuente Nunito incluida.
3. Fuera de Play, selecciona **Tools > Parlem Catala > Crear UI 3D**. Guarda el trabajo pendiente cuando Unity lo solicite. Se abre una escena nueva y se guarda como **Assets/ParlemUI3D/Generat/UI_Mostra3D.unity**. El generador crea los prefabs en **Generat/Prefabs** y los materiales y mallas de prueba en **Generat/Mostra**.
4. Abre Game en 16:9 y pulsa Play. Usa el menú o los accesos de la tabla. Antes de Play, selecciona **MOSTRA_3D** y usa el Inspector para aislar una pantalla. Los textos dinámicos y los datos guardados se rellenan en Play.
5. Para editar el diseño, abre el prefab con doble clic desde Project. Los botones, textos, iconos, campos y paneles tienen componentes uGUI editables. Conserva los nombres de los elementos que actualiza el controlador. Usa Prefab Mode para evitar guardar la visibilidad temporal de la escena. El generador crea una carpeta nueva si ya existe Generat.

Con la escena abierta, **Tools > Parlem Catala > Comprobar escena activa** revisa en la consola los paneles, botones y componentes básicos. Puedes usarlo también después del merge.

La versión anterior está en **Assets/ParlemUI**. La nueva tiene carpeta, namespace, comando y claves de guardado distintos. Usa los prefabs de una sola versión en cada escena. Si la consola muestra errores de compilación en otra carpeta, Unity puede dejar de mostrar los comandos del editor hasta resolverlos.

## Qué colocar en cada escena

| Tecla de demo | Destino de ejemplo | Prefab propio | Contenido |
|---|---|---|---|
| F1 | Menu | UI_Inici | Jugar, continuar, partida nueva y salir |
| F2 | LV_HUB_00 | UI_Poble | Guía, marcador de proximidad, progreso, dictado y color |
| F3 | LV_KIT_01 | UI_Cuina | Selección de receta, instrucciones y valoración |
| F4 | LV_SHOP_02 | UI_Supermercat | Reposición, etiqueta, cliente, escaneo, nombre y precio |
| F5 | LV_SCH_03 | UI_Escola | Ronda, práctica, imágenes, fichas, opciones y clasificación |
| Todas | Una instancia por escena | UI_Comuna | Controlador, diccionario, pausa, opciones, avisos, destinos, comodines y final |

Arrastra a la raíz de la jerarquía el prefab propio y **UI_Comuna** desde Project. Cada escena necesita un único EventSystem activo, una cámara con la etiqueta MainCamera o una referencia asignada y un solo AudioListener. Conserva los scripts, recursos y .meta de la carpeta. Deja **MOSTRA_3D** con su cámara, los modelos y los atajos F1 a F5 en la escena de prueba.

La referencia de Canvas Scaler es 1280 × 720 con Expand. El orden de dibujo de la capa común es 100 y el del nivel es 10. Los objetos del juego se proyectan sobre la pantalla con Camera.WorldToScreenPoint. El decorado del menú se verá a través de UI_Inici y lo proporciona la cámara de vuestra escena.

## Conectar el mundo del equipo

En **UI_Comuna > InterficieParlem** configura los campos del Inspector.

- **Player** apunta al personaje y **Scene Camera** a la cámara de juego. En **Movement Scripts** arrastra los scripts de movimiento y giro que deban suspenderse mientras entra texto o hay un panel abierto. Evita añadir el controlador de UI a la lista. Si el personaje ya tiene un gestor de controles, usa el evento **Input Blocked**.
- **Manage Cursor** gestiona el cursor en exploración y paneles. Desactívalo si otro script controla el cursor. **Freeze During Pause** guarda y restaura Time.timeScale. Desactívalo si el equipo tiene su propio gestor de pausa y usa **Pause Changed**.
- **Scene Names** contiene el menú, el pueblo, la cocina, la tienda y la escuela en ese orden. Sustituye los nombres por los reales y registra las escenas en la lista de compilación. Si una escena no está disponible, se emite **Level Requested** con su nombre.
- **Use Sample Rules** permite probar los retos con los datos incluidos. Para delegar la validación en los minijuegos del equipo, desactívalo en las escenas de destino, escucha **Action Pressed** y actualiza la UI con los métodos públicos. En la escena de muestra las reglas siguen activas.
- **Panel Changed** comunica el identificador de pantalla. **Word Found** comunica el índice de una palabra nueva. Si tenéis un sistema de guardado propio, coordinadlo con **Learn** y **MarkCompleted**. La muestra y las escenas reales usan claves distintas de PlayerPrefs.

### Objetos de la escena

Añade un Collider y **ObjecteUI** al objeto o a un padre del Collider. Coloca el punto de anclaje en Anchor o ajusta Offset en coordenadas locales. Range está en metros sobre el plano horizontal. La interacción con el ratón usa un raycast de la cámara y respeta los elementos de UI.

| Campo Action | Uso |
|---|---|
| word | Dictado por proximidad. Usa Word para asignar el mismo índice a todas las copias del objeto. |
| guia | Guía de la plaza |
| receptes, reposicio, aula | Puertas de los tres edificios |
| estri0, estri1, estri2, estri3, estri4 | Plato, tomate, cuchillo, cuchara y pan |
| prestatge0, prestatge1, prestatge2 | Fruta, panadería y lácteos |
| scan | Escanear el producto de la caja |

Para el cambio de color, parte de los materiales originales y asigna un material gris a **Grey**. **Parts** acepta una lista de renderizadores o usa los renderizadores hijos si está vacía. **On Restored** permite añadir partículas o una animación. Si aparecen objetos después de cargar la escena, llama a **RefreshObjects()**.

El catálogo de muestra usa estos índices en Contingut.json.

| 0 | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | 11 |
|---|---|---|---|---|---|---|---|---|---|---|---|
| llet | fanal | plat | taula | llit | arbre | banc | tomàquet | ganivet | poma | pa | cadira |

### Métodos y acciones para programadores

- **Show(id)** cambia el panel base del nivel. **Open(id)** abre una ventana común y **Back()** restaura el estado anterior.
- **SetText(clave, texto)** actualiza el panel activo. Por ejemplo, **SetText("order", "Talla el tomàquet.")** o **SetText("step", "Pas 3 de 4")**.
- **Feedback(texto, acierto)** reproduce un sonido y cambia el mensaje del panel activo donde existe el campo feedback.
- **Learn(índice)** registra una sola vez la palabra y restaura las instancias asociadas. **MarkCompleted(0)** registra la cocina, **MarkCompleted(1)** la tienda y **MarkCompleted(2)** la escuela.
- **Act(acción)** recibe las pulsaciones de botones y atajos. **Use(objeto)** procesa un ObjecteUI del mundo. En las escenas del equipo los scripts pueden invocarlos desde eventos.
- **BlocUI > Panels** contiene los identificadores, las referencias a los botones y las acciones. Consulta **Editor/Pantalles.json** para ver el diseño completo. Si añades botones a mano, añade también la acción en el mismo índice de Actions o conecta el On Click directamente.
- Las preguntas de la muestra se definen en **Contingut.json**. La pantalla de fichas está diseñada para cinco palabras, y las de texto e imágenes para cuatro opciones. La demo contiene 20 preguntas de prueba. Para el banco de 100 del LDD se necesitarán fichas de longitud variable y revisar las respuestas aceptadas.

## Prueba de aceptación

1. En la plaza, muévete con WASD. Mantén el botón derecho y arrastra para girar. Pulsa E junto al banco. Prueba un error y después escribe **banc**. Las dos copias recuperan el color. Tab abre el diccionario y cada palabra conocida permite repetir su audio. Busca también **fanal** y **arbre**.
2. Desde el mapa de la esquina superior derecha entra en la cocina. En la primera receta pulsa tomate, cuchillo, tomate y plato. En la segunda pulsa pan, tomate, pan y plato. Prueba también una selección equivocada.
3. En el supermercado elige **Fruita**, **Fleca** y **Làctics** según el producto. Escanea cada pedido. Introduce **pa** con **1,20** y después **llet** con **1,50**. Un error debe conservar el pedido.
4. En la escuela hay diez preguntas por ronda. Confirma la respuesta y revisa la corrección. Esc congela el reloj. Cada tres aciertos consecutivos se obtiene un comodín. Se puede descartar una opción, usar 50/50, duplicar los puntos o cambiar de pregunta. Las dos primeras ayudas se aplican solo a preguntas con opciones. La práctica funciona sin tiempo ni clasificación.
5. La victoria de la demostración requiere las tres actividades, el primer puesto escolar y las doce palabras. Vuelve a la plaza para ver el final. Comprueba que Continuar conserva el último punto estable, los resultados y las palabras. Nova partida pide confirmación y mantiene los ajustes.

## Git

Incluye en el commit la carpeta Assets/ParlemUI3D, la escena y los prefabs generados y todos los .meta que cree Unity. Evita subir Library, Temp, Logs y UserSettings. Tras el merge, abre los prefabs ya generados para conservar las referencias de tu rama.

## Alcance

La escena usa geometría 3D de prueba, sin físicas de locomoción ni navegación de NPC. El equipo conserva sus propios modelos, controladores, datos lingüísticos y reglas definitivas. Los bots, los precios, los tiempos y la dificultad sirven para probar el HUD. La demostración web tiene un selector externo de pantallas, una opción para ocultar el mundo y un botón para descargar el ZIP. No usa el guardado de Unity.

Se ha comprobado el flujo de la versión web, la sintaxis de los scripts y la estructura de los paquetes. El generador y Play Mode siguen pendientes de validación en vuestra instalación de Unity. La fuente Nunito incluye su licencia en Tipus/OFL.txt. Las voces provisionales están sintetizadas en catalán con eSpeak NG. La música y los efectos de la muestra son originales.
