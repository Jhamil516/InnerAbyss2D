# Menú principal «Ante la cavidad» — informe de implementación

**Fecha:** 2026-12-09.
**Rama:** `Feature_MasterPlan2D`.
**Punto de recuperación:** tag `recovery/pre-cavern-menu`.
**Referencia:**
- Maqueta de Codex `09_docs/UI_Character_Poses_2026-12-09/Concepts/05_Ante_La_Cavidad.png`.
- Informe de Codex `Reports/Cavern_Reference_Variant.md`.

## Qué se hizo

El menú real del juego (`SC_MainMenu` → `MainMenuController` → `AbyssMainMenu`) se construye ahora con la composición de la maqueta.

### La escena

- Es una sola lámina de 1920 × 1080: cavidad, luz, esporas, gotas y pareja.
- Se escala de forma uniforme hasta cubrir la pantalla, sin estirarse.
- Así la pareja siempre pisa su saliente, también en 16:10.
- Hay un paralaje muy leve con el ratón y una deriva lenta de toda la lámina. La pareja no se desliza sobre el suelo.

### La pareja

- Cero y Kael aparecen de espaldas con la misma escala y posición que en la maqueta: 313 × 320 px, apoyados en y = 923.
- La integran con el fondo:
  - una luz cian difusa detrás;
  - una sombra de contacto en los pies;
  - un ligero oscurecimiento frío para que no parezca una pegatina;
  - una respiración casi imperceptible.

### Interfaz

- **Título:** «INNER ABYSS» en Cinzel, arriba a la izquierda, con la línea orgánica y el punto bioluminiscente de la maqueta.
- **Última partida:** arriba a la derecha.
  - Con partida guardada: «RANURA 01 · ACTO II · 02:14» y «MUTÁGENO 08», leídos del guardado real.
  - Sin partida: «SIN PARTIDA GUARDADA · COMIENZA UNA NUEVA PARTIDA».
- **Seis acciones** en columna a la derecha, con su texto exacto.
- **Foco:**
  - una membrana carmesí con punta orgánica, venas tenues y un punto cian que late;
  - entra suave con el foco;
  - el texto enfocado se aclara, crece un poco y se desplaza 4 px.
  - Las acciones sin foco llevan una línea fina con un nódulo.
  - «CONTINUAR» sin partida aparece apagado y nunca recibe el foco, ni con el mando ni pasando el ratón por encima.
- **Finales vistos:** abajo a la derecha, «FINALES VISTOS n / 2», y debajo los nombres de los ya vistos.
- **Velo y viñeta:** un velo oscuro bajo la columna del menú y la viñeta común mantienen la lectura.
- **Con un panel abierto** (opciones, créditos, ranuras):
  - el título y los textos de las esquinas se ocultan, para no cruzarse con el título del panel;
  - la columna queda al 12 %.

## Qué se respetó

- **Mismo código:** sigue siendo `AbyssMainMenu`, creado por el mismo `MainMenuController`. La escena `SC_MainMenu` no se tocó.
- **Acciones y nombres:**
  - Las seis acciones, sus funciones y los nombres de los botones no cambian; las pruebas existentes los buscan por nombre.
  - Continuar carga la partida más reciente.
  - Nueva y Cargar abren el selector de ranuras.
  - Opciones y Créditos abren sus paneles.
  - Salir.
- **Navegación:**
  - Teclado, ratón y mando usan el mismo `EventSystem` y la misma navegación automática.
  - Esc o B cierran los paneles, como antes.
- **Datos reales:**
  - La partida más reciente se lee con `LatestSlot`.
  - Los finales se leen del perfil global `EndingsProfile` (sin cambios).
- **«PROBAR UN ACTO»:**
  - Solo aparece en el Editor, en builds de desarrollo o con `-innerabyss-actselect`.
  - Se movió a la esquina inferior izquierda.
  - El build de entrega no lo muestra.
- **Sin cambios en:**
  - los paneles de opciones, créditos y ranuras;
  - la música del menú;
  - el fundido de entrada;
  - el selector de actos;
  - `AbyssTheme`.
- **Es reversible:**
  - Los sprites anteriores (`menu_bg`, `menu_far`, `menu_heroes`, `menu_logo`) siguen en `Resources/UI/Abyss`.
  - Volver al menú anterior es revertir un solo archivo (`AbyssMainMenu.cs`) o el commit.

## Qué queda provisional

- **La pareja:**
  - Es la ilustración conceptual de Codex (`Pose_05_Pair_Rear_Concept.png`): dos figuras en una sola capa, no poses del rig.
  - Se limpió el halo de color: corte de alfa como en la maqueta, más una erosión de 1 px y un suavizado de 0,7 px.
  - Falta cotejar las espadas hermanas y los detalles anatómicos con las fuentes canónicas antes de considerarla arte final.
- **El fondo:**
  - Es la ilustración nueva de Codex a 1672 × 941, ampliada a 1920 × 1080 (factor 1,15; la proporción coincide en un 0,05 %).
  - En pantallas de 1440p o 4K se notará algo blando; para arte final hace falta una versión de al menos 2560 × 1440.
- **Tiempo de juego:**
  - Se muestra como horas:minutos (02:14 = 2 h 14 min), igual que en la maqueta.
  - El panel de ranuras sigue diciendo «134 min de viaje»; habría que unificar ambos formatos.
- **Teclado:**
  - En las pruebas automáticas, el teclado virtual no llega a la interfaz sin foco en la Game View (limitación conocida del Editor).
  - El teclado usa la misma acción `Navigate` que el mando, que sí se probó.
  - Falta comprobarlo a mano.

## Qué mejoraría después

1. **Arte final de la pareja:** una pose de espaldas exportada desde el arte canónico, separando a Cero y a Kael en capas para animar capa y cresta con el aire de la cavidad.
2. **Fondo:** un fondo de mayor resolución y, si se quiere más profundidad, separado en 2–3 planos (bóveda, cavidad, saliente) para un paralaje real.
3. **Paneles:** aplicar el mismo lenguaje (membrana de foco, líneas con nódulo) a opciones, créditos y ranuras, que conservan el estilo anterior de marcos y botones en hexágono.
4. **Formato de tiempo:** unificar el tiempo de juego en todo el juego.

## Archivos

### Modificado

- `Assets/_InnerAbyss2D/Scripts/UI/Abyss/AbyssMainMenu.cs`: composición, foco, datos de guardado y finales, escala de la lámina.

### Creados

- `Assets/_InnerAbyss2D/Resources/UI/Abyss/MenuCavern/` (con sus `.meta`). Los sprites de interfaz se dibujan al doble de tamaño para que sigan nítidos a 1080p:
  - `cavern_bg.png`: fondo 1920 × 1080, con el velo izquierdo/derecho de la maqueta; compresión de alta calidad.
  - `cavern_pair.png`: pareja limpia, 625 × 640 (el doble de su tamaño en pantalla); compresión de alta calidad.
  - `focus_membrane.png`: la membrana de foco.
  - `row_line.png`: la línea con nódulo de las acciones sin foco.
  - `title_line.png`: la línea bajo el título.
  - `glow_dot.png`: el punto bioluminiscente.
  - `soft_glow.png`: luces, sombra y esporas.
  - `shade_h.png`: rampa para el velo de la columna.
- `09_docs/menu_cavidad_2026-12-09/build_menu_cavern_assets.py`: genera todo lo anterior a partir de las fuentes de Codex, de forma reproducible.
- `Assets/_InnerAbyss2D/Editor/Tests/InnerAbyssMainMenuCavernTests.cs` (+ `.meta`): 2 pruebas de Play Mode.
- `09_docs/review_captures/menu_cavidad_2026-12-09/`: capturas reales de Game View, renderizadas en Unity.
- Este informe y la entrada en `09_docs/PROGRESO_DESARROLLO.md`.

**No se versiona** la carpeta de Codex `09_docs/UI_Character_Poses_2026-12-09/`: las fuentes quedan donde estaban, sin tocar.

## Validación

Pruebas automáticas en Unity 6000.5.5f1 en modo batch: `InnerAbyssMainMenuCavernTests` (2 pruebas):

| Comprobación | Resultado |
|---|---|
| Seis acciones con su nombre exacto | ✔ |
| Sin partida: Continuar apagado, foco inicial en Nueva partida | ✔ |
| Con partida: foco en Continuar | ✔ |
| Mando: la cruceta arriba/abajo recorre todas las acciones; nunca cae en Continuar apagado; la membrana sigue al foco | ✔ |
| A abre opciones, créditos y ranuras; B los cierra y devuelve el foco a la acción | ✔ |
| Guardado real (ranura 1, acto II, 2 h 14 min, 8 de mutágeno) | «RANURA 01 · ACTO II · 02:14», «MUTÁGENO 08» ✔ |
| Finales: perfil con el final de Cero | «FINALES VISTOS 1 / 2», «LA CREACIÓN» ✔ |
| Sin finales | «FINALES VISTOS 0 / 2» ✔ |
| Ningún texto se corta (`isTextOverflowing` y anchura) a 1920 × 1080, 1280 × 720 y 1920 × 1200 | ✔ |
| Fondo sin deformar: escala uniforme, proporción de la imagen igual a la del rectángulo, cubre todo el lienzo | ✔ (escala 1,025 en 16:9; 1,080 en 16:10) |
| Contraste WCAG de cada acción contra el fondo renderizado, tomando el 90 % más claro detrás de las letras | 11,0:1 a 12,4:1 (mínimo exigido 4,5:1) ✔ |

**Regresión de las pruebas que ya tocaban el menú:** 9/9 pasan.

- `Delivery_MainMenu_GamepadAcceptBackNavigate`
- `Delivery_SaveFlow_NewGameCheckpointSanctuarySwitchContinue`: nueva partida desde el menú, guardado y Continuar.
- `Act1_EnemiesWorldAndMenus`
- `ActSelect_StartsAnyActInTheTestSlot`
- `Music_FollowsActsRoomsPauseDeathVolumeAndMenu`
- `AudioListener_ExactlyOneInMenuAndGameplay`
- `EndingsProfile_IsGlobalAtomicAndSummarised`
- Las 2 pruebas nuevas.

No se ejecutó la suite completa: el cambio solo afecta al menú principal.

### Capturas

En `09_docs/review_captures/menu_cavidad_2026-12-09/`:

- `menu_01_sin_partida_{1920x1080, 1280x720, 1920x1200}`
- `menu_02_con_partida_{…}`
- `menu_03_foco_cargar_partida`, `menu_03_foco_salir`
- `menu_04_opciones`, `menu_05_creditos`, `menu_06_cargar_partida`
- `menu_07_editor_con_probar_un_acto`: la vista del Editor, con el botón de pruebas.

En las demás capturas, el botón de pruebas se oculta para mostrar el menú como lo verá el jugador.

### Sin validar

- Una partida humana con teclado y mando físicos.
- El ratón real (el paso del puntero se probó solo por código).
- Monitores 1440p/4K.
- Un build nuevo con este menú.
