# INNER ABYSS 2D — Inventario de lo implementado (2026-11-28)

**Rama:** `Feature_MasterPlan2D` · **Último commit:** `3d00946`, etiqueta `recovery/sfx-vfx` · **Unity:** 6000.5.5f1 · URP 17.6.0 · PC Windows · **Entrega:** 3 de diciembre de 2026.

Este documento reúne lo que existe hoy en el proyecto, comprobado en el código, los datos y los tests. Para el detalle de cada fase manda `09_docs/PROGRESO_DESARROLLO.md`.

**Leyenda:**
- ✅ implementado y cubierto por tests automáticos;
- 🧪 falta la prueba humana jugando;
- ⚠️ limitación o pendiente conocido.

**Cifras globales:**
- **Mundo:** 88 salas (22 + 19 + 25 + 22) en una sola escena de juego.
- **Código:** 155 scripts de juego en 11 áreas.
- **Tests:** 63 tests automáticos, los 63 en verde el 28/11.
- **Audio:** 15 pistas de música y 84 efectos de sonido.
- **Efectos visuales:** 13 hojas.
- **Finales:** 2.

---

## 1. Arquitectura y escenas

- **Escenas:**
  - `SC_Boot` arranca y pasa al menú (`BootToMenu`).
  - `SC_MainMenu` es el menú principal.
  - `SC_Act1_Prototype` contiene **todo el juego**: los cuatro actos viven en la misma escena, uno a continuación del otro hacia el este.
  - `SC_GameplayBase` y `SC_CharacterMovement` son escenas base y de pruebas de movimiento.
- **Niveles por datos.** Todo el mundo se describe en `Resources/Levels/SC_Act1_Prototype.json`: áreas, sectores, salas, conexiones, geometría, plataformas, puertas, NPC, enemigos, jefes, puntos de control, coleccionables y escenas.
  - Lo construyen en tiempo de ejecución `LevelLayout2D`, `LevelGeometry2D` (bloques, bóvedas, límites del mundo y red de caída), `OrganicTerrain2D` y `CaveTerrain2D` (terreno orgánico con texturas por acto).
  - Ese JSON lo generan scripts idempotentes en `.claude/skills/level-authoring/tools/`, ejecutados en orden: `author_act2_zone_a…d`, `author_act2_enemies`, `author_act3_zone_a…e`, `author_act3_pacing`, `author_act4_common`, `author_act4_choice`, `author_act4_cero`, `author_act4_kael`, `author_act4_duel` y, el último, `author_act4_kael_escape`.
- **`GameplayDirector2D`** monta la partida: protagonistas, compañero, cámara, HUD, música, efectos, ambiente, vigilancia de límites y respawn.
- **Editor:**
  - **Play desde el menú:** `PlayFromMenu`.
  - **Reglas de importación:** música (`MusicImportRules`), efectos (`FxImportRules`) y mapas normales (`NormalMapImportRules`).
  - **Tests de EditMode y Play Mode:** se ejecutan en batchmode.

## 2. Protagonistas, control y cámara

- **Cero y Kael**, intercambiables con Tab o RB (`CharacterSwitcher2D`). Se conservan la posición y el estado de cada uno; no se puede cambiar a un cuerpo caído, ni durante una cinemática ni después de la decisión D2. ✅
- **Movimiento** (`CharacterMotor2D`):
  - correr y saltar con coyote time y buffer de salto;
  - doble salto (los dos) y triple salto de Cero, que se desbloquea en el Acto III;
  - dash o esquiva;
  - caída con daño por altura en zonas mortales.
  - Eventos `Jumped`, `Dashed` y `Landed`, que usan el sonido y los efectos. ✅
- **Rigs por piezas** (`CutoutRig2D`, `CutoutAnimator2D`, `abyss_clips.json`):
  - animación de estilo Ori (arranque, carrera, frenado, salto, ápice, caída, aterrizaje, ataques, poderes, daño, muerte);
  - muelles secundarios en pelo, brazos y espada, con protección contra valores NaN;
  - variantes `kael.*` y poses de cinemática de Kael (`clutch_chest`, `kneel_pain`, `resist_arm`, `rigid`, `rise_slow`, `heavy_breath`, `sword_plant`, `discharge_prepare`, `discharge`, `reach_down`, `hand_suspended`). ✅
  - ⚠️ Bloqueado (F3-01/F3-02): faltan las piezas definitivas en capas limpias. El arte actual sale de láminas.
- **Compañero IA** (`CompanionFollower2D`):
  - sigue al personaje activo por rutas reales y usa su doble salto;
  - baja de los salientes y sale de las esquinas;
  - vuelve a su ruta si se cae;
  - se reagrupa discretamente tras 4 s sin progresar;
  - combate cuando tiene al enemigo a su alcance, sin golpear a escudos que giran.
  - ✅ Tests de rutas y de combate.
  - ⚠️ En tres pasos todavía necesita reagruparse (balsas de ácido de C10, membranas de C22→C23, una bajada de C18). `Companion_HelpsInFightsSafely` es inestable por tiempos: pasa ejecutado aislado.
- **Cámara** (`CharacterCameraTarget2D`): sigue al personaje con adelanto en la dirección de la carrera, encuadres de sala y de cinemática, y sacudidas.
- **Controles** (`Input/InnerAbyss2D.inputactions`):

| Acción | Teclado/ratón | Mando |
|---|---|---|
| Moverse | WASD | stick izquierdo |
| Saltar | Espacio | A (sur) |
| Dash/esquiva | Mayús izq. | RT |
| Atacar | clic izq. / J | X (oeste) |
| Defender (guardia/parry) | K / clic der. | LT |
| Poder seleccionado | Q | Y (norte) |
| Elegir poder 1/2/3 | 1 / 2 / 3 | cruceta ← / ↑ / → |
| Cambiar personaje | Tab | RB |
| Interactuar | E | B (este) |
| Sincronía | F | LB |
| Pausa | Esc | Start |
| Mapa | M | Select |

**Mando completo desde el 28/11:** la Sincronía (LB) y la elección de poder (cruceta) no tenían botón de mando. El test `Input_EveryGameplayActionOnKeyboardAndGamepad_WithoutGamepadClashes` exige ahora tecla y botón para cada acción, sin dos acciones en el mismo botón. Además, el test de la Sincronía la lanza pulsando LB en un mando virtual.

⚠️ Las insignias del HUD (F, 1–3) y la mayoría de los avisos muestran solo las teclas. Los avisos de la Sincronía ya dicen «F / LB».

## 3. Combate

- **Espada** (`MeleeAttack2D`):
  - golpes únicos y legibles, cada uno con preparación, ventana activa y recuperación;
  - ataque hacia arriba, y hacia abajo en el aire con rebote;
  - también corta velos y sellos fibrosos. ✅
- **Vida y daño** (`CombatHealth2D`): esferas de vida (3 al empezar, tope 15), invulnerabilidad tras recibir un golpe, aturdimiento, barras de vida en el mundo (`WorldHealthBar2D`).
- **Defensa** (`ProtagonistDefense2D`):
  - **Kael:** guardia y **parry** en una ventana de 0,18 s, que aturde 1,1 s y da energía.
  - **Cero:** **esquiva precisa** en una ventana de 0,16 s, que atraviesa ataques y da energía. ✅
- **Energía:** 3 esferas al empezar (tope 13). Se gana golpeando (1/3 por golpe) y con parry o esquiva precisa (+0,5).
- **Poderes** (`CharacterPower2D`, `PowerLoadout2D`, tres por personaje):
  - **Cero:**
    - Pulso infeccioso (1 de energía): onda que daña.
    - Infiltración (gratis, solo en velos marcados): atraviesa membranas.
    - Ruptura orgánica (2 de energía, Acto III): carga de 0,38 s y estallido de radio 2,7 que rompe compuertas frágiles.
  - **Kael:**
    - Barrera de contención: absorbe golpes.
    - Corte purificador (2 de energía): seca costras, raíces y nubes de esporas.
    - Impacto de contención (2 de energía, Acto III): picado y onda de radio 2,5 que quiebra placas y despierta anclajes. ✅
- **Vínculo infeccioso de Cero** (`InfectiousLinkCaster2D`): mantener E 1 s en suelo firme gasta 1 de energía y crea un punto de guardado y reaparición propio.
- **Sincronía (F)** (`Synchrony2D`): onda conjunta de los dos que daña y aturde (a los jefes no los aturde), con recarga de 14 s. Activa mecanismos dobles (`ISyncTarget2D`, `SyncNode2D`, compuertas `sync`). Desaparece tras la decisión D2. ✅
- **Mejoras** (`UpgradeCatalog`, pantalla MEJORAS en la pausa): 12 mejoras compradas con Mutágeno; el nivel 1 cuesta 2 y el nivel 2 cuesta 4.
  - Cero: Evolución (Pulso), Movilidad (dash) y Supervivencia (esquiva).
  - Kael: Defensa (parry), Combate (espada y barrera) y Resistencia (invulnerabilidad y curación). ✅

## 4. Mundo, mecanismos y progresión

- **Puntos de control y santuarios** (`Checkpoint2D`, `Sanctuary2D`): reaparición, guardado y curación en los santuarios. Al reaparecer, los enemigos vivos vuelven enteros a su sitio y los caídos siguen caídos.
- **Coleccionables** (`CollectiblePickup2D`): Mutágeno, Fragmentos de memoria, aumento de vida y aumento de energía. Además, nódulos que curan 1 de vida o de energía (`ResourceNode2D`) y objetos de historia (`StoryPickup2D`, `BiologicalSamplePickup2D`).
- **Núcleos de memoria** (`MemoryCore2D`): gastan fragmentos para revelar la silueta de un sector del mapa.
- **Mecanismos:**
  - **Puertas y paso:** puertas y compuertas que crecen hasta el techo, para que no se puedan saltar (`FlowMechanisms2D`, `PassageSeal2D`); escotillas horizontales; ascensores y plataformas móviles (`GeoMover2D`); atajos (`ShortcutBridge2D`).
  - **Aire y fluidos:** corrientes de aire (`AirCurrent2D`); venas que transportan (`VeinConduit2D`); válvulas y placas cooperativas (`CoopValveInteractable2D`, `CoopPlateInteractable2D`, `CoopBarrierPuzzle2D`).
  - **Bloqueos por habilidad** (`AbilityGate2D`): velos densos (Infiltración), tejido frágil (Ruptura), placas fracturables y anclajes (Impacto), costras (Corte purificador).
  - **Peligros:** charcos de ácido y de plaga (`AcidPuddle2D`); raíces enfermas (`DiseasedRoot2D`); membranas de presión (`PressureGate2D`); piezas que ceden (`Crumble2D`); vainas que escupen y ondas de derrumbe (`KaelEscapeHazards2D`).
  - **Persecuciones por derrumbe** (`CollapseChase2D`).
- **Mundo que cambia con la historia** (`FlagPresence2D`): las salas tienen versión sana o enferma según las banderas de la partida, y se reconstruyen al cargar.
- **Límites:** paredes invisibles en los extremos, techo, red de caída y vuelta al último suelo firme si se sale de todas las salas.

## 5. Guardado y perfil

- **Ranuras:** 3 ranuras más una de pruebas (`SaveSystem`, `GameSaveData`, `GameSession`), en JSON con escritura segura.
- **Contenido:** posición, vida, energía, Mutágeno, mejoras, poderes, banderas de historia, decisiones D1 y D2, final visto y punto de reaparición.
- **Guardado protegido previo a D2** (`slotN_fork.json`): solo lo escribe la entrada a los Dos Umbrales; un guardado normal nunca lo toca. Es la base de «Revive la decisión».
- **Perfil global de finales** (`EndingsProfile`, `endings.json`): marca los finales desbloqueados, independiente de la ranura y con escritura atómica. El menú muestra «FINALES VISTOS».

## 6. Historia por actos

### Acto I — Mar Carmesí ✅🧪
- 22 salas.
- **Prólogo P0–P8:** apertura de la cápsula y diálogos del GDD.
- **Entrega de la espada hermana:** `SisterSwordCeremony2D`.
- **Aldea del Flujo:** pintada con piezas de las imágenes del usuario, NPC con retrato y santuario de pétalos.
- **Primera Sincronía:** vesícula gemela en la Escalera de Conductos.
- **Mar Carmesí no lineal**, con enemigos del bestiario del Acto I.
- **Jefe: Centinela Carmesí** (`CrimsonSentinelBoss2D`):
  - rig, máquina de estados, arena y orbes;
  - dos fases, combos en la fase II;
  - apunta con predicción y tiene 22 de vida.
- **Cierre:** aviso discreto y guardado. La puerta del Bosque se abre.
- **Misión opcional:** la flor de Luma.

### Acto II — Bosque Respirante ✅🧪
- 19 salas en cuatro zonas:
  - A, Raíces del Aliento;
  - B, Copas Alveolares, con el doble salto compartido;
  - C, Membranas Marchitas, con la Infiltración de Cero, el Corte purificador de Kael y el puzle de Sincronía del Pulmón;
  - D, Corazón de Esporas.
- **Jefa: Madre de las Esporas** (`SporeMotherBoss2D`):
  - rig de 20 piezas;
  - solo se le daña rompiendo sus 3 nódulos en las ventanas;
  - ataques de lluvia de esporas, raíces, pétalo barredor y nube tóxica;
  - fase II al 50 %.
- **Decisión D1** en la Membrana de la Elección (`MembraneChoice2D`): Regenerar (Cero) o Contener (Kael), con confirmación y guardado.
- **Bestiario regional:** 6 criaturas y la Raíz Enferma.

### Acto III — Ciudad de Carne ✅🧪
- 25 salas, C01–C25:
  - Puertas;
  - Distritos (mercado, viviendas, canal, enfermería);
  - Laboratorios;
  - Umbral de los Registros;
  - Distrito del Silencio.
- **Habilidades nuevas:** triple salto (Cero), Ruptura orgánica (Cero) e Impacto de contención (Kael).
- **Enemigos E31–E35**, entre ellos el Nexo Infeccioso y el Autómata de Contención. 22 enemigos en toda la ciudad.
- **Jefe: Guardián del Umbral** (`ThresholdGuardianBoss2D`):
  - un duelista con corte de avance, caída perforante, cortes cruzados y guardia con contraataque;
  - en la fase II, la Ejecución del Umbral;
  - 26 de vida.
- **La revelación** del origen de Cero en los Registros.
- **El intento de cura y el desastre** (`HealingAttempt2D`), obligatorio y atómico. Después la ciudad queda enferma de forma persistente y el distrito en silencio.

### Acto IV — Santuario del Pulso ✅🧪
- 22 espacios.
- **Zona común IV00–IV06:** ecos que cambian según D1, Galería de las Espadas, Puente de Resonancia y Torre de Sincronía.
- **IV07, la inyección de Kael** (`KaelInjection2D`): una capa cian y magenta sobre su diseño, con temblores. Kael pierde el control en momentos de la historia.
- **IV08, los Dos Umbrales, decisión D2:** con confirmación y guardado protegido. Desde ahí solo se controla al elegido; el compañero desaparece y se desactivan Tab y la Sincronía.
- **Ruta de Cero «La creación»:**
  - C01–C06: infiltración, la espina del triple salto y la Ruptura;
  - **huida C05:** seis tramos A–F en 10 secciones, unos 564 u;
  - Antesala.
- **Ruta de Kael «El ciclo continúa»:**
  - K01–K06: membranas de presión, costras y anclajes;
  - **huida K05:** seis tramos A–F en 12 secciones, unos 900 u, con vainas que escupen y ondas de derrumbe;
  - Último Respiro.
- **B01, el duelo final** (`FinalDuel2D` / `DuelRival2D`): el otro protagonista es el jefe, con su propio rig. Son dos fases distintas por ruta. No hay QTE: el último choque se sobrevive y lo decide un golpe normal.
- **Finales** (`FinalEnding2D`, `AbyssEndingScreen`):
  - **Cero, «La creación»** (7 escenas): Kael cae, las espadas hermanas, la infección liberada, los científicos, las ciudades humanas en ruinas, el planeta destruido y Cero como único superviviente.
  - **Kael, «El ciclo continúa»** (8 escenas): Cero se disuelve, Kael recupera su voluntad y se **sacrifica** para purificar el núcleo, el organismo se recupera, los científicos y una cápsula nueva.
  - Ambos se pueden omitir manteniendo Esc o Start; la historia y el guardado se aplican igual.
- **Menú final:** «Revive la decisión», Créditos y Menú principal.

### Cinemáticas
- **Escenas con dirección** (`CinematicScript2D`, `AbyssCinemaOverlay`): bandas de cine, planos ilustrados, recuerdos, silencios, oleadas de la inyección, música y poses.
- **Expresiones y poses:** 12 expresiones y 11 poses de Kael.
- **Diálogos** (`AbyssDialogueBox`): con retratos de cada hablante.
- **Objetivos de historia:** `StoryObjectives2D`.

## 7. Interfaz

- **Menú principal:**
  - CONTINUAR, NUEVA PARTIDA, CARGAR PARTIDA (3 ranuras), OPCIONES, CRÉDITOS y SALIR;
  - línea «FINALES VISTOS»;
  - **PROBAR UN ACTO** ⚠️ es una ayuda temporal de pruebas: 11 puntos de inicio en una ranura aparte. Hay que retirarla antes de la versión final.
- **HUD** (`AbyssHud`): retratos y esferas de vida y energía de Cero y Kael, Mutágeno, poder seleccionado, recarga de la Sincronía y barra de jefe con su nombre y fase.
- **Pausa:** REANUDAR, MAPA, MEJORAS, OPCIONES y MENÚ PRINCIPAL. El juego se detiene de verdad.
- **Mapa** (`AbyssMapScreen`, `OrganicMapRenderer`, `MapSystem2D`):
  - mapa orgánico de las salas visitadas, con zoom y nombres que no se solapan;
  - los núcleos de memoria revelan sectores;
  - la ruta no elegida en D2 nunca aparece.
- **Opciones:**
  - volúmenes GENERAL, MÚSICA, EFECTOS, INTERFAZ y AMBIENTE;
  - RESOLUCIÓN y PANTALLA COMPLETA;
  - accesibilidad: TAMAÑO DEL TEXTO (100/120/140 %), REDUCIR DESTELLOS y OPACIDAD DEL HUD.
- **Otras pantallas:** muerte (`AbyssDeathScreen`), confirmaciones propias (`AbyssConfirmDialog`), resultados, mejoras y créditos con todas las licencias.

## 8. Audio

- **Música** (`MusicDirector2D`, único reproductor): 15 pistas de Kevin MacLeod, CC BY 4.0, asignadas por contexto.
  - **Actos:** cuatro actos y sus regiones.
  - **Combate y huidas:** tres jefes, el duelo en dos fases y dos huidas.
  - **Finales:** los dos finales.
  - **Comportamiento:**
    - baja en pausa, diálogo, cinemática, combate y muerte;
    - no se reinicia al cambiar de sala;
    - se reanuda donde iba;
    - se apaga en el menú.
  - Créditos en el juego y en `09_docs/CREDITOS_MUSICA.md`. ✅
  - ⚠️ El menú principal no tiene pista.
- **Efectos de sonido** (`Sfx2D`): 84 sonidos CC0 y 74 señales en cuatro buses (Música, Efectos, Interfaz, Ambiente).
  - **Mezcla:** voces reutilizables, variación de tono, paneo y nada fuera de cámara.
  - **Ambiente:** un fondo propio por acto.
  - **Jefes:** muestras reales encima de las voces sintetizadas de `BossAudio2D`. ✅
- **Un único AudioListener** garantizado (`AudioListenerGuard2D`).

## 9. Efectos visuales y atmósfera

- **`Fx2D`:** 13 hojas CC0 teñidas por identidad (Cero verde, Kael carmesí y cian, cada enemigo con su color). Máximo 80 efectos, nunca fuera de cámara y con REDUCIR DESTELLOS respetado. ✅
- **Respuesta a eventos:**
  - **Personajes** (`CharacterFeedback2D`): pasos, saltos, aterrizajes, dash, estela de espada, chispas en el punto de contacto, guardia, parry y poderes.
  - **Enemigos** (`EnemyFeedback2D`): sus golpes, avisos y derrotas.
- **Atmósfera:**
  - ambiente por acto (`ActAmbience2D`): burbujas, esporas, polvo, laboratorios y latido del núcleo;
  - motas (`AmbientMotes2D`), vida ambiental (`AmbientLife2D`) y `AtmosphereFx2D`.
- **Profundidad:** mapas normales en todo el arte con luz rasante (`DepthLighting2D`), parallax y fondos lejanos (`ParallaxLayer2D`, `LandmarkParallax2D`, `DeepBackdrop2D`), sombras de contacto (`ContactShadow2D`) y decoración animada (`DecorAnimator2D`).
- **Enemigos:** se deforman por malla (`WarpSprite2D`) con perfiles y clips en JSON, tienen destello de aviso y mapa normal.

## 10. Rendimiento

- **Medición en build** (RTX 3050 Laptop, i5-12450H, 1920×1080, calidad Ultra): **60 fps estables** en 8 puntos de los cuatro actos; CPU de 7,6 a 8,1 ms por frame. ✅
- **Por qué es posible:** el mundo entero está cargado, pero lo lejano duerme (`ViewTicker2D`, `ViewCull2D`, enemigos dormidos, sombras y animación solo en vista).
- ⚠️ Con la ventana en segundo plano se vieron tirones aislados de ~0,5 s; no se ha confirmado con la ventana activa.

## 11. Tests automáticos (63, todos en verde el 28/11)

`InnerAbyssCoreTests`, `Act1SmokeTests`, `Act1IntegrationTests`, `Act2Tests`, `Act2ZoneDTests`, `Act2BestiaryTests`, `Act3Tests`, `Act3PolishTests`, `Act4Tests` (zona común, D2, rutas, duelos y finales), `BossTests`, `EnemyBehaviourTests`, `EnemyArticulationTests`, `CompanionTests`, `SynchronyTests`, `AtmosphereTests`, `BugfixTests`, `PlaytestFixesTests`, `MusicTests`, `PerformanceTests` y `FxTests`.

Muchos toman capturas reales de Game View, que se guardan en `09_docs/review_captures/`.

## 12. Licencias y créditos

- **Música:** Kevin MacLeod (CC BY 4.0), con atribución.
- **Sonidos (CC0):** Kenney, bart, EZduzziteh.
- **Efectos visuales (CC0):** Kenney, para, Mikodrak, superjoe, Soluna Software, rubberduck.
- **Voces de jefes y música de respaldo:** síntesis original.
- **Arte de personajes, enemigos, jefes y escenarios:** recortado de las láminas del usuario.

## 13. Lo que falta o está a medias

1. **Prueba humana completa** de los cuatro actos y ambos finales: dificultad, ritmo, duración de las huidas, legibilidad de jefes y duelo, cinemáticas a velocidad real. Ningún test sustituye esto.
2. **Escucha humana** de la música y los efectos, y de su mezcla.
3. **Mando:** botones asignados el 28/11. Falta probarlo con un mando físico, revisar la navegación de menús y hacer que el HUD y los avisos muestren los botones del mando.
4. **Arte definitivo por piezas** de Cero y Kael (bloqueado), de enemigos y jefes. Además: estados quebrados de la Madre, láminas del Acto II en alta resolución y piezas articuladas del Guardián.
5. **Sonidos y arte que faltan:** respiración de la Madre, rugido vocal del Centinela, viento del Acto II, desintegración y sacrificio, barrera propia de Kael, membranas y esporas auténticas.
6. **Pista de música** para el menú principal.
7. **Retirar «PROBAR UN ACTO»** antes de la entrega.
8. **Compañero:** tres pasos donde aún se reagrupa.
9. **Documentación:** la tabla de estados de `TASKS_INNER_ABYSS_2D.md` está desfasada (por ejemplo, F4–F8 figuran «Pendiente» aunque están implementadas con tests); hay que actualizarla.
10. **Propuestas sin confirmar:** algunos textos nuevos de las cinemáticas (subtítulos de los científicos y de los finales) y el reparto de pistas Aldea/descubrimiento del Acto IV.
