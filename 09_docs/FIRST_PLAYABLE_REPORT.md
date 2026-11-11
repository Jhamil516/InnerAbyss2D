# First Playable Report — Vertical Slice del Acto I

**Proyecto:** Inner Abyss 2D, Unity 6000.5.5f1, Universal 2D  
**Rama:** `Feature_FirstPlayable2D`, creada desde `33aedda` (`Feature_CharacterArt2D`).  
**Estado:** escena y prefab generados/importados; falta validar el recorrido en Play Mode.

## Protección y estado de partida

Antes de cambiar de rama se guardaron los cambios pendientes y assets no rastreados de `Feature_CharacterArt2D` en el stash local `pre-vertical-slice backup Feature_CharacterArt2D pending work`; se reaplicaron con índice al crear la rama. El stash se conserva como copia de recuperación. No se descartaron los cambios previos de `SC_Boot`, `SC_MainMenu`, `SC_GameplayBase`, `AGENTS.md` ni `SC_CharacterMovement`. No se editó ninguna escena del menú. No se hizo commit ni push.

El usuario confirmó en Play Mode que las animaciones provisionales de movimiento se ven en Cero y Kael. Esa confirmación se registra como evidencia manual previa; no cubre la nueva escena o el combate de este informe.

## Incremento implementado en código

- `Scripts/Gameplay/CombatHealth2D.cs`: salud individual, invulnerabilidad después de recibir daño, evento de salud/muerte, empuje opcional y flash de impacto. Los equipos Protagonistas y Hostile se ignoran a sí mismos para impedir daño aliado.
- `Scripts/Gameplay/MeleeAttack2D.cs`: hitbox cuerpo a cuerpo, daño único por objetivo en cada pulsación y cooldown. Reutiliza el trigger `Attack1` del Animator. Cero está configurado por el constructor con daño 2/cooldown 0.34 s; Kael, daño 3/cooldown 0.52 s.
- `Scripts/Gameplay/SentinelEnemy2D.cs`: estados Patrol, Chase, Attack, Hurt y Dead; patrulla local, persigue al personaje activo en un plano horizontal cercano, prepara el ataque con un destello/anticipación, aplica daño con cooldown y se derrota al agotar salud. No usa navegación externa ni salta; la aproximación está limitada a una ruta directa y segura.
- `CharacterInteraction2D.cs`, `InteractableMessage2D.cs`, `BiologicalSamplePickup2D.cs`, `Act1ObjectiveController2D.cs`, `Act1Exit2D.cs`, `Act1Hud2D.cs` y `Act1GameFlow2D.cs`: lectura contextual con E, recogida de muestra solo por el protagonista activo, objetivo secuencial, salida condicionada, HUD uGUI/TMP, salud del personaje activo, victoria/derrota y reinicio del nivel.
- Se ajustó `InnerAbyss2D.inputactions`: Attack conserva clic izquierdo y añade J; Interact usa E; Ability usa Q; Synchrony usa F. Space, Left Shift y Tab conservan salto, dash y alternancia.
- `Editor/FirstPlayableSceneBuilder.cs` crea `PF_CrimsonSentinel` y `SC_Act1_Prototype` usando la escena técnica existente como base cargada en memoria y guardando el resultado con nombre nuevo. Expande el suelo, conserva la cámara Cinemachine y los prefabs, dispone las zonas A/B/C, plataformas, muestra, punto de interacción, centinela, salida y Canvas/EventSystem. Añade la nueva escena al final de `EditorBuildSettings` sin reemplazar las escenas actuales. Si la escena de prototipo ya existe, pide confirmación antes de regenerarla.

## Estado de integración

El Editor generó `SC_Act1_Prototype.unity` (177,598 bytes) y `PF_CrimsonSentinel.prefab` (6,351 bytes). El log registra Tundra build success en 16.71 s con 11 elementos actualizados; la escena fue importada y se añadió habilitada al final de `EditorBuildSettings.asset`. El constructor cargó la escena técnica y la guardó bajo un nombre nuevo; no guardó `SC_CharacterMovement` ni alteró las escenas de menú. Los prefabs Cero/Kael recibieron componentes de salud, ataque e interacción requeridos para el nivel. La llamada `dotnet build InnerAbyss2D.slnx --no-restore` normal falla en este entorno por la referencia faltante de Visual Studio `Microsoft.Unity.Analyzers.dll`. La compilación diagnóstica final incluyó temporalmente los scripts nuevos en los `.csproj` generados por Unity y omitió solamente ese analyzer externo; terminó con **0 errores y 27 advertencias** `CS0649` de campos serializados asignados por Unity. Los `.csproj` generados se restauraron byte por byte al terminar. La compilación estándar no pasa en este entorno por la referencia faltante al analyzer externo. `git diff --check` señala whitespace de `m_Name:` vacío en los prefabs Cero/Kael ya modificados; no se reformateó YAML de Unity. No se ha leído una Console limpia ni se hizo Play Mode.

No se afirma que el nivel o el combate ya funcionen en Play Mode. No se modificaron `CharacterMotor2D`, `CharacterSwitcher2D`, `CompanionFollower2D`, Cinemachine ni las escenas de menú.

## Flujo de nivel previsto

1. **Zona A — Despertar:** Cero y Kael aparecen juntos en el Mar Carmesí. El HUD explica movimiento, salto, dash, alternancia y ataque; una introducción contextualiza el inicio.
2. **Zona B — Exploración:** plataformas escalonadas, una marca de tejido que se lee con E y una muestra biológica recogida al tocarla con el personaje activo.
3. **Zona C — Conflicto:** obstáculo de tejido saltables y un Centinela Carmesí. El jugador ataca con J o clic izquierdo; la salida solo se abre después de recuperar la muestra y derrotar al centinela.
4. **Cierre:** alcanzar la apertura muestra victoria. Si Cero o Kael pierde toda su salud, aparece derrota. Ambos paneles ofrecen reintento y retorno al menú existente.

## Controles

- A/D: mover; Space: saltar; Left Shift: dash; Tab: alternar protagonista.
- J o clic izquierdo: ataque; E: interactuar; Q: habilidad (aún sin implementar); F: Sincronía (aún sin implementar); Esc: pausa (aún sin implementar).

## Verificaciones pendientes

1. Abrir `SC_Act1_Prototype` desde Project y pulsar Play. La escena ya está generada e incluida en Build Profiles. No volver a ejecutar el constructor salvo que quiera regenerarla; si hace falta, usar `Inner Abyss > Build Act I Playable Prototype` y confirmar la sustitución en el diálogo.
2. Abrir `SC_Act1_Prototype` desde `Assets/_InnerAbyss2D/Scenes/Gameplay`, verificar PF_Cero/PF_Kael, cámara, EventSystem, TMP, colliders y que no haya Missing Scripts.
3. Probar A/D, Space, Shift, Tab y cámara; revisar el seguimiento del compañero sobre la ruta.
4. Probar J y clic izquierdo con ambos protagonistas; confirmar Attack1 visible, daño al enemigo una vez por ataque, sin daño a aliados, diferencia de ritmo/daño y flash/retroceso.
5. Confirmar patrulla, persecución, anticipación del golpe, daño al personaje activo, estados Hurt/Dead y que la muestra no la recoja accidentalmente el compañero.
6. Leer la marca con E; recoger la muestra; derrotar al enemigo; alcanzar salida y comprobar victoria. Repetir la salida antes de cumplir requisitos. Probar derrota y los botones de reintento/menú. Revisar Console tras cada recorrido.
7. Confirmar que Build Profiles registra Boot, MainMenu, GameplayBase y luego el prototipo, y que el retorno al menú usa `SC_MainMenu`.

## Siguiente incremento recomendado

Tras generar e inspeccionar la escena, ejecutar el recorrido de Zona A con movimiento/switch/cámara y corregir solo defectos de integración. Después comprobar combate y vida, y finalmente completar muestra, salida y estados terminales. No implementar habilidades, pausa, checkpoints persistentes, combos, enemigos de navegación, diálogos largos ni arte final en este vertical slice.

## Corrección de navegación UI (2026-11-08)

La captura de Unity mostró InvalidOperationException al leer Vector2 desde <Keyboard>/d en UI/Navigate. El asset persistente tenía Navigate como PassThrough con teclas WASD/flechas enlazadas directamente; esas teclas emiten valores escalares, incompatibles con el vector que espera InputSystemUIInputModule. Se cambió la acción a Value (Vector2) y se agruparon WASD y flechas en composites 2DVector. Se conservó el GUID del .inputactions y el ID de Navigate, y se añadieron stick izquierdo y D-pad como fuentes vectoriales. La comprobación estática del JSON confirma 12 bindings de navegación y cero teclas individuales mal enlazadas; las referencias serializadas del módulo siguen apuntando al mismo asset y acciones. Aún requiere reabrir/reimportar el asset si Unity no refrescó automáticamente y probar con las flechas/WASD en Play Mode; no se declara resuelto en runtime hasta confirmar ausencia del error en Console.


## Preparacion del pulido de la vertical slice (2026-11-08)

Se prepararon tres recursos originales de entorno: fondo medio 2172x724, capa distante 1774x887 y plataforma transparente 2172x724. Se prepararon una ruta vertical semisólida con bajada S+Espacio, el descenso del compañero, parallax, luces 2D y señales contextuales. `MainMenuController.NewGame()` apunta a `SC_Act1_Prototype`; el aplicador añade cama ambiental/FX locales al prototipo y al menú y sonido a los botones sin reconstruir su interfaz.

El Editor seguía en Play Mode con recarga de dominio desactivada y el helper de control falló, por lo que el constructor aún no guardó el rediseño de SC_Act1_Prototype ni la integración de audio en SC_MainMenu. `Library/InnerAbyss_Act1Polish.request` queda pendiente para ejecutarse cuando Unity vuelva a modo edición. La compilación diagnóstica externa de los scripts terminó en 0 errores y 29 advertencias CS0649 serializadas; los csproj generados se restauraron. La compilación/importación y todas las comprobaciones Play Mode de ruta vertical, parallax, luces, audio y recorrido del menú siguen pendientes. Ver `VERTICAL_SLICE_POLISH_REPORT.md`.