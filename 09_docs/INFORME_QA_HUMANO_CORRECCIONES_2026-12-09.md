# INNER ABYSS — Correcciones tras las pruebas humanas (2026-12-09)

Encargo «Corrección urgente de errores y mejoras de orientación», tras la partida del usuario y de tres compañeros de clase (valoraciones de 3 a 4 sobre 5). La entrega es el lunes 14 de diciembre de 2026.

- **Rama:** `Feature_MasterPlan2D`.
- **HEAD real al empezar:** `c834790`, un commit de documentación sobre el `1e6c35f` que se había informado.
- **Punto de recuperación:** etiqueta `recovery/pre-qa-humano`, en `c834790`.
- **Push:** ninguno.

**Cómo leer este informe:**
- **Comprobado:** reproducido o medido en Play Mode por un test automático, a través del mando virtual (la misma vía de entrada que un jugador) siempre que se afirma que algo se alcanza.
- **Hipótesis:** deducido del código, sin reproducir.
- **Verificado:** el test de la corrección pasa.

Ninguna corrección se ha probado todavía en una partida humana.

---

## 1. Problemas reportados

| # | Problema (usuario y compañeros) | Prioridad |
|---|---|---|
| 1 | Tras morir contra la Madre de las Esporas apareces fuera de la arena y no puedes volver a entrar | P0 |
| 2 | El Guardián del Umbral golpea con la barrera de entrada sin abrir | P0 |
| 3 | Acto III: no se alcanza el objetivo «Sube con el triple salto y libera el sello alto» | P0 |
| 4 | La flecha guía a veces apunta mal | Alta |
| 5 | El cambio entre Cero y Kael es confuso, sobre todo cuando uno está incapacitado | Alta |
| 6 | El juego no explica adónde ir, qué hacer ni cuándo usar cada habilidad; los controles no se entienden | Alta |
| 7 | El mapa es difícil de leer y el zoom máximo se queda corto | Media |
| 8 | No se entiende bien la relación entre Cero y Kael | Revisión |
| 9 | La dificultad se percibe distinta según el jugador; «le falta una música estilo Silent Hill» | Solo registro |

## 2. Problemas reproducidos

| # | Estado | Evidencia |
|---|---|---|
| 1 Madre | **Comprobado** | El test entra caminando, muere y pulsa el botón de la pantalla de muerte. Resultado: Cero reaparece en el pulso previo (x 256,6), pero la Madre está en `Intro`, la arena **sellada**, el combate activo y Kael **dentro** del trono (x 265,3). Es justo lo que vio el usuario. |
| 2 Guardián | **Hipótesis**, después verificada | El código es el mismo que el de la Madre y su pulso de control (x 518) está a 2,4 u de la arena (x 520,4). No ejecuté el test antes de corregirlo, así que el fallo original no está reproducido. Después de la corrección, el test confirma el comportamiento pedido. |
| 3 Sello alto | **Comprobado** | Se sube caminando y saltando desde el pasillo del Archivo (39,8): membrana de 39,8, membrana de 43,8, nódulo de 46,0. Desde ese nódulo, el triple salto en vertical **choca con la cabeza** contra la cornisa (la velocidad cae de golpe a 50,4). Solo se llega saliendo por el borde derecho del nódulo y volviendo en el aire hacia la izquierda, una maniobra nada evidente. Es decir, no era físicamente imposible, pero sí muy poco intuitivo. |
| 4 Flecha | **No reproducido** con un caso concreto | El informe no indica sala ni objetivo. El sistema se rehízo el 09/12 (`1e6c35f`), con estas medidas: 47 de 47 objetivos alcanzables, 0 puertas en roca, la flecha apunta a roca 49 veces (antes 67) y en línea recta 12 (antes 29). Ver §9. |
| 5 Tab | **Comprobado** (aviso mudo); **hipótesis** (bloqueo permanente) | Tab rechazado no daba ninguna señal. Además, `RecoverCompanion` guardaba el estado de «cambio permitido» al caer el compañero y lo restauraba al levantarse. Si eso coincidía con el bloqueo de una escena, podía dejar Tab desactivado para siempre. Esto último es deducción del código, sin reproducir. |
| 6 Orientación | Revisión del diseño | Había objetivo y flecha, pero ninguna pista progresiva ni explicación de los pasos cerrados. |
| 7 Mapa | **Comprobado** | Zoom máximo 4×. Los nombres ya no se solapaban (test previo), pero solo se veían de cerca. |

## 3. Causas identificadas

1. **Madre y Guardián.** `CharacterMotor2D.TryWarpTo` mueve el `Rigidbody2D`, pero el `transform` no lo sigue hasta el siguiente paso de física.
   - En ese fotograma, `BossEncounter2D.Update` todavía veía al protagonista dentro de la arena y reactivaba el combate.
   - El jefe sellaba la entrada y metía dentro al compañero (`KeepCompanionInside`).
   - Un combate sellado se mantiene activo «esté donde esté el jugador», así que quedabas fuera, sin poder entrar, con el combate en marcha y sus ataques alcanzándote a través de la barrera.
2. **Sello alto.** La cornisa del sello (x 484–490, cara inferior a 51,8) era **sólida**. Estaba justo encima del único nódulo de acceso (487–490 a 46,0) y lo tapaba entero.
3. **Tab.**
   - El rechazo era silencioso.
   - El estado de «cambio permitido» se guardaba y restauraba en dos sitios a la vez (la recuperación del compañero y los bloqueos de escena).
   - El compañero caía de rodillas en cualquier combate. El usuario prefiere que eso pase solo contra jefes.
4. **Orientación.** El objetivo se mostraba en una sola línea, sin dónde, sin qué habilidad pide y sin explicar los pasos cerrados por la historia. La flecha sigue la ruta incluso a través de un paso cerrado (es intencionado: suele ser donde ocurre la historia), pero nada lo explicaba.
5. **Mapa.** Zoom máximo de 4×, y no había forma de volver a centrar la vista en ti o en el objetivo.

## 4. Correcciones

- **A · Reintento de los jefes** (`BossEncounter2D`):
  - La activación usa la posición del cuerpo físico, no la del `transform`.
  - Durante 0,6 s tras reaparecer no se activa ningún combate.
  - Si el protagonista activo queda fuera de una arena sellada por su propio jefe (Madre o Guardián) más de 0,5 s, el combate se libera y se reinicia (contador `StrandedReleases`).
  - Victoria, recompensas y patrones de los jefes sin cambios.
- **B · Guardián.** Lo cubre la misma corrección. Fuera de la arena y sin combate iniciado, no despierta ni golpea. Tras vencerlo se abren la arena y la puerta de los Registros.
- **C · Sello alto.** La cornisa pasa a ser un nódulo **de un solo sentido** (se atraviesa saltando desde abajo), cambiado en el JSON del nivel y en `author_act3_zone_d.py`.
  - La altura no cambia: sigue haciendo falta el triple salto (46,0 + 2 × 2,6 = 51,2 < 52,6).
  - No hay teletransporte ni salto de salas.
- **D · Flecha.** Ahora la ayuda **dice qué falta** cuando el camino depende de un paso cerrado («Camino cerrado: …», con el texto de la propia puerta o barrera; si no tiene, una explicación genérica). Nuevas funciones `StoryObjectives2D.RouteRooms`, `LockReason`, `AbilityOf` y `Explain`, que reutilizan las salas y conexiones del nivel.
- **E · Orientación progresiva:**
  - **Nivel 1:** la línea de objetivo que ya existía.
  - **Nivel 2:** tras 120 s de juego libre con el mismo objetivo, una «PISTA» de paso que no detiene el juego: dónde, hacia dónde, qué habilidad hace falta y qué cierra el camino. Se repite cada 180 s.
  - **Nivel 3:** en Pausa · GUÍA · «Qué hacer ahora», además, la ruta por cámaras.
  - Las cámaras no visitadas se muestran como «una cámara sin explorar», así que no se revelan secretos.
  - Consejos de tutorial nuevos, en el momento en que importan:
    - **Moverse y saltar:** es el primero de una partida nueva.
    - **Atacar, bloquear y esquivar:** al tener el primer enemigo cerca.
    - **Curarse:** con poca vida.
  - El consejo de Tab explica qué aporta cada protagonista.
- **E · Cambio con Tab:**
  - Un Tab rechazado explica por qué («Kael está incapacitado: se levantará cuando termine el combate contra el jefe», o tras la decisión D2: «cada uno sigue su propio camino»). Además, la insignia de Tab tiembla.
  - Un cambio aceptado dice a quién controlas.
  - El retrato del compañero pone «COMPAÑERO», o «INCAPACITADO» si ha caído.
  - `RecoverCompanion` ya no toca el estado de «cambio permitido».
- **F · Regla de incapacitación** (`CompanionGrit2D`): **fuera de los jefes**, el compañero recibe cada golpe en su propia vida, pero uno mortal lo deja con 1 punto. **Contra un jefe** puede caer de rodillas: no lucha ni se puede elegir, y se levanta al terminar el combate (regla anterior). El protagonista activo no cambia: si cae, es la derrota de siempre.
- **G · Mapa:**
  - Zoom máximo de 4× a 7×.
  - C o L3 centran la vista en ti; O o R3 en el objetivo (o en tu marca, si no hay objetivo).
  - Leyenda actualizada.
  - Los nombres de región y de cámara siguen sin solaparse y aparecen según el zoom.
- **Test runner:** el ejecutor por marcador del Editor acepta un filtro de tests.

**Sin cambios, como se pidió:** vida, daño, patrones y anticipaciones de los jefes, enemigos, banda sonora y diálogos.

## 5. Archivos modificados

- **Código:**
  - `Scripts/Boss/BossEncounter2D.cs`
  - `Scripts/Characters/CharacterSwitcher2D.cs`
  - `Scripts/Gameplay/Act1GameFlow2D.cs`
  - `Scripts/Gameplay/CompanionGrit2D.cs` (nuevo, con su `.meta`)
  - `Scripts/Gameplay/GameplayDirector2D.cs` (una línea)
  - `Scripts/Gameplay/GuideTips2D.cs`
  - `Scripts/Narrative/StoryObjectives2D.cs`
  - `Scripts/UI/Abyss/AbyssGuidePanel.cs`
  - `Scripts/UI/Abyss/AbyssHud.cs`
  - `Scripts/UI/Abyss/AbyssMapScreen.cs`
- **Datos:**
  - `Resources/Levels/SC_Act1_Prototype.json` (una cornisa de C18)
  - `.claude/skills/level-authoring/tools/author_act3_zone_d.py`
- **Herramientas:** `Editor/Tools/InnerAbyssTestRunner.cs`
- **Tests:**
  - `Editor/Tests/InnerAbyssQaHumanTests.cs` (nuevo: 7 tests)
  - `InnerAbyssAct1SmokeTests.cs`, `InnerAbyssCompanionAITests.cs` (D y JK), `InnerAbyssBugfixTests.cs` (paso del compañero caído) y `InnerAbyssPlaytestFixesTests.cs` (arrastre del mapa)

Estos tests cambian porque cambió la regla decidida por el usuario, o porque su condición previa era casual (ver §7). No se han tocado para forzar que pasen.

## 6. Pruebas ejecutadas

Todas en Unity 6000.5.5f1 en batchmode, con el Editor cerrado, y el manifest y el lock restaurados sin cambios en cada ejecución.

| Test | Qué hace | Resultado |
|---|---|---|
| `Qa_Mother_DieRetryReenterAndWin` | Tres muertes y reintentos, el 2.º con Kael activo y Cero caído, el 3.º en fase II con nube tóxica. Vuelve a entrar caminando cada vez y luego la vence, se abre la puerta y camina hasta D04. | ✅ |
| `Qa_Guardian_OnlyFightsInsideItsArena` | En la entrada, 3 s sin daño. Dentro, se sella. Tras morir: dormido, abierto, sin daño. Entra de nuevo. Protagonista fuera de la arena sellada → combate liberado. Victoria → arena y puerta abiertas. | ✅ |
| `Qa_Act3_HighSealReachableByJumping` | Sube desde el pasillo del Archivo con el mando virtual, triple salto vertical, de pie en la cornisa, libera el sello con B (Interactuar). Con la geometría original **falla** en el salto vertical. | ✅ (corregido) |
| `Qa_Orientation_ExplainHintsAndGuide` | Explicación del objetivo, «Camino cerrado» detrás del Guardián, cámaras sin explorar sin nombre, el objetivo siguiente tras completar uno, la PISTA del nivel 2 y la ruta en la GUÍA. | ✅ |
| `Qa_Tutorial_NewGameExplainsControlsFirst` | Una partida nueva explica primero cómo moverse, sin detener el juego. | ✅ |
| `Qa_Switch_FeedbackAndKneelingOnlyInBossFights` | Compañero herido que se queda en 1 fuera de los jefes; RB cambia y lo dice; contra la Madre cae y Tab lo rechaza con su explicación; el reintento lo levanta; guardado con la vida de cada uno. | ✅ |
| `Qa_Map_ZoomLabelsAndCentering` | Actos II y III con zoom mínimo, intermedio, 4× (el máximo anterior) y 7×: 0 solapamientos de nombres. Centrar en el objetivo y volver. | ✅ |

**Regresión dirigida:**
- Tras A–C, 9 de 9: zona D del Acto II, Umbral y Guardián del Acto III, jefes y bugfix.
- Tras D–G: guía y ayuda, compañero, mapa, núcleo, Acto I, entrada y Sincronía. Resultado en §7.

**Regresión amplia** (toda la suite EditMode salvo las métricas de IA de jefes y enemigos, que son mediciones largas; 133 tests con gráficos y capturas; 2 h 11 min): **129 de 133 pasan**. Los 4 fallos se explican en §7.

## 7. Resultados

- Los 7 tests QA pasan.
- **Tests adaptados a la regla nueva** (no a conveniencia):
  - `Act1_SmokeSuite` y `CompanionAI_D` / `JK` daban por hecho que el compañero se arrodilla en cualquier combate. Ahora comprueban la regla nueva y, «como en un combate contra un jefe» (interruptor de test `CompanionGrit2D.TreatAsBossFight`), que sigue arrodillándose, se levanta y Tab lo rechaza.
  - `Map_ZoomStops…`: su comprobación del arrastre a 3× pasaba por casualidad. Al principio del Acto I, lo explorado (380 de ancho) cabe entero en la vista y no hay nada que arrastrar; lo que veía «moverse» era un desplazamiento antiguo al ajustarse. Ejecuté el test con el código anterior y con registros para comprobarlo. Ahora arrastra a 7×, donde sí hay recorrido.
- **Fallos ya conocidos antes de este encargo:**
  - `Synchrony_JointWave_DoubleMechanism_Recharge`, «and staggers them».
  - Pruebas del compañero contra voladores (`CompanionAI_EF`), que fallan de forma intermitente en ejecuciones largas: falló una vez en la regresión de D–G y pasó al repetirla.

- **Fallos de la regresión amplia y qué se hizo con cada uno:**
  - `Bugfix_DoorsBoundsDeathAndBossAim`, «the downed companion is locked»: mismo caso que el Smoke y CompanionAI. Daba por hecho que un golpe letal tumba al compañero en cualquier sitio; con la regla nueva se queda en 1. Ese paso se ejecuta ahora «como en un combate contra un jefe»; el resto del test (puertas, límites del mundo, muerte del activo, puntería del jefe) no cambia. **Pasa** al repetirlo.
  - `Act2_SporeMother_ArticulatedRig`, «gradually, not a swap» (0,97 frente a < 0,95): mide el fundido de fase tras esperas fijas; con capturas a 1080p los fotogramas son más lentos. **Pasa** al repetirlo.
  - `Act2Enemies_ArticulatedRigs`, «the impact flashes at the horn»: el destello de la Raíz dura 0,15 s y el test solo lo ve si un fotograma cae dentro; un fotograma lento por una captura se lo salta. Falló en la ejecución de 3 tests y **pasa ejecutado solo**. Ya figuraba como intermitente en ejecuciones largas (08/12). No toca nada de lo cambiado aquí.
  - `Synchrony_JointWave_DoubleMechanism_Recharge`: fallo previo conocido, sin cambios.

## 8. Capturas

Carpeta `09_docs/review_captures/qa_humano_2026-12-09/`. Imágenes reales de la cámara del juego con el HUD, generadas por los tests.

- **Madre:**
  - `qa_mother_1_fight`: el combate.
  - `qa_mother_attempt1_death` y `_checkpoint`: la muerte y el pulso previo, con la arena abierta.
  - `qa_mother_attempt1_arena`: la arena al volver a entrar.
  - Lo mismo para los intentos 2 (Kael activo, Cero caído) y 3 (fase II).
- **Guardián:**
  - `qa_guardian_1_entrance`: la barrera de entrada, sin combate.
  - `qa_guardian_2_sealed`: dentro, la arena sellada.
  - `qa_guardian_death`, `qa_guardian_3_retry`: muerte y reintento.
  - `qa_guardian_4_victory`: tras la victoria.
- **Acto III:**
  - `qa_act3_1_entrance`, `qa_act3_2_below_ledge`: la llegada y la plataforma bajo la cornisa.
  - `qa_act3_3_seal_ledge`, `qa_act3_4_released`: la ruta hasta el sello y el sello liberado.
  - `antes_qa_act3_*`: la geometría original, donde se llega rodeando el borde.
- **Tab:**
  - `qa_tab_1_switched`: el cambio aceptado.
  - `qa_tab_2_refused_downed`: el mensaje al rechazar Tab.
  - `qa_switch_death`.
- **Orientación y tutorial:**
  - `qa_orientation_1_hint`: la PISTA.
  - `qa_tutorial_1_controls`: el primer consejo, en una partida nueva.
- **Mapa:**
  - `qa_map_{act2,act3}_{min,mid,max_anterior_4x,max}`: antes (4×) y después (7×).
  - `qa_map_*_objective`: el objetivo centrado.

**Flecha guía:** las capturas de la flecha dorada y la cian del 09/12 siguen en `09_docs/review_captures/guia_ayuda_2026-12-09/`. Las de este encargo muestran la PISTA y el mensaje de Tab.

## 9. Fallos pendientes

- **Partida humana completa:** ninguna corrección se ha probado todavía en manos de un jugador.
  - Pendiente lo más delicado: reintentar contra la Madre y el Guardián, subir el C18 y Tab con mando físico.
- **Flecha guía:**
  - No hay un caso concreto reproducido del informe.
  - Quedan las medidas del 09/12 (apunta a roca en 49 de las mediciones del recorrido de prueba, en línea recta en 12). Suele pasar cuando la siguiente puerta está a otra altura de la misma cámara.
  - Si el usuario indica en qué sala vio la flecha equivocada, se puede reproducir y corregir ese caso.
- **Mapa a 7×:** la textura pintada (1200 px de ancho) se ve **algo pixelada** de cerca. Los nombres e iconos siguen nítidos. Repintarla a más resolución costaría más tiempo de apertura (≈ 1 s ahora).
- **Relación entre Cero y Kael (revisión sin cambios narrativos):**
  - En el encuentro (`act1.dialogue.awakening`) se presentan los nombres y por qué siguen juntos («será mejor que no sigas solo»).
  - **No** se dice quién es Kael ni qué protege, y la espada se entrega sin contexto.
  - Recomendación (necesita tu aprobación, porque es un cambio de diálogo): una o dos líneas de Kael sobre su papel en el organismo, y una de Cero sobre por qué lo sigue. Los diálogos avanzan cuando el jugador pulsa, así que da tiempo a leerlos.
  - Mientras tanto, solo el consejo de Tab explica qué aporta cada uno.
- **Dificultad:** no se ha reequilibrado nada, como pediste.
- **Audio:** queda registrado como opinión sobre la atmósfera el comentario «le falta una música estilo Silent Hill». No he detectado ni medido ningún fallo de volumen o mezcla; no hay escucha humana.
- **Ya fallaban antes:** `Synchrony_JointWave` y la intermitencia de `CompanionAI_EF`.
- **Guardián:** sigue abierto que «castiga poco a quien machaca botones» (de la mejora de IA del 08/12).

## 10. Riesgos de progresión

- **Arenas selladas** (Madre y Guardián): ya no pueden quedar selladas con el jugador fuera; si ocurre, se liberan en 0,5 s.
  - El Centinela del Acto I y el duelo del Acto IV usan otra arena. Su reactivación al reaparecer también queda protegida por la pausa de 0,6 s, pero el «liberar si estás fuera» no se aplica a ellos. Sus tests pasan.
- **C18:** la cornisa de un solo sentido sigue exigiendo el triple salto. Atravesarla desde abajo no salta ninguna sala ni requisito, porque la habilidad ya es obligatoria para estar ahí.
- **Compañero:** fuera de los jefes nunca puede bloquear Tab. Contra un jefe, el reintento o el final del combate lo levantan.
- **Nada nuevo se guarda.** La regla de incapacitación no se persiste; `tipsSeen` ya existía.

## 11. Nueva build

- **Ruta:** `A:\Unity_Projects\InnerAbyss2D_Builds\Entrega_2026-12-09_qa\InnerAbyss2D.exe` (fuera del repo, 730 MB). Generada desde `088aa69` más el ajuste del test `Bugfix`, que es solo de Editor y no entra en la build.
- **Resultado:** `Build Finished, Result: Success`. El manifest y el lock quedaron idénticos tras la build.
- **Build anterior conservada:** `Entrega_2026-12-09_guia` sigue intacta como recuperación.
- **Arranque:** lanzada en ventana 1280×720; sigue abierta a los 30 s, D3D12 en la RTX 3050 y ninguna excepción ni error en el log del jugador.
- **Partidas reales:** antes de lanzarla copié `Saves` a una carpeta temporal y comparé las sumas MD5 antes y después: idénticas (`slot1.json` y el resto). La prueba se quedó en el menú, sin cargar ni guardar.
- **Guardar y reintentar:** comprobados con tests automáticos sobre una carpeta de guardado aparte: `Qa_Switch_…` (guardado con la vida de cada uno), `Qa_Mother_…` y `Qa_Guardian_…` (muerte y reintento). **No** se han comprobado jugando en la build: no he manejado la build con teclado o mando.
- Al repartirla, no incluir `InnerAbyss2D_BurstDebugInformation_DoNotShip`.

## 12. Commits locales

| Commit | Contenido |
|---|---|
| `6137dc5` | A–C: reintento de los jefes, Guardián solo dentro de su arena, sello alto alcanzable, tests QA, runner con filtro |
| `088aa69` | D–G: ayuda de orientación, mensajes de Tab, incapacitación solo contra jefes, mapa 7× y centrado, tests adaptados |
| (este) | Documentación: este informe, la bitácora `PROGRESO_DESARROLLO.md`, las 38 capturas y el test `Bugfix` adaptado a la regla F |

Recuperación: etiqueta `recovery/pre-qa-humano`. Sin push.

---

## Adenda 2026-12-10 — Duelo final y huidas (Acto IV)

Petición del usuario: «revisa las huidas y la pelea, sobre todo en la pelea con dos golpes te mostraba el final en cualquier ruta».

### Duelo: el final aparecía tras dos golpes (reproducido y corregido)

- **Causa:** en el duelo de B01 el rival es el cuerpo del otro protagonista, con 48 de vida de jefe. `GameplayDirector2D.OnResourcesChanged` devolvía a los dos protagonistas la vida máxima de personaje cada vez que cambiaban los recursos. Eso ocurre con cada golpe de espada que acierta (carga energía) y al gastar energía en un poder.
  - El rival bajaba a 3–5 de vida.
  - El umbral del choque final es 4, así que el segundo golpe (o ninguno) lo disparaba y el golpe siguiente mostraba el final.
  - Pasaba en las dos rutas.
  - Muy probablemente era también la causa real del «duelo que acaba en pocos golpes» del 01/12, cuando solo se subió la vida de 28 a 48.
- **Arreglo:**
  - `OnResourcesChanged` ya no toca un cuerpo que no esté en el equipo de los protagonistas (la misma regla que ya usaba el guardado de vida).
  - `CompanionGrit2D` tampoco actúa sobre el rival.
- **Pruebas nuevas:** `Act4_Duel_RealSwordHitsKeepTheRivalsHealth_CeroRoute` y `_KaelRoute`. El jugador golpea con la espada real (botón X del mando virtual) partiendo con la energía vacía.
  - **Con el código anterior fallan:** el rival queda en **3/3** y en el choque final sin haber recibido un golpe.
  - **Con el arreglo pasan:** tras 5 golpes reales el rival tiene 38/48 (ruta de Cero) y 33/48 (ruta de Kael), sin choque final ni final.
  - Los tests anteriores del duelo no lo veían porque aplicaban el daño directamente, sin pasar por la energía.

### Huidas: objetivo equivocado en la ruta de Cero (reproducido y corregido)

- **Causa:** el objetivo de la huida de Cero estaba en la lista **después** del del duelo.
  - Durante la huida, el HUD mostraba «La Cámara de las Espadas Hermanas» en vez de «Escapa del derrumbe hasta la Antesala de la Espada».
  - Al llegar al duelo mostraba «Encuentra la muestra biológica», un texto del primer prototipo.
- **Arreglo:**
  - El objetivo de la huida va antes que el del duelo (JSON del nivel y `author_act4_escape.py`).
  - Un nivel con objetivos de historia ya no recurre a los objetivos del prototipo: si no hay objetivo, la línea queda vacía.
- **Prueba:** los tests nuevos comprueban que el objetivo del duelo es el correcto en las dos rutas. Las capturas `antes_qa_huida_cero_objetivo` y `qa_huida_cero_objetivo_corregido` muestran el cambio.
- **Ruta de Kael:** su objetivo ya estaba bien.

### Revisión de las huidas

- **Clase completa del Acto IV: 15 de 15** (antes del arreglo del objetivo). Después, 11 de 11 tests afectados por los objetivos y la guía. Cubre:
  - las dos huidas por secciones;
  - la subida a pie de Kael por B y F1 con mando virtual;
  - el duelo en ambas rutas;
  - los finales, la inyección y la elección.
- **Lógica revisada:** el frente avanza a velocidad fija y al doble si el jugador se aleja más de 13 u. Al tocarlo quitas 1 de vida y vuelves al último pulso firme; al morir solo se repite la sección y la energía se restaura. No hay un fallo del mismo tipo.
- **Límite:** la huida de Cero a pie no la recorre ningún bot. Su test se teletransporta a cada disparador, así que solo está comprobada su geometría. Si encontraste un punto concreto en una huida (un salto, un tramo demasiado rápido), dime dónde y lo reproduzco.

### Build

- **Ruta:** `A:\Unity_Projects\InnerAbyss2D_Builds\Entrega_2026-12-10_duelo\InnerAbyss2D.exe`, generada desde `9f5eaee`. Es la build a usar.
- **Resultado:** Success. Lanzada en ventana, sigue abierta a los 30 s sin excepciones en el log.
- **Partidas reales:** las sumas MD5 de `Saves` son idénticas antes y después.
- **Builds anteriores:** se conservan `Entrega_2026-12-09_qa` y `Entrega_2026-12-09_guia`.

### Commit

`9f5eaee`. Etiqueta de recuperación `recovery/pre-duel-health-fix`. Sin push.


## Adenda 2026-12-10 — Encuentro de Cero y Kael (líneas aprobadas por el usuario)

El usuario aprobó el 10/12 la propuesta de la revisión del inicio (§9): explicar quién es Kael y por qué entrega la espada.

- **Cambios en `act1.dialogue.awakening`:**
  - Después de «Yo soy Kael. Entonces será mejor que no sigas solo.» se añaden tres líneas:
    - **Kael:** «Defiendo este organismo. Recorro sus conductos para que nada lo dañe.»
    - **Cero:** «¿Y si yo fuera una de esas cosas?»
    - **Kael:** «Te juzgaré por lo que hagas, no por lo que seas.»
  - «Y porque confío en lo que acabas de hacer» pasa a ser «Porque quizá la necesites. Es la hermana de la mía: juntas se protegen.»
- **Escena:** `SisterSwordCeremony2D` reparte las líneas por bloques. Las nuevas se dicen de pie, después de que Cero se levante y antes de sacar la espada.
- **Prueba:** `Qa_Meeting_KaelSaysWhoHeIsBeforeTheSword`. Avanza cada línea con el botón A del mando virtual y comprueba:
  - las 12 líneas en su orden;
  - que Cero solo tiene la espada a partir de «No quiero fallarte».
  - Capturas `qa_encuentro_06/07/08/10`.
- **Otros tests que siguen pasando:** `Act1_SmokeSuite`, `Capture_SisterSwordCeremony` y los 18 de `InnerAbyssCoreTests`.
- **GDD:** el GDD v4.0 es un archivo del usuario sin versionar y no se ha tocado; conviene copiar allí estas líneas en las escenas P4–P5.
- **Build:** `A:\Unity_Projects\InnerAbyss2D_Builds\Entrega_2026-12-10_encuentro\InnerAbyss2D.exe`, generada desde `0102263`.
  - Resultado: Success; sigue abierta a los 30 s sin errores en el log.
  - Partidas reales intactas (MD5).
  - Es la build a usar. Se conservan las anteriores.
- **Commit:** `0102263`. Etiqueta de recuperación `recovery/pre-meeting-lines`.


## Adenda 2026-12-10 (tarde) — Segunda prueba humana

Informe del usuario, con 8 capturas tomadas en el Editor.

| # | Problema | Estado | Prueba |
|---|---|---|---|
| 1 | Al inicio, la flecha solo apuntaba hacia arriba | **Corregido.** El primer objetivo era la subida opcional del Pozo (GDD P2). Deja de ser un paso de la historia y el primero pasa a ser el Pliegue del Encuentro, por la Cueva Inferior. | `Qa_StartArrow_PointsAlongTheCaveToTheMeeting`: la flecha apunta al este. Captura `qa_flecha_inicio`. |
| 2 | Acto III (C18): no había forma de llegar al sello alto | **Corregido.** Escalón de un solo sentido a 49,3, entre el nódulo de 46,0 y la cornisa de 52,6: dos subidas cortas en vez de una de 6,6 u con triple salto perfecto. | `Qa_Act3_HighSealReachableByJumping`: cada salto con 2 pulsaciones como máximo; libera el sello con B. |
| 3 | Caras de otro estilo en las rutas de Kael y Cero | **Quitadas:** la hoja de expresiones de Kael en sus líneas, las ilustraciones `#closeup` y `#shot` (los ojos, entre otras), los recuadros del duelo y el retrato de expresión del cuadro de diálogo, que vuelve al retrato normal. Se mantienen los planos en tinta de los finales. | Los tests de la escena del duelo comprueban 0 primeros planos. Capturas `act4_b01_kael_intro`, `_phase2`. |
| 4 | Huida de Cero: no se podía subir | **Corregido.** En B había un escalón de +5,8 (triple salto perfecto) y una losa sólida justo encima del último apoyo (se chocaba con la cabeza, a la altura y≈98). Ahora son escalones de +4 y una cornisa superior de un solo sentido. | `Act4_CeroEscape_ClimbsB_OnFoot`: Cero sube los 16 apoyos con mando virtual, incluida la membrana móvil. |
| 5 | «Si no voy al fondo la huida no se activa» | **No reproducido.** Entrando caminando desde C04, la huida A se activa en x 929, a 8 m de la entrada. | `Act4_CeroEscape_StartsWhenWalkingIn`. Hace falta saber en qué tramo ocurrió. |
| 6 | Error en el duelo final controlando a Cero | **No reproducido.** Un minuto de duelo real (Kael ataca solo; el bot se acerca, golpea, se protege y salta) termina sin errores ni excepciones en el log, con Kael dentro de la arena y una victoria normal. Antes, en esta misma sesión, ya se corrigió el final que salía con dos golpes. | `Act4_Duel_CeroRoute_PlayedForAMinute`. Hace falta saber qué se vio. |

- **Regresión:**
  - clase del Acto IV completa (19 tests, incluidos los nuevos): todos pasan. El de la ruta de Kael falló una vez por tiempos y pasó al repetirlo.
  - guía, QA, Acto I, Acto III, mapa y núcleo: **52 de 52**.
- **Commit:** `9b3d40b`. Etiqueta de recuperación `recovery/pre-playtest-1210`.
- **Build:** `A:\Unity_Projects\InnerAbyss2D_Builds\Entrega_2026-12-10_prueba2\InnerAbyss2D.exe`. Success; sigue abierta a los 30 s sin errores en el log. Se conservan las anteriores.
