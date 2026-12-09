# Señalización, instrucciones y explicación de mecánicas — informe

**Fecha:** 2026-12-09.
**Rama:** `Feature_MasterPlan2D`.
**Punto de recuperación:** tag `recovery/pre-guide-help`.
**Petición:** «la señalización que muestra dónde ir está bugueada y solo se activa en la historia principal; arregla eso, e instrucciones de qué hacer y explicaciones de las mecánicas».

## 1. Qué estaba mal (reproducido)

La flecha guía (`ObjectiveGuide2D` + `StoryObjectives2D.Waypoint`) calculaba la ruta por las cámaras del nivel (`rooms`/`links` del JSON). Recorriendo la historia objetivo por objetivo, con física real, aparecieron estos fallos:

- **Fuera de una cámara, la flecha apuntaba en línea recta al destino final, atravesando roca.** Pasa en los pasos entre cámaras, en los huecos de pared y con el cuerpo justo bajo una línea de suelo. 34 de los 131 enlaces del nivel tienen hueco entre sus cámaras.
- **Las «puertas» eran el borde rectangular de la cámara, no la abertura real.** En una pared compartida larga, la flecha señalaba a la altura del personaje, contra la roca.
- **Las venas de teletransporte no se tenían en cuenta.** La ruta hacia la Aldea por la vena del Acto III oscilaba entre dos cámaras.
- **Las cámaras solapadas confundían la ruta.** En el Derrumbe Cian (ruta de Kael), las etapas están dentro de una sala mayor. Desde el final de la persecución, la flecha mandaba de vuelta al principio.
- **Ruta cerrada por la historia.** Si el único paso al objetivo se abre al llegar, la ruta alternativa elegía otro camino también cerrado (atravesaba la ruta de Cero).
- **Plantado en una puerta, la flecha no tenía dirección y señalaba a la derecha.**
- **Solo existía la historia.** Las marcas del mapa (ya existían, hasta 12) no guiaban a ningún sitio, y con el mando no se podían poner.
- **Faltaba explicar el juego.** Solo había avisos sueltos de controles. No había un sitio donde consultar qué hacer ni cómo funcionan los poderes, las barreras, los santuarios, el mutágeno o el mapa.

### Medición en Unity

Prueba `Guide_RouteReachesEveryObjectiveThroughOpenings`: un caminante recorre los 47 objetivos desde el anterior, con la física del nivel, comparando la regla anterior con la nueva en los mismos puntos.

| | Regla anterior | Ahora |
|---|---|---|
| La flecha apunta a roca (1,5–2,5 u delante) | 67 de 292 puntos | 49 |
| Apunta en línea recta a un destino a varias cámaras | 29 | 12 |
| Objetivos alcanzables siguiendo la flecha | — (la anterior no llegaba en 4 tramos, medido fuera de Unity) | 47 / 47 |
| Puertas señaladas dentro de roca | — | 0 |

Los 49 casos restantes son, en su mayoría, relieve dentro de una misma cámara (un saliente entre el personaje y la puerta). Hacerlo perfecto exigiría un mapa de navegación por plataformas, que no existe en el proyecto.

## 2. Qué se hizo

### Flecha guía (`Scripts/Narrative/StoryObjectives2D.cs`)

**Cámara actual.** Se determina en este orden:
1. **La cámara anterior, mientras sigas dentro.** Al cruzar un paso, sigue siéndolo hasta que entras en la siguiente.
2. **Si estás en varias cámaras a la vez:** la que tiene la ruta más corta. Una sala que engloba otras cámaras cede ante la cámara interior.
3. **Si no estás en ninguna:** la más cercana (`RoomNear`).

**La puerta (`Doorway`).** Es la vena que lleva a la siguiente cámara, si la hay. Si no, es el punto libre de roca más cercano de la franja que une las dos cámaras: su borde común o el hueco de pared entre ellas.

**Rutas cerradas por la historia.** Se pueden cruzar con un coste alto: gana el camino con menos pasos cerrados.

**Plantado en la puerta.** La flecha mira a la puerta siguiente. Si la siguiente cámara envuelve a la actual, apunta directamente al paso siguiente. Dentro de un pozo entre dos cámaras, apunta hacia el interior de la siguiente.

### La guía, más allá de la historia

- **Dos flechas** (`ObjectiveGuide2D`):
  - **Dorada:** el objetivo de la historia, como antes.
  - **Cian:** la marca del mapa que sigues.
  - Cada una tiene su columna de luz en el destino y las mismas reglas de aparición, y Opciones · «Flecha al objetivo» las controla igual.
  - Al llegar a la marca, la flecha cian se apaga con un aviso y la marca sigue en el mapa.
- **Mapa** (`AbyssMapScreen`, `MapSystem2D`):
  - Un clic pone una marca y la flecha cian te guía hasta ella; las demás marcas quedan como recordatorios.
  - Un clic sobre una marca la sigue o deja de seguirla.
  - Junto a un santuario o un lugar conocido, la marca se coloca encima.
  - **Mando:** retícula en el centro de la vista. A marca o sigue, X quita, Y borra todas.
  - La leyenda cambia según uses ratón o mando, y la marca seguida se dibuja en cian.
- **HUD:** bajo el objetivo, «Sigues tu marca del mapa (flecha cian) · al oeste» (dirección en palabras).
- **Guardado:** la marca seguida es una marca normal con `type = 1`. No cambia el formato.

### Instrucciones y mecánicas

**Pausa · «GUÍA»** (`AbyssGuidePanel`, nuevo): 10 temas con navegación por teclado, ratón y mando. Esc o B vuelven a la columna de la pausa en vez de cerrarla; lo mismo ocurre ahora en Opciones.

| Tema | Contenido |
|---|---|
| **QUÉ HACER AHORA** | El objetivo actual y en qué dirección está, la marca seguida y qué hacer si te pierdes |
| **CONTROLES** | Teclado y ratón frente a mando, sacado del Input Actions real del proyecto |
| **MOVIMIENTO** | Salto variable, impulso, doble y triple salto (solo si están despiertos), corrientes, plataformas que se desmoronan, venas |
| **COMBATE Y DEFENSA** | Golpe dirigido, guardia y parry de Kael, esquiva y esquiva precisa de Cero, vida y energía, avisos de los enemigos, ventanas de los jefes, nódulos |
| **CERO Y KAEL** | El cambio, vida y energía propias, cómo ayuda el compañero, el compañero de rodillas, la orden «espera aquí» / «sígueme» |
| **PODERES** | Los seis, con coste y efecto. Los que no has despertado solo aparecen como «aún no despertado» |
| **SINCRONÍA Y BARRERAS** | Qué abre cada tipo de barrera |
| **SANTUARIOS Y PULSOS** | Santuarios, pulsos de control, vínculo infeccioso y qué ocurre al caer |
| **MUTÁGENO Y HALLAZGOS** | Árboles de mejora, fragmentos vitales y de energía, memoria y núcleos, secretos |
| **MAPA Y FLECHAS** | Uso del mapa y de las dos flechas, y las opciones relacionadas |

Cada afirmación del texto se comprobó en el código antes de escribirla. Por ejemplo:
- la Barrera anula el daño enemigo (`IsWardActive` → 0);
- el mutágeno sale de cristales y jefes, no de los enemigos comunes;
- la caída a un pozo devuelve a terreno firme con daño.

**Consejos de primera vez** (`GuideTips2D`, nuevo). Nueve avisos «CONSEJO», cada uno una sola vez por partida:
- la Guía de la pausa;
- la flecha si te pierdes;
- el primer pulso de control;
- el cambio de protagonista;
- el primer mutágeno;
- el primer santuario;
- un segundo poder;
- el compañero de rodillas;
- las marcas del mapa.

Nunca salen sobre otro mensaje, una escena, un diálogo, un jefe o la pausa, y dejan 20 s entre uno y otro. Se guardan en un campo nuevo, `GameSaveData.tipsSeen`, y no en las banderas de la historia. Los guardados antiguos lo reciben vacío al cargar, sin cambiar de versión.

## 3. Qué se respetó

- No cambia ningún objetivo, texto de la historia, mapa, cámara, enlace, nivel ni balance.
- Sin cambios en el arte, la música, los enemigos, los jefes ni el compañero.
- Las opciones «Flecha al objetivo» y «Señales del mapa» funcionan igual. Con las señales ocultas no se pueden poner marcas, como antes.
- Las APIs que usan otras pruebas se conservan: `RoomAt`, `NextRoom`, `Waypoint(objective)` y `ArrowAlpha` / `CurrentWaypoint` / `BeaconAlpha`.

## 4. Validación

Unity 6000.5.5f1 en modo batch.

**Pruebas nuevas: `InnerAbyssGuideHelpTests`** (4):
- **La ruta a los 47 objetivos:** tabla anterior.
- **La flecha cian:**
  - sigue una marca lejana por la ruta y no en línea recta;
  - convive con la dorada y aparece en el HUD;
  - un clic sobre la marca la sigue o la deja;
  - con el mando, A pone una marca bajo la retícula y X la quita;
  - al llegar se apaga y la marca se queda.
- **La Guía de la pausa:**
  - ningún tema se sale de su caja y el tamaño de letra es al menos 16,5;
  - los poderes dormidos no se explican;
  - la cruceta cambia de tema;
  - B vuelve a la pausa y otra vez B la cierra.
- **Los consejos:**
  - aparecen una vez;
  - no tocan las banderas de la historia;
  - se guardan con la partida;
  - un guardado antiguo sin el campo carga bien.

**Regresión de las áreas tocadas:** 46 de 46 pasan.

| Área | Pruebas |
|---|---|
| Guía, mapa y marcas | las 4 nuevas, `Guide_FollowsTheStory…`, `Map_*`, `Act1Map_*`, `Act3_Polish_*` |
| Pausa con B | `Delivery_*`, `Act1_SmokeSuite`, `Act1_EnemiesWorldAndMenus` |
| Guardado y su formato | `InnerAbyssCoreTests` completa, `Act1_SwordShortcuts…`, `Act2_TwinSphincter…` |
| Finales | `Act4_Ending*` |
| Aldea | `Village_*` |
| Compañero | `CompanionAI_JK_*` |
| Música | `Music_*` |
| Menú principal | `InnerAbyssMainMenuCavernTests` |

Tras el último ajuste (el velo de la Guía), las 4 pruebas nuevas pasan otra vez: 4 de 4. No se ejecutó la suite completa.

**Capturas:** `09_docs/review_captures/guia_ayuda_2026-12-09/`
- las dos flechas en la Aldea;
- el mapa con la marca seguida;
- el mapa con la retícula del mando;
- la Guía: qué hacer, controles, poderes y barreras;
- un consejo.

### Sin validar

- Una partida humana: si la flecha «se siente» bien en todos los tramos, sobre todo en las persecuciones del Acto IV, donde las cámaras se solapan.
- El mando físico.
- Si nueve consejos son demasiados o pocos.

## 5. Archivos

### Modificados

- `Scripts/Narrative/StoryObjectives2D.cs`
- `Scripts/Level/MapSystem2D.cs`
- `Scripts/UI/Abyss/AbyssMapScreen.cs`
- `Scripts/UI/Abyss/AbyssHud.cs`
- `Scripts/UI/Abyss/AbyssPauseMenu.cs`
- `Scripts/Core/GameSaveData.cs`
- `Scripts/Gameplay/GameplayDirector2D.cs`: una línea, que crea los consejos.

### Nuevos (cada uno con su `.meta`)

- `Scripts/UI/Abyss/AbyssGuidePanel.cs`
- `Scripts/Gameplay/GuideTips2D.cs`
- `Editor/Tests/InnerAbyssGuideHelpTests.cs`
- este informe
- las capturas

## 6. Pendiente y mejoras posibles

- **Navegación por plataformas real:** un grafo de saltos para que la flecha nunca apunte a un saliente. Es más trabajo y más riesgo.
- **Datos de cámaras del Derrumbe Cian:** los rectángulos se solapan, y la guía los resuelve con reglas de continuidad. Separar esos rectángulos en el JSON lo dejaría limpio, pero también cambiaría el dibujo del mapa, así que no se ha tocado.
- **Opción para desactivar los consejos:** no existe. Hoy cada uno sale una sola vez por partida.
