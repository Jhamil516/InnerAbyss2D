# Traspaso de sesión — 2026-11-15 (rama `Feature_MasterPlan2D`)

Estado para continuar sin re-explicar. **Nada está commiteado** (el usuario pidió no hacer commit; no incluir nunca `09_docs/GDD_INNER_ABYSS_2D_v4_0.md` en un commit; no hacer push).

## Objetivo actual del usuario
"Solo el Acto I, versión mejorada, parecida al primer Ori" (feel, atmósfera, mapa con pasillos, historia de ~40 min hasta el Centinela). Respuestas siempre en español.

## Hecho en esta sesión (verificado: suite EditMode 26/26 en batchmode SIN los paquetes Aura/MCP/Autopilot)
1. **Salto estilo plataformas fluidas** — `Scripts/Characters/CharacterMotor2D.cs`: coyote time .11 s, buffer .13 s, salto variable (cortar al soltar, mínimo .07 s), suspensión en el ápice. Solo saltos del jugador; IA siempre balística; altura máxima = `jumpHeight` (tests de alcance intactos).
2. **Build solo Acto I** — `ProjectSettings/EditorBuildSettings.asset`: desactivadas (no borradas) SC_GameplayBase, SampleScene, SC_CharacterMovement.
3. **IA del compañero** — `CompanionFollower2D.cs` + `CompanionServices2D.cs`: llegada suave y acompasa velocidad (lead), esquiva ataques telegrafiados (`ThreatNear`), autodefensa si un enemigo está a <2.2 u, vida en espera (mira alrededor `look_around`, mira la caverna). Interfaz `ICompanionContext2D` ganó `ThreatNear` y `Gesture`.
4. **NPC ilustrados** (fichas del usuario en `09_docs/references/npcs_aldea_2026-11-15/`): recortados con rembg → `Resources/Npcs/<Luma|Daren|Sira|Orven>/concept.png` + `_n.png`; `NpcSpeaker2D.cs` los dibuja como `WarpSprite2D` (canales sway/nod/antenna/breath/flutter), Luma salta, Daren respira lento (anciano), Sira se mece, Orven patrulla (guardia). `NpcArt2D.cs` carga sprites con pivote+normal map.
   - Pendiente: **roles Daren/Orven invertidos** respecto al GDD (fichas: Daren anciano, Orven guardia) — se respetaron los nombres de las fichas; preguntar si intercambiar. Sin parpadeo/expresiones (las fichas traen ojos/párpados/bocas sueltos: se pueden añadir).
5. **Aldea**: decor type `home` (+ campo `style` en `GeoDecor2D`) → `VillageHome2D.cs` con piezas de `Resources/Npcs/Homes` (generadas por `.claude/skills/character-rig/tools/make_npc_parts.py`, arte de transición). 6 casas en el JSON (luma/orven/daren/sira + 2 lejanas order -18). Siguen junto a casa de Luma unos arcos blancos y una elipse oscura de decor antiguo (sin tocar).
6. **Bug "no hay salida" de los Conductos Profundos arreglado** — la plataforma `top -15.8` del pozo de la escotilla tenía 1.3 u de techo; movida a `x0 25.9 – x1 28.9` (bajo la abertura). La losa NO se adelgaza (abría una fuga sin escotilla). Nuevo test: `Reach.DeadEnds` en `InnerAbyssAct1IntegrationTests` exige volver a la aldea (50,-3.15) desde todo punto y<-12.5 para Kael y Cero.
7. Test nuevo en `InnerAbyssEnemyBehaviourTests`: los 4 NPC `IsArticulated`, ≥6 `VillageHome2D`, captura `village_npcs_close`.

## Hallazgo importante: paquetes del usuario rompen 3 tests
`Packages/manifest.json` tiene (añadidos por el usuario) `com.coplaydev.unity-mcp`, `com.ramenvr.aura-unity`, `com.ramenvr.autopilot` (+ `Packages/Aura/`, `.Aura/`, `Assets/.Aura/`). Con ellos fallan 3 tests sensibles al tiempo (Smoke run_start, tentáculos, oleadas): Autopilot reescribe IL de input y MCP cambia el throttling. **Procedimiento usado**: copiar manifest+lock a scratchpad, quitar esas 3 líneas, correr batchmode, restaurar byte a byte (cmp). No modificar los paquetes sin permiso.

## Cómo validar (Unity cerrado)
`"C:/Program Files/Unity/Hub/Editor/6000.5.5f1/Editor/Unity.exe" -batchmode -projectPath "a:/Unity_Projects/InnerAbyss2D" -runTests -testPlatform EditMode -testFilter InnerAbyss2D -testResults <scratch>/results.xml -logFile <scratch>/unity.log` con `INNER_ABYSS_CAPTURE_DIR` para capturas. Con Editor abierto: marcador `Library/InnerAbyss_RunTests.request`. Herramientas Python: venv `C:/Users/jf745/.innerabyss_tools/venv` (rembg, PIL, scipy). Heredocs grandes en Git Bash fallan: escribir scripts a archivo.

## No verificado aún (pedir al usuario en Play Mode)
Sensación del salto; IA del compañero en partida; movimiento de los NPC; subir por el pozo de la escotilla con ambos personajes (último salto 1.9 u por abertura de 1.6 u — ensanchar si es incómodo).

## Siguientes pasos posibles
Parpadeo/expresiones de NPC desde las fichas; fichas ilustradas para casas; intercambio Daren/Orven si se pide; primeros planos/atmósfera Ori; sala estándar diseñada a mano (Cápsula → Pozo → Pliegue); medir los ~40 min; decidir sobre los paquetes Aura/MCP/Autopilot; commit cuando el usuario lo autorice.

---

## Continuación 2026-11-16 (nada commiteado; suite EditMode 26/26 en batchmode sin Aura/MCP/Autopilot, manifest restaurado byte a byte)
1. **Daren/Orven según el GDD** (decisión del usuario): Daren = guardia (patrulla x 55.5–58.1 ante el esfínter), Orven = anciano (respiración lenta junto al santuario). Se intercambiaron los pares `concept[_n].png(.meta)` entre `Resources/Npcs/Daren` y `Resources/Npcs/Orven` (copia previa en scratchpad, sin referencias por GUID) y en `NpcSpeaker2D.cs` los ajustes por arte (altura, antenas, cabeza, sombra, brillo cálido) y los comportamientos. Las fichas de `09_docs/references/npcs_aldea_2026-11-15/` conservan sus nombres originales (invertidos respecto al canon).
2. **Sala a mano, paso 1: Cápsula → Pozo** (GDD §16.1):
   - `GeoPlatform2D.kind` (`auto|branch|nodule|membrane`) en `LevelGeometry2D.cs`: la anatomía se elige en datos (Auto no ve la roca tallada porque la cueva se construye después).
   - `CaveTerrain2D.cs`: los `fills` usan su `round` (por defecto 1) y una irregularidad que solo come hacia dentro (wobble·0.3).
   - JSON: cúpula de la Cápsula cerrada (x −66.5…−52), sin plataformas en el encuadre del despertar (ortho 4.5 → x −68.4…−52.4). Pozo = chimenea x −51.6…−45 con paredes `fills` y membranas-válvula alternas incrustadas en la pared (0.55 / 2.4 / 4.25 / 6.0 / 7.0) + abultamiento de tejido (sólido −47.6…−45.6, top −1.3) como primer escalón. Movidos (mismos ids): `act1.mutagen.shaft` (−50.6, 4.95), `act1.dialogue.shaft` (−48.6, −1.6), parásito (−48.3, 3.4, zone 2.4). Captura de test `(-55,4.3)` → `(-50.6,0.7)`.
   - Pendiente: el abultamiento se ve como muñón cuadrado (arte de `BuildSolid` pequeño); las paredes siguen siendo masas grandes; **Pliegue del Encuentro aún sin rediseñar**; subir el Pozo en Play Mode con Cero, Kael y el compañero (no verificado).
   - Script de tests: el manifest se depura con json (quitar líneas dejaba una coma colgante).

---

## Continuación 2026-11-17 — "que se parezca a Ori" (nada commiteado)
Petición del usuario: no parar hasta que se parezca a Ori, arreglando errores. Validación: suite EditMode completa en batchmode sin Aura/MCP/Autopilot (script `run_unity_tests.py` del scratchpad: copia manifest+lock, los depura con json, corre Unity, restaura y compara byte a byte). Capturas en `INNER_ABYSS_CAPTURE_DIR`.
1. **Atmósfera cinematográfica** — nuevo `Scripts/Gameplay/AtmosphereFx2D.cs` (instalado al final de `LevelGeometry2D.Build`): Volume global creado en runtime (Bloom umbral .82 / intensidad .75, viñeta carmesí .36, contraste +12, saturación +6) y activa `renderPostProcessing` en la cámara (el Renderer2D ya tenía PostProcessData; no se modifica ningún asset). Siluetas de primer plano por sala en la capa de sorting `Foreground` (orden 95): masas colgantes del techo, montículos con pólipos y cortinas de raíces en salas altas; parallax horizontal 0.3, borde de corte siempre fuera de pantalla (pegadas verticalmente al borde), solo visibles con la cámara dentro de su sala (fundido), y se aclaran al 28 % si el héroe queda detrás. Arte: `Resources/World/Layers/fg_hang_0-2`, `fg_mound_0-2`, `fg_side_0-1` generados por `.claude/skills/character-rig/tools/make_fg_silhouettes.py` (**arte de transición**, no ilustración final). Observación: sobre interior de roca oscura los montículos apenas se ven; lucen sobre fondo iluminado (techos).
2. **Cueva (CaveTerrain2D)** — errores de topología corregidos:
   - las compuertas de habilidad (`AbilityGate2D`: velos, membranas densas) ya no cuentan como suelo (el velo de las Raíces excavaba un bolsillo/escalón bajo el Pliegue);
   - cimas de colliders cubiertas por otro sólido (pilares bajo losas) no son suelo (`IsBuried`);
   - no hay columna de caída en una costura entre suelos contiguos a la misma altura;
   - los "saltos entre vecinos" se descartan si el hueco está ocupado por suelo sólido (`GapIsSolid`; excavaban a través de la losa del Pliegue);
   - los bolsillos de contenido (santuario, pickups) se apoyan en la línea de suelo y no excavan bajo él;
   - la corteza (1 u superior) de todo suelo sólido es roca en el campo: un solo labio en el suelo (antes había doble banda);
   - irregularidad de huecos de mayor contraste (`Lobes`: lóbulos amplios + rizo fino; el hueco solo crece).
3. **Losas de tejido gruesas** (`OrganicTerrain2D.BuildSolid`, h ≥ 2.6): flancos que se estrechan abajo y fondo lobulado (antes cortes rectos).
4. **Placeholders**: `LevelGeometry2D` oculta sprites `TEMP_*` de la escena (se veía "Zone B - Membrane trace/Membrane marker", un bloque cian); `BiologicalSamplePickup2D` sustituye su bloque blanco por el cristal `shard` con brillo. Excepción: el marcador de personaje activo (`CharacterActiveIndicator`, sprite TEMP_Cero_GeometricProxy) sigue igual — **pendiente arte final**.
5. **Cápsula**: el conducto decor 54 (tubo diagonal que se leía como rampa en el despertar) pasa a arteria de fondo en la Galería (y 10.2, rot 12).
6. **Test nuevo** `Editor/Tests/InnerAbyssAtmosphereTests.cs`: Volume activo + post-procesado en cámara, ≥10 siluetas, ninguna silueta opaca delante del héroe, ningún sprite TEMP_/primitivo visible (excepto barras de vida y marcador activo), capturas `std_*` de Cápsula/Pozo/Pliegue.

No verificado por humano: aspecto en Play Mode real, rendimiento del bloom, legibilidad de siluetas en movimiento. Siguientes pasos: repisa de Kael como formación (sin muñón), contraste/luz de borde del terreno, revisar Aldea y Conductos con el mismo estándar, actualizar TASKS cuando el usuario apruebe visualmente.

### Barrido de bugs del Acto I (2026-11-17, segunda parte) — suite 27/27, 0 excepciones en el log
Revisado: log completo (sin excepciones; el aviso de SaveSystem por slot corrupto es un test deliberado), informe `Logs/InnerAbyss_EnemyDiagnostics.txt` (19 enemigos visibles, sin atascos ni caídas, ninguno dentro de roca, 10 oleadas OK) y capturas de todas las zonas (prólogo, Cápsula, Pozo, Pliegue, Raíces, Galería, Conductos, Aldea, Conductos Profundos, arena, mapa).
Corregido:
- **Muro derecho de la arena** (sólido 85.9–87.1, 14 u) se veía como barra negra: los sólidos altos y finos (muros/pilares) ahora son roca de cueva en toda su altura, con labio iluminado.
- **Costuras horizontales del fondo en los Conductos Profundos**: los planos de profundidad (`DepthLayers2D`) no se repiten en vertical; ahora su posición se limita para cubrir siempre la vista.
- **Lente hueca bajo el suelo de la garganta** (x 26–31, y −27): el carve del Descenso tenía `floorFlat: false`; pasa a `true`.
- **Mapa**: la etiqueta del objetivo dentro del mapa chocaba con el nombre de región; queda solo el marcador dorado (el texto ya está en el pie). Las siluetas se ocultan con menús que pausan (mapa, pausa, árboles).
- **Marcador de personaje activo**: ya no usa `TEMP_Cero_GeometricProxy`; ahora es una mota luminosa del color del personaje con flotación suave (`CharacterActiveIndicator.MarkerName`).
- **Siluetas** escaladas con el zoom de la cámara (en los primeros planos del prólogo eran enormes).
- Captura con UI de los tests (`CaptureWithUi`) pone los canvas en la capa `UI`.
- Test de atmósfera: empieza con el encuentro ya hecho (la cinemática de la espada toma la cámara), verifica que la cámara sigue a Cero en los Conductos Profundos (< 2.5 s; medido ~0.6 s) y que Cero queda sobre suelo firme en los checkpoints garganta/santuario/corazón.
Descartado como bug (verificado): la "cámara que no sigue" y "warp que no se aplica" eran del propio test (cinemática activa; transform se actualiza en el siguiente paso de física). El prólogo sí presenta el organismo antes de mostrar plataformas.
Decisión pendiente del usuario: repisa de Kael (1.6 u sobre el suelo) — subirla rompería la subida suelo→repisa→escalón hacia los Conductos.

### Punto de reanudación (cierre 2026-11-17)
- Estado: todo guardado en disco, **nada commiteado** (el usuario no ha autorizado commits). Última suite: 27/27, 0 excepciones; manifest/lock restaurados idénticos.
- El script de tests (`run_unity_tests.py`) se copió del scratchpad a `.claude/skills/unity-validate/tools/run_unity_tests.py` para que no se pierda.
- Nota: el punto 4 de arriba ("marcador activo pendiente de arte final") quedó resuelto en el barrido de bugs.
- Siguiente paso: el usuario juega el Acto I y dice qué mejorar; decidir la altura de la repisa de Kael.

---

## Continuación 2026-11-17 (noche) — revisión, bugs visuales y animación estilo Ori (nada commiteado; suite 27/27)
El usuario indicó que **este checkout principal es la versión final** (no los worktrees de `.claude/worktrees/`, que estaban en `2273a46`).
1. **Costura horizontal en la arena**: la causaba la capa de primer plano `Foreground tendrils` (`DepthLayers2D` en `DeepBackdrop2D.cs`): al alejar la cámara (ortho 5.6) su altura en mosaico superaba una baldosa (10 u) y la textura se repetía en vertical. Ahora la capa se escala entera. Medido en capturas: salto de brillo en la fila 103 de 16 → 5 (`boss_04`) y 11 → 0.5 (`boss_10`).
2. **"Decor sobrante" junto a la casa de Luma** = era el **Santuario del Flujo** (`act1.sanctuary.village`), solapado con la casa. Movido x 50.4 → 48.9 (no se borró nada).
3. `InnerAbyssBossTests`: la captura `boss_00_idle_before` enfoca al Centinela (antes mostraba la Cápsula).
4. **Animación estilo Ori** (`abyss_clips.json`): `run` (inclinación −26°, cabeza nivelada, rebote contacto/paso más marcado, brazo de la espada atrás con la hoja arrastrada en ángulo fijo del mundo), `run_start` (hundirse y empujar), `jump` (agacharse → estirarse → rodillas recogidas, brazos barridos atrás; ya no alza la espada), `apex` (el cuerpo se abre y flota), `fall` (equilibrio: brazos arriba/atrás, piernas sueltas; ya no apunta con la espada). Variantes de Kael más pesadas: `kael.run`, `kael.jump`. `CutoutAnimator2D` resuelve `kael.<clip>` para Kael y expone el nombre lógico sin prefijo (`CurrentClipName`). Generador de los clips: `make_clips.py` en el scratchpad de la sesión (no versionado).
No verificado por humano: sensación en Play Mode; las capturas de test muestran a Cero sin espada (antes de la ceremonia), la versión armada solo se vio en `rig_preview.py` (sin muelles/mezclas). Posible ajuste: el brazo trasero sube algo alto en la carrera por el sobreimpulso del seguimiento.

### Continuación 2026-11-18 — menú al dar Play, retratos NPC, enemigos, carpetas (nada commiteado; suite 27/27)
1. **Play desde cualquier escena abre el menú**: `Editor/Tools/PlayFromMenu.cs` fija `EditorSceneManager.playModeStartScene = SC_Boot` (que carga `SC_MainMenu`). Se desactiva durante tests y en batchmode; conmutador en `Inner Abyss > Play Starts From Menu` (EditorPrefs).
2. **Retratos de NPC en diálogo** (antes: marco vacío negro): `Resources/Npcs/<Luma|Daren|Sira|Orven>/portrait.png` recortados de `concept.png` con `.claude/skills/character-rig/tools/make_npc_portraits.py`; `AbyssDialogueBox.NpcPortrait(nombre)`; un hablante sin retrato no muestra marco. Test: cada NPC tiene retrato.
3. **Enemigos que se atascaban/caían**: `WaveEnemy2D.Patrol` adopta su posición como nuevo territorio si quedó lejos y el camino de vuelta está cortado (antes giraba y pausaba en el sitio para siempre); un enemigo de suelo que cae al vacío (`FallDeathZone2D` o 30 u bajo su origen) muere para que oleadas/compuertas terminen. Diagnóstico: desvío máximo de los fragmentos de los Conductos Profundos 17.9 → 6.6 u.
4. **Carpetas**: `Scripts/Gameplay` (65) repartido en `Scripts/{Enemies,Boss,Combat,Level,World,Narrative,Interaction,Characters}`; en `Gameplay` quedan los 8 scripts de flujo. Constructores → `Editor/Builders`, herramientas → `Editor/Tools`. Archivados (sin referencias): `_Archive/Scenes/SampleScene.unity`, `_Archive/Animations/AC_CharacterMovement.controller`. Borradas carpetas vacías (Scripts/AI, Scripts/Save, ScriptableObjects, Animations/CharacterMovement, Assets/Scenes). GUIDs conservados (cada archivo con su .meta). Lista completa de movimientos: `09_docs/REORGANIZACION_CARPETAS_2026-11-17.json`. No se movió nada de `Resources/` (rutas cargadas por código) ni los `TEMP_*` (aún referenciados por prefabs/escenas).
No verificado por humano: retrato en pantalla durante un diálogo real; Play desde el Editor abierto.

### Continuación 2026-11-18 (2) — Sincronía (F) (nada commiteado; suite 28/28)
`Scripts/Combat/Synchrony2D.cs` (instalada por `GameplayDirector2D.Start`): se despierta tras `act1.coop.first_steps` (flag `synchrony.unlocked`), F con ambos a ≤3.2 u, preparación 0.45 s (ambos se giran, se tienden la mano; clip `synchrony` en `abyss_clips.json`), onda compartida que daña/aturde enemigos (jefe: 2 de daño, sin aturdir) y abre `ISyncTarget2D` (compuerta `kind: "sync"` en `WorldMechanisms2D`), recarga 14 s con indicador F en `AbyssHud`. Mecanismo doble colocado (el usuario pidió elegir sitio): **vesícula gemela** `SyncNode2D` (entrada `sync_node` `act1.sync.vesicle`, x 14.6 y −1.0, segundo escalón de la Escalera de Conductos, justo tras la compuerta cooperativa de `act1.coop.first_steps`) que solo se abre con F y suelta 3 de Mutágeno (pickup persistente `act1.sync.vesicle.reward`). Se descartó x 11: junto a un hundimiento donde los personajes caían. El tipo `sync` de compuerta sigue disponible para Actos posteriores. Suite 28/28. Test: `Editor/Tests/InnerAbyssSynchronyTests.cs`. TASKS F5-03 → En progreso.

### Continuación 2026-11-18 (3) — aldea según el concept art del usuario, diálogos del GDD, build Windows (nada commiteado)
1. **Aldea del Flujo** recompuesta con piezas recortadas de las tres imágenes de concepto del usuario (decisión del usuario): `Resources/Npcs/Village/` (home_pod, home_leaf, heart_tree, shrine_petals, banner, mushroom_glow, far_plaza, far_terraces). Herramientas: `.claude/skills/character-rig/tools/cut_village_pieces.py` (rembg isnet/u2net) y `finish_village_pieces.py` (cierre de huecos, borde suavizado, fundido de cortes del recorte). Código: decor `piece` → `VillagePiece2D` (casas respiran, estandartes se mecen, setas y corazón del árbol laten con luz; escala negativa = espejo), `landmark` con `style` pinta una vista lejana con parallax, `Sanctuary2D` acepta `style` (santuario de pétalos en la aldea). Casas: Luma = vaina (51.9), Orven = hoja (55.2), Daren = hoja en espejo (58.6), Sira = vaina pequeña en la terraza (50.6, 2.4); árbol-corazón detrás (54.7); santuario 48.6 (47.6 rompía el alcance de Kael). Se quitaron las 2 casas genéricas lejanas y el saco del 53. Sin siluetas oscuras de primer plano en la sala `village` (`AtmosphereFx2D`). Las capturas de test movían solo la cámara: el test de la aldea ahora lleva a Cero allí antes de capturar.
2. **Diálogos del GDD §5** (decisión del usuario): P1 (despertar), P2 (Pozo y vista panorámica, `RevealMoment2D` acepta líneas), P3–P5 (ceremonia: tras el rescate, mano, levantarse, espada, con la espada; los controles pasan a avisos del HUD), P6 (primer puzle cooperativo), P7 (Luma, Daren, Sira, Orven), **P8**: «¿Lo conseguimos?» / «El flujo vuelve a moverse…» / «Espera. ¿Eso estaba ahí antes?» / «No lo sé.» (sin «late como yo»).
3. **Build Windows generada** (2026-11-18, Unity cerrado, sin paquetes Aura/MCP/Autopilot; «Build Finished, Result: Success», 267 MB) en `A:/Unity_Projects/InnerAbyss2D_Builds/Windows/InnerAbyss2D.exe` (fuera del repo). Suite final 28/28. La build serializó en `ProjectSettings.asset` los valores por defecto de batching de Standalone. Pendiente: jugar el ejecutable (arranque sin ventana solo mostró el log de memoria, sin errores; no prueba el recorrido). En el Editor abierto con esos paquetes falla `Act1_PlacedEnemiesAreVisibleGroundedAndStable` (enemigos dañados sin ataque del test): sin ellos pasa.

## Acto II — fase 1 (2026-11-19/20): zona A, Raíces del Aliento (vertical slice A01–A04) · suite 29/29 · sin commit (punto de partida: commit 5fe3fa6, tag recovery/pre-act2)
Decisiones del usuario: Acto II como **ampliación de SC_Act1_Prototype** (x > 87), arte de enemigos **recortado de las láminas**, **crear la misión opcional de la flor de Luma** (pendiente, fase B), alcance **completo por fases**.
- Datos: `.claude/skills/level-authoring/tools/author_act2_zone_a.py` (idempotente; todo lo que escribe lleva `"_src": "act2a"`). Salida de la arena: el muro derecho (85.9–87.1) baja a 0.95 y la puerta `act2.door.breath_threshold` (flag del Centinela) abre el paso. Área `act2.area.roots` (terrain `act2`, backdropMix .85, tendrils lila), sector `act2.sector.forest`. Salas a01–a04, escenas 01–04 (reveal `act2.entered` con líneas, `act2.dialogue.breathing`, `act2.dialogue.current`, `act2.rest.first`), santuario `act2.sanctuary.breath` (loto del kit), 2 checkpoints, recompensas, 2 enemigos ligeros, marcadores de C02/B01/B02 futuros.
- Mecánicas nuevas: `AirCurrent2D` (geometry `currents`; compensa la gravedad y lleva a velocidad de ascenso; abajo = descenso suave; motas que respiran), vejiga respirante = mover vertical. Motor: `MoveInput`, `ApplyAirCurrent`, `SetAutomatedVertical`.
- Color por región: texturas `World/Terrain/*_act2.png` (tono −70°), `OrganicTerrain2D.Variant` + `LevelLayout2D.TerrainVariantAt`; la roca de la cueva elige textura por bloque y las bandas de superficie se parten por región. Fondo: `backdropMix` por área. Mapa: límites = unión de sectores.
- Kit del Acto II: 88 piezas separadas por alfa de la lámina del chat (843×632, baja resolución) → usadas solo en fondos/planos medios (`Resources/Npcs/Village/act2/`); **pedir al usuario la lámina original en alta resolución**.
- Tests: `InnerAbyssAct2Tests` (puerta, umbral, revelación, vejiga, corriente sube a ambos y baja con abajo, santuario loto) + tests del Acto I acotados a x < 86.
- Pendiente: validación humana del slice; B01–B06 (doble salto, mirador, flor de Luma), C, D (jefe), enemigos regionales recortados, música.

## Acto II — fase 2 (2026-11-20): zona B, Copas Alveolares (B01–B06) + flor de Luma · suite 29/29 · sin commit (última: 5329aed, tag recovery/act2-zone-a)
- Datos: `.claude/skills/level-authoring/tools/author_act2_zone_b.py` (tag `act2b`; ejecutar DESPUÉS de zona A). Encima de la zona A: B01 tronco (desde lo alto de la corriente de A03), B02 doble salto (escena 06, `grantFlag ability.double_jump`, aviso + autoguardado), B03 opcional con corriente y nicho, B04 Mirador (reveal `act2.mirador` con escena 07 + línea opcional si `act1.quest.luma_flower.done`), B05 Puente de Membranas, B06 Eco Hueco secreto (doble salto; capacidad de energía + núcleo `act2.core.forest`, escena 08). B02→B04 y B03→B05 exigen doble salto (4.3–4.4 u). Atajo: vejiga `act2.mover.refuge_lift` A04↔B02, palanca en B02 (`act2.shortcut.b02`). Área renombrada a «Bosque Respirante» (B está encima de A en x).
- Flor de Luma: `StoryPickup2D` (entrada `story`) `act1.quest.luma_flower` en el Puente de Venas (11.6, 7.9); Luma la pide (líneas añadidas a su primera charla) y agradece con el diálogo `act1.quest.luma_flower.done`.
- Diálogos: `grantFlag`, `message`, `autosave` en `LayoutDialogue2D`/`DialogueTrigger2D`.
- Tests: InnerAbyssAct2Tests ampliado (doble salto para ambos, atajo dormido/despierto, mirador, núcleo, flor); tests del Acto I acotados (salas por área, palanca del Acto I).
- Pendiente: prueba humana (sensación del doble salto, alturas 4.3–4.4 u, lectura de la zona), sólidos aún con forma de losa redondeada (GDD pide anatomía), zona C, zona D, enemigos regionales.

