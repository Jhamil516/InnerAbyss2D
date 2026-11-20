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

