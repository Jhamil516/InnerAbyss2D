# AGENTS.md — Reglas técnicas y arquitectura de INNER ABYSS 2D

**Última actualización:** 2026-11-15
**Proyecto:** `A:/Unity_Projects/InnerAbyss2D` · Unity **6000.5.5f1** · URP **17.6.0** · PC Windows · 2D lateral
**Bitácora obligatoria:** `ESTADO_PROYECTO.md` (raíz). Todo agente anota allí lo que hizo antes de terminar.

---

## 0. Orden de autoridad

1. Instrucción explícita nueva del usuario.
2. `09_docs/GDD_INNER_ABYSS_2D_v4_0.md` — GDD vigente. Reemplaza las decisiones contradictorias de v2.0 y v3.0.
3. **Los archivos reales del proyecto** (escenas, scripts, `ProjectSettings`, `packages-lock.json`, pruebas, Git) para todo lo técnico.
4. `09_docs/MASTER_PLAN_INNER_ABYSS_2D.md` y `09_docs/TASKS_INNER_ABYSS_2D.md` — seguimiento; deben mantenerse actualizados.
5. GDD v3.0 como antecedente y v2.0 como archivo histórico. No ejecutar reglas antiguas que contradigan al v4.0.

- Si el GDD contradice al proyecto, **manda el proyecto** y la contradicción se reporta; si cambia el canon narrativo, se pide aprobación.
- Las marcas `[PROPUESTA]`, `[POR ESCRIBIR]` y `[BORRADOR]` **no son canon**. Los números de balance (daño, costes, duración) son propuestas ajustables.

## 1. Inicio obligatorio de cada sesión

- Leer `09_docs/GDD_INNER_ABYSS_2D_v4_0.md`, `09_docs/TASKS_INNER_ABYSS_2D.md`, `09_docs/MASTER_PLAN_INNER_ABYSS_2D.md` y `ESTADO_PROYECTO.md`.
- Leer el informe de la fase activa en `09_docs/` (`ACT1_EXPANSION_REPORT.md`, `FIRST_PLAYABLE_REPORT.md`, `CHARACTER_ART_INTEGRATION_REPORT.md`, `VERTICAL_SLICE_POLISH_REPORT.md`, `AI_TOOLS_SETUP_REPORT.md`).
- Comprobar rama y estado de Git antes de editar. Rama de trabajo verificada: `Feature_MasterPlan2D`.
- Al cerrar, añadir la entrada correspondiente en `ESTADO_PROYECTO.md`.

## 2. Datos verificados del proyecto (2026-11-15)

- **Unity:** `6000.5.5f1` (`ProjectSettings/ProjectVersion.txt`).
- **Render:** URP `17.6.0`; el proyecto es exclusivamente 2D.
- **Paquetes relevantes** (`Packages/manifest.json`): Input System `1.19.0`, Cinemachine `3.1.7`, 2D Animation `15.1.0`, PSD Importer `14.0.3`, SpriteShape `15.0.3`, Tilemap Extras `8.0.3`, Aseprite `5.0.3`, uGUI `2.5.0`, Test Framework `1.7.0`, Timeline `1.8.12`, Behavior `1.0.17`. Herramientas de trabajo: `com.coplaydev.unity-mcp`, `com.ramenvr.aura-unity`, `com.ramenvr.autopilot` (git).
- **DOTween** está dentro de `Assets/DOTween/` (asset importado, no aparece en `manifest.json`). No reinstalar dependencias que ya funcionan.
- **Escenas existentes:** `SC_Boot`, `SC_MainMenu`, `SC_GameplayBase`, `SC_CharacterMovement`, `SC_Act1_Prototype`. Las carpetas `Scenes/Acts/Act01..Act04` están vacías.
- **Input:** un único asset `Assets/_InnerAbyss2D/Input/InnerAbyss2D.inputactions`.
- **Compilación:** comprobada sin errores el 2026-11-15 (`check_compile_errors`). Esto no valida Play Mode.

## 3. Estructura de carpetas

```
Assets/_InnerAbyss2D/
├─ Animations/  Art/  Audio/  Materials/  Prefabs/  ScriptableObjects/  Settings/
├─ Editor/            builders con menú "Inner Abyss/*"  +  Tests/
├─ Input/             InnerAbyss2D.inputactions  +  UIReferences/
├─ Resources/         Characters/  Enemies/  Fonts/  Levels/  UI/  World/
├─ Scenes/            Boot/  Menus/  Gameplay/  Acts/Act01..Act04
└─ Scripts/
   ├─ Characters/     motor, cambio de protagonista, compañero IA, rig cutout
   ├─ Core/           sesión, guardado, datos, balance, JSON, mapa
   ├─ Gameplay/       director, niveles, combate, enemigos, jefes, mundo, HUD legacy
   ├─ UI/             menú, HUD, overlays y UI temática (subcarpeta Abyss/)
   └─ AI/ Combat/ Interaction/ Narrative/ Save/   (reservadas, hoy sin scripts)
```

- Namespace = `InnerAbyss2D.<Carpeta>` (`InnerAbyss2D.Characters`, `InnerAbyss2D.Core`, `InnerAbyss2D.Gameplay`, `InnerAbyss2D.UI`).
- Todo contenido propio vive bajo `Assets/_InnerAbyss2D/`. Nada de escenas o scripts sueltos en `Assets/` raíz.

## 4. Arquitectura en ejecución (leída del código, no supuesta)

### 4.1 Bootstrap y orquestación — `GameplayDirector2D`
- Se **auto-instancia** tras cada carga de escena si existe un `CharacterSwitcher2D` (`RuntimeInitializeOnLoadMethod` + `SceneManager.sceneLoaded`); crea `[INNER ABYSS] Gameplay Director` con `[DefaultExecutionOrder(-50)]` y singleton `Instance`.
- Es el dueño único de: arranque de sesión, recursos de los protagonistas, checkpoints de reintento y respawn, recuperación de hazards, bloqueos de control (diálogo/pausa/muerte), efectos de mejoras, descubrimiento de mapa, carga del contenido de nivel y capa de UI.
- Expone eventos (`MessageRequested`, `DeathStarted`, `DialogueRequested`, `UpgradeScreenRequested`, `ResultsRequested`, `InteractionPromptChanged`, `LinkChannelProgress`) y un `HashSet` de locks (`IsLocked`).
- **No escribe en disco** salvo por guardados explícitos (santuario / Vínculo infeccioso).
- Regla de la capa Acto I: `CompanionHeld` desactiva Tab y al compañero hasta que se cumpla la bandera del encuentro (Cero despierta solo y desarmado).

### 4.2 Contenido de nivel por datos — `Resources/Levels/<Escena>.json`
- El director carga el nivel desde `Resources/Levels/<nombre de escena>.json` y lo interpreta con `LevelLayout2D` / `LevelGeometry2D`.
- Estructura raíz verificada: `scene`, `act`, `regionName`, `areas[]` con `id`, `name`, `minX`, `maxX`, `color`, además de las colecciones de elementos del nivel.
- **Añadir habitaciones, NPC, recolectables o checkpoints se hace por datos**, no duplicando lógica en escena. Los IDs (`act1.area.*`, etc.) son la clave de persistencia: no renombrarlos sin migración.

### 4.3 Sesión y guardado — `Core/GameSession.cs`, `GameSaveData.cs`, `SaveSystem.cs`
- `GameSession` es estático: `Data` es el progreso vivo; `RetryCheckpoint` es una instantánea **en memoria** que nunca se persiste. `EnsureSession()` crea una sesión de depuración sin guardar si se juega una escena de gameplay directamente.
- `SaveSystem`: 3 ranuras + `DebugSlot = -1`, raíz `Application.persistentDataPath/Saves`, escritura atómica (temporal + replace) con `.bak` de respaldo, `GameSaveData.Sanitize()` al leer, y un archivo `_fork` (guardado protegido pre-D2) que **solo** se escribe vía `WriteFork`.
- La recarga de dominio está desactivada: **todo estado estático debe resetearse** en `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]` (así lo hacen `GameSession`, `GameplayDirector2D` y `AbyssUiRoot`). Un sistema nuevo que olvide esto arrastra estado entre sesiones de Play.

### 4.4 Personajes — `Scripts/Characters`
- `CharacterMotor2D` es el **único ejecutor de movimiento con Rigidbody2D**. Requiere `Rigidbody2D`, `Collider2D` y `CharacterIdentity2D`; lee `InputActionAsset` (mapa `Gameplay`) y expone `CharacterMovementState` (`Idle/Run/Jump/Fall/Dash`), parámetros serializados (velocidad, aceleración, gravedad, salto, dash, ground check) y `IMovingGround2D` para plataformas móviles.
- `CharacterSwitcher2D` gestiona la alternancia y expone `ActiveCharacter` / `Companion`; `CompanionFollower2D` mueve al inactivo (nunca provoca Game Over); `CharacterIdentity2D` identifica a Cero/Kael.
- Rig visual **separado del collider**: `CutoutRig2D`, `CutoutClipLibrary2D`, `CutoutAfterimageFade2D` + datos en `Resources/Characters/*_rig.json` y `abyss_clips.json`. El arte nunca mueve el root de física.

### 4.5 Combate — `Scripts/Gameplay`
- `CombatHealth2D`: equipos `Protagonists` / `Hostile`, invulnerabilidad tras impacto, eventos `HealthChanged`, `Died`, `Damaged`, `DamageNegated`. Los bloqueos/parry/evasiones se resuelven con `IDamageModifier2D`, no con condiciones repartidas por el código.
- `MeleeAttack2D` (golpes individuales, direccionales, pogo), `ProtagonistDefense2D` (parry Kael / evasión Cero), `CharacterPower2D` + `PowerLoadout2D` + `PowerVfx2D` (poderes por slot 1–3), `InfectiousLinkCaster2D` (Vínculo de Cero).
- Recursos: vida y energía en esferas; topes objetivo 15 / 13. `BalanceConfig` y `UpgradeCatalog` centralizan números y mejoras — no repartas constantes por los componentes.

### 4.6 Enemigos y jefes
- `EnemyFactory2D`, `SentinelEnemy2D`, `WaveEnemy2D`, `EnemyProjectile2D`, `EnemyWaveSpawner2D`, `EnemyAnimator2D`, `EnemyArt2D`; perfiles y clips en `Resources/Enemies/*.json`.
- Jefe: `BossEncounter2D` (barra, fases, activación), `CrimsonSentinelBoss2D` (FSM de dos fases), `BossArena2D`, `BossRigAnimator2D`, `BossVfx2D`, `BossAudio2D`, `BossOrb2D`.
- Estados legibles obligatorios: idle → patrulla → detección → anticipación → ataque → recuperación → daño → muerte. Nada de daño antes del impacto visible.

### 4.7 UI — `Scripts/UI` y `Scripts/UI/Abyss`
- **uGUI + TextMeshPro** para runtime. Fuentes: Cinzel (títulos) y Alegreya Sans (cuerpo) en `Resources/Fonts` con sus licencias OFL.
- `AbyssUiRoot` se registra como `GameplayDirector2D.UiFactory` en `SubsystemRegistration`, construye el Canvas (prioridad 50) con `AbyssTheme` y apila overlays: `AbyssHud`, `AbyssDialogueBox`, `AbyssPauseMenu`, `AbyssMapScreen`, `AbyssUpgradeScreen`, `AbyssDeathScreen`, `AbyssResultsScreen`.
- **Dirección de dependencia:** `Gameplay` no referencia `UI`; se comunica por eventos y por el hook estático. No la inviertas.
- Menú fuera de gameplay: `MainMenuController` / `AbyssMainMenu`, `AbyssSlotMenu`, `AbyssOptionsPanel`, `AccessibilitySettings`, `AudioSettingsStore` + `AudioBusSource`.
- Prohibido dejar botones uGUI por defecto: todo elemento va tematizado con `AbyssTheme`.

### 4.8 Editor y pruebas
- Builders idempotentes en `Assets/_InnerAbyss2D/Editor` con menú `Inner Abyss/…`:
  `Build Setup Scenes and Assets`, `Build Character Movement Test Scene`, `Build Character Switch Test Setup`, `Build Character Rigs and Animations`, `Build Act I Playable Prototype`, `Apply Act I Vertical Slice Polish`, `Apply Act I Expansion (waves, powers, map and HUD)`, `Run Core Tests (EditMode)`.
- Pruebas en `Editor/Tests/` (6 archivos, EditMode `[Test]` + PlayMode `[UnityTest]`), runner `InnerAbyssTestRunner`, resultados históricos en `Logs/InnerAbyss_TestResults.txt`.
- Los builders deben seguir siendo **idempotentes** y no destruir recursos válidos ya existentes.

### 4.9 Input System
- Asset único: `Assets/_InnerAbyss2D/Input/InnerAbyss2D.inputactions`.
- Mapa `Gameplay`: `Move`, `Jump`, `Dash`, `Attack`, `Defend`, `Ability`, `SwitchCharacter`, `Interact`, `Pause`, `Map`.
- Mapa `UI`: `Navigate`, `Submit`, `Cancel`, `Point`, `Click`, `ScrollWheel`.
- **No renombrar ni regenerar el asset**: los `id`/GUID de acciones y mapas están referenciados por `InputSystemUIInputModule` y por los componentes. Remapear sin cambiar GUIDs (así se corrigió `UI/Navigate` a `Vector2` con composites `2DVector`).

## 5. Reglas técnicas obligatorias

1. **Solo 2D**: Rigidbody2D, colliders 2D y física 2D. Nada de mecánicas ni arquitectura heredadas de un proyecto 3D.
2. **Movimiento:** solo `CharacterMotor2D` aplica movimiento al Rigidbody2D. Ningún script nuevo mueve el `Transform` del personaje ni escribe `linearVelocity` por su cuenta.
3. **Arte vs collider:** el rig visual es independiente del collider; los colliders pueden ser simples si la forma **visible** es orgánica y coincide con la trayectoria real.
4. **Sin sistemas inventados:** no crear guardado, salud, progresión, inventario, combate ni multijugador/red fuera de las tareas aceptadas. Sin cooperativo en red, sin servicios de pago, sin farmeo obligatorio.
5. **Datos, no duplicación:** parámetros de balance en `BalanceConfig` / JSON de nivel / catálogo de mejoras; componentes pequeños y reutilizables.
6. **Nombres:** escenas `SC_…`, prefabs `PF_…`, tipos C# en PascalCase, miembros privados en camelCase, campos serializados con `[SerializeField] private`.
7. **Sin dependencias nuevas** ni actualización de Unity/paquetes sin necesidad demostrada; conservar `packages-lock.json`.
8. **Arte procedural = provisional.** Un script que genera malla, material o animación no es arte final. Debe declararse como transición.
9. **No romper identidad de assets:** preservar GUID y `.meta`, no borrar recursos usados ni partidas sin migración.
10. **No declarar verificado sin evidencia.** Distinguir siempre: (1) implementado en código/datos, (2) funciona en Unity (pruebas/Play Mode), (3) aprobado visualmente por revisión humana de Game View.
11. **Guardado:** cualquier cambio en `GameSaveData` mantiene versión y `Sanitize()`; el archivo `_fork` solo se escribe con `WriteFork`.
12. **Estado estático:** reseteo obligatorio en `SubsystemRegistration` (recarga de dominio desactivada).

## 6. Canon de diseño que no se puede romper

- **Cero empieza desarmado.** Kael le entrega la espada hermana en el Pliegue del Encuentro; hasta entonces no hay ataque ni icono de ataque. Bandera persistente: `CeroHasSisterSword`.
- **Tab** alterna protagonista en Actos I–III; el inactivo es compañero IA. Se bloquea en cinemática, muerte, compañero incapacitado y todo el Acto IV tras **D2**.
- **D1** (final del Acto II) es una decisión sutil de consecuencias ambientales/de diálogo: **no** bifurca niveles ni elige final. **D2** (inicio del Acto IV) fija protagonista y ruta, es irreversible y su guardado es protegido («Revive la decisión»).
- **Dos finales cerrados:** «La creación» (Cero) y «El ciclo continúa» (Kael). No improvisar un tercero. Perder el duelo final no cambia el desenlace.
- **Revelación del origen de Cero** solo después del Guardián del Umbral (Acto III). No adelantarla en HUD, subtítulos, tutoriales ni diálogos de NPC.
- **Habilidades por hito, no compradas:** Cero → Pulso infeccioso (I), Infiltración (II), Ruptura orgánica (III), triple salto solo Cero en III; Kael → Barrera de contención (I), Corte purificador (II), Impacto de contención (III). Sincronía (F) existe hasta D2.
- **El compañero nunca provoca Game Over:** cae → incapacitado ~5 s, Tab bloqueado, se recupera; si cae al vacío se reagrupa de forma discreta.
- **Interfaz no genérica:** marcos orgánicos, orbes cálidos de vida, energía cian, acentos verdes (Cero) y carmesí (Kael), base 1920×1080 escalable. Sin minimapa permanente (M abre mapa).
- **Identidad visual:** el mundo debe leerse como un organismo vivo, no como «plataformas rectangulares con texturas biológicas». Prohibido copiar sprites, sonidos, niveles o personajes de otras obras (*Ori*, *Hollow Knight*, *GRIS*, etc. son referencias de principios, no material).

## 7. Verificación antes de cerrar

- `check_compile_errors` sin errores tras cualquier cambio de C#.
- Si el cambio es de runtime: Play Mode real (guardar escena → play → ejercitar → stop) y registrar el resultado; no basta la compilación.
- Si el cambio es visual: captura de Game View y revisión; el código que dibuja no demuestra arte terminado.
- Si tocas un builder de Editor: ejecutarlo en **modo edición** (nunca en Play Mode) y confirmar que sigue siendo idempotente.
- Anotar la evidencia (comando, prueba, captura, ruta de log) en `ESTADO_PROYECTO.md` y, si cambia un estado, en `TASKS_INNER_ABYSS_2D.md`.

## 8. Protección y Git

- No borrar `Library`, `Temp`, `Logs`, `obj`, `UserSettings`, builds ni cachés; mantenerlos fuera de Git.
- Revisar `git status` y el diff antes de modificar recursos existentes. No sobrescribir ramas existentes ni reescribir historia.
- Sin `push` ni publicación sin autorización expresa y URL remota confirmada.
- Antes de acciones destructivas o irreversibles (borrar escenas/prefabs, resetear assets, cambiar decisiones narrativas, instalar herramientas de pago): preguntar.

## 9. Cierre de sesión (obligatorio)

Añadir una entrada al final de `ESTADO_PROYECTO.md` con: fecha, agente, qué se hizo, **rutas exactas** de los scripts/escenas/prefabs creados o modificados, evidencia de compilación/pruebas, pendientes abiertos y errores encontrados. No borrar entradas anteriores.
