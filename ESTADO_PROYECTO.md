# ESTADO_PROYECTO.md — Bitácora de INNER ABYSS 2D

**Última actualización:** 2026-11-15
**Rama de trabajo:** `Feature_MasterPlan2D`
**Unity:** 6000.5.5f1 · URP 17.6.0 · PC Windows · 2D lateral
**Reglas del proyecto:** `AGENTS.md` · **Diseño vigente:** `09_docs/GDD_INNER_ABYSS_2D_v4_0.md` · **Checklist:** `09_docs/TASKS_INNER_ABYSS_2D.md`

---

## 1. Cómo se usa esta bitácora

- Es **append-only**: se añaden entradas al final (sección 7). No se borra ni se reescribe historial.
- Toda sesión de agente termina con una entrada: fecha, agente, hecho, **rutas exactas** de lo creado/modificado, evidencia, pendientes y errores.
- Leyenda de estado: ✅ verificado · 🟡 implementado sin verificar en Unity · 🔴 bloqueado · ⬜ pendiente.
- **Nunca** se escribe «funciona» sin evidencia. Compilar no es probar; una captura no es una prueba de gameplay.
- Los estados oficiales de tareas viven en `09_docs/TASKS_INNER_ABYSS_2D.md`; aquí se registra el trabajo y su evidencia.

## 2. Estado verificado en esta sesión (2026-11-15)

| Comprobación | Resultado | Evidencia |
|---|---|---|
| Compilación C# del proyecto | ✅ Sin errores | `check_compile_errors` (2026-11-15) |
| Versión de Unity | ✅ 6000.5.5f1 | `ProjectSettings/ProjectVersion.txt` |
| Rama activa | ✅ `Feature_MasterPlan2D` | `.git/HEAD` |
| Pruebas automáticas | ⬜ No ejecutadas en esta sesión | No afirmar 24/24 sin log nuevo |
| Play Mode / recorrido manual | ⬜ No ejecutado en esta sesión | — |

> Los informes del GDD v4.0 (§15.2) reportan 24/24 pruebas en Unity y capturas en `09_docs/review_captures/prologue_2026-11-14/`. Son **[REPORTADO]**, no re-verificado aquí.

## 3. Inventario de scripts

**Total: 120 scripts de runtime + 14 de Editor** bajo `Assets/_InnerAbyss2D/`.

### 3.1 `Scripts/Core` — 9 archivos (sesión, datos y guardado)
`BalanceConfig` · `BootToMenu` · `GameSaveData` · `GameSession` · `MapGrid` · `MiniJson` · `SaveSystem` · `UnityObjectExtensions2D` · `UpgradeCatalog`

| Script | Rol |
|---|---|
| `GameSession.cs` | Progreso vivo en estático, checkpoint de reintento en memoria, eventos de recursos/mutágeno/progreso. Reset en `SubsystemRegistration`. |
| `SaveSystem.cs` | 3 ranuras + `DebugSlot`, escritura atómica con `.bak`, guardado `_fork` protegido solo por `WriteFork`. |
| `GameSaveData.cs` | Datos serializables del guardado + `Sanitize()`. |
| `BalanceConfig.cs` | Números de balance centralizados (propuestas ajustables). |
| `UpgradeCatalog.cs` | Árboles de mejoras 2 personajes × 3 ramas × 2 niveles. |
| `MiniJson.cs` / `MapGrid.cs` | Parser JSON auxiliar y rejilla del mapa. |

### 3.2 `Scripts/Characters` — 10 archivos (movimiento, alternancia y rig cutout)
`CharacterActiveIndicator2D` · `CharacterAnimationDebug2D` · `CharacterCameraTarget2D` · `CharacterIdentity2D` · `CharacterMotor2D` · `CharacterSwitcher2D` · `CompanionFollower2D` · `CutoutAfterimageFade2D` · `CutoutClipLibrary2D` · `CutoutRig2D`

| Script | Rol |
|---|---|
| `CharacterMotor2D.cs` | Único ejecutor de movimiento Rigidbody2D. Requiere `Rigidbody2D` + `Collider2D` + `CharacterIdentity2D`. Lee el asset de Input System. |
| `CharacterSwitcher2D.cs` | Alternancia Tab; expone `ActiveCharacter` / `Companion` y el bloqueo de cambio. |
| `CompanionFollower2D.cs` | Seguimiento del compañero IA (nunca Game Over). |
| `CharacterIdentity2D.cs` | Identidad Cero/Kael usada por el resto de sistemas. |
| `CutoutRig2D.cs` / `CutoutClipLibrary2D.cs` | Rig visual por piezas y librería de clips desde `Resources/Characters/*.json`. |

### 3.3 `Scripts/Gameplay` — 72 archivos (orquestación, mundo, combate y jefes)
AcidPuddle2D · Act1Exit2D · Act1GameFlow2D · Act1Hud2D · Act1ObjectiveController2D · Act1ProceduralAudio2D · Act1ZoneIntro2D · AmbientLife2D · AmbientMotes2D · BiologicalSamplePickup2D · BossArena2D · BossAudio2D · BossEncounter2D · BossOrb2D · BossRigAnimator2D · BossVfx2D · CaveTerrain2D · CharacterInteraction2D · CharacterPower2D · Checkpoint2D · CollectiblePickup2D · CombatHealth2D · CompanionServices2D · ContactShadow2D · CoopBarrierPuzzle2D · CoopPlateInteractable2D · CoopValveInteractable2D · CrimsonSentinelBoss2D · CutoutAnimator2D · DecorAnimator2D · DeepBackdrop2D · DepthLighting2D · DialogueTrigger2D · EnemyAnimator2D · EnemyArt2D · EnemyFactory2D · EnemyProjectile2D · EnemyWaveSpawner2D · FallDeathZone2D · FlowMechanisms2D · **GameplayDirector2D** · HudPulseAnimation2D · IDamageModifier2D · InfectiousLinkCaster2D · InteractableMessage2D · LandmarkParallax2D · LevelGeometry2D · LevelLayout2D · MapSystem2D · MeleeAttack2D · MemoryCore2D · NpcSpeaker2D · OrganicTerrain2D · ParallaxLayer2D · ParasiteTentacles2D · PowerLoadout2D · PowerVfx2D · PrologueCinematic2D · ProtagonistDefense2D · ResourceNode2D · Sanctuary2D · SentinelEnemy2D · ShortcutBridge2D · SisterSwordCeremony2D · StoryObjectives2D · WarpSprite2D · WaveEnemy2D · WorldArt2D · WorldHealthBar2D · WorldMechanisms2D · WorldPickup2D

| Script | Rol |
|---|---|
| `GameplayDirector2D.cs` | Orquestador de escena auto-instanciado (`[DefaultExecutionOrder(-50)]`). Sesión, recursos, reintentos, locks, mapa, nivel y capa de UI. |
| `LevelLayout2D.cs` / `LevelGeometry2D.cs` | Interpretan `Resources/Levels/<Escena>.json` (áreas, checkpoints, plataformas, NPC…). |
| `CombatHealth2D.cs` | Salud por equipo, invulnerabilidad e impactos; base del daño de protagonistas y enemigos. |
| `MeleeAttack2D.cs` / `ProtagonistDefense2D.cs` | Golpes individuales direccionales/pogo y defensa (parry de Kael / evasión de Cero). |
| `CrimsonSentinelBoss2D.cs` / `BossEncounter2D.cs` | FSM de dos fases del Centinela Carmesí y gestión de barra/arena/activación. |
| `MapSystem2D.cs` / `MemoryCore2D.cs` | Descubrimiento de mapa por habitaciones y Núcleos de Memoria. |
| `Sanctuary2D.cs` / `Checkpoint2D.cs` | Guardado, descanso, árboles de Mutágeno y checkpoints en sitio. |
| `SisterSwordCeremony2D.cs` | Ceremonia de entrega de la espada hermana (bandera `CeroHasSisterSword`). |
| `PrologueCinematic2D.cs` | Secuencia inicial del prólogo (latido → cápsula → despertar). |

> `Act1Hud2D` es el HUD heredado del prototipo; la UI activa la construye `AbyssUiRoot`. No ampliar el HUD legacy.

### 3.4 `Scripts/UI` — 8 archivos
`AudioBusSource` · `AudioSettingsStore` · `CharacterHUDView` · `MainMenuController` · `MenuButtonAudioFeedback2D` · `MenuButtonEffects` · `UIHealthBar` · `UIOverlayPanel`

### 3.5 `Scripts/UI/Abyss` — 21 archivos (UI temática activa)
`AbyssButtonFeedback` · `AbyssCredits` · `AbyssCycleForward` · `AbyssCycleSelector` · `AbyssDeathScreen` · `AbyssDialogueBox` · `AbyssHud` · `AbyssMainMenu` · `AbyssMapScreen` · `AbyssOptionsPanel` · `AbyssPauseMenu` · `AbyssResultsScreen` · `AbyssScreen` · `AbyssSlotMenu` · `AbyssTheme` · **`AbyssUiRoot`** · `AbyssUpgradeScreen` · `AccessibilitySettings` · `MenuSelectionReporter` · `OrganicMapRenderer` · `UpgradeNodeFocus`

`AbyssUiRoot` se registra como `GameplayDirector2D.UiFactory` y construye Canvas + HUD + overlays (diálogo, pausa, mapa, mejoras, muerte, resultados). `Gameplay` **no** referencia `UI`.

### 3.6 `Editor` — 14 archivos
Builders: `ProjectSetupBuilder` · `CharacterMovementSceneBuilder` · `CharacterSwitchSceneBuilder` · `CharacterAnimationAssetBuilder` · `FirstPlayableSceneBuilder` · `Act1VerticalSlicePolisher` · `Act1ExpansionBuilder` · `InnerAbyssTestRunner` · `NormalMapImportRules`
Pruebas: `InnerAbyssCoreTests` · `InnerAbyssAct1IntegrationTests` · `InnerAbyssAct1SmokeTests` · `InnerAbyssBossTests` · `InnerAbyssEnemyBehaviourTests` · `InnerAbyssEnemyArticulationTests`

Carpetas `Scripts/AI`, `Scripts/Combat`, `Scripts/Interaction`, `Scripts/Narrative` y `Scripts/Save` existen **vacías** (reservadas). No crear ahí sin motivo: la lógica actual vive en `Gameplay`.

## 4. Assets y datos no-script relevantes

- `Resources/Levels/SC_Act1_Prototype.json` — nivel del Acto I por datos (áreas con `id`, `minX`, `maxX`, `color`).
- `Resources/Characters/` — `Cero_rig.json`, `Kael_rig.json`, `CrimsonSentinel_rig.json`, `abyss_clips.json` + carpetas de piezas.
- `Resources/Enemies/` — `enemy_profiles.json`, `enemy_clips.json`, `sentinel_clips.json`, sprites y normales.
- `Resources/World/` — terreno, membranas, portales, nodos, pickups, decoración, FX, capas.
- `Resources/Fonts/` — `Cinzel.ttf`, `AlegreyaSans-Regular.ttf` + licencias OFL.
- `Input/InnerAbyss2D.inputactions` — mapas `Gameplay` y `UI`. Los GUID de acciones están referenciados; no regenerar.
- `Assets/DOTween/` — tweening instalado como asset (no figura en `manifest.json`).

## 5. Pendientes abiertos

### 5.1 Bloqueados 🔴
| ID | Pendiente | Bloqueo |
|---|---|---|
| F3-01 / F3-02 | Rig y animación articulada definitiva de Cero y Kael | Faltan capas limpias exportadas (PSD/PSB o PNG por pieza con alfa real). Los candidatos generados tienen damero, halos o anatomía alterada. |
| ENM-04 | Diseño propio del Centinela Inmunológico | Requiere ilustración dedicada; no se acepta recolorear al jefe. |

### 5.2 En progreso P0/P1 🟡 (implementados, sin validación manual completa)
`A1-01…A1-05` (vertical slice) · `BASE-01…BASE-04` (compañero sin Game Over, ataques individuales, checkpoints, defensa) · `SYS-01…SYS-06` (energía, guardado, HUD, mapa, Mutágeno, selector de poderes) · `ACT1-06…ACT1-08` · `WRL-01…WRL-03` · `AI-02` · `ART-10/ART-11` (terreno anatómico, no final) · `ANIM-05` · `STORY-06/STORY-07` · `LEVEL-07` · `UI-10/UI-11`.

### 5.3 No iniciados ⬜
`F4-01…F4-04` (combate completo) · `F5-01…F5-03` (interacción y Sincronía) · `F6-01…F6-03` (narrativa y decisiones) · `F7-01…F7-04` (Actos I–IV completos) · `F8-01/F8-02` (duelo final y dos desenlaces) · `F9-01…F9-03` (UI/audio definitivos) · `F10-01/F10-02` (pruebas y build Windows).

> **Actos II–IV, Sincronía completa y habilidades avanzadas no están confirmados como implementados.** No afirmarlo sin evidencia nueva (GDD §15.2).

## 6. Errores y bloqueos conocidos

| Síntoma | Causa / contexto | Acción correcta |
|---|---|---|
| Compilación estándar por `dotnet` falla | Referencia local ausente `Microsoft.Unity.Analyzers.dll` | Usar la compilación de Unity / `check_compile_errors`. No «arreglar» el `.csproj` generado ni borrar el analyzer. |
| Un builder de Editor no guarda escenas | Editor en **Play Mode** con recarga de dominio desactivada; el helper batch falla | Ejecutar builders solo en modo edición. Repetir el marcador tras salir de Play. |
| `InvalidOperationException` al navegar UI con teclado | `UI/Navigate` devolvía un tipo incompatible | Corregido a `Vector2` con composites `2DVector` (WASD/flechas/gamepad). **Confirmación en Play Mode pendiente.** |
| Estado que «se arrastra» entre sesiones de Play | Recarga de dominio desactivada y estáticos sin reset | Todo sistema estático debe resetearse en `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]`. |
| Arte de personajes rechazado | Hojas con damero opaco, etiquetas, piezas cortadas o anatomía reinterpretada | No integrar. Requiere exportación por capas limpia (ver `CHARACTER_ART_INTEGRATION_REPORT.md`). |
| Ataque hacía daño antes del corte visible | Sincronización ataque/animación | Verificar ventana activa de `MeleeAttack2D` contra el clip antes de dar por cerrado `BASE-02`. |
| Terreno con apariencia de barras rectangulares | Arte procedural provisional | Declararlo provisional; no presentarlo como arte final (GDD §6.1 y §15.4). |
| Escenas sin validación visual | Pendientes `VSP-B03`, `ART-02`, `ART-03` | Revisión humana en Game View antes de marcar completado. |

## 7. Bitácora de entradas

### 2026-11-15 — Aura (documentación de proyecto)
**Hecho:** creación/consolidación de los documentos de raíz que gobiernan el trabajo de agentes.
**Creados / modificados:**
- `AGENTS.md` — reescrito: orden de autoridad, datos verificados del proyecto, estructura de carpetas, arquitectura de runtime (director, niveles por JSON, sesión/guardado, personajes, combate, enemigos/jefes, UI, Editor, Input System), reglas técnicas obligatorias, canon de diseño, protocolo de verificación y reglas de Git.
- `ESTADO_PROYECTO.md` — creado: esta bitácora (estado verificado, inventario de scripts, pendientes, errores y registro de entradas).
**Evidencia:** `check_compile_errors` → sin errores (2026-11-15). Inventario leído del sistema de archivos, no inferido.
**Pendientes abiertos:** los de la sección 5. **Errores nuevos:** ninguno.

---

### Plantilla para nuevas entradas

```
### YYYY-MM-DD — <agente>
**Hecho:** <una línea>
**Creados:** Assets/.../Nuevo.cs — <rol>
**Modificados:** Assets/.../Existente.cs — <qué cambió>
**Evidencia:** compile errors / test / Play Mode / captura (ruta)
**Pendientes abiertos:** <IDs de TASKS o descripción>
**Errores encontrados:** <síntoma, causa, qué se hizo>
```

### 2026-11-15 — Aura (línea base del prólogo)
**Hecho:** investigación de solo lectura de la escena `Assets/_InnerAbyss2D/Scenes/Gameplay/SC_Act1_Prototype.unity`, su layout `Assets/_InnerAbyss2D/Resources/Levels/SC_Act1_Prototype.json`, el guion y los sistemas de prólogo, cápsula y encuentro. La secuencia y geometría se generan parcialmente en runtime; las capturas del 14 de noviembre son históricas, no confirman el estado actual.
**Creados / modificados:** ninguna escena, recurso ni script. Actualizada esta bitácora y registrado el estado del plan `Assets/.Aura/plans/prologo_mar_carmesi_bloques_v1.md`.
**Evidencia:** investigación estática y dependencias de la escena; verificación runtime inconclusa. El primer intento no cargó la escena solicitada; en el segundo la herramienta de verificación informó de un error de modelo y no produjo informe. No hay capturas nuevas ni validación de controles o guardado en esta sesión.
**Pendientes abiertos:** completar la línea base en `SC_Act1_Prototype`, proteger las partidas y verificar apertura, omisión y recuperación de cámara/control antes de modificar el prólogo. El manifest solicita URP 17.6.0 mientras el lock y la lista de paquetes indican 17.5.0; comprobar antes de cambiar dependencias.
**Errores encontrados:** no se obtuvo una sesión verificable en el editor; no se realizaron cambios en el juego.

### 2026-11-15 — Aura (inspección visual de la cápsula)
**Hecho:** iniciada y detenida una sesión directa de `SC_Act1_Prototype` en Unity, sin guardar cambios en la escena, que estaba limpia. Se observaron la cápsula cerrada y abierta: el HUD y superficies jugables aparecen durante la cinemática; Cero se ve parcialmente al lado de la cápsula cerrada.
**Evidencia:** capturas de Game View en `C:/Users/jf745/AppData/Local/AuraForUnity/CapturedImages/38d5a7323b390025/9ed458fe-5494-47bc-9fae-55204503edc3.jpeg` y `C:/Users/jf745/AppData/Local/AuraForUnity/CapturedImages/38d5a7323b390025/650950f0-183b-4de0-9ace-12f85fec7435.jpeg`. Consulta de errores de Console sin resultados. La verificación automática no generó informe y el recorrido u omisión con teclado no se probaron.
**Creados / modificados:** sin cambios en scripts, escenas o assets de juego; actualizados plan y bitácora.
**Pendientes abiertos:** validar recuperación de controles y cámara, omisión y recorrido. Establecer línea base completa antes del bloque de cápsula.
**Errores encontrados:** servicio de verificación no produjo informe; Unity CLI no encontró servidor Pipeline conectado.

### 2026-11-15 — Aura (cápsula y HUD del prólogo, revisión parcial)
**Hecho:** el usuario confirmó que, antes de estos cambios, mantener Saltar para omitir permite mover y saltar con Cero y la cámara lo sigue. Cambios acotados: ocultar el HUD durante el prólogo y devolverlo gradualmente; esconder los renderizadores de Cero hasta la apertura y restaurar su estado previo al abrir u omitir; crear el velo antes del primer frame.
**Modificados:** `Assets/_InnerAbyss2D/Scripts/Gameplay/PrologueCinematic2D.cs`, `Assets/_InnerAbyss2D/Scripts/UI/Abyss/AbyssHud.cs`, este registro y `Assets/.Aura/plans/prologo_mar_carmesi_bloques_v1.md`. No se modificaron la escena ni el guardado de forma intencional.
**Evidencia:** `check_compile_errors` → sin errores. Capturas de Game View: cápsula cerrada sin Cero ni HUD (`C:/Users/jf745/AppData/Local/AuraForUnity/CapturedImages/38d5a7323b390025/4fa50be5-e14d-459b-aa7b-95e351cb1f9a.jpeg`), cápsula abierta con Cero y sin HUD (`C:/Users/jf745/AppData/Local/AuraForUnity/CapturedImages/38d5a7323b390025/f23849d9-57d5-4f88-a3d9-4917edc17c27.jpeg`). Sin errores en la consulta de Console tras Play.
**Pendientes abiertos:** la toma de viaje todavía muestra plataformas (`C:/Users/jf745/AppData/Local/AuraForUnity/CapturedImages/38d5a7323b390025/d46c04dc-e7f9-4f6b-8fe2-1f8212c3e07b.jpeg`); nueva prueba de omisión, restauración gradual de HUD y controles tras los cambios, recorrido completo y aprobación visual humana. La verificación automática no produjo informe y cambió la escena activa; se reabrió `SC_Act1_Prototype` antes de la prueba directa.
**Errores encontrados:** verificación automatizada inconclusa; no se ha demostrado el bloque completo.

### 2026-11-20 — Claude Code (seguimiento Actos I–II)
**Hecho:** Acto I cerrado en contenido; Acto II zonas A y B; arreglado el bloqueo al entrar al Acto II. El seguimiento detallado vive ahora en `09_docs/PROGRESO_DESARROLLO.md`.
**Creados:** `09_docs/PROGRESO_DESARROLLO.md` — estado por actos, commits/etiquetas, decisiones del usuario, errores corregidos y cómo validar.
**Modificados:** `Assets/_InnerAbyss2D/Scripts/Gameplay/Act1GameFlow2D.cs` — el cierre del Acto I ya no abre la pantalla de resultados que bloqueaba el paso al Acto II.
**Evidencia:** `InnerAbyssAct2Tests` en verde en batchmode (incluye la regresión); commits `5fe3fa6`, `5329aed`, `efdde6a`.
**Pendientes abiertos:** prueba humana Actos I–II; zona C y D del Acto II; enemigos regionales; arte del Acto II en alta resolución.
**Errores encontrados:** pantalla de resultados del Acto I con «MENÚ PRINCIPAL» por defecto bloqueaba el paso al este; reemplazada por un aviso discreto.

### 2026-11-22 — Codex (revisión de la carpeta)
**Hecho:** revisión estática de estructura, Git, documentación, datos de nivel, paquetes y cambios locales existentes; no se modificó código, escenas ni recursos de juego.
**Modificados:** `ESTADO_PROYECTO.md` — se añadió esta entrada de revisión. **Creados:** ninguno.
**Evidencia:** `git branch --show-current` → `Feature_MasterPlan2D`; `git status --short` → cambios previos sin confirmar; lectura de `09_docs/GDD_INNER_ABYSS_2D_v4_0.md`, `09_docs/TASKS_INNER_ABYSS_2D.md`, `09_docs/MASTER_PLAN_INNER_ABYSS_2D.md`, `09_docs/PROGRESO_DESARROLLO.md` e informes de fase; parseo de `Assets/_InnerAbyss2D/Resources/Levels/SC_Act1_Prototype.json` → 62 salas (22 Acto I, 19 Acto II, 21 Acto III), sin IDs de sala duplicados; `git diff --check` sin errores; comparación de `Packages/manifest.json` (URP 17.6.0) y `Packages/packages-lock.json` (URP 17.5.0). `check_compile_errors` y `get_unity_editor_state` no pudieron ejecutarse: no hay instancia del Editor conectada. No se ejecutaron tests ni Play Mode.
**Pendientes abiertos:** revisar los seis borrados previos de PNG y `.meta` antes de confirmarlos (sus GUID no se encontraron referenciados bajo `Assets/_InnerAbyss2D/`, pero no se ha verificado importación); sincronizar los estados y la fuente de diseño de `09_docs/TASKS_INNER_ABYSS_2D.md` con GDD v4 y el progreso real; resolver la discrepancia de versión URP sin actualizar paquetes a ciegas; validar los cambios locales de C# y el nuevo test del Acto III en Unity; completar C22–C25 y Acto IV según el plan.
**Errores encontrados:** ausencia de Editor Unity conectado impide certificar compilación, pruebas o Game View en esta revisión. El último `Logs/InnerAbyss_TestResults.txt` local es del 2026-11-18 y no valida los cambios actuales.

### 2026-11-24 — Claude Code (informe de prueba: diálogos, compañero, enemigos, audio, mapa; cierre del Acto III)
**Hecho:** reproducidos y corregidos los cinco problemas del informe de prueba del usuario (2026-11-23), cada uno con causa localizada en código o datos y test de regresión; Acto III completo (C01–C25, E31–E35, Guardián, escenas 01–24) con build de Windows regenerada.
**Modificados:** `Scripts/Characters/CompanionFollower2D.cs` (vigilante de progreso, historial de ruta, bajada y salida de debajo de salientes, salida de encajamientos, saltos aéreos de la IA, memoria de navegación que se borra al cambiar de personaje, apoyo en combate al alcance), `Scripts/Characters/CharacterMotor2D.cs` (`TryAutomatedAirJump`), `Scripts/Gameplay/CompanionServices2D.cs` (el aviso del Nexo no es amenaza; no golpea a un escudado que gira), `Scripts/Enemies/WaveEnemy2D.cs` (`ResetForRespawn`), `Scripts/Narrative/NpcSpeaker2D.cs` y `Scripts/UI/Abyss/AbyssDialogueBox.cs` (retrato por carpeta de arte), `Scripts/UI/Abyss/AbyssMapScreen.cs` (nombres con tamaño constante y sin solapes), `09_docs/PROGRESO_DESARROLLO.md`. **Creados:** `Scripts/Core/AudioListenerGuard2D.cs`, `Resources/Npcs/{Citizen,CityGuard,Healer}/portrait.png`, `Editor/Tests/InnerAbyssCompanionTests.cs`, `Editor/Tests/InnerAbyssPlaytestFixesTests.cs`. Sin cambios en escenas, prefabs, Input Actions ni paquetes.
**Evidencia:** compilación en batchmode de Unity 6000.5.5f1 sin errores (el Editor estaba cerrado: `check_compile_errors` de Aura no disponible). Suite completa sin capturas: 44/46; los dos fallos (`Act1_AtmosphereFramesRoomsWithoutHidingPlay`, `Act1_PlacedEnemiesAreVisibleGroundedAndStable`) son intermitentes: pasan solos y en la secuencia Act III → Atmósfera → Núcleo → Enemigos. Tests nuevos en verde: rutas del compañero (sin reagrupe en C22→C24, C24→C22, C24→C25, torre C15), combate del compañero (golpea a todos los enemigos de suelo, también el Nexo), AudioListener (1 en menú y en juego, 0 avisos), retratos (Mercader, Sanadora, Kael), mapa (sin solapes a zoom 0,7/1,25/2,2/4), reinicio de enemigos. Capturas revisadas: cuadro temático con retrato, mapa a cuatro zooms. Build de Windows: `Build Finished, Result: Success` (`A:/Unity_Projects/InnerAbyss2D_Builds/Windows`); `Packages/manifest.json` y `packages-lock.json` restaurados idénticos tras cada ejecución.
**Pendientes abiertos:** prueba humana en Play Mode del compañero (VSP-A02 / F2-02 siguen «En progreso»); reagrupe discreto aún necesario en las balsas de ácido de C10, el hueco de membranas de C22→C23 y una bajada de C18; arte por piezas del Guardián y de E34/E35; pistas de música CC0 pendientes de copiar por el usuario. La advertencia de Visual Studio es de la preferencia del Editor (ruta `C:\Program Files\Microsoft Visual Studio\18`, carpeta vacía): *Edit › Preferences › External Tools* → VS Code.
**Errores encontrados:** retrato buscado solo por nombre exacto; IA que nunca usaba su doble salto (el motor solo encolaba saltos desde el suelo); compañero quieto sin rescate entre 5 y 13 u; memoria de navegación heredada al cambiar de personaje (rompía la Sincronía en dos tests); enemigos vivos sin reinicio al reaparecer; menús sin AudioListener; nombres del mapa escalados con el contenido.

### 2026-11-27 — Codex (revisión de contexto del proyecto y chats)
**Hecho:** revisión de solo lectura del repositorio, GDD v4.0, plan, tareas, informes de fase y de ambas rutas del Acto IV, datos de nivel, estructura de scripts/pruebas, Git y conversaciones antiguas relevantes de Codex y ChatGPT. No se cambió código, escena, prefab, arte ni estado de tareas.
**Modificados:** `ESTADO_PROYECTO.md` (esta entrada). **Creados:** ninguno.
**Evidencia:** `git branch --show-current` = `Feature_MasterPlan2D`; `git status --short` y `git diff --check` revisados; `ProjectSettings/ProjectVersion.txt` = 6000.5.5f1 y `Packages/manifest.json` = URP 17.6.0; lectura y parseo de `Assets/_InnerAbyss2D/Resources/Levels/SC_Act1_Prototype.json` (98 entradas `rooms`, 130 `links`, 65 `enemies`, 70 `dialogues`); consulta de chats «Revisa la carpeta», «Visión completa del juego», «Revisión del juego» y «Revisión proyecto INNER Abyss», entre otros. No se ejecutó `check_compile_errors`, tests ni Play Mode porque esta sesión fue una auditoría de lectura sin cambios de runtime; el resultado histórico en `Logs/InnerAbyss_TestResults.txt` no valida el HEAD actual.
**Pendientes abiertos:** partida humana completa de los cuatro actos y revisión visual/ritmo; medir las dos huidas y finales a velocidad normal; nueva suite completa tras los ajustes finales de Kael; actualizar las tablas antiguas de `TASKS_INNER_ABYSS_2D.md` y las cabeceras/resúmenes de `PROGRESO_DESARROLLO.md`; integrar música autorizada; revisar los seis borrados locales de PNG y `.meta` antes de confirmarlos.
**Errores o contradicciones encontrados:** `PROGRESO_DESARROLLO.md` aún afirma 55/55, mientras `ACT4_KAEL_ROUTE_REPORT.md` informa 55/58 en la última suite completa (los tests afectados se retocaron después y no consta otra suite completa); `TASKS_INNER_ABYSS_2D.md` mantiene varias filas históricas «Pendiente» pese a trabajo posterior. El epílogo de Cero muestra la caída del planeta según el informe reciente, detalle más fuerte que el desenlace descrito por el GDD v4.0; requiere aclaración canónica antes de cambiarlo. En la build Windows, el ejecutable conserva fecha 2026-11-18 pero los datos tienen fecha 2026-11-26; la fecha del ejecutable por sí sola no demuestra que la build esté desactualizada.


### 2026-11-27 — Claude Code (música de Kevin MacLeod por contexto; rendimiento a 60 fps)
**Hecho:**
- Integradas las alternativas de `09_docs/Soundtrack_References/Downloadable_Alternatives/`: 15 pistas de Kevin MacLeod, CC BY 4.0, una copia por pista y sin modificar. Cubren los cuatro actos, los tres jefes, el duelo final en dos fases, las dos huidas y ambos finales.
- Ampliado el único reproductor, `MusicDirector2D`, para responder a eventos reales:
  - combate de jefe y su fase II, inicio y fin de cada huida, y el final de cada ruta;
  - muerte con la pista congelada, de modo que el reintento no la reinicia;
  - atenuación en pausa, diálogo, cinemática y combate cercano;
  - vuelta al menú, y reanudación de la pista al volver a una región.
- Créditos visibles en el juego y en `09_docs/CREDITOS_MUSICA.md`, con las pistas CC0 antiguas separadas: nunca estuvieron en el proyecto. Las bandas sonoras comerciales son solo referencia.
- Optimizado el gameplay a 60 fps: el mundo fuera de cámara ya no trabaja (decoración, enemigos, sombras y piezas del derrumbe).

**Creados:**
- **Música:** `Assets/_InnerAbyss2D/Resources/Audio/Music/km_{long_road_ahead,ascending_the_vale,fairytale_waltz,colorless_aura,cryptic_sorrow,halls_of_the_undead,rising_game,despair_and_triumph,five_armies,the_descent,division,feral_chase,chase,at_rest,rains_will_fall}.mp3` y sus `.meta`.
- **Importación:** `Assets/_InnerAbyss2D/Editor/Tools/MusicImportRules.cs` (streaming, Vorbis 0,6, sin precarga, carga en segundo plano).
- **Tests:** `Assets/_InnerAbyss2D/Editor/Tests/InnerAbyssMusicTests.cs` y `Assets/_InnerAbyss2D/Editor/Tests/InnerAbyssPerformanceTests.cs`.

**Modificados:**
- **Música y créditos:**
  - `Scripts/Gameplay/MusicDirector2D.cs`;
  - `Scripts/UI/Abyss/AbyssCredits.cs`;
  - `Scripts/UI/Abyss/AbyssUiRoot.cs` (`TimePaused`);
  - `Scripts/Level/CollapseChase2D.cs` (`AnyRunning`, piezas frágiles solo en vista).
- **Rendimiento:**
  - `Scripts/Enemies/WaveEnemy2D.cs` (registro `Enabled`, sueño `Dormant` a más de 34 u y fuera de cámara);
  - `Scripts/Enemies/EnemyAnimator2D.cs`;
  - `Scripts/World/DecorAnimator2D.cs` (`ViewTicker2D`, `IViewTick2D`; `ViewCull2D` sigue aquí);
  - `Scripts/World/VillagePiece2D.cs`;
  - `Scripts/World/ContactShadow2D.cs`.
- **Tests:**
  - comprobaciones de música en `InnerAbyssBossTests.cs`, `InnerAbyssAct2ZoneDTests.cs`, `InnerAbyssAct3Tests.cs` e `InnerAbyssAct4Tests.cs`;
  - espera del teletransporte en `InnerAbyssAtmosphereTests.cs`.
- **Documentación:** `09_docs/CREDITOS_MUSICA.md`, `09_docs/PROGRESO_DESARROLLO.md`, `09_docs/TASKS_INNER_ABYSS_2D.md` (F9-02 → En progreso) y esta entrada.

Sin cambios en escenas, prefabs, Input Actions, paquetes ni ajustes del proyecto. Los MP3 de `09_docs` no se tocaron.

**Evidencia:**
- **Licencias:** las 15 páginas de origen de Incompetech se comprobaron renderizadas en navegador el 27/11/2026: título, Kevin MacLeod y «Creative Commons: By Attribution 4.0».
- **Suite completa en Unity 6000.5.5f1 batchmode:** 59/61. El Editor estaba cerrado; `check_compile_errors` no estaba disponible, y la compilación se verificó con la propia suite y la build.
  - `Companion_HelpsInFightsSafely` falló y pasa aislado: inestable ya conocido.
  - `Act1_AtmosphereFramesRoomsWithoutHidingPlay` medía la posición un frame antes de que se reflejara el teletransporte; corregido el test, pasa.
- **`Music_FollowsActsRoomsPauseDeathVolumeAndMenu`:** el audio suena de verdad en batchmode. Comprobado:
  - pistas correctas al empezar cada acto desde «PROBAR UN ACTO»;
  - sin reinicio entre salas y reanudación al volver de los Laboratorios;
  - atenuación de cinemática (0,75), pausa (0,35) y muerte (0,30), sin reinicio tras el reintento;
  - la opción MÚSICA a 0,25 y a 0;
  - el menú sin música: 0 fuentes.
- **Jefes, huidas, duelo y finales:** sus contextos y pistas se comprobaron dentro de `Boss_FullEncounterRules`, `Act2_ZoneD`, `Act3_Threshold`, `Act4_CeroRoute`, `Act4_KaelRoute`, `Act4_Duel_CeroRoute` y los cuatro tests de final, todos en verde.
- **Rendimiento:** sonda temporal en una build aparte (ya borrada), a 1920×1080 en 8 puntos. CPU por frame de 12,5 a ~7 ms; 60 fps estables, p99 ≈ 17,2 ms.
- **Build de Windows:** `Build Finished, Result: Success` (`A:/Unity_Projects/InnerAbyss2D_Builds/Windows`); manifest y lock restaurados idénticos.

**Pendientes abiertos:**
- Escucha humana de la mezcla: volumen relativo de las 15 pistas, el bucle completo de cada archivo, la música bajo efectos y diálogos.
- Pista para el menú principal, que no tiene ninguna asignada.
- Confirmar los tirones aislados de ~0,5 s vistos solo con la ventana en segundo plano.
- Decidir si se avisa a Kevin MacLeod para la lista blanca de retransmisiones (lo pide la FAQ de Incompetech).
- El reparto Aldea/descubrimiento y el corte tensión/tragedia del Acto IV son propuestas de esta sesión.

**Errores encontrados:**
- La carpeta `Resources/Audio/Music` estaba vacía, aunque los créditos listaban seis pistas CC0.
- `MusicDirector2D` daba la música del Centinela a cualquier jefe que no fuera la Madre.
- Unas 2600 piezas de decoración, ~65 enemigos y ~80 sombras trabajaban cada frame aunque estuvieran lejos de la cámara.

---

## 2026-11-28 — Efectos de sonido (SFX) y visuales (VFX) de las bibliotecas CC0

**Hecho:**
- **Recursos:** 84 de los 86 sonidos de `09_docs/Sound_Effects_Library/` y 13 hojas de efectos creadas a partir de 9 recursos de `09_docs/VFX_Library/`.
- **Respuesta a eventos reales:**
  - movimiento: pasos por superficie, saltos, triple salto de Cero, dash, aterrizaje por velocidad de caída;
  - combate: corte, impacto en el punto de contacto, guardia, parry en ventana, guardia rota;
  - poderes de Cero y de Kael;
  - enemigos y los cuatro jefes;
  - mecanismos, cinemáticas e interfaz.
- **Ambiente por acto:** sonido de fondo y partículas.
- **Opciones:** volúmenes INTERFAZ y AMBIENTE.
- **Música:** no se tocó.
- **Respaldo previo:** commit `9c2a8b9`, etiqueta `recovery/pre-sfx-vfx`.

**Creados:**
- **Código:** `Scripts/Gameplay/Sfx2D.cs`, `Scripts/World/Fx2D.cs`, `Scripts/Characters/CharacterFeedback2D.cs`, `Scripts/Enemies/EnemyFeedback2D.cs`, `Scripts/World/ActAmbience2D.cs`.
- **Editor:** `Editor/Tools/FxImportRules.cs` y `Editor/Tests/InnerAbyssFxTests.cs`.
- **Recursos:** `Resources/Audio/Sfx/` (84 audios y `sfx_bank.json`) y `Resources/Fx/` (13 hojas y `fx_bank.json`).
- **Herramienta:** `.claude/skills/enemy-boss-animation/tools/prepare_fx.py`.
- **Documentación:** `09_docs/SFX_VFX_REPORT.md` y `09_docs/review_captures/sfx_vfx_2026-11-28/`.

**Modificados:**
- **Personajes:** `CharacterMotor2D` (eventos `Jumped`, `Dashed` y `Landed`), `CharacterPower2D` (`PowerEvent`) y `Synchrony2D`.
- **Audio:** `BossAudio2D` (muestras reales por señal) y `Act1ProceduralAudio2D` (sin sonidos duplicados).
- **Jefes y enemigos:** `BossEncounter2D`, `SporeMotherBoss2D`, `ThresholdGuardianBoss2D`, `FinalDuel2D` y `WaveEnemy2D`.
- **Nivel:** `Checkpoint2D`, `FlowMechanisms2D`, `WorldMechanisms2D` y `CollapseChase2D`.
- **Cinemáticas:** `PrologueCinematic2D`, `SisterSwordCeremony2D`, `KaelInjection2D`, `HealingAttempt2D` y `FinalEnding2D`.
- **Interfaz:**
  - `AbyssUiRoot`, `AbyssOptionsPanel`, `AudioSettingsStore`, `AudioBusSource`;
  - `AbyssCredits` (créditos CC0);
  - `AbyssButtonFeedback`, `AbyssCycleSelector`, `MenuButtonAudioFeedback2D`.
- **Arranque:** `GameplayDirector2D`.
- **Documentación:** `PROGRESO_DESARROLLO` y `TASKS` (F9-02 en nota, F9-03 en progreso).

Sin cambios en escenas, prefabs, Input Actions, paquetes ni ajustes del proyecto.

**Evidencia:**
- **Suite completa en Unity 6000.5.5f1 batchmode:** 63/63 en 77 min.
  - `Fx_GameplayFeedbackFollowsRealEvents` comprueba cada sonido y efecto sobre el evento real: ningún paso en el aire, un solo sonido de impacto por golpe, ningún efecto vivo al terminar, y la música y el ambiente siguen sonando.
- **Rendimiento:** sonda temporal en una build aparte (ya borrada), en una RTX 3050 Laptop con i5-12450H, a 1920×1080 en calidad Ultra.
  - 60 fps estables en 8 puntos (p99 ≤ 17,6 ms).
  - CPU de 7,6 a 8,1 ms por frame, frente a 6,8–7,3 ms antes.
  - Con el presupuesto de 80 efectos lleno y sonidos continuos: +0,2 ms.
- **Build de Windows:** `Build Finished, Result: Success`; manifest y lock restaurados idénticos.
- **Capturas:** 10 capturas reales de Game View revisadas. Tras verlas se redujeron el destello del parry y la mancha de la Ruptura.

**Pendientes abiertos:**
- **Escucha humana** de todos los sonidos y de la mezcla. No se pudo oír el audio: los tests verifican qué suena, cuándo y a qué volumen.
- **Revisión a velocidad normal** de los efectos con mando, en los cuatro actos, los jefes y las cinemáticas.
- **Nueva distribución del panel de opciones** (cinco volúmenes): sin captura.
- **Sonidos y arte que faltan:**
  - respiración de la Madre, rugido vocal del Centinela, viento del Acto II;
  - desintegración y sacrificio;
  - barrera propia de Kael;
  - membranas y esporas auténticas.

  Lista completa en el informe.
- Sin commit todavía.

**Errores encontrados:**
- Los sonidos de salto, dash y ataque del Acto I sonaban al pulsar la tecla aunque la acción no ocurriera.
- `ProtagonistDefense2D` se añade al personaje después del arranque, así que la respuesta de defensa se engancha tarde.
- En el código, «precise» es la esquiva precisa de Cero; el parry en ventana de Kael es «parry».

---

## 2026-11-28 — Mando: Sincronía (LB) y elección de poder (cruceta)

**Hecho:**
- La Sincronía y la elección de poder 1/2/3 no tenían botón de mando; con mando no se podían resolver los puzles de Sincronía.
- Ahora la Sincronía va en **LB** y los poderes 1/2/3 en la **cruceta ← ↑ →**, botones libres en el juego.
- Los avisos de la Sincronía dicen «F / LB».

**Modificados:**
- `Input/InnerAbyss2D.inputactions`: 4 entradas nuevas, sin tocar identificadores existentes.
- Avisos: `Synchrony2D`, `SyncNode2D`, `WorldMechanisms2D`.
- Test: `InnerAbyssSynchronyTests`.

**Creados:**
- `Editor/Tests/InnerAbyssInputTests.cs`.
- `09_docs/INVENTARIO_IMPLEMENTADO_2026-11-28.md`, el inventario completo de lo implementado.

**Evidencia:**
- **Tests nuevos:** `Input_EveryGameplayActionOnKeyboardAndGamepad_WithoutGamepadClashes` y la Sincronía activada pulsando LB en un mando virtual: 2/2.
- **Regresión (núcleo, Acto I, compañero):** 23/24. `Companion_FollowsRealRoutesWithoutRegroup` falló en la torre C15 (un reagrupe) y pasa repetido aislado; es inestable por tiempos, ya conocido.

**Pendientes abiertos:**
- Probar con un mando físico.
- Que el HUD (insignias F y 1–3) y el resto de avisos muestren los botones del mando.
- Revisar la navegación de los menús con mando.


## 2026-11-29 — Codex (segunda fase de recursos visuales y SFX)

**Hecho:** auditadas las bibliotecas anteriores (112 PNG y 86 audios) y el informe de integración; descargada y organizada una selección nueva, sin implementación en Unity. Se descartaron candidatos redundantes y una respiración con picos de audio excesivos.

**Creados:** `09_docs/Visual_Audio_Enhancements/ENHANCEMENT_INDEX.md`; `09_docs/Visual_Audio_Enhancements/Advanced_VFX/` (2 hojas de espada, 1 hoja de activación de barrera y 33 cuadros de barrera continua); `09_docs/Visual_Audio_Enhancements/Destruction/Melt_Mask/` (15 PNG); `09_docs/Visual_Audio_Enhancements/Organic_Particles/Smoke30Frames.png`; `09_docs/Visual_Audio_Enhancements/Cinematic_Effects/Dissolve_Mask/` (17 PNG) y `Cinematic_Effects/LICENSE_TRANSITIONS.txt`; `09_docs/Visual_Audio_Enhancements/Shaders/TextureDissolveShader.shadergraph` y `Shaders/LICENSE_MIT.txt`; `09_docs/Visual_Audio_Enhancements/Missing_SFX/` (8 audios). Se preparó `09_docs/Visual_Audio_Enhancements/Boss_Effects/` sin copias redundantes.

**Modificados:** `ESTADO_PROYECTO.md` (esta entrada). Ningún script, escena, prefab, asset de juego, paquete, configuración, música o acto.

**Evidencia:** rama `Feature_MasterPlan2D`; 69 PNG nuevos abiertos y verificados con Pillow (4 con alfa, 65 máscaras/texturas sin alfa), 8 audios decodificados completos con SoundFile y duración positiva, Shader Graph legible como JSON, secuencias completas de 33/17/15 cuadros. SHA-256: sin duplicados internos ni coincidencias exactas con los 112 PNG/86 audios previos o sus copias integradas. Fuentes y licencias CC0/MIT enlazadas en `ENHANCEMENT_INDEX.md`. No se ejecutó compilación, Play Mode ni Game View porque no se modificó ni importó contenido de Unity. No se hizo commit ni cambio de rama.

**Pendientes abiertos:** escucha humana y revisión visual; probar migración del Shader Graph antiguo a Unity 6000.5.5f1/URP 17.6.0 antes de implementarlo; crear arte propio de grietas, membranas, esporas, escombros y restauración; diseñar sonidos específicos de la inyección, desintegración y sacrificio.

**Errores o límites:** `horrorbreathing.ogg` fue descartado por picos superiores a 1,0; la hoja Smoke Aura tiene 1279 px de alto (un píxel menos que cinco filas de 256); las máscaras son de 128×128 y no son VFX terminados; no se verificó compatibilidad del shader en el Editor.

---

## 2026-11-30 — Pulido final, integración selectiva y build de entrega

**Hecho:**
- **Recuperación:** etiqueta `recovery/pre-entrega` (`a411581`) antes de modificar.
- **Segunda colección integrada:** barrera de Kael en bucle con apertura y cierre, medias lunas de los tajos (Cero verde, Kael carmesí, Corte purificador cian), fundido orgánico de Cero en el final de Kael, liberación de contención en el sacrificio de Kael, rugido del Centinela, respiración de la Madre y acentos de agua, hojas y viento.
- **Descartado:** rugido largo, respiración corta, humo, máscaras de ruido y Shader Graph (importa sin errores en Unity 6, pero no se integró).
- **Menús:** «PROBAR UN ACTO» oculto en la build de entrega (sigue en el Editor y en builds de desarrollo). A acepta y B vuelve con mando; Esc y B cierran paneles del menú.
- **Música del menú:** «Cryptic Sorrow» (Kevin MacLeod, reutilizada).
- **Build de entrega:** `A:\Unity_Projects\InnerAbyss2D_Builds\Entrega_2026-11-30\InnerAbyss2D.exe` (Success, arranca sin errores).

**Evidencia:**
- Tests dirigidos en verde, entre ellos los nuevos `InnerAbyssDeliveryTests` (barrera, cortes, pausa con B, guardado completo con Continuar) y el final de Kael.
- Capturas en `09_docs/review_captures/entrega_2026-11-30/`.
- Rendimiento medido de nuevo: CPU de 7,1 a 8,1 ms por frame.

**Pendiente:**
- Repetir la suite completa: la del 30/11 se detuvo a petición del usuario.
- Partida humana con mando físico.
- Navegación del menú en la build: no se pudo verificar porque Windows estaba bloqueado.
- Escucha de los sonidos nuevos.
- Informe: `09_docs/INFORME_ENTREGA_2026-11-30.md`.

---

## 2026-12-03 — Codex (paquetes de diseño del Centinela y mejoras)

**Hecho:** preparadas dos propuestas, sin implementación en Unity: continuidad visual fase I→II del Centinela Carmesí y progresión de las 12 mejoras pasivas por actos. Cuatro imágenes conceptuales del jefe creadas con `image_gen` a partir de la lámina de referencia del proyecto; son referencias, no sprites de producción.

**Creados:** `09_docs/Boss_Act1_Redesign/REDISENO_CENTINELA_CARMESI.md`, `HOJA_TECNICA_PIEZAS.md`, `Centinela_Fase1_Concepto.png`, `Centinela_Fase2_Concepto.png`, `Centinela_Desglose_Conceptual.png`, `Centinela_Transicion_Conceptual.png`; `09_docs/Balance_Act1_Upgrades/PROPUESTA_REBALANCEO.md`.

**Modificados:** `ESTADO_PROYECTO.md` — esta entrada. No se modificaron scripts, escenas, prefabs, recursos de `Assets`, paquetes ni configuración.

**Evidencia:** inspección estática de `UpgradeCatalog.cs`, `BalanceConfig.cs`, `GameSession.cs`, `BossRigAnimator2D.cs`, `CrimsonSentinelBoss2D.cs` y `SC_Act1_Prototype.json`: 12 pasivas a 2/4 Mutágeno (36 total), 25 recogibles de Mutágeno con x<87 por 40 nominales, vesícula por 3 y jefe por 3; el modo visual activo del jefe mezcla dos imágenes integrales. Cuatro PNG guardados y abiertos; 3 RGBA con canal alfa y 1 storyboard RGB. `git diff --check` y parseo de datos de nivel en la verificación de cierre. No procede compilación ni Play Mode al ser solo documentación e imágenes fuera de `Assets`.

**Pendientes abiertos:** revisión humana de los conceptos y del presupuesto propuesto; dibujar capas limpias con pivotes; medir Mutágeno alcanzable en partidas y confirmar costes/actos; implementar y probar en Unity en una sesión posterior. **Errores encontrados:** la hoja modular generada tiene zonas de fondo semitransparente y no sirve como atlas final; el cálculo de 46 es máximo nominal, no accesibilidad demostrada.

---

## 2026-12-03 — Codex (preproducción artística de la Madre de las Esporas)

**Hecho:** revisados el GDD v4, guion del Acto II, datos de D03, rig y comportamiento real de `SporeMotherBoss2D`; preparadas vistas conceptuales de fase I, transición y fase II del mismo cuerpo anclado, una lámina conceptual de los cuatro estados del nódulo, especificación de piezas/pivotes, propuesta visual de ataques existentes, storyboard de derrota e inventario de reutilización. Se distingue en los documentos entre conceptos y sprites de producción.

**Creados:** `09_docs/Boss_Act2_Redesign/REDISENO_MADRE_ESPORAS.md`, `09_docs/Boss_Act2_Redesign/HOJA_TECNICA_PIEZAS.md`, `09_docs/Boss_Act2_Redesign/PROMPTS_GENERACION.md`, `09_docs/Boss_Act2_Redesign/Madre_Fase1_Concepto.png`, `09_docs/Boss_Act2_Redesign/Madre_Transicion_Concepto.png`, `09_docs/Boss_Act2_Redesign/Madre_Fase2_Concepto.png`, `09_docs/Boss_Act2_Redesign/Nodulo_Cuatro_Estados_Concepto.png`.

**Modificados:** `ESTADO_PROYECTO.md` (esta entrada). No se modificaron scripts, escenas, prefabs, recursos de `Assets`, paquetes, configuración, música ni datos de nivel. No se hizo commit ni cambio de rama.

**Evidencia:** `git branch --show-current` → `Feature_MasterPlan2D`; inspección estática de `SporeMotherBoss2D.cs`, `BossEncounter2D.cs`, `SC_Act1_Prototype.json` y 20 recortes `mother_*.png` existentes; cuatro PNG generados con `image_gen`, guardados en `09_docs/Boss_Act2_Redesign/`, abiertos y revisados con canal RGBA y esquinas alfa 0. `git status -- Assets` mantiene solo los cambios preexistentes. No procede compilación, Play Mode ni Game View porque no se cambió Unity.

**Pendientes abiertos:** aprobación humana de la dirección de arte; ilustrar y exportar piezas individuales limpias con pivotes, cuatro estados por cada nódulo, capas de marchitez/grietas y derrota; decidir la sincronización exacta del brote respecto al retroceso de la infección antes de una implementación posterior. **Límites:** las cuatro imágenes son conceptuales, no capas editables ni sprites listos para rigging; no se ha verificado la lectura a tamaño real en Game View.

---

## 2026-12-04 — Codex (piezas de producción artística de la Madre de las Esporas)

**Hecho:** creado un paquete de 48 PNG individuales con alfa bajo `09_docs/Boss_Act2_Redesign/Production_Assets/`, incluyendo cuerpo, ocho rostros, seis pétalos y seis variantes marchitas, raíces y variantes infectadas, tentáculos segmentados, cuatro estados alineados de nódulo, overlays y VFX. Compuestas dos pruebas de fase exclusivamente desde las piezas individuales. Se mantuvieron intactas las ilustraciones conceptuales previas.

**Creados:** `09_docs/Boss_Act2_Redesign/Production_Assets/Body/*.png`, `Face/*.png`, `Petals/*.png`, `Roots/*.png`, `Tentacles/*.png`, `Nodules/*.png`, `Phase_2_Variants/*.png`, `Damage_Overlays/*.png`, `VFX/*.png`; `09_docs/Boss_Act2_Redesign/Production_Assets/Animation_References/Source_Sheets/*.png`, `Composicion_Prueba_Fase1.png`, `Composicion_Prueba_Fase2.png`, `export_cutouts.py`, `normalize_nodules.py`, `assemble_previews.py`, `validate_assets.py`; `09_docs/Boss_Act2_Redesign/Production_Assets/Rig_Specification.md`, `Asset_Manifest.md`, `Quality_Report.md`. La lista exacta de los 48 PNG figura en `Asset_Manifest.md`. No se crearon ni modificaron scripts C# de Unity, escenas o prefabs.

**Modificados:** `ESTADO_PROYECTO.md` (esta entrada). No se modificó `Assets`, paquetes, configuración, combate ni música; sin commit, push ni cambio de rama.

**Evidencia:** `validate_assets.py` abrió 48/48 PNG, confirmó RGBA y transparencia real, dimensión menor ≥512 px, esquinas transparentes y ausencia de duplicados binarios. `assemble_previews.py` produjo dos composiciones de 1600×1300; inspección visual comparada con los conceptos anteriores. Las variantes de pétalo tienen IoU de silueta 0.943–0.959 y las de raíz 0.954–0.976 (alfa >64). `git status` conserva los cambios preexistentes de `Assets` sin intervención en ellos. Compilación, Play Mode y Game View no proceden porque no se importó nada a Unity.

**Pendientes abiertos:** calibrar PPU/pivotes/orden en D03 durante una futura implementación autorizada; retocar solapes de raíces y tentáculos, registro fino de expresiones, proporción del torso, overlays de infección y alineación del brillo, VFX y brote. `Quality_Report.md` distingue los PNG aptos para prototipo de rig de los que aún no alcanzan aprobación artística final. **Errores encontrados:** un primer recorte de la lámina conceptual de nódulos mostraba bordes cortados y fue sustituido por cuatro sprites generados individualmente y alineados; algunas uniones articuladas siguen visibles en las composiciones.

---

## 2026-12-04 — Codex (revisión de solo lectura del Acto III)

**Hecho:** revisados GDD v4, guion y mapa de `09_docs/acto_3/`, planes, inventario, informe de entrega, datos reales del nivel, controlador del Guardián, escena del intento de cura, música, arte y pruebas del Acto III. No se alteró el contenido del acto.

**Archivos creados:** ninguno. **Scripts, escenas y prefabs creados o modificados:** ninguno. **Modificado:** `ESTADO_PROYECTO.md` únicamente por esta entrada obligatoria. Se leyeron `Assets/_InnerAbyss2D/Resources/Levels/SC_Act1_Prototype.json`, `Assets/_InnerAbyss2D/Scripts/Boss/ThresholdGuardianBoss2D.cs`, `Assets/_InnerAbyss2D/Scripts/Narrative/HealingAttempt2D.cs`, `Assets/_InnerAbyss2D/Scripts/Gameplay/MusicDirector2D.cs`, `Assets/_InnerAbyss2D/Editor/Tests/InnerAbyssAct3Tests.cs` e `InnerAbyssAct3PolishTests.cs`; no se modificaron.

**Evidencia:** JSON parseado: 25 salas `a3c01`–`a3c25` con IDs únicos, 43 enlaces con extremos válidos (8 marcados como atajos), 21 enemigos ordinarios, 27 disparadores de diálogo y 13 objetivos del Acto III. `A3_OriginRevealed` exige `A3_GuardianDefeated`; el intento de cura exige la revelación y persiste el desastre solo tras completar la secuencia. Se inspeccionaron `Logs/InnerAbyss_Act3Review.txt` y `InnerAbyss_Act3Polish.txt` (30/11), arte y archivos de música. `get_unity_editor_state` y `check_compile_errors` devolvieron «No Unity Editor instances found»; no se ejecutaron pruebas nuevas ni Play Mode. Rama `Feature_MasterPlan2D`; cambios preexistentes de Git sin tocar.

**Pendientes y diferencias:** el GDD v4 pide regreso a la Aldea del Flujo y enfermedad de Luma en el Acto III, pero el contenido construido vuelve a C11 desde C22 y no muestra ese regreso; requiere decisión narrativa antes de cambiar canon. Documentos de progreso mencionan 22 enemigos, el JSON contiene 21 enemigos ordinarios más el jefe por separado. El Guardián usa cuerpo y dos alas recortados, no un rig final por articulaciones; enemigos E34/E35 y decorado requieren validación visual humana. La duración objetivo no se ha medido. El informe de entrega más reciente comunica 65/67 tests en la suite del 30/11 y ausencia de una repetición completa tras correcciones; `TASKS` conserva el resumen anterior 63/63. Falta partida humana completa del Acto III, captura actual de Game View y validación de compilación/Play Mode con Unity conectado.

---

## 2026-12-04 — Codex (rediseño artístico del Guardián del Umbral, trabajo detenido a petición del usuario)

**Hecho:** auditoría de solo lectura del controlador, arte, hitboxes, cinco patrones y dos fases; generación y organización de 27 PNG individuales y dos composiciones de prueba. Se detuvo el trabajo al recibir la indicación del usuario. No se hicieron commits, push ni cambio de rama.

**Creados:** `09_docs/Boss_Act3_Redesign/Asset_Manifest.md`, `Asset_Metrics.csv`, `Rig_Specification.md`, `Quality_Report.md`, `Animation_References/Animation_Specification.md`, `Animation_References/build_package.py`, `Animation_References/Guardian_Fase_I_Composicion.png`, `Animation_References/Guardian_Fase_II_Composicion.png`, `Source_References/Guardian_Head_Reference_Crop.png` y 27 PNG bajo `09_docs/Boss_Act3_Redesign/Production_Assets/` (rutas exactas en `Asset_Metrics.csv`). **Scripts, escenas y prefabs creados o modificados:** ninguno. **Modificado fuera de esa carpeta:** `ESTADO_PROYECTO.md` por esta entrada obligatoria.

**Evidencia:** Pillow abrió los 27 PNG; 27 huellas SHA-256 distintas, RGBA con alfa variable, esquina transparente y tamaño mayor que 1 KB. Dos composiciones RGBA 1600 × 1300. No procede compilación ni Play Mode al no haber cambios en Unity. Se inspeccionó `ThresholdGuardianBoss2D.cs`; no se modificó. Rama observada: `Feature_MasterPlan2D`.

**Pendientes abiertos:** revisar y retocar solapes de alas, hombros, pies y agarre del arma en las composiciones; decidir si la espada de mano propuesta corresponde al diseño existente; confirmar fidelidad visual con el arte actual; crear normales y clips solo cuando el usuario reanude y autorice la implementación; verificar Game View más adelante. **Límite:** el paquete es apto para prototipo de rig, no está aprobado como arte final. Los cambios preexistentes de `Assets` no se tocaron.

---

## 2026-12-04 — Codex (continuación del paquete artístico del Guardián del Umbral)

**Hecho:** se compararon las piezas con `guardian_full.png` y se sustituyó la primera dirección demasiado acorazada por partes espectrales estrechas y membranosas más próximas al jefe actual. Se reajustaron las cadenas de alas, brazos y piernas por puntos de unión; el faldón cubre parcialmente las caderas como en la imagen vigente. La espada de mano quedó fuera de las composiciones de fase y se documentó solo como propuesta visual separada. No se implementó nada en Unity.

**Creados o modificados en `09_docs/Boss_Act3_Redesign/`:** `Production_Assets/` (27 PNG revisados, rutas y SHA-256 exactos en `Asset_Metrics.csv`), `Animation_References/build_package.py`, `Animation_References/Guardian_Fase_I_Composicion.png`, `Animation_References/Guardian_Fase_II_Composicion.png`, `Animation_References/Wing_Anchor_Study.png`, `Animation_References/Arma_Propuesta_Prueba.png`, `Asset_Manifest.md`, `Rig_Specification.md`, `Quality_Report.md` y `Asset_Metrics.csv`. Se eliminaron únicamente tres láminas temporales de alternativas rechazadas dentro de `Animation_References/`. **Scripts, escenas y prefabs de Unity creados o modificados:** ninguno. **Archivo modificado fuera del paquete:** `ESTADO_PROYECTO.md` por esta entrada obligatoria.

**Evidencia:** `build_package.py` reconstruyó las composiciones desde `Production_Assets/` sin recurrir a los archivos externos de generación. Pillow abrió los 27 PNG: todos RGBA, alfa variable, esquina transparente, tamaño >1 KB y 27 SHA-256 únicos; tamaño total 16.43 MiB. Dos composiciones RGBA de 1600×1300 revisadas visualmente; rama `Feature_MasterPlan2D`. El estado de Git conserva cambios preexistentes en `Assets` sin intervención nuestra. Compilación, Play Mode y Game View no proceden porque no se importó arte a Unity.

**Pendientes:** aprobación visual humana de la nueva interpretación de las zonas ocultas; calibrar PPU, pivotes y solapes en poses extremas; pintar reversos de articulaciones si aparecen huecos; decidir si la espada opcional se usa y, de ser así, crear una mano que cierre sobre su empuñadura; crear normales por pieza; montar y probar los diez clips en una futura implementación autorizada. **Límite:** sprites utilizables para prototipo de rig, no arte final verificado en Game View.

---

## 2026-12-05 — Codex (paquete artístico del Centinela Carmesí)

**Hecho:** auditados el jefe y arena (`CrimsonSentinelBoss2D.cs`, `BossArena2D.cs`), las imágenes v3 de ambas fases, atlas de fragmentos, capturas recientes, informe de 2026-12-03, GDD v4, guion Acto I y procedimiento de los rigs de Madre/Guardián. Se preparó un rig artístico de prueba del mismo cuadrúpedo con cinco composiciones, sin implementación en Unity.

**Rutas creadas/modificadas:** `09_docs/Boss_Act1_Redesign/Production_Assets/` (50 PNG individuales y `sprite_data.json`), `09_docs/Boss_Act1_Redesign/Animation_References/` (`build_production_package.py`, `Animation_Specifications.md`, 5 PNG en `Compositions/`, `Part_Review_Sheet.png` y 15 imágenes de trabajo en `Source_References/`), `09_docs/Boss_Act1_Redesign/Asset_Manifest.md`, `09_docs/Boss_Act1_Redesign/Rig_Specification.md`, `09_docs/Boss_Act1_Redesign/Quality_Report.md`, además de esta entrada en `ESTADO_PROYECTO.md`. **Scripts/escenas/prefabs de Unity modificados:** ninguno. No se tocaron `Assets`, estadísticas, hitboxes, guardado, música ni otros jefes. Sin commit, push o cambio de rama.

**Evidencia:** `build_production_package.py` generó 50 PNG y cinco montajes solo a partir de piezas; Pillow verificó apertura, dimensiones, alfa y pivotes; SHA-256: sin duplicados binarios. Cero archivos opacos, vacíos o con alfa visible en las cuatro esquinas. Se inspeccionaron visualmente las cinco composiciones y la hoja de piezas. Rama `Feature_MasterPlan2D`. La compilación, Play Mode y Game View no proceden porque nada se importó a Unity.

**Pendientes y errores:** las uniones de cuello/codo/rodilla/tobillo, la raíz de membranas y los reversos/bordes de las placas abiertas requieren repintado; las expresiones son luces del ojo, no nueve rostros completos; la anomalía verde requiere limpieza de halo. Los montajes permiten bloqueo de animaciones, pero el arte no está aprobado como final. El GDD aún menciona 18 PV históricos; el proyecto actual documenta 22 PV, sin cambios en este trabajo. El estado de Git ya contenía cambios y eliminaciones ajenos antes de esta sesión; permanecen sin intervención.

---

## 2026-12-05 — Codex (biblioteca artística de personajes secundarios)

**Hecho:** auditados GDD v4, guiones de cuatro actos, nivel `SC_Act1_Prototype.json`, `NpcSpeaker2D.cs`, `AbyssDialogueBox.cs`, conceptos y retratos de NPC y captura de Game View disponible. Se prepararon cutouts articulables de Luma, Daren, Sira y Orven, tres anatomías urbanas compartidas, accesorios de nueve roles, retratos y poses de prueba. No se implementó nada en Unity ni se alteró la historia.

**Rutas creadas/modificadas:** `09_docs/NPC_Redesign/Village/Luma/`, `Village/Daren/`, `Village/Sira/`, `Village/Orven/`, `City/Citizens/`, `City/Guards/`, `City/Porters/`, `City/Merchant/`, `City/Healer/`, `City/Patients/`, `City/Refugees/`, `City/Family/`, `City/Caregivers/`, `Dialogue_Portraits/`, `Animation_References/Source_Sheets/`, `Animation_References/Compositions/`, `09_docs/NPC_Redesign/Animation_References/build_package.py`, `generate_manifest.py`, `validate_package.py`, `Generation_Notes.md`, `09_docs/NPC_Redesign/Asset_Data.json`, `Asset_Manifest.md`, `Rig_Specifications.md`, `Animation_Specifications.md`, `Quality_Report.md`, `Validation_Results.json` y esta entrada de `ESTADO_PROYECTO.md`. Las rutas individuales de los 148 PNG están en `Asset_Manifest.md` y `Asset_Data.json`. **Scripts, escenas y prefabs de Unity creados o modificados:** ninguno. `Assets` se usó solo para lectura.

**Evidencia:** `validate_package.py` abrió 148/148 PNG indexados con alfa real y borde superior transparente; 0 rutas faltantes, 0 diferencias de SHA-256, 0 duplicados binarios. Abrió 36 composiciones y 19 hojas fuente. Se inspeccionaron visualmente reposo, poses narrativas, retratos y los cuatro giros de estrés. Rama `Feature_MasterPlan2D`, sin commit, push ni cambio de rama. Compilación y Play Mode no proceden porque no hubo cambio en Unity; no hay aprobación visual de Game View.

**Pendientes y errores:** repintar cuello y articulaciones de Daren; pulir hombros y velos de Sira; verificar registro de retratos y escala en la interfaz; aumentar variedad de silueta en roles urbanos y ajustar las variantes de cuerpo para recibir rostros; comprobar pivotes, solapamientos y lectura en la escena real antes de arte final. No se encontraron errores de apertura o integridad de PNG. Los cambios y eliminaciones ajenos que ya aparecían en Git no se tocaron.

---

## 2026-12-06 — Codex (auditoría de rutas, huidas y finales del Acto IV)

**Hecho:** revisión de solo lectura del GDD v4, guion completo de Acto IV, planes, tareas, informes de rutas Cero/Kael, progreso, JSON del nivel, código de D2/guardado, persecuciones, duelo, finales, música, pruebas y capturas históricas. Se compararon canon, datos y estado documentado; se entregó resumen detallado al usuario.

**Archivos creados:** ninguno. **Scripts, escenas y prefabs creados o modificados:** ninguno. **Archivo modificado:** `ESTADO_PROYECTO.md` únicamente por esta entrada obligatoria. Se leyeron, sin modificarlos, `09_docs/Acto_4/INNER_ABYSS_Acto_IV_Guion_Completo.md`, `09_docs/ACT4_CERO_ROUTE_REPORT.md`, `09_docs/ACT4_KAEL_ROUTE_REPORT.md`, `09_docs/PROGRESO_DESARROLLO.md`, `Assets/_InnerAbyss2D/Resources/Levels/SC_Act1_Prototype.json`, `Assets/_InnerAbyss2D/Scripts/Narrative/FinalChoice2D.cs`, `FinalEnding2D.cs`, `Assets/_InnerAbyss2D/Scripts/Level/CollapseChase2D.cs`, `KaelEscapeHazards2D.cs`, `Assets/_InnerAbyss2D/Scripts/Boss/FinalDuel2D.cs`, `Assets/_InnerAbyss2D/Scripts/Gameplay/MusicDirector2D.cs`, `Assets/_InnerAbyss2D/Scripts/Core/SaveSystem.cs`, `EndingsProfile.cs` y `Assets/_InnerAbyss2D/Editor/Tests/InnerAbyssAct4Tests.cs`.

**Evidencia:** JSON parseado: 32 registros de sala del Acto IV (22 espacios narrativos, con C05/K05 subdivididos en seis registros cada uno), 10 secciones `act4.chase.green`, 12 `act4.chase.cyan`, 37 enlaces con al menos un extremo del Acto IV y 36 entradas de checkpoint de fuente act4. Código leído: D2 fija ruta/Tab, rival de dos fases, guardado y perfil de los dos finales. Se inspeccionaron cuatro capturas históricas de huidas y epílogos. La bitácora de 2026-12-01 documenta 17/17 pruebas dirigidas en verde tras correcciones de Kael; en esta auditoría no se abrió Unity, no se recompiló ni se ejecutó Play Mode. Rama `Feature_MasterPlan2D`; cambios preexistentes de Git sin tocar. Sin commit, push ni cambio de rama.

**Pendientes y riesgos:** falta prueba humana completa de ambas huidas y del duelo con 48 PV, y revisar los finales a velocidad normal. La build `Entrega_2026-12-01` no incluye los arreglos de huida/duelo de ese día. En D2, `FinalChoiceSnapshot2D.Take()` fija la bandera antes de confirmar la escritura del fork y `FinalThreshold2D.Commit()` no revalida la existencia del archivo si la bandera ya está presente; una escritura fallida podría permitir elegir sin snapshot recuperable. `SaveSystem.WriteInternal()` usa archivo temporal y respaldo, pero borra el destino antes de mover el temporal, por lo que la sustitución no es atómica ante una interrupción. No se alteró el guardado.


---

## 2026-12-06 — Codex (rediseño artístico cinematográfico de los dos finales)

**Hecho:** se auditaron GDD v4, guion del Acto IV, `FinalEnding2D.cs`, `AbyssEndingScreen.cs`, `AbyssTheme.cs`, ilustraciones y capturas existentes, hoja canónica de Cero/Kael y sprites de espadas. Se produjeron 15 nuevas ilustraciones compuestas (C1–C7, K1–K8) y dos hojas maestras; C2 y C6 se regeneraron para corregir su correspondencia con el orden y la escala del final real. No se implementó nada en Unity.

**Rutas creadas:** `09_docs/Final_Endings_Redesign/Cero_Ending/C1.png` a `C7.png`; `09_docs/Final_Endings_Redesign/Kael_Ending/K1.png` a `K8.png`; `09_docs/Final_Endings_Redesign/References/Character_And_Swords_Master.png`, `Environment_Materials_Master.png`, `Palette_Lighting.md`; `09_docs/Final_Endings_Redesign/Storyboard/Sequence_Notes.md`; `09_docs/Final_Endings_Redesign/Art_Direction.md`, `Scene_Manifest.md`, `Quality_Report.md`. **Archivo modificado fuera del paquete:** `ESTADO_PROYECTO.md` únicamente por esta entrada. **Scripts, escenas y prefabs creados o modificados:** ninguno. No se tocaron `Assets`, música, diálogos, mecánicas ni guardados. Sin commit, push o cambio de rama.

**Evidencia:** Pillow abrió y verificó 17/17 PNG: todos RGB 1672×941, 17 hashes SHA-256 distintos, tamaños mayores de 1,9 MB. Se inspeccionaron visualmente las imágenes y se comparó su secuencia con las marcas C/K de `FinalEnding2D.cs`. El sistema usa lienzo de referencia 1920×1080 y encuadre `Cover`; la relación de aspecto de los PNG difiere ~0,06 %. Rama `Feature_MasterPlan2D`. No proceden compilación ni Play Mode porque no hubo cambios de Unity; no existe validación en Game View.

**Pendientes y errores:** corregir o justificar el equipo técnico visible en los fondos de C1/K1; comprobar proporciones y espadas a tamaño de presentación; decidir planos y capas adicionales para las etapas que hoy usan varios `Shot` (en especial C4–C6, K3–K6); verificar espacio de subtítulos y paneos en Game View; evaluación visual humana y posible simplificación del detalle pictórico para armonizar con el juego 2D. `Quality_Report.md` registra los límites por escena. No hubo errores de apertura de archivos. Los cambios preexistentes de Git en otras rutas permanecieron intactos.

---

## 2026-12-06 — Codex (sustitución artística de los dos finales)

**Hecho:** a petición expresa del usuario se retiró el paquete de ilustraciones anterior de `09_docs/Final_Endings_Redesign/` y se sustituyó por 15 escenas y dos referencias maestras nuevas de tinta/aguada desaturada. Se usaron las dos imágenes aportadas por el usuario solo para atmósfera y trazo, conservando el diseño canónico de Cero, Kael y las espadas. Se eliminaron también 20 archivos temporales exactos de generación de la versión descartada en `C:\Users\jf745\.codex\generated_images\01a21d09-cb16-7712-bdd8-e8b9419c186b\`; no se tocaron otros archivos de esa carpeta. La narración C1–C7 y K1–K8 no cambió.

**Rutas creadas o sustituidas:** `09_docs/Final_Endings_Redesign/Cero_Ending/C1.png` a `C7.png`; `09_docs/Final_Endings_Redesign/Kael_Ending/K1.png` a `K8.png`; `09_docs/Final_Endings_Redesign/References/Character_And_Swords_Master.png`, `Environment_Materials_Master.png`, `Palette_Lighting.md`; `09_docs/Final_Endings_Redesign/Storyboard/Sequence_Notes.md`; `09_docs/Final_Endings_Redesign/Art_Direction.md`, `Scene_Manifest.md`, `Quality_Report.md`; y esta entrada de `ESTADO_PROYECTO.md`. **Scripts, escenas, prefabs y otros archivos de Unity modificados:** ninguno. No hubo commit, push ni cambio de rama.

**Evidencia:** se eliminaron 22 archivos anteriores del paquete y se entregaron 22 archivos nuevos (15 escenas, dos hojas maestras, cinco documentos). Pillow verificó apertura de 17/17 PNG RGB; las 15 escenas son 1672×941 y la hoja de personajes 1536×1024; 17/17 SHA-256 distintos. Se inspeccionaron visualmente escenas clave de ambos finales, incluida progresión C4–C7 y laboratorio K7–K8. Rama `Feature_MasterPlan2D`. El estado de Git contenía eliminaciones y cambios ajenos en `Assets` antes de esta tarea; no se intervinieron. Compilación, Play Mode y Game View no proceden porque no se importó ni alteró nada en Unity.

**Pendientes y errores:** revisión humana del nuevo tono; validar recorte `Cover` y franja de subtítulos en Game View cuando se autorice la integración; definir planos extra/capas para etapas con varios `Shot`; evaluar si la red orgánica de C6 debe reducirse aún más. La primera prueba de C2 mezcló escenarios de la hoja de entornos y fue descartada antes de entregar; la versión final respeta el santuario y el momento posterior a Kael. No se encontraron errores de integridad en los PNG entregados.
---

## 2026-12-06 — Codex (auditoría de enemigos e ilustraciones del Acto I)

**Hecho:** revisión de las cinco especies ordinarias del Acto I y del Centinela Carmesí: canon del GDD v4, distribución en el JSON de nivel, prefabs y oleadas de la escena, perfiles y clips de animación, IA, hitboxes, sprites v2, rig articulado v4 y capturas existentes. No se cambió contenido de Unity.

**Rutas creadas:** ninguna. **Scripts, escenas, prefabs, ilustraciones y datos creados o modificados:** ninguno. **Ruta modificada:** `ESTADO_PROYECTO.md` (esta entrada obligatoria). Se leyeron `09_docs/GDD_INNER_ABYSS_2D_v4_0.md`, `09_docs/TASKS_INNER_ABYSS_2D.md`, `09_docs/MASTER_PLAN_INNER_ABYSS_2D.md`, `09_docs/ACT1_EXPANSION_REPORT.md`, `09_docs/FIRST_PLAYABLE_REPORT.md`, `09_docs/CHARACTER_ART_INTEGRATION_REPORT.md`, `09_docs/VERTICAL_SLICE_POLISH_REPORT.md`, `09_docs/INFORME_CENTINELA_ARTICULADO_2026-12-05.md`, `Assets/_InnerAbyss2D/Resources/Levels/SC_Act1_Prototype.json`, `Assets/_InnerAbyss2D/Resources/Enemies/enemy_profiles.json`, `enemy_clips.json`, `Assets/_InnerAbyss2D/Resources/Enemies/v2/`, `v4/`, `Assets/_InnerAbyss2D/Scenes/Gameplay/SC_Act1_Prototype.unity`, `Assets/_InnerAbyss2D/Prefabs/Enemies/PF_CrimsonSentinel.prefab` y scripts de enemigos, jefe y nivel.

**Evidencia:** el JSON contiene 17 enemigos ordinarios del Acto I: 6 fragmentos, 5 parásitos, 2 centinelas inmunológicos, 2 entidades de esporas y 2 macrófagos; el jefe está definido aparte con 22 PV. Los cinco perfiles activos apuntan a PNG v2 recortados y animados por deformación de malla; el inmunológico tiene escudo separado. El Centinela carga primero `Resources/Enemies/v4/sentinel_rig.json` y 50 piezas originales preparadas como rig de 46 renderers, con 29 mapas normales; el prefab antiguo conserva `SentinelEnemy2D`, que `BossEncounter2D` reemplaza por `CrimsonSentinelBoss2D` al cargar el nivel. El informe de 2026-12-05 registra 11/11 pruebas dirigidas y 21 capturas del jefe; son evidencia histórica, no una prueba ejecutada ahora. La escena define cuatro oleadas con 10 apariciones nominales, pero `EnemyWaveSpawner2D.InQuietZone` descarta las dos últimas oleadas en x40–87/y>-12; quedan hasta cinco apariciones de oleadas de las dos primeras, sujetas al estado de partida. Se inspeccionaron PNG y capturas históricas; no se abrió Unity ni se ejecutaron compilación, Play Mode o Game View nuevos. Rama `Feature_MasterPlan2D`; no hubo commit ni push.

**Pendientes y diferencias:** validar en Game View actual la lectura de las cinco especies, la separación visual entre fragmento y macrófago y las animaciones del jefe a velocidad normal. Los cinco enemigos comunes son una ilustración compuesta por cuerpo (más escudo en el inmunológico y apéndices simulados en el parásito), no rigs de piezas independientes. El GDD menciona 18 PV orientativos para el jefe y el JSON usa 22. Las seis eliminaciones de arte de personajes y otros cambios preexistentes de Git estaban presentes antes de esta auditoría y no se tocaron.

---

## 2026-12-06 — Codex (paquete artístico por piezas de enemigos comunes Acto I)

**Hecho:** se generaron cinco hojas transparentes con `image_gen`, guiadas por los PNG v2 del juego como referencia de identidad; se exportaron 60 PNG anatómicos independientes, 29 composiciones hechas solo con esas piezas y cinco vistas comparativas. Se documentaron pivotes, jerarquías, orden de dibujo, animación y límites de calidad. No se integró nada en Unity ni se cambiaron mecánicas.

**Rutas creadas:** `09_docs/Enemies_Act1_Redesign/Production_Assets/{Fragmento_Adaptativo,Macrofago_Rastreador,Centinela_Inmunologico,Entidad_de_Esporas,Parasito_Flotante}/` (12 PNG por carpeta); `09_docs/Enemies_Act1_Redesign/Source_Sheets/` (5 PNG); `09_docs/Enemies_Act1_Redesign/Compositions/` (29 PNG); `09_docs/Enemies_Act1_Redesign/References/` (5 PNG); `09_docs/Enemies_Act1_Redesign/Asset_Manifest.md`, `Rig_Specifications.md`, `Animation_Specifications.md`, `Quality_Report.md`, `Generation_Prompts.md`, `Validation_Results.json` y `build_package.py`. **Archivo modificado fuera del paquete:** `ESTADO_PROYECTO.md` solo por esta entrada. **Scripts, escenas, prefabs, JSON del juego y `Assets` creados o modificados:** ninguno. Sin commit, push ni cambio de rama; rama `Feature_MasterPlan2D`.

**Evidencia:** `build_package.py` se ejecutó satisfactoriamente. `Validation_Results.json` confirma 99/99 PNG esperados presentes y abribles con tamaño válido: 60 piezas, 29 composiciones, cinco vistas y cinco hojas. Los 60 PNG de piezas son RGBA con alfa 0–255 y SHA-256 distintos; las 29 composiciones también tienen hashes distintos. Se inspeccionaron visualmente vistas de las cinco criaturas, variantes del Fragmento, ataques de Macrófago/Centinela/Parásito y secuencia de Esporas (idle, carga, apertura, disparo, recuperación). Se verificó sintaxis de `build_package.py` con `python -m py_compile`. No proceden compilación Unity, Play Mode ni Game View porque no hubo cambios en Unity.

**Pendientes y errores:** reparar tapas circulares visibles en articulaciones, ajustar pivotes y escudo, comprobar siluetas y detalle a escala de Game View, revisar halos residuales y superficies ocultas antes de aprobar arte final. El paquete permite montar un prototipo de rig, no demuestra animación final. `python -m py_compile` creó `09_docs/Enemies_Act1_Redesign/__pycache__/build_package.cpython-311.pyc`; el intento de retirar ese caché exacto con `Remove-Item` fue rechazado automáticamente por la política de ejecución. Se dejó intacto y se informa al usuario. Los cambios de Git preexistentes fuera de este paquete no se tocaron.

---

## 2026-12-06 — Codex (paquete artístico por piezas de enemigos comunes del Acto II)

**Hecho:** se auditaron el GDD v4, el guion y bestiario del Acto II, perfiles/clips, imágenes regionales, IA de los seis perfiles y cuatro Raíces Enfermas, así como el paquete previo del Acto I. Se generaron siete hojas de piezas anatómicas transparentes; se aislaron 88 PNG individuales y se montaron 46 poses de prueba únicamente a partir de esas piezas. Se documentaron jerarquía, pivotes, orden, escala relativa de composición, animaciones y límites de calidad. No se implementó nada en Unity.

**Rutas creadas:** `09_docs/Enemies_Act2_Redesign/Production_Assets/{Esporita_Errante,Medusa_Volatil,Guardian_Alveolar,Rastreador_del_Bosque,Entidad_Explosiva,Hongo_del_Bosque,Raiz_Enferma}/` (88 PNG en total), `09_docs/Enemies_Act2_Redesign/Compositions/` (46 PNG), `09_docs/Enemies_Act2_Redesign/References/Source_Sheets/` (7 PNG), `09_docs/Enemies_Act2_Redesign/References/` (7 vistas generales y una comparación de siluetas), `09_docs/Enemies_Act2_Redesign/Asset_Manifest.md`, `Rig_Specifications.md`, `Animation_Specifications.md`, `Quality_Report.md`, `Validation_Results.json`, `build_package.py`. **Archivo modificado fuera del paquete:** `ESTADO_PROYECTO.md` solo por esta entrada obligatoria. **Scripts, escenas, prefabs, datos del juego y archivos de `Assets` creados o modificados por esta tarea:** ninguno. Rama `Feature_MasterPlan2D`; sin commit, push ni cambio de rama.

**Evidencia:** `python 09_docs/Enemies_Act2_Redesign/build_package.py` terminó correctamente. `Validation_Results.json` registra 149/149 PNG abribles y de tamaño válido, 88 piezas RGBA con alfa real 0–255, 0 duplicados binarios de piezas y 46 composiciones distintas. Se inspeccionaron visualmente las siete vistas generales, la comparación de siluetas y el agarre del escudo en pose neutral; se corrigió una asignación cruzada de tres hojas fuente antes de cerrar el paquete. La Entidad `a2_burst` se documentó como torreta de proyectiles, sin inventar autoexplosión. Compilación Unity, Play Mode y Game View no proceden porque no se alteró Unity.

**Pendientes y defectos:** probar en Unity los pivotes, PPU, contacto de articulaciones, agarre de escudo durante toda la animación, curvatura de la Raíz, legibilidad a escala de juego y sincronización con hitboxes y ventanas de ataque actuales. Faltan poses pintadas de muerte, reversos y oclusiones para flexiones extremas; pueden quedar halos finos que exijan retoque al 100 %. Las piezas son aptas para montaje técnico de prueba, no están aprobadas como arte final. Los cambios preexistentes de Git en otras rutas quedaron intactos.

---

## 2026-12-06 — Codex (auditoría integral de Acto III, Ciudad de Carne)

**Hecho:** revisión de solo lectura del GDD v4, guion y mapa del Acto III, planes y tareas, progreso, JSON del nivel, perfiles/clips y arte de enemigos, lógica de habilidades, NPC, música, peligro de la enfermería, controlador y rig del Guardián, informe de pruebas y capturas históricas de Game View. Se preparó para el usuario un informe detallado de estructura, jugabilidad, narrativa, enemigos, ilustraciones, jefe, estado y discrepancias. No se cambió Unity.

**Archivos creados:** ninguno. **Scripts, escenas, prefabs, datos, arte y audio creados o modificados:** ninguno. **Archivo modificado:** `ESTADO_PROYECTO.md` únicamente por esta entrada obligatoria. Se leyeron `09_docs/GDD_INNER_ABYSS_2D_v4_0.md`, `09_docs/acto_3/INNER_ABYSS_Acto_III_Guion_Mapa_Claude.md`, `09_docs/PROGRESO_DESARROLLO.md`, `09_docs/TASKS_INNER_ABYSS_2D.md`, `09_docs/MASTER_PLAN_INNER_ABYSS_2D.md`, `09_docs/INFORME_GUARDIAN_UMBRAL_2026-12-05.md`, `Assets/_InnerAbyss2D/Resources/Levels/SC_Act1_Prototype.json`, `Assets/_InnerAbyss2D/Resources/Enemies/enemy_profiles.json`, imágenes `Resources/Enemies/act3/`, `Assets/_InnerAbyss2D/Scripts/Enemies/{EnemyFactory2D,EnemyAnimator2D,EnemyRig2D,WaveEnemy2D}.cs`, `Assets/_InnerAbyss2D/Scripts/Boss/{ThresholdGuardianBoss2D,GuardianRig2D}.cs`, `Assets/_InnerAbyss2D/Scripts/Narrative/{NpcSpeaker2D,HealingAttempt2D}.cs`, `Assets/_InnerAbyss2D/Scripts/Gameplay/MusicDirector2D.cs`, y capturas `09_docs/review_captures/guardian_v2_2026-12-05/`.

**Evidencia:** se parseó el JSON actual: 25 salas C01–C25, 5 áreas, 42 enlaces de fuente act3, 64 entradas (23 NPC, 19 checkpoints, 5 santuarios, 8 mutágenos, mejoras y eventos), 27 diálogos y 21 enemigos colocados (6 fragmentos urbanos, 2 patrulleros, 4 cuchillas, 4 nexos, 2 autómatas y 3 parásitos reutilizados), además del jefe como entrada separada. Los cinco perfiles regionales `a3_*` aún usan un PNG completo con deformación de malla, sin `rig`; el Guardián sí carga `GuardianRig2D` de 30 piezas y conserva 26 PV y cinco patrones. Se abrieron los cinco sprites actuales y dos capturas históricas de las fases del jefe. Los informes previos registran 12/12 pruebas de regresión del rig y 63/63 de la suite de campaña en fechas anteriores; no se ejecutaron pruebas nuevas, compilación ni Play Mode en esta auditoría. Rama `Feature_MasterPlan2D`; sin commit, push ni cambio de rama.

**Diferencias y pendientes:** `PROGRESO_DESARROLLO.md` afirma 22 enemigos tras pulido, pero el JSON actual contiene 21; el GDD v4 exige un retorno a la Aldea del Flujo con Luma enferma y Daren protector, mientras la ruta implementada no regresa allí (ya reconocido en el progreso). Dos colocaciones hostiles de C23 no llevan `hideFlag` para el desastre aunque el informe histórico afirma que el distrito posterior queda sin enemigos; verificar en Play Mode. El arte de los cinco enemigos comunes sigue siendo ilustración entera deformada; falta rig por piezas. El Guardián requiere aprobación humana en movimiento; falta partida humana completa del Acto III. Otros cambios preexistentes de Git, incluidos los del Acto II, quedaron intactos.

---

## 2026-12-06 — Codex (paquete artístico de enemigos regionales del Acto III)

**Hecho:** se revisaron GDD v4, guion y nivel del Acto III, perfiles/clips, sprites actuales, IA y paquetes artísticos de los Actos I y II. Se generaron cinco hojas de anatomía con transparencia, se exportaron 80 PNG individuales (16 por especie) y se montaron 52 poses de prueba usando solo esos PNG. Se corrigió una clasificación errónea de la hoja de la Cuchilla: una hoz adicional quedó como variante excluida, con dos hoces visibles. No se implementó nada en Unity ni se cambiaron mecánicas.

**Rutas creadas:** `09_docs/Enemies_Act3_Redesign/Production_Assets/{Fragmento_Urbano,Patrullero_Inmunologico,Cuchilla_de_Tejido,Nexo_Infeccioso,Automata_de_Contencion}/` (80 PNG); `09_docs/Enemies_Act3_Redesign/Compositions/` (52 PNG); `09_docs/Enemies_Act3_Redesign/References/Source_Sheets/` (5 PNG); `09_docs/Enemies_Act3_Redesign/References/` (5 vistas generales y una comparación de siluetas); `09_docs/Enemies_Act3_Redesign/{Asset_Manifest.md,Rig_Specifications.md,Animation_Specifications.md,Quality_Report.md,Generation_Notes.md,Validation_Results.json,build_package.py}`. **Archivo modificado fuera del paquete:** `ESTADO_PROYECTO.md` solo por esta entrada obligatoria. **Scripts, escenas, prefabs, JSON del juego y archivos de `Assets` creados o modificados por esta tarea:** ninguno. Rama `Feature_MasterPlan2D`; sin commit ni push.

**Evidencia:** `python 09_docs/Enemies_Act3_Redesign/build_package.py` terminó correctamente. `Validation_Results.json` registra 143/143 PNG presentes, abribles y de tamaño válido; 80 piezas RGBA con alpha real (mínimo 0, máximo >= 200), SHA-256 únicos; 52 montajes binariamente distintos. Se verificaron por separado enlaces Markdown, hashes de piezas y apertura de todos los PNG: PASS. Se inspeccionaron visualmente las cinco hojas fuente, cinco montajes generales y comparación de siluetas. Las 52 poses tienen una sola región opaca grande al umbral medido tras recolocar seis casos detectados inicialmente; persisten uniones pintadas abiertas. No procede compilación Unity, Play Mode ni Game View porque no se modificó Unity.

**Pendientes y defectos:** repintar superficies ocultas y tapas de articulación; repintar uniones en seis poses extremas ya recolocadas (Fragmento `recover`, Patrullero `bash` y `death`, Cuchilla `windup`, Nexo `burst` y `death`); revisar cadera de Cuchilla, tramos del tallo del Nexo, VFX de interrupción y pisotón, pivotes/PPU/sorting/orientación y lectura a escala de Game View. Recursos aptos para montaje técnico de prueba; arte final no aprobado. Los cambios de Git preexistentes fuera de este paquete no se tocaron.

---

## 2026-12-07 — Codex (revisión para prueba de curso y encuesta)

**Hecho:** revisión de solo lectura del estado de la campaña, GDD v4, planes, informes de los cuatro actos, estructura de nivel, controles, dos rutas y finales, y entrega de Windows para preparar una prueba de 30–60 minutos. Se creó y publicó en Google Forms la encuesta «INNER ABYSS 2D — prueba del curso · 7 de diciembre de 2026», con 18 preguntas (16 obligatorias y dos comentarios opcionales) sobre recorrido, controles, orientación, combate, dificultad, legibilidad, sonido, personajes, valoración e incidencias. Enlace para participantes: https://docs.google.com/forms/d/e/1FAIpQLSfobGo8doDPov5tq6IiA2JibZ96ovQyBjFPVpXmphfJxi7eHg/viewform?usp=publish-editor . No recopila direcciones de correo ni exige una respuesta por cuenta.

**Rutas creadas en el proyecto:** ninguna. **Scripts, escenas, prefabs, JSON, arte, audio, GDD y configuración creados o modificados:** ninguno. **Ruta modificada:** `ESTADO_PROYECTO.md` solo por esta entrada obligatoria. La build revisada está fuera del repositorio: `A:\Unity_Projects\InnerAbyss2D_Builds\Entrega_2026-12-07\` (se debe distribuir la carpeta completa). Rama `Feature_MasterPlan2D`; sin commit, push ni cambio de rama. Los cambios de Git preexistentes quedaron intactos.

**Evidencia:** el ejecutable `A:\Unity_Projects\InnerAbyss2D_Builds\Entrega_2026-12-07\InnerAbyss2D.exe` existe, mide 667648 bytes y tiene fecha de modificación 2026-12-07 08:56; los archivos `InnerAbyss2D_Data`, `MonoBleedingEdge` y `UnityPlayer.dll` acompañan a la entrega. El historial de build indica éxito y una prueba de arranque previa de 30 s sin excepción; no equivale a una partida humana completa. El formulario figura como «Publicado», el enlace de participante carga las 18 preguntas y el botón «Enviar», y la pestaña Respuestas muestra 0 respuestas antes de la prueba. No se ejecutaron compilación, Play Mode ni pruebas de Unity nuevas porque no se modificó el juego.

**Pendientes y errores:** realizar la prueba humana de hoy, recopilar las respuestas y revisar por separado bloqueos, claridad, dificultad y arte/sonido; los resultados de automatización y el arranque breve no validan toda la campaña ni ambos finales en una sesión real. No se encontraron errores nuevos durante esta preparación.

---

## 2026-12-07 — Codex (auditoría integral del Acto IV)

**Hecho:** revisión de solo lectura del Santuario del Pulso y Núcleo del Origen: GDD v4, guion, informes de las dos rutas, estado de tareas, JSON real del nivel, cinco perfiles de enemigos, IA, sprites y mapas normales, último puzle de Sincronía, inyección, elección D2, dos persecuciones, duelo final, dos finales, música, pruebas históricas y capturas existentes. No se abrió ni modificó Unity.

**Rutas creadas:** ninguna. **Scripts, escenas, prefabs, datos, arte y audio creados o modificados:** ninguno. **Ruta modificada:** `ESTADO_PROYECTO.md` solo por esta entrada obligatoria. Se leyeron `09_docs/GDD_INNER_ABYSS_2D_v4_0.md`, `09_docs/Acto_4/INNER_ABYSS_Acto_IV_Guion_Completo.md`, `09_docs/ACT4_CERO_ROUTE_REPORT.md`, `09_docs/ACT4_KAEL_ROUTE_REPORT.md`, `09_docs/PROGRESO_DESARROLLO.md`, `09_docs/TASKS_INNER_ABYSS_2D.md`, `09_docs/MASTER_PLAN_INNER_ABYSS_2D.md`, `09_docs/Final_Endings_Redesign/Quality_Report.md`, `09_docs/CREDITOS_MUSICA.md`, `Assets/_InnerAbyss2D/Resources/Levels/SC_Act1_Prototype.json`, `Assets/_InnerAbyss2D/Resources/Enemies/enemy_profiles.json`, PNG de `Assets/_InnerAbyss2D/Resources/Enemies/act4/` y `Assets/_InnerAbyss2D/Resources/Cinematics/Finales/`, scripts `Enemies/{EnemyFactory2D,EnemyAnimator2D,WaveEnemy2D}.cs`, `Boss/FinalDuel2D.cs`, `Narrative/{FinalChoice2D,FinalEnding2D}.cs`, `Level/{CollapseChase2D,KaelEscapeHazards2D}.cs`, `Gameplay/MusicDirector2D.cs` y capturas históricas en `09_docs/review_captures/`. Rama `Feature_MasterPlan2D`; sin commit, push ni cambio de rama.

**Evidencia:** el JSON contiene 32 registros técnicos de sala para 22 espacios narrativos (9 comunes, 6 Cero, 6 Kael y arena compartida; C05 y K05 están subdivididas), 10 enemigos colocados de 5 perfiles (`a4_echo` 2, `a4_crawler` 2, `a4_defender` 1, `a4_drifter` 1, `a4_sprout` 4), 36 checkpoints, 3 santuarios, 22 secciones de derrumbe (10 Cero, 12 Kael), 71 losas `crumble`, 14 obstáculos que caen, 14 vainas de proyectiles y 3 ondas. Los cinco PNG de enemigos abren, son RGBA con transparencia y tienen un mapa normal RGB del mismo tamaño; sus perfiles carecen de `rig` y se animan por deformación de la ilustración completa. `FinalDuel2D` configura 48 PV y ataques distintos según rival; `BossEncounter2D` inicia fase II a mitad de vida. Están presentes C1–C7 y K1–K8 en `Resources/Cinematics/Finales/`. Los informes previos registran 19/19 pruebas dirigidas de Acto IV, entrega, música y rendimiento después del rediseño de finales; no se ejecutaron pruebas nuevas. Se inspeccionaron visualmente los cinco sprites, dos capturas de huida/duelo y una captura de final históricas, además de C1 y C7; no son aprobación visual actual en Game View.

**Pendientes y diferencias:** falta partida humana de principio a fin por ambas rutas y revisión del ritmo/legibilidad en movimiento con sonido. La duración de ambas persecuciones no está medida en una partida humana; los informes estiman 2–3 min sin errores para la de Cero y unos 5 min para la de Kael. Los enemigos Acto IV aún no son rigs anatómicos; `a4_defender` usa la IA de Fragmento ágil y no un comportamiento nuevo de élite. La Membrana Errante del guion no aparece como perfil enemigo independiente; los mecanismos y peligros del nivel cubren ese papel ambiental. Vigilar la separación de enemigos carmesí sobre fondos carmesí en Game View. No se encontraron errores técnicos nuevos mediante esta revisión de solo lectura.

---

## 2026-12-07 — Codex (paquete artístico de enemigos del Acto IV)

**Hecho:** auditoría de GDD v4, guion, cinco sprites originales, perfiles/clips, IA real, JSON del nivel, capturas históricas y paquetes de enemigos I–III. Se generaron y exportaron 80 PNG de anatomía ilustrada por separado, 52 composiciones construidas con esas piezas, cinco hojas fuente y siete comparaciones visuales para los cinco perfiles existentes (`a4_echo`, `a4_crawler`, `a4_defender`, `a4_drifter`, `a4_sprout`). No se añadió enemigo, ataque ni mecánica. Rama `Feature_MasterPlan2D`; sin commit, push ni cambio de rama.

**Rutas creadas:** `09_docs/Enemies_Act4_Redesign/Production_Assets/{Eco_Inmunologico,Rastreador_del_Santuario,Defensor_del_Santuario,Errante_del_Santuario,Brote_Infeccioso}/`; `09_docs/Enemies_Act4_Redesign/Compositions/` con las mismas cinco subcarpetas; `09_docs/Enemies_Act4_Redesign/References/Source_Sheets/`; archivos `09_docs/Enemies_Act4_Redesign/{Asset_Manifest.md,Rig_Specifications.md,Animation_Specifications.md,Quality_Report.md,Validation_Results.json,build_package.py}` y siete imágenes bajo `References/`. **Ruta modificada fuera del paquete:** `ESTADO_PROYECTO.md` solo por esta entrada. **Assets, scripts del juego, escenas, prefabs, JSON, hitboxes, configuración, música y otros actos modificados:** ninguno por este trabajo.

**Evidencia:** `python 09_docs/Enemies_Act4_Redesign/build_package.py` completó la exportación; `Validation_Results.json` documenta 144 PNG que abren, 80/80 piezas únicas RGBA con transparencia, 52/52 composiciones distintas, pieza mínima >24 KB y las 52 poses sin fragmentos secundarios mayores de 500 px a umbral alfa 80. Inspección visual de reposo, poses extremas, siluetas y contraste sobre fondo carmesí aproximado; las composiciones usan solo PNG de `Production_Assets/`. No se ejecutaron compilación ni Play Mode porque no se modificó Unity; no hay aprobación de Game View.

**Pendientes y errores:** revisar en Unity pivotes, orden y solapas durante animación, espejo, escala real y contraste sobre fondos verdaderos; repintar superficies ocultas si aparecen huecos, y aclarar gráficamente la boca de disparo del Brote. El número uniforme de 16 piezas por criatura no garantiza segmentación final óptima; véase `Quality_Report.md`. La primera extracción por celdas truncó piezas que cruzaban sus límites; se corrigió segmentando componentes sobre la hoja completa y se regeneró el paquete. No se detectaron errores de apertura ni duplicados binarios en la entrega final.

---

## 2026-12-08 — Codex (auditoría de IA de enemigos comunes)

**Hecho:** auditoría estática de la IA de los enemigos comunes de los cuatro actos, sus 21 perfiles regionales y 63 colocaciones declaradas, variantes, oleadas del Acto I, Raíces Enfermas, detección, selección de objetivo, persecución, combate, defensas, coordinación, proyectiles y respuesta a Cero/Kael. Se comparó código y datos vigentes con GDD v4, guiones e informes; se documentaron diferencias entre comportamiento confirmado, hipótesis y propuestas. No se implementó ninguna mejora.

**Ruta creada:** `09_docs/AUDITORIA_IA_ENEMIGOS_2026-12-08.md`. **Ruta modificada:** `ESTADO_PROYECTO.md` solo por esta entrada obligatoria. **Scripts, escenas, prefabs, JSON, perfiles, rigs, animaciones, proyectiles y demás archivos de Assets creados o modificados por esta tarea:** ninguno. Rama `Feature_MasterPlan2D`; sin commit, push ni cambio de rama. Los cambios preexistentes del árbol de trabajo no se tocaron.

**Evidencia:** lectura de `Assets/_InnerAbyss2D/Scripts/Enemies/{WaveEnemy2D,EnemyFactory2D,EnemyProjectile2D,EnemyWaveSpawner2D,EnemyAnimator2D,EnemyRig2D,EnemyFeedback2D}.cs`; `Scripts/Level/{LevelLayout2D,DiseasedRoot2D,AcidPuddle2D}.cs`; `Scripts/Combat/{CombatHealth2D,ProtagonistDefense2D}.cs`; `Scripts/Boss/BossVfx2D.cs`; `Resources/Levels/SC_Act1_Prototype.json`; `Resources/Enemies/{enemy_profiles,enemy_clips}.json`; escena de oleadas, GDD y guiones. Se verificaron identificadores, variantes, rangos y rutas contra el código. `Logs/InnerAbyss_EnemyDiagnostics.txt` y `Logs/InnerAbyss_TestResults.txt` se consultaron solo como historial; no miden dificultad de una partida actual. No se ejecutaron compilación ni Play Mode porque la tarea fue de análisis y no alteró Unity.

**Pendientes y errores:** reproducir en Play Mode la interacción espora-pared, alcance efectivo, interrupción de ráfaga del Nexo y ataques simultáneos; medir precisión y legibilidad con jugadores. Se detectaron discrepancias de parámetros de recuperación (`hunter`, `armored` y golpe de `warden`) y diferencias entre nombres/guion y patrón real de Cuchilla, Entidad Explosiva y Defensor. No se declara fallo crítico confirmado ni se juzga dificultad sin prueba humana.

---

## 2026-12-08 — Codex (auditoría de IA, combate y dificultad de jefes)

**Hecho:** auditoría estática del Centinela Carmesí, Madre de las Esporas, Guardián del Umbral y las dos versiones del duelo final Cero–Kael. Se compararon selección de ataques, anticipación, daño, alcance, defensa, proyectiles, ventanas vulnerables, fases, reinicio y progresión con GDD v4 y guiones. Se separó comportamiento confirmado, evidencia histórica, hipótesis para Play Mode y recomendaciones de dificultad moderada. No se implementó ninguna mejora.

**Ruta creada:** `09_docs/AUDITORIA_IA_JEFES_2026-12-08.md`. **Ruta modificada:** `ESTADO_PROYECTO.md` solo por esta entrada obligatoria. **Scripts, escenas, prefabs, JSON, rigs, assets, configuración y mecánicas creados o modificados por esta tarea:** ninguno. Rama `Feature_MasterPlan2D`; sin commit, push ni cambio de rama. Los cambios preexistentes del árbol de trabajo quedaron intactos.

**Evidencia:** lectura de `Assets/_InnerAbyss2D/Scripts/Boss/{BossEncounter2D,CrimsonSentinelBoss2D,SporeMotherBoss2D,ThresholdGuardianBoss2D,FinalDuel2D,BossOrb2D,BossVfx2D,BossArena2D,BossRigAnimator2D,MotherRig2D,GuardianRig2D,CrimsonSentinelRig2D}.cs`; `Scripts/Combat/{CombatHealth2D,MeleeAttack2D,ProtagonistDefense2D,CharacterPower2D}.cs`; `Scripts/Characters/CharacterMotor2D.cs`; `Scripts/Gameplay/GameplayDirector2D.cs`; `Scripts/Core/{BalanceConfig,GameSaveData,GameSession}.cs`; `Resources/Levels/SC_Act1_Prototype.json`; GDD v4, plan, tareas, guiones I–IV, pruebas de jefes existentes, informes y capturas históricas bajo `09_docs/review_captures/`. Se confirmó el JSON de 22 PV del Centinela, 21 PV/3 nódulos de la Madre, 26 PV del Guardián y 48 PV por rival del duelo; fase II a media vida. No se ejecutaron compilación, pruebas nuevas ni Play Mode porque no hubo cambios de C# y la tarea fue solo de auditoría.

**Pendientes y riesgos:** medir dificultad real y tasa de acierto con ambos protagonistas; comprobar cierre de Ejecución desesperada tras interrupciones, estado transitorio del duelo al reintentar, cobertura de plataformas y claridad de guardia del Guardián. La apertura de todos los nódulos tras cada ataque y la falta de adaptación estratégica a nódulos rotos están confirmadas por código. No se confirmó fallo crítico de progresión.

---

## 2026-12-08 — Codex (auditoría de IA del compañero Cero y Kael)

**Hecho:** auditoría estática de seguimiento, navegación, recuperación de atascos, combate, defensa, habilidades, órdenes, puzles, cambio Tab, muerte, guardado, Acto IV/D2 y presentación del compañero. Se comparó código vigente con GDD v4, guiones I–IV, prefabs, datos del nivel, pruebas y logs históricos. Se distinguieron capacidades implementadas, ausencias, riesgos comprobados en código y escenarios pendientes de Play Mode. No se implementaron mejoras.

**Ruta creada:** `09_docs/AUDITORIA_IA_COMPANERO_2026-12-08.md`. **Ruta modificada:** `ESTADO_PROYECTO.md` solo por esta entrada obligatoria. **Scripts, prefabs, escenas, JSON, IA de enemigos/jefes, rigs, animaciones, guardado y demás archivos de Assets creados o modificados por esta tarea:** ninguno. Rama `Feature_MasterPlan2D`; sin commit, push ni cambio de rama. Los cambios ajenos preexistentes se dejaron intactos.

**Evidencia:** lectura de `Assets/_InnerAbyss2D/Scripts/Characters/{CompanionFollower2D,CharacterSwitcher2D,CharacterMotor2D,CutoutAnimator2D,CutoutRig2D}.cs`; `Scripts/Gameplay/{CompanionServices2D,GameplayDirector2D,Act1GameFlow2D}.cs`; `Scripts/Combat/{MeleeAttack2D,CombatHealth2D,ProtagonistDefense2D,CharacterPower2D,PowerLoadout2D,Synchrony2D}.cs`; `Scripts/Level/{CoopBarrierPuzzle2D,CoopPlateInteractable2D,CoopValveInteractable2D,SyncNode2D,WorldMechanisms2D,PressureGate2D,LevelLayout2D}.cs`; `Scripts/Interaction/CharacterInteraction2D.cs`; sistemas de enemigos, jefes, D2 y guardado; `Prefabs/Characters/{PF_Cero,PF_Kael}.prefab`; `Resources/Levels/SC_Act1_Prototype.json`; `Input/InnerAbyss2D.inputactions`; escena, pruebas `InnerAbyssCompanionTests.cs` e integraciones. `Logs/InnerAbyss_CompanionReport.txt` y `Logs/InnerAbyss_CompanionFights.txt` se consultaron como ejecuciones anteriores: 7 rutas llegaron, 3 necesitaron reagrupamiento, varias pruebas contra voladores registraron 0 daño. No se ejecutaron compilación, tests nuevos ni Play Mode por tratarse de una auditoría sin cambios de runtime.

**Hallazgos y pendientes:** la IA sí sigue, salta, espera y ataca con hitbox real; Cero suele hacer 1 PV y Kael 2 PV por golpe automático según prefabs. No activa defensa, dash ni poderes por cuenta propia. `CommandHold` puede reagrupar a un punto no validado; `EnemyProjectile2D` puede dañar al compañero; una placa cooperativa no comprueba muerte del titular mientras este permanece sobre ella; `SetFollowTarget` deja historial largo de huellas hasta que el detector de nuevo tramo lo borra. Reproducir esos riesgos, medir Cero como seguidor y validar transiciones Tab/fade, jefes, última Sincronía y D2 con ambos protagonistas. No se confirmó bloqueo crítico de progresión.

---

## 2026-12-09 — Codex (auditoría visual y funcional estática del menú principal)

**Hecho:** revisión crítica del menú temático de INNER ABYSS a partir de los PNG originales, código actual, GDD v4, documentación y una captura histórica de gameplay usada solo como comparación de tono. Se analizaron composición, identidad, tipografía, estados de botones, ranuras, finales vistos, navegación cableada y paneles relacionados. Se propuso una dirección visual sin implementarla. Rama `Feature_MasterPlan2D`; sin commit, push ni cambio de rama. Se respetaron todas las modificaciones preexistentes.

**Rutas creadas:** `09_docs/AUDITORIA_UI_2026-12-09.md`; `09_docs/UI_Direction_Proposal.md`; `09_docs/review_captures/ui_audit_2026-12-09/CAPTURES_PENDING.md`. **Ruta modificada:** `ESTADO_PROYECTO.md` únicamente para esta entrada. **Assets, escenas, prefabs, scripts, JSON, configuraciones y guardados modificados:** ninguno.

**Evidencia:** lectura de `Assets/_InnerAbyss2D/Scripts/UI/Abyss/{AbyssMainMenu,AbyssTheme,AbyssButtonFeedback,MenuSelectionReporter,AbyssSlotMenu,AbyssOptionsPanel,AbyssCredits}.cs`, `Scripts/UI/MainMenuController.cs`, `Scripts/Core/EndingsProfile.cs` y `Scenes/Menus/SC_MainMenu.unity`; inspección de `Resources/UI/Abyss/{menu_bg,menu_far,menu_heroes,menu_logo,button,button_hover}.png` y dimensiones/alfa con Pillow; comparación con `09_docs/review_captures/regreso_aldea_2026-12-07/07_aldea_conversacion_cero_kael.png`, claramente etiquetada como histórica. No se ejecutaron Unity, Play Mode, compilación ni pruebas automatizadas; no hubo cambios de código que verificar. **Capturas nuevas de Game View: 0.**

**Pendientes y errores:** falta comprobar en Game View el menú vacío, con una ranura, ambos finales, estados hover/foco, opciones/créditos y resoluciones. El control de ventanas no pudo iniciar («failed to write kernel assets: El sistema no puede encontrar la ruta especificada») y el proyecto no declara ahora los paquetes de puente MCP de Unity en `Packages/manifest.json`; no se creó una captura sustitutiva. Los riesgos de compresión del fondo 3:1, línea de dos finales y contacto visual de los personajes con el entorno constan en el informe como conclusiones de recursos/código o hipótesis de composición según corresponda.

---

## 2026-12-09 — Codex (dos conceptos visuales del menú principal)

**Hecho:** se produjeron dos maquetas visuales originales a 1920 × 1080: «El umbral vivo» y «Memoria del Abismo». Se generaron dos fondos conceptuales nuevos y se compuso encima el PNG existente de Cero y Kael, preservando su identidad. Se trazaron logotipo, seis acciones exactas, estados de foco e información de partida/finales con las fuentes del proyecto. Se compararon ambas opciones y se documentaron ventajas, límites y recursos pendientes. Las cifras de la propuesta A son ejemplos de maqueta, no datos de guardado.

**Rutas creadas:** `09_docs/UI_Redesign_Concepts_2026-12-09/Proposal_A_El_Umbral_Vivo.png`, `Proposal_B_Memoria_Del_Abismo.png`, `Comparison_A_B.png`, `Concept_Design_Report.md`, `Concept_Composition_Source.py`, `Sources/Background_A.png`, `Sources/Background_B.png` e `INNER_ABYSS_UI_CONCEPTS.zip`. **Ruta modificada:** `ESTADO_PROYECTO.md` solo por esta entrada. **Assets, escenas, prefabs, scripts de Unity, configuración y guardados modificados:** ninguno. Rama `Feature_MasterPlan2D`; sin commit, push ni cambio de rama. Se conservaron los cambios preexistentes.

**Evidencia:** inspección del GDD v4, auditoría y propuesta UI, recursos del menú y referencia de personajes. Las imágenes finales abrieron con Pillow; A y B miden 1920 × 1080 y la comparativa 3840 × 1162. El ZIP contiene las tres imágenes finales y el informe; `ZipFile.testzip()` devolvió `None` y la lista de miembros coincidió con la esperada. No se abrió Unity, no hubo cambios C# y no se ejecutaron compilación ni Play Mode.

**Pendientes:** aprobación humana de una composición; arte final por capas, limpieza de bordes de personajes, estados interactivos, escalado y prueba real de navegación/legibilidad en Unity. No se encontraron errores de archivo o empaquetado.

---

## 2026-12-09 — Codex (tres poses narrativas de Cero y Kael para el menú)

**Hecho:** se tomó «Memoria del Abismo» como base y se prepararon tres maquetas 1920 × 1080 con poses nuevas: «Antes del viaje», «Dos naturalezas» y «Compañeros ante el abismo». Se generaron tres ilustraciones conceptuales RGBA de la pareja usando turnarounds, arte del menú y espadas como referencias; se integraron con sombras suaves sobre el fondo limpio B. Se retiraron los subtítulos conceptuales y las marcas «Propuesta». Se conservaron las seis acciones, se reforzó el foco de «Continuar» y se mostraron datos ficticios de ranura/acto/tiempo/mutágeno/finales para evaluar la jerarquía.

**Rutas creadas:** `09_docs/UI_Character_Poses_2026-12-09/Concepts/{01_Antes_Del_Viaje.png,02_Dos_Naturalezas.png,03_Companeros_Ante_El_Abismo.png,04_Comparacion_Poses.png,Compose_Menu_Poses.py}`; `09_docs/UI_Character_Poses_2026-12-09/Characters/{Pose_01_Pair_Concept.png,Pose_02_Pair_Concept.png,Pose_03_Pair_Concept.png}`; `09_docs/UI_Character_Poses_2026-12-09/References/{Background_B.png,REFERENCE_SOURCES.md}`; `09_docs/UI_Character_Poses_2026-12-09/Reports/Pose_Design_Report.md`; `09_docs/UI_Character_Poses_2026-12-09/INNER_ABYSS_CHARACTER_POSES.zip`. **Ruta modificada:** `ESTADO_PROYECTO.md` solo por esta entrada. **Assets, rigs, escenas, prefabs, scripts C#, configuración y guardados modificados:** ninguno. Rama `Feature_MasterPlan2D`; sin commit, push ni cambio de rama. Se preservaron los cambios preexistentes.

**Evidencia:** inspección de GDD v4, guion I, auditoría y conceptos de UI, `menu_heroes.png`, turnarounds, referencia de espadas, dos JSON de rig y captura histórica de Cero/Kael en juego. Pillow abrió y verificó las tres maquetas a 1920 × 1080, la comparativa a 1920 × 3456 y alfa real en las tres parejas. ZIP con 11 miembros y CRC válido (`ZipFile.testzip() == None`). No se abrió Unity ni se hicieron compilación o Play Mode, porque no se modificó código ni escena.

**Pendientes:** las parejas son ilustraciones conceptuales de dos personajes en una capa, no sprites individuales ni exportaciones del rig. Limpiar halos, revisar detalles anatómicos y siluetas de espada, separar o posar personajes de forma genuina y comprobar composición/navegación en Game View tras escoger variante. No se detectaron errores de archivo o paquete.

---

## 2026-12-09 — Codex (variante de menú ante la cavidad)

**Hecho:** a partir de la referencia visual aportada por el usuario se preparó una nueva composición 1920 × 1080 con Cero y Kael vistos desde atrás sobre un saliente biológico, ambos mirando al interior del organismo. Se ilustró un fondo nuevo, se generó una pareja conceptual RGBA basada en los turnarounds originales y se corrigió la orientación de las cabezas. Se añadieron los seis textos exactos del menú, foco visible en «Continuar», título único «INNER ABYSS» e información de partida/finales con datos ficticios de maqueta. No se implementó nada en Unity.

**Rutas creadas:** `09_docs/UI_Character_Poses_2026-12-09/Concepts/05_Ante_La_Cavidad.png`, `Concepts/Compose_Cavern_Reference.py`, `Characters/Pose_05_Pair_Rear_Concept.png`, `References/Background_05_Ante_La_Cavidad.png`, `Reports/Cavern_Reference_Variant.md` e `INNER_ABYSS_CAVERN_MENU_CONCEPT.zip`. **Ruta modificada:** `ESTADO_PROYECTO.md` solo por esta entrada. **Assets, rigs, escenas, prefabs, scripts C#, configuración y guardados modificados:** ninguno. Rama `Feature_MasterPlan2D`; sin commit, push ni cambio de rama. Los cambios preexistentes permanecieron intactos.

**Evidencia:** inspección visual de la composición final, verificación con Pillow de PNG 1920 × 1080 y transparencia real en la pareja; ZIP con cinco miembros y CRC válido (`ZipFile.testzip() == None`). No se ejecutaron Unity, compilación o Play Mode por tratarse de una maqueta documental.

**Pendientes:** aprobación humana del encuadre; limpieza de bordes cromáticos, revisión de espadas/anatomía y producción de personajes separados o poses reales de rig antes de implementar. No se detectaron errores de archivo o paquete.

---

## 2026-12-11 — Codex (revisión y build Windows de la versión local vigente)

**Hecho:** se revisaron rama, estado de Git, Unity 6000.5.5f1, escenas activas, documentación de progreso y procedimiento de build. Se generó una entrega nueva para Windows desde `Feature_MasterPlan2D`, HEAD `37984936fffa5003e6f3039281e08c1410996cd4`, con los archivos locales presentes, sin cambiar de rama ni hacer commit/push. Las eliminaciones de arte y archivos no rastreados preexistentes quedaron intactos.

**Rutas creadas fuera del repositorio:** `A:\Unity_Projects\InnerAbyss2D_Builds\Entrega_2026-12-11\InnerAbyss2D.exe` y carpeta completa del reproductor; `A:\Unity_Projects\InnerAbyss2D_Builds\Build_Logs_2026-12-11\{build.log,smoke.log,smoke2.log,manifest.bak,lock.bak}`. **Rutas modificadas en el proyecto:** `ESTADO_PROYECTO.md` y `09_docs/PROGRESO_DESARROLLO.md` para registrar la entrega. **Scripts, escenas, prefabs, assets, balance y partidas modificados por esta tarea:** ninguno. El script de build escribió temporalmente `Packages/manifest.json` y `Packages/packages-lock.json`, y los restauró byte por byte; se confirmaron SHA-256 idénticos a las copias previas.

**Evidencia:** `.claude/skills/unity-validate/tools/build_windows.py` ejecutó Unity batchmode y devolvió `unity exit 0`; `build.log` contiene `Build Finished, Result: Success` y carga las escenas activas `SC_Boot`, `SC_MainMenu`, `SC_Act1_Prototype`. Entrega limpia: 217 archivos, 764 005 296 bytes; existen `.exe`, `UnityPlayer.dll`, `InnerAbyss2D_Data` y `MonoBleedingEdge`. SHA-256 del ejecutable: `c7e7c0fb799bc979d2a086d8836d9570443f925c753442c2979fac9e38d69c13`. El reproductor permaneció abierto 45 s y el log de arranque registró inicialización de entrada/gráficos sin excepción. `git diff --check` no detectó problemas. No se corrió Play Mode ni la suite de tests; el arranque no demuestra que toda la campaña sea jugable.

**Pendientes y observaciones:** probar una partida humana completa, teclado/mando y los dos finales. El log muestra `d3d12: failed to query info queue interface (0x80004002)` durante inicialización, pero no provocó cierre ni error de build. No aparecieron errores C# ni excepciones en la prueba corta.

---

## 2026-12-11 — Codex (publicación privada del proyecto en GitHub)

**Hecho:** se creó el repositorio privado `Jhamil516/InnerAbyss2D` para publicar la rama local `Feature_MasterPlan2D` y su historial. Se incluyeron únicamente los archivos ya versionados y las bitácoras de seguimiento modificadas, conforme a la selección del usuario. No se incorporaron los materiales artísticos y de audio sin seguimiento, el GDD v4 local, los paquetes de herramientas locales ni los seis borrados preexistentes de atlas y `.meta`.

**Rutas modificadas en el proyecto:** `ESTADO_PROYECTO.md` (esta entrada) y `09_docs/PROGRESO_DESARROLLO.md` (entrada del build anterior). No se modificaron scripts, escenas, prefabs, recursos de juego ni configuración de Unity.

**Evidencia:** `git status --short --branch` verificó la rama y los cambios locales; `git remote -v` estaba vacío antes de esta tarea; GitHub confirmó el repositorio nuevo con visibilidad `private`, rama predeterminada `Feature_MasterPlan2D` y URL `https://github.com/Jhamil516/InnerAbyss2D`. Se publicaron 115 commits por tramos tras dos cortes de conexión al intentar enviar todo el historial en un solo paquete. `git ls-remote --heads origin Feature_MasterPlan2D` coincidió con el HEAD local `121c93aa82c60abf4079fc75b85c9e0adb651b08` antes de esta actualización final de bitácora. Búsqueda de patrones de credenciales en HEAD y ambas bitácoras: sin coincidencias. No se ejecutó Unity ni pruebas porque no hubo cambios de runtime.

**Pendientes y errores:** los dos intentos iniciales de `git push` completo se cortaron por conexión; la publicación por tramos se completó. Pendiente únicamente verificar que esta entrada final quede en el remoto. El build Windows del 11/12 permanece fuera del repositorio.
