# INNER ABYSS 2D — Auditoría, conflictos y plan maestro

**Fecha:** 10 de noviembre de 2026 · **Rama:** `Feature_FirstPlayable2D` · **Unity:** 6000.5.5f1 (Universal 2D)
**Origen:** «Prompt maestro para Claude Code» entregado por el usuario el 10 nov 2026, que tiene prioridad sobre decisiones anteriores del GDD cuando hay contradicción (sección 4 del prompt).
**Regla:** programado ≠ comprobado. Cada estado indica el tipo de evidencia.

---

## 1. Auditoría (Fase 0)

### 1.1 Entorno y dependencias verificadas en `Packages/manifest.json`

| Paquete | Reportado en el prompt | Real | Nota |
|---|---|---|---|
| URP | 17.5.0 | **17.6.0** | Se conserva; no se cambia. Shader Graph llega como dependencia de URP, no está declarado directamente. |
| Input System | 1.19.0 | 1.19.0 | — |
| Cinemachine | 3.1.7 | 3.1.7 | — |
| 2D Animation / PSD Importer / SpriteShape / Tilemap Extras | 15.1.0 / 14.0.3 / 15.0.3 / 8.0.3 | Igual | — |
| uGUI (incluye TMP) | 2.5.0 | 2.5.0 | — |
| Behavior | — | 1.0.17 | Instalado antes; sin uso en gameplay. |
| DOTween Free | 1.3.045 | Presente en `Assets/DOTween` | Versión no reverificada en esta sesión. |

Build Settings: Boot, MainMenu, GameplayBase, **`Assets/Scenes/SampleScene.unity`** (plantilla, revisar si debe salir del build), CharacterMovement y Act1_Prototype.

### 1.2 Estado de compilación

- Última compilación del Editor registrada (`Logs/Editor.log`, 9 nov 09:59): **Tundra build success**. Ningún `.cs` es posterior a ese log.
- En esta sesión (10 nov) se compiló `Assembly-CSharp` y `Assembly-CSharp-Editor` con el compilador Roslyn incluido en Unity 6000.5.5f1 y los mismos archivos `.rsp` que generó Unity (mismas referencias, defines y analizadores), con salida al directorio temporal. Resultado: **0 errores** en ambos; la única advertencia es CS0618 preexistente en `CharacterAnimationAssetBuilder.cs`. Esto **no** es importación ni Play Mode.
- No hay marcadores `Library/*.request` pendientes. La expansión del Acto I está aplicada en `SC_Act1_Prototype` (la escena contiene `EnemyWaveSpawner2D`, `Act1Hud2D`, `FallDeathZone2D`; los prefabs contienen `CharacterPower2D`).

### 1.3 Sistemas: implementado / comprobado / ausente

| Sistema | Código | Evidencia de runtime |
|---|---|---|
| Movimiento, salto, dash (`CharacterMotor2D`) | Sí | Confirmado por el usuario (Fase 1). |
| Cambio Tab (`CharacterSwitcher2D`) | Sí | Confirmado parcialmente (F2-01 En progreso). |
| Compañero IA (`CompanionFollower2D`) | Sí | Confirmado parcialmente (F2-02 En progreso). |
| Animaciones Idle/Run/Jump/Fall/Dash/Attack1 (cuerpo completo) | Sí | Confirmado visualmente por el usuario (8 nov). No hay rig articulado. |
| Salud/daño (`CombatHealth2D`), espada (`MeleeAttack2D`) | Sí | Sin Play Mode documentado. |
| Centinela + tres enemigos de oleada + proyectiles | Sí | Usuario indicó el 9 nov que la versión actual funciona; sin lista de pruebas por criterio. |
| Poderes provisionales Q (pulso de Cero, velo de Kael) | Sí | Igual que arriba. |
| HUD Acto I, victoria/derrota, caída | Sí | Igual que arriba. |
| Audio procedural, parallax, luces 2D | Sí | Pendiente de validación formal. |
| Defensa (K/clic derecho), parry, evasión | **No** (acción `Defend` existe, ligada a Ctrl izq.) | — |
| Checkpoints / respawn sin recargar escena | **No** (derrota recarga la escena entera) | — |
| Doble/triple salto, selector de poderes 1–3, Sincronía | **No** | — |
| Guardado, ranuras, mapa, Fragmentos de Memoria, Mutágeno, energía | **No** | — |
| Diálogos, pausa, mapa M, opciones en partida | **No** (solo opciones del menú principal) | — |
| Actos II–IV, jefes 2–4, finales | **No** | — |

### 1.4 Defectos detectados en la auditoría

1. **Game Over injusto por el compañero IA** (viola §4 y §7 del prompt): `Act1GameFlow2D` declaraba derrota cuando moría *cualquier* protagonista; los proyectiles pueden alcanzar al compañero. Además, `FallDeathZone2D` declaraba derrota si caía el compañero. → Corregido en el Incremento 1.
2. **Daño de espada instantáneo** al pulsar, antes del corte visible (ya registrado en TASKS). → Corregido en el Incremento 1.
3. **Empuje del proyectil invertido**: el vector apuntaba hacia el proyectil. → Corregido en el Incremento 1.
4. `Defend` ligado a Ctrl izquierdo; el prompt exige K / clic derecho. → Pendiente (Incremento 2, requiere editar `.inputactions` conservando GUID/IDs).
5. `SampleScene` de plantilla dentro de Build Settings. → Pendiente de decisión del usuario.

### 1.5 Arte de referencia recibido (10 nov)

- **Turnarounds de Cero y Kael**: referencias principales de diseño; correctas como guía de silueta, paleta y proporción. Son opacas (fondo crema) y no son sprites.
- **Hoja de partes de Cero**: piezas sobre fondo transparente pero con **halos verdes de croma/contaminación** alrededor de casi todas las piezas y etiquetas de texto incrustadas. No apta para rig sin limpieza manual.
- **Hoja de partes de Kael**: **fondo oscuro opaco** con marcos y etiquetas. Requiere enmascarado de cada pieza.
- Conclusión: **F3-01 (rig) sigue Bloqueada**. Para desbloquear hace falta PSD/PSB por capas o PNG individuales con alfa limpio. No se integraron estas hojas.

---

## 2. Conflictos de especificación y resolución

Se aplica el prompt maestro (prioritario). El GDD v2.0 **no se ha reescrito todavía**; esta tabla es el registro de resolución hasta actualizarlo (tarea DOC-01).

| # | Tema | GDD v2.0 | Prompt maestro (aplica) | Impacto |
|---|---|---|---|---|
| C1 | Estructura del mundo | Retorno limitado; «no metroidvania» | Mundo conectado, regreso a regiones antes del punto sin retorno del Acto IV | Requiere sistema de transiciones entre salas y persistencia de estado de mundo. |
| C2 | Mapa | No especificado | Revelación automática, Fragmentos de Memoria, Núcleos, marcadores, zoom; sin minimapa | Sistema nuevo (Fase 3). |
| C3 | Combate | «Combo corto» | Ataques individuales, direccionales, golpe hacia abajo | **Aplicado** en Incremento 1. F4-02 debe redactarse sin combo. |
| C4 | Progresión | «No árbol extenso» | Mutágeno: 2 árboles × 3 ramas × 2 mejoras (costes 2/4) | Compatible (árboles pequeños). Sistema nuevo. |
| C5 | Vida/energía | Sin cifras | Inicio 3/3; máx. 15 vida / 13 energía compartidos; salud actual independiente | Hoy la salud es entera por personaje (5). Migración en Fase 3. |
| C6 | D1 (Acto II) | Gesto sutil, por definir | Tratamiento (Cero) o contención (Kael); afecta diálogos y recuerdos, no el final | El prompt rellena el «por definir». Compatible. |
| C7 | Jefe final | Siempre «Kael transformado» | Kael si se elige Cero; Cero si se elige Kael | Dos variantes de jefe IA. |
| C8 | Final de Kael | Contención a costa de ambas vidas | Kael derrota a Cero y se sacrifica | Compatible en esencia. |
| C9 | Habilidades por acto | Infiltración/escudo Acto II; pulso/ruptura Acto III | Primeros poderes en Acto I; doble salto Acto II; triple salto Cero, Ruptura e Impacto Acto III | Los poderes provisionales del Acto I quedan permitidos. |
| C10 | Controles | Defensa clic derecho/K | K/clic derecho, Q, 1–3, M, Esc | `Defend` debe remapearse. |
| C11 | Guardado | Guardado local simple | 3 ranuras, santuarios, Vínculos de Cero, guardado de bifurcación, «Revive la decisión» | Sistema nuevo (Fase 3/5). |
| C12 | Enemigos | «Fragmento Corrupto» | «Fragmento Adaptativo» + Parásito Flotante | Renombrado de texto visible; el prefab conserva GUID. |
| C13 | Personajes secundarios | No | Luma, Daren, Sira, Orven | Contenido narrativo (Fase 4). |

---

## 3. Plan por fases (numeración del prompt maestro)

**Realismo de alcance:** quedan **23 días** hasta el 3 dic 2026. La lista completa (cuatro regiones conectadas, mapa, mutágeno, tres ranuras, cuatro jefes, dos rutas finales, UI temática y rig) excede lo que puede producirse *y verificarse* en ese plazo. Se recomienda proteger primero un recorrido completo de principio a fin con contenido compacto, siguiendo la regla ya documentada en TASKS («recortar variaciones, contenido opcional, animaciones secundarias y pulido P2»). Las decisiones de recorte las toma el usuario.

| Fase | Contenido | Depende de | Prueba de cierre |
|---|---|---|---|
| **1 · Base jugable** | Compañero sin Game Over (✔ código), ataque con ventana/direccional (✔ código), checkpoints en sitio, defensa K (parry Kael / evasión Cero), Tab bloqueado en estados | Fase 1/2 de TASKS | Play Mode: lista de §4.6 + checkpoints/respawn sin recarga |
| **2 · Acto I completo** | Ruta de salas, puzle cooperativo lineal, HUD temático según §13, primer guardado, Centinela Carmesí como jefe con barra | Fase 1 | Recorrido Boot→Acto I→jefe→cierre sin errores |
| **3 · Sistemas globales** | `GameState` persistente (IDs únicos), 3 ranuras, vida/energía 3→15/13, Mutágeno y árboles, selector 1–3, diálogos, pausa, mapa | Fase 2 | Guardar/cargar en cada ranura conserva todo el estado listado en §11 del prompt |
| **4 · Campaña** | Actos II–III compactos, doble/triple salto, Madre de las Esporas, Guardián del Umbral, D1 | Fase 3 | Cada acto recorrible y conectado |
| **5 · Finales** | Bifurcación Acto IV + guardado especial, dos persecuciones, jefe IA Cero/Kael, dos epílogos, Revive la decisión | Fase 4 | Ambas rutas completadas desde guardado de bifurcación |
| **6 · Pulido** | Rig (si hay capas limpias), audio, VFX, accesibilidad, build Windows | Todas | Build limpia completa una ruta |

---

## 4. Incremento 1 — Equidad de combate y seguridad del compañero (10 nov 2026)

### 4.1 Archivos modificados (solo C#; sin escenas, prefabs, constructores ni paquetes)

| Archivo | Cambio |
|---|---|
| `Scripts/Gameplay/Act1GameFlow2D.cs` | Solo la muerte del **activo** produce derrota. El compañero caído queda **aturdido** `companionRecoverySeconds` (5 s), Tab se bloquea mientras tanto (se restaura el estado previo) y revive con el 50 % de salud. Nuevo `HandleProtagonistFell`. |
| `Scripts/Gameplay/FallDeathZone2D.cs` | Delega en `HandleProtagonistFell`: caída del activo → derrota (comportamiento autorizado el 9 nov); caída del compañero → reagrupación segura junto al activo. |
| `Scripts/Gameplay/CombatHealth2D.cs` | `Revive(health, grace)`; los protagonistas caídos se oscurecen hasta revivir. |
| `Scripts/Gameplay/MeleeAttack2D.cs` | Ataque individual con **anticipación** (0,08 s) y **ventana activa** (0,10 s) evaluada cada frame, un golpe por objetivo; **arriba** (W) y **abajo en el aire** (S) con **rebote** al acertar. No daña protagonistas. Valores serializados editables. |
| `Scripts/Characters/CharacterMotor2D.cs` | `ApplyBounce(speed)` (aditivo). |
| `Scripts/Characters/CompanionFollower2D.cs` | `ForceSafeRejoin()` público que reutiliza `TrySafeRejoin` ignorando visibilidad (aditivo). |
| `Scripts/Gameplay/EnemyProjectile2D.cs` | El empuje aleja al protagonista del proyectil. |

### 4.2 Pruebas ejecutadas

- Compilación Roslyn de Unity con los `.rsp` del proyecto: `Assembly-CSharp` y `Assembly-CSharp-Editor` → **0 errores**; ninguna advertencia nueva.
- Revisión del diff: los cambios en `CharacterMotor2D` y `CompanionFollower2D` son aditivos y no tocan los cambios del usuario pendientes de commit.

### 4.3 No verificado

Importación en el Editor, Console y **Play Mode**. Los tiempos (anticipación, ventana, rebote, 5 s de recuperación) son **propuestas** sin ajustar. No hay animaciones específicas para los ataques hacia arriba o hacia abajo: se reutiliza `Attack1`.

### 4.4 Elementos provisionales

Oscurecimiento como indicador de «aturdido»; mensaje de HUD en texto; ausencia de clips direccionales.

### 4.5 Cambios respecto a la especificación

Ninguno. Se mantiene la «derrota por caída» del personaje activo porque el usuario la autorizó para esta versión el 9 nov; cuando existan checkpoints debería pasar a «reaparecer en el último suelo seguro con daño».

### 4.6 Cómo verificar en Unity

1. Abre el proyecto, espera a la compilación y confirma que Console no muestra errores.
2. Abre `SC_Act1_Prototype` → Play.
3. **Ataque:** pulsa J frente a un enemigo; el daño debe coincidir con el corte visible, no con la pulsación. Pulsa J repetidamente: un único impacto por golpe.
4. **Arriba:** mantén W + J bajo un Espectro de Esporas; debe recibir daño.
5. **Abajo:** salta sobre un enemigo, mantén S + J en el aire; al acertar, el personaje rebota hacia arriba. En el suelo, S + J es un ataque frontal (S + Espacio sigue bajando de plataformas).
6. **Compañero aturdido:** deja que un proyectil reduzca la vida del compañero a 0 (o baja `maximumHealth` del compañero a 1 en el Inspector durante la prueba). Esperado: **no** aparece derrota; el compañero se oscurece y se queda quieto, Tab no funciona, aparece el mensaje y a los 5 s revive y vuelve a seguir; Tab vuelve a funcionar.
7. **Caída del compañero:** provoca que el compañero caiga en la zona de caída. Esperado: reaparece junto al activo, sin derrota. La caída del activo sigue mostrando la derrota.
8. **Muerte del activo:** sigue mostrando derrota y los botones de reintento y menú.
9. Revisa Console tras cada prueba e informa del resultado. Hasta entonces, BASE-01 y BASE-02 siguen En progreso.

### 4.7 Próximo incremento propuesto (autorizado por el usuario el 10 nov; ejecutado en el Incremento 2)

- **BASE-03 Checkpoints en sitio:** `Checkpoint2D` (trigger) + respawn de ambos protagonistas en el último checkpoint **sin recargar la escena** (se conservan muestra, oleadas y enemigos derrotados). Necesita colocar 3–4 checkpoints en `SC_Act1_Prototype` (edición de escena).
- **BASE-04 Defensa:** remapear `Gameplay/Defend` a K + clic derecho (conservando GUID/ID); parry temporizado de Kael y evasión precisa de Cero.

---

## 5. Incremento 2 — Base jugable completa y sistemas globales (10 nov 2026)

**Autorización:** el usuario pidió continuar de forma autónoma con toda la especificación (scripts, escenas, prefabs, Input Actions, UI y recursos), consultando solo ante acciones destructivas o cambios narrativos.
**Rama:** `Feature_MasterPlan2D` (creada desde `Feature_FirstPlayable2D`).
**Commits:**
- `9882fe9`: punto de recuperación con todo el trabajo previo.
- `ffb3f99`: sistemas.
- `f317506`: interfaz, contenido del Acto I, puzle y pruebas.
- Documentación: commit siguiente.

### 5.1 Decisión de arquitectura
Para no reescribir escenas grandes sin Editor disponible, los sistemas nuevos se **inyectan en tiempo de ejecución**:
- `GameplayDirector2D` se crea automáticamente en toda escena con `CharacterSwitcher2D` y añade a Cero/Kael defensa, selector de poderes y Vínculo.
- El contenido del nivel se define en `Resources/Levels/<escena>.json` (`LevelLayout2D`).
- La UI temática se construye por código (`AbyssUiRoot`).

Las escenas y prefabs existentes **no se modificaron**. El HUD antiguo se oculta en tiempo de ejecución y sus mensajes se reenvían al nuevo.

### 5.2 Funcionalidades implementadas (código compilado; sin Play Mode)
| Área | Implementación |
|---|---|
| Checkpoints y reaparición | `Checkpoint2D` (instantánea temporal), reaparición de ambos **sin recargar la escena** (se conserva lo descubierto); el jefe se reinicia de forma justa. Caída del activo: vuelve al último suelo seguro con 1 de daño; caída del compañero: se reagrupa. |
| Defensa (K / clic derecho) | Input remapeado conservando el ID del binding. Kael: bloqueo frontal y **parry** (0,18 s) que aturde al atacante (`IStaggerable2D`). Cero: **evasión** y **evasión precisa** (0,16 s) con energía y ralentización breve. |
| Energía | Esferas compartidas (3 → máx. 13), +1/3 por golpe, +0,5 por parry/evasión precisa, Q cuesta 1, nódulos y santuarios restauran. Vida: 3 → máx. 15 compartido, actual por personaje. |
| Poderes | Selector 1–3 por personaje (persistente). Acto I: Pulso infeccioso / Barrera de contención. Los demás indican el acto en que despiertan. |
| Guardado | 3 ranuras JSON con escritura atómica y `.bak`, guardado de bifurcación protegido, «Revive la decisión», IDs únicos de recolectables, jefes y diálogos. Santuarios y Vínculo (mantener E con Cero, 1 energía) guardan. |
| Mapa | Rasterizado de la geometría real, revelación automática por celdas, Núcleos de Memoria (contorno), entradas bloqueadas conocidas, marcadores, zoom y desplazamiento. |
| Mutágeno | 11 unidades en el Acto I + 3 por el jefe; 12 mejoras pasivas con efecto real (dash, pulso, parry, evasión, daño, barrera, invulnerabilidad, nódulos). |
| Interfaz | HUD según la referencia, pausa con opciones, mapa, árboles, diálogo con retrato, muerte, resultados y selector de ranuras. Atenuación en exploración. |
| Acto I | 4 áreas con nombre, 2 santuarios, 4 checkpoints, NPC Luma/Daren/Sira/Orven, diálogos de la mano extendida y la espada hermana, **puzle cooperativo lineal** (placa + membrana + válvula) y **Centinela Carmesí** como jefe (18 PV, fase II al 50 %, barra) en arena propia antes de la salida. |
| Movimiento | Un dash aéreo por salto (antes ilimitado). Infraestructura de doble/triple salto por banderas (bloqueada en el Acto I). |

### 5.3 Pruebas realizadas
- Compilación de `Assembly-CSharp` (85 archivos) y `Assembly-CSharp-Editor` (9) con el Roslyn de Unity 6000.5.5f1 y los `.rsp` del proyecto: **0 errores** y ninguna advertencia nueva (solo la CS0618 previa).
- Validación del JSON del nivel: 30 entradas, sin IDs duplicados.
- Vista previa de composición del HUD a 1920×1080 con las mismas coordenadas del código (no es una captura de Unity). Detectó dos problemas, ya corregidos: el solapamiento entre la barra del jefe y la ranura 3, y el orden de dibujo del relleno.
- **13 pruebas EditMode** escritas en `Editor/Tests/InnerAbyssCoreTests.cs`: ranuras, bifurcación protegida, copia de seguridad ante corrupción, saneamiento, energía, topes 15/13, catálogo y compras, núcleos, mapa, layout y presencia de arte.
- **Las pruebas no se han ejecutado todavía** porque el Editor estaba en Play Mode. Quedó el marcador `Library/InnerAbyss_RunTests.request`: al salir de Play Mode y recompilar, el Editor las ejecuta y escribe `Logs/InnerAbyss_TestResults.txt`. También se pueden lanzar con *Inner Abyss > Run Core Tests*.

### 5.4 No verificado
- Importación en Unity de los scripts y PNG nuevos.
- Console y **Play Mode completo**.
- Apariencia real de la UI en Game View.
- Ajuste de tiempos y daños.
- Rendimiento del rasterizado del mapa.
- Navegación con mando.

### 5.5 Problemas conocidos / riesgos
- **Vida inicial:** 3 (según la especificación) con oleadas de hasta 3 enemigos puede resultar duro. Lo mitigan la vida independiente por personaje, los nódulos, el bloqueo, la evasión y los checkpoints. Se ajusta en `BalanceConfig`.
- **Importación de PNG:** la UI depende de que Unity importe los PNG como Sprite. Las `.meta` se escribieron con esa configuración y hay respaldo `Texture2D → Sprite`.
- **Permiso de cambio de personaje:** `CharacterSwitcher2D` y la recuperación del compañero en `Act1GameFlow2D` lo manipulan en paralelo a los bloqueos del director. Hay que probar los casos combinados (diálogo + compañero aturdido).
- **Animaciones:** no hay clips específicos de golpe arriba/abajo, Hurt ni Death (bloqueados por el arte).

### 5.6 Elementos provisionales
- Todo el arte de interfaz y de objetos de mundo (generado por código).
- Los retratos, recortados de las hojas de referencia.
- Los textos de los NPC y las posiciones del layout.
- Todos los valores de `BalanceConfig`.

### 5.7 Cambios respecto a la especificación
- **Centinela Carmesí:** se reubica en tiempo de ejecución desde x=38 a una arena propia (x≈82), porque en x=38 coincidía con la oleada 3. Es reversible editando `boss.relocate` en el JSON.
- **Caída del personaje activo:** deja de ser una derrota inmediata y devuelve al último suelo seguro con daño (cumple «restauración de progreso al morir»).

### 5.8 Próximas tareas
1. Validar en Unity (pasos en 5.9) y corregir lo que aparezca.
2. Sincronía (F) y su uso en el puzle y el combate; animaciones Hurt/Death con el arte actual.
3. Parásito Flotante y Centinela Inmunológico con escudo frontal (enemigos 4–5).
4. Acto II: escena, Madre de las Esporas, doble salto, Infiltración, Corte purificador y decisión D1.
5. Música con motivo recurrente (síntesis local o recursos libres documentados).
6. Actos III–IV, finales y build Windows.

### 5.9 Cómo verificar en Unity
1. **Compilación y pruebas:** sal de Play Mode y espera a que termine la compilación. Console no debe mostrar errores y `Logs/InnerAbyss_TestResults.txt` debe indicar 13 pruebas aprobadas.
2. **Importación:** los PNG de `Resources/UI/Abyss` y `Resources/World` deben aparecer como *Sprite (2D and UI)*.
3. **Inicio de partida:** Play en `SC_Boot` → menú → **Nueva partida** abre la selección de ranuras → ranura vacía → Acto I.
4. **Diálogo inicial:** Tab queda bloqueado durante el diálogo; se avanza con E.
5. **HUD:** retrato, 3 esferas de vida y 3 de energía, compañero a la derecha y selector 1–3 (2 y 3 bloqueados).
6. **Energía:** golpea enemigos con J y la energía se llena (3 golpes = 1 esfera). Q consume 1.
7. **Defensa:**
   - Kael: mantén K frente a un ataque para bloquear. Pulsa K justo antes del golpe para hacer parry; el enemigo queda aturdido.
   - Cero: K esquiva. Justo antes del golpe es una evasión precisa (anillo verde y cámara lenta breve).
8. **Exploración:**
   - Recoge Mutágeno (contador abajo a la derecha) y los 3 Fragmentos.
   - Activa el Núcleo de la Aldea del Flujo, que cuesta 2 fragmentos.
   - Abre el mapa con M: se ven las zonas visitadas y el contorno del sector, y se colocan marcadores con clic.
9. **Santuario (E):** restaura, guarda y abre los árboles. Compra una mejora de coste 2.
10. **Muerte y caída:**
    - Al morir, la pantalla de muerte reaparece en el último checkpoint sin recargar la escena y conserva lo recogido.
    - Al caer al abismo, vuelves al último suelo seguro con 1 de daño.
11. **Barrera Carmesí y jefe:**
    - En la placa, pide al compañero que la sostenga (E), cruza la membrana y usa la válvula.
    - Centinela: aparece la barra inferior y entra en fase II al 50 %.
12. **Final y guardado:**
    - La salida muestra la pantalla de resultados.
    - Al volver al menú, la ranura muestra Acto I, tiempo y Mutágeno.
    - Continuar retoma en el último santuario.


---

## 6. Incremento 3 — Corrección de UI y personajes articulados (10 nov 2026)

**Commits:**
- `bb10bae`: corrección del fallo de creación de UI, HUD compactado. Sirve de punto de recuperación antes del cambio de arte.
- `702716e`: rig y animación.

### 6.1 Fallo corregido (detectado por el usuario en Unity)
`MissingComponentException` en `AbyssScreen.Initialize`. En el Editor, `GetComponent<CanvasGroup>()` de un componente nativo ausente devuelve un «nulo falso» que `??` no reconoce, así que la UI se detenía tras el HUD y no se creaban el diálogo, la pausa, el mapa, la muerte ni los resultados. Todos los `GetComponent ?? AddComponent` pasan a `UnityObjectExtensions2D.GetOrAdd` (basado en `TryGetComponent`). Además se oculta el título antiguo «ACTO I · MAR CARMESÍ», que se solapaba con el compañero, y el HUD se reduce un ~25 %.

### 6.2 Recursos gráficos creados
- **Piezas:** `Resources/Characters/{Cero,Kael}/*.png`, 23 piezas por personaje más la espada. Se extrajeron de las **hojas de partes del propio proyecto**, que ya dibujan cada pieza por separado con sus zonas de solape, así que no son recortes de una ilustración plana:
  - cabeza, cuello, torso, pelvis y hombreras;
  - brazos, antebrazos y manos (L/R);
  - muslos, espinillas y pie;
  - bufanda, capa, faldón trasero y delantero, dos tiras y cinturón.
- **Limpieza:**
  - Se descartaron etiquetas, letras y marcos por análisis de componentes conexos.
  - En Kael se eliminó el fondo opaco con un des-premultiplicado del mate oscuro.
  - Se revisó en hojas de contacto sobre gris: no hay restos de fondo ni de etiquetas.
- **Espadas:** las espadas hermanas existentes, recortadas y escaladas.

### 6.3 Rig
- `<Name>_rig.json`: 26 huesos por personaje con pivotes en las articulaciones, solapes ampliados en codo y rodilla, tinte del lado lejano y la espada como hija de la mano delantera.
- **Escala:** 1,85 u (Cero) y 1,98 u (Kael), con los pies en el borde inferior del collider (0,72 × 1,4, sin cambios). Las crestas sobresalen del hitbox, como en referentes del género.
- **Construcción:** `CutoutRig2D` crea la jerarquía en tiempo de ejecución (con `SortingGroup` y el personaje activo delante) y oculta los sprites anteriores. Prefabs y escenas no se modifican.
- **Decisión técnica:** el rig es **cutout por transformaciones** (huesos = Transforms). El pesado de vértices de Sprite Skin requiere el Skinning Editor y no puede verificarse sin el Editor. Se puede añadir más adelante para la capa y la bufanda sin cambiar el animador.

### 6.4 Animaciones (22 clips de datos en `abyss_clips.json`)
- **Locomoción:** idle (respiración), run (fase por distancia recorrida, contra el deslizamiento), jump, fall, land, dash (con estelas del rig) y flip para el doble y triple salto.
- **Combate:**
  - Ataque frontal, hacia arriba y hacia abajo, con anticipación de 0–0,07 s, impacto de 0,11–0,16 s dentro de la ventana activa de `MeleeAttack2D` y recuperación.
  - Hurt, death (también para el compañero incapacitado) e interact.
- **Cero:** evade (evasión precisa), pulse, infiltration y rupture.
- **Kael:** block (bucle mientras se mantiene K), parry, barrier, purify_cut y containment_impact.
- **Movimiento secundario:** capa, tiras y faldón reaccionan a la velocidad.
- **Variantes por acto:** `Instability` (temblor; tinte preparado) para la infección de Cero desde el Acto III y la pérdida de control de Kael tras la inyección.
- **Hitbox:** la caja de espada se realinea a la altura y el alcance de la nueva espada; antes estaba a 0,15 u sobre los pies.

### 6.5 Comprobado
- Compilación con el Roslyn de Unity (91 + 10 archivos): 0 errores.
- **Vistas previas renderizadas en Python con la misma cinemática y los mismos datos** (no son capturas de Unity): ensamblaje de ambos personajes, todas las poses clave, juntas sin huecos, espada sujeta en la mano, escala frente a collider y plataforma a 120 px/u.
- Prueba de humo ampliada (rig construido, sprites antiguos ocultos, transiciones idle → run → attack_fwd y pose de incapacitado). **Pendiente de que el Editor la ejecute.**

### 6.6 Pendiente / requiere intervención artística
- **Validación en Unity:** comprobar en Game View el volteo izquierda/derecha, el orden de dibujo entre ambos personajes y el aspecto con la luz 2D.
- **Perspectiva:** el torso y la pelvis de las hojas son frontales (comprimidos al 70 % para dar 3/4). Un torso de perfil dibujado ex profeso mejoraría la silueta.
- **Animaciones especiales:** las de Infiltración, Ruptura, Corte purificador e Impacto de contención existen como poses, pero sus poderes todavía no están implementados.
- **Variantes visuales por acto:** solo existe el temblor. Hacen falta piezas alternativas (marcas infecciosas de Cero y señales de Kael tras la inyección), que pueden añadirse con el mismo nombre de pieza más un sufijo.


### Evidencia en Unity (10 nov 2026, 22:24) — suite automática 14/14

`Logs/InnerAbyss_TestResults.txt`: 13 pruebas EditMode y la prueba de humo `Act1_SmokeSuite`, que entra en **Play Mode real** con `SC_Act1_Prototype`. Todas aprobadas.

**Verificado en runtime:**
- director, UI temática y layout (2 santuarios, 4 checkpoints, NPC, puzle, jefe reubicado con 18 PV);
- rig articulado construido en ambos personajes, con los sprites antiguos ocultos;
- clips idle → run → attack_fwd según el estado;
- diálogo inicial con bloqueo de Tab;
- Mutágeno recogido con su ID;
- compañero incapacitado sin Game Over, con pose de muerte y recuperación a los 5 s;
- muerte del activo con reaparición sin recargar la escena y conservando lo recogido;
- pausa (timeScale 0/1) y revelado del mapa;
- santuario que guarda y abre el árbol de Mutágeno;
- placa cooperativa que abre la membrana;
- jefe que se activa en su arena y entra en fase II al 50 %.

**No cubierto:** entrada real por teclado, aspecto visual en Game View (volteo, deformaciones, espada en la mano vista en pantalla), audio y rendimiento. Las tareas con criterios visuales o manuales siguen En progreso.


---

## 7. Incremento 4 — Enemigos animados, Mar Carmesí ampliado y menús temáticos (10–11 nov 2026)

**Commits:**
- `8130275`: enemigos y jefe.
- `c721bd3`: mundo.
- `b622f1a`: menús y pruebas.

### 7.1 Enemigos
- **Técnica:** `WarpSprite2D` (deformación de malla por regiones: doblar, ondular, inflar, desplazar) junto con `EnemyAnimator2D`, que elige clips de datos según el estado de la IA. Se usan las ilustraciones existentes, así que no hay sustituciones de arte.
- **Estados con clip:** idle, patrol, detect (marca de alerta), chase, windup (brillo de telegrafía), attack, recover, hurt, stunned y dead (desvanecimiento).
- **Tipos:**
  - Fragmento Adaptativo: patas que pisan y mandíbula.
  - Macrófago Rastreador: tentáculos ondulantes; embestida con daño por contacto solo durante el impulso.
  - Entidad de Esporas: el bulbo se carga y dispara.
  - Centinela Inmunológico (nuevo): escudo de membrana frontal. Se vence por la espalda, desde arriba, con poderes o tras un parry.
  - Parásito Flotante (nuevo): picado telegrafiado dentro de su zona.
  - Los voladores tienen una correa de zona y regresan a ella.
- **Centinela Carmesí:** `CrimsonSentinelBoss2D`, de unas 3 u de altura.
  - Movimientos: marcha, golpe al suelo, embestida (aturdido y vulnerable ×1,5 si choca con un muro o recibe un parry), salto con onda al aterrizar, explosión defensiva al acosarlo, y orbes con charcos ácidos temporales en fase II.
  - Fase II: rugido invulnerable.
  - Muerte: deja la anomalía verde.
- **Revisión visual previa:** las regiones se comprobaron con una vista previa en Python. Las flexiones grandes del Centinela arrastraban bloques de píxeles, así que los brazos se limitaron a ±24° y los grandes gestos pasan al cuerpo entero.

### 7.2 Mundo
- **Geometría por datos (`LevelGeometry2D`):** bloques de tejido en la capa de suelo, plataformas de membrana, puente atajo con válvula, decorado animado (sacos, conductos, zarcillos, chozas, farolillos, motas, goteo, luces 2D) y telón de fondo profundo tintado por región. Los límites antiguos se desactivan por nombre; la escena no se modifica.
- **Habitaciones nuevas:**
  - Cámara de la Cápsula: Cero despierta solo y Kael espera hasta el encuentro de la mano extendida.
  - Pozo de Ascenso, vertical.
  - Cámara Alta, secreta, con fragmento de vida y 3 de Mutágeno.
  - Galería Alta, ruta alternativa.
  - Cueva Inferior, con un atajo desbloqueable.
  - Conducto Alto, ruta opcional con Centinela Inmunológico, parásito, esporas y un nicho secreto.
  - Plaza alta de la Aldea, con chozas y farolillos.
  - Arena de la Barrera, con decorado vivo.
- **Contenido:** 11 habitaciones con 12 conexiones; 8 enemigos colocados más las oleadas; 22 de Mutágeno; 4 Fragmentos de Memoria; 7 checkpoints.
- **Mapa:** colores por región, contornos y nombres de las habitaciones visitadas, conexiones descubiertas como venas, fondo de tejido y progreso de exploración.

### 7.3 Menús
- **Menú principal:**
  - Fondo de dos capas con parallax, motas y latido de luz.
  - Cero y Kael renderizados desde sus rigs tendiéndose la mano, y el logotipo.
  - Botones orgánicos con una hoja como indicador de selección.
  - Continuar (la partida más reciente), Nueva partida y Cargar partida (modos de ranura con confirmación de sobrescritura), Opciones, Créditos y Salir, con fundidos.
- **Opciones compartidas:** volúmenes, resolución, pantalla completa, tamaño del texto, reducir destellos (desactiva la cámara lenta) y opacidad del HUD. Se guardan y se aplican.
- **Pausa:** velo translúcido y Reanudar, Mapa, Mejoras, Opciones y Menú principal.
- **Árboles de mejora:** placas verde y carmesí, venas que se iluminan y nodos asequibles que laten.
- **Créditos:** con desplazamiento automático.
- **Sin cambios en este incremento:** diálogo, muerte y resultados conservan el estilo anterior.

### 7.4 Pruebas
- Compilación de ambos ensamblados con el Roslyn de Unity: 0 errores.
- La suite de Unity amplía la prueba de humo (inicio en solitario y encuentro) y añade `Act1_EnemiesWorldAndMenus`. Resultado: ver §7.6.

### 7.5 Pendiente / riesgos
- **Sin verificar en Game View:**
  - legibilidad de la deformación y de las alturas de plataformas;
  - saltos de los nuevos tramos (diseñados para un salto de 2,5 u sin doble salto);
  - orden de dibujo del decorado;
  - rendimiento de las motas.
- **Arte:** el Parásito y los iconos son arte provisional generado; el Centinela Inmunológico es un recoloreado del Centinela.
- **Fuera de alcance de este incremento:** música con motivo, Sincronía, poderes de los Actos II–III y Actos II–IV.

### 7.6 Resultado de la suite en Unity (11 nov 2026)
Unity 6000.5.5f1 en **modo batch** (`-runTests`, importación y compilación reales, con Play Mode dentro de las pruebas): **15/15 aprobadas**, sin errores de compilación.
- Primera ejecución: 13/15. Los dos fallos eran de las propias pruebas:
  - la prueba esperaba 4 checkpoints y ahora hay 7;
  - la prueba del escudo leía el `Transform` antes del paso de física.
- Aviso de DOTween por un fundido sobre un `CanvasGroup` destruido al descargar la escena: corregido con `SetLink`.


---

## 8. Incremento 5 — Mar Carmesí no lineal, compañero, espada hermana y enemigos pulidos (11 nov 2026)

Punto de recuperación previo: tag `recovery/pre-increment5` (commit `679a780`).

### 8.1 Espada hermana (corrección narrativa)
- **Inicio desarmado:** Cero empieza sin espada. `MeleeAttack2D.WeaponAvailable` rechaza el ataque en origen, de modo que no hay animación, hitbox ni energía. La pieza `sword` del rig se oculta.
- **Sin afectar al resto:** correr, saltar, esquivar e interactuar siguen disponibles. Al intentar atacar aparece un aviso breve.
- **Escena de entrega (`SisterSwordCeremony2D`, en el Pliegue del Encuentro), en orden:**
  1. Cero cae de rodillas.
  2. Kael se acerca y le tiende la mano; Cero se levanta.
  3. Conversan.
  4. Kael saca la segunda espada hermana: un objeto real sujeto a su mano trasera.
  5. La espada viaja hasta la mano de Cero y en ese instante se activa la pieza del rig.
  6. Cero alza la espada y aparece la indicación de controles de combate.
- **Diálogo:** solo se reordenaron líneas ya aprobadas; se eliminó una línea duplicada sobre Tab.
- **Persistencia:** bandera `CeroHasSisterSword`, guardada en la partida.
  - Las partidas antiguas que ya habían pasado el encuentro conservan la espada (migración en `GameSaveData.Sanitize`).
  - La escena no se repite si la bandera `act1.dialogue.awakening` existe.
- **Poses nuevas:** kneel, rise_take_hand, offer_hand, offer_sword, receive_sword y sword_raise. Revisadas en una vista previa del rig en Python.

### 8.2 Mapa (16 habitaciones, 22 conexiones)
- **Habitaciones nuevas:**
  - Puente de Venas: ruta superior desde la Galería Alta hasta la Escalera y el Conducto Alto. Tiene plataformas pulsantes, una vejiga móvil y una cornisa que requiere doble salto.
  - Raíces Hundidas: zona tranquila con un fragmento de memoria. Su pozo es de doble sentido.
  - Bolsa Sellada (secreta): membrana densa que requiere Infiltración (Acto II).
  - Conductos Inferiores: zona de combate con un canal ácido cruzado por una vejiga móvil y un elevador-atajo con válvula.
  - Cámara Calcificada (secreta): quiste que requiere Corte purificador (Acto II).
- **Barreras:**
  - Velos de zarcillos que se abren con la espada. Esto obliga a pasar por el encuentro y luego funcionan como atajos persistentes.
  - Barreras de habilidades futuras.
- **Estructura:**
  - El antiguo foso mortal de la Escalera ahora lleva a los Conductos Inferiores. La red de seguridad pasa a y = −22.
  - Grafo con 7 circuitos independientes, 5 atajos y 2 conexiones secretas.
  - Atajos en el mapa: se muestran cuando su bandera existe.
  - Cuatro zonas conservadas.
- **Checkpoints:** 10 en total (3 nuevos); se mantienen los 2 santuarios.
- **Encuentros con intención:**
  - Antes de la espada solo hay parásitos territoriales, que se esquivan.
  - Los fragmentos de las Cavidades aparecen tras la entrega, en el viaje de vuelta.
  - Primer fragmento de práctica tras la entrega.
  - Variante blindada en los Conductos y ágil en la Barrera.
- **Correcciones:**
  - Pozo de Ascenso del incremento 4: la plataforma a 6,0 quedaba bajo el suelo de la Cámara Alta con 1,3 de holgura (el personaje mide 1,4), así que la parte alta era inalcanzable. Se recolocó.
  - Último escalón del Puente de Venas: se bajó a 6,0.
- **Análisis de alcanzabilidad:** una prueba recorre los colisionadores reales con los arcos de salto reales de Kael y Cero y comprueba lo siguiente:
  - todo lo obligatorio es alcanzable;
  - los 3 secretos de habilidades futuras no lo son;
  - sin espada no se puede rodear el encuentro.

### 8.3 Compañero (`CompanionFollower2D`)
- **Estados:** Follow, Wait, Jump, AvoidHazard, Assist, Shelter, Hold, Stuck y Recover.
- **Seguimiento:**
  - Sigue el rastro real del jugador (apoyos y despegues), así que usa las mismas rutas, saltos, caídas y elevadores.
  - Mantiene distancia natural con histéresis.
  - Evita charcos ácidos, orbes y caídas a zonas mortales.
  - Espera de forma segura si no puede avanzar.
  - Sus saltos se limitan a sus capacidades reales (altura de salto y saltos aéreos desbloqueados).
- **Cooperación:**
  - Orden contextual con E: «espera aquí» / «sígueme».
  - Camina hasta la placa del puzle (antes se teletransportaba) y vuelve a seguir al jugador al terminar.
  - Asiste con la espada contra enemigos que luchan con el jugador, con daño reducido y sin golpear el frente del escudo.
  - Contra el jefe se refugia en el extremo opuesto de la arena y solo ataca cuando el jefe está aturdido.
- **Reagrupamiento excepcional:** solo tras un bloqueo largo o mucha separación.
  - Fuera de cámara se mueve al instante.
  - En cámara usa un fundido de 0,28 s, sin aparición brusca.
  - Contador de diagnóstico `RegroupCount`.
- **Sin Game Over por el compañero:** sus fallos nunca terminan la partida. Se conserva el sistema de recuperación del compañero aturdido.

### 8.4 Enemigos
- **Fragmento Adaptativo:**
  - Patrulla con pausas.
  - Anticipación de 0,4 s con agachado y paso atrás, embestida corta y recuperación de 0,6 s (ventana de castigo).
  - Se acelera tras cada herida (adaptación).
  - Variantes regionales: blindada y ágil.
- **Macrófago Rastreador:**
  - Se detiene a distancia de embestida, se agacha con temblor 0,55 s y embiste en la dirección fijada.
  - Recuperación de 0,7 s.
  - Aceleración suavizada para evitar giros bruscos.
- **Centinela Inmunológico:**
  - Gira despacio (0,7 s, con la espalda expuesta).
  - Al bloquear: chispa de escudo en el punto de contacto, retroceso y aviso la primera vez.
  - Tras 2 bloqueos responde con un golpe de escudo y después baja el escudo 1 s (visible y vulnerable de frente).
- **Parásito Flotante:**
  - Correa estricta (zona + 0,4).
  - Persecución máxima de 3,5 s y luego 2,5 s de retirada.
  - El picado se acorta para terminar dentro de su zona.
  - Atraviesa las membranas, así que no se atasca.
- **Centinela Carmesí** (sin cambios de vida):
  - Marcas en el suelo durante cada anticipación: zona del golpe, carril de embestida, punto de aterrizaje, impactos de orbes y anillo de explosión. Los orbes caen en los puntos marcados.
  - Chispas de aturdimiento con aviso.
  - Estremecimiento al recibir daño con un tiempo mínimo entre reacciones (sin bloqueo en bucle).
  - Rugido de fase II de 1,3 s con mensaje.

### 8.5 Pruebas
- **Compilación:** ambos ensamblados con el Roslyn de Unity, 0 errores.
- **Pruebas nuevas en la suite de Unity:**
  - Core: espada y migración, la ceremonia sustituye al diálogo antiguo, y grafo del mapa (conexo, ≥4 circuitos, ≥4 bifurcaciones, atajos con bandera, secretos, 4 zonas).
  - Play Mode: persistencia de espada, velos y elevador tras guardar y cargar; comportamiento del compañero; alcanzabilidad sin saltos imposibles.
  - La prueba de humo se actualizó para el inicio desarmado y la entrega completa.
- **Resultado:** 21/21 aprobadas en Unity 6000.5.5f1 en modo batch (-runTests EditMode, incluye 5 pruebas con Play Mode), 0 errores de compilación, 0 avisos de DOTween. Ejecuciones previas: 19/21 (una ranura de guardado inválida en la propia prueba; el compañero golpeaba desde encima de Cero porque los protagonistas colisionaban entre sí, corregido con IgnoreCollision) y 20/21.

### 8.6 Pendiente / riesgos
- **Sin verificar en Game View:**
  - lectura visual de la entrega y de las poses nuevas;
  - lectura de las marcas del jefe;
  - comportamiento del compañero en recorridos largos reales (elevador, plataformas pulsantes);
  - orden de dibujo del arte nuevo.
- **Arte provisional:** velos, membrana densa, quiste y vejiga, dibujados por código.
- **El análisis de alcanzabilidad es estático:** aproxima el tiempo de las plataformas móviles y pulsantes.


---

## 9. Incremento 6 — Centinela Carmesí como jefe completo (11 nov 2026)

Punto de recuperación previo: tag `recovery/pre-increment6` (commit `778c913`). Regla vigente: todo se desarrolla con intención de versión final; lo que aún no la alcanza se indica como dependencia.

### 9.1 Arte y animación del jefe
- **Rig jerárquico:** la ilustración del Centinela (`Art/Enemies/Sentinel/CrimsonSentinel_Test.png`) se recortó en 12 piezas con «tapas» de tendón en las articulaciones.
  - Se generó con un script reproducible, guardado en el scratchpad de la sesión.
  - Archivos: `Resources/Characters/CrimsonSentinel/*`, rig en `CrimsonSentinel_rig.json`.
  - Sustituye la deformación de un único sprite.
  - Los brazos se alargaron un 18 % en el rig para que los gestos grandes se lean.
- **25 clips** (`Resources/Enemies/sentinel_clips.json`): reposo con respiración, marcha, marcha enfurecida, detección, rugido, anticipación y golpe al suelo, recuperación, preparación y embestida, choque contra pared, aturdimiento, preparación, salto, caída y aterrizaje, preparación y explosión defensiva, preparación y disparo de orbes, daño, transformación, reposo enfurecido, muerte y cadáver.
- **`BossRigAnimator2D`:**
  - Mezcla entre clips.
  - Estremecimiento aditivo al recibir daño, que no interrumpe el ataque.
  - Tinte pulsante y luz roja durante la anticipación.
  - Chispas de aturdimiento.
  - Fase II: fisuras luminosas sobre las placas y núcleo expuesto con luz propia (`torso_cracks.png`, `core.png`).
- **Escala:** el prefab del jefe tiene escala 0,554. Ahora se compensa tanto en el rig como en la caja de daño (≈3 u de altura). Las capturas en Unity revelaron que antes el jefe medía lo mismo que los protagonistas.
- **Corrección del incremento 5:** en Unity un valor de fotograma clave sustituye al valor base. Tres poses de la entrega de la espada (arrodillarse, tender la mano, ofrecer la espada) estaban escritas como desplazamientos y no se habrían visto en el juego.

### 9.2 Máquina de estados y combate (`CrimsonSentinelBoss2D`)
- **Estados:** Intro, Idle, Evaluate, Approach, Telegraph, Attack, Recovery, Stunned, PhaseTransition, Dying y Dead, más el indicador Enraged (fase II).
- **Selección de ataque:**
  - por distancia, altura del objetivo, longitud del carril de embestida, tiempos de reutilización y penalización por repetición;
  - la explosión defensiva responde a la cercanía prolongada o a 4 golpes recibidos;
  - nunca lee las entradas del jugador.
- **Ataques:**
  - Golpe al suelo: zona marcada, impacto y ondas que recorren el suelo; se saltan o se atraviesan con el impulso.
  - Embestida: dirección fijada al empezar la anticipación. Contra una pared aturde 2,1 s; un parry en el momento comprometido aturde 1,6 s; si falla, patina con una ventana de castigo.
  - Salto pesado: aterriza exactamente en el punto marcado, con onda y ventana de castigo.
  - Explosión defensiva: anillo que se contrae como aviso.
  - Fase II — orbes orgánicos en parábola hacia puntos marcados.
  - Fase II — charcos ácidos temporales (3,6 s, máximo 4 a la vez).
- **Reglas:**
  - Solo hace daño dentro de la ventana activa de cada ataque.
  - Aturdido recibe ×1,5 de daño.
  - Tras un aturdimiento tiene 5 s de inmunidad al parry: no se puede encadenar.
  - Estremecimiento visual sin bloqueo en bucle.
  - Invulnerable durante el rugido, la transformación y la muerte.
  - La transición de fase ocurre una sola vez.
  - La vida no cambia: 18.
- **Física:**
  - El jefe no colisiona con los protagonistas (el jugador no puede frenar la embestida con el cuerpo).
  - Atraviesa las membranas de un sentido, que son refugio del jugador.

### 9.3 Arena y presentación (`BossArena2D`)
- **Inicio del combate:** pasada la válvula de la barrera.
  - La membrana de entrada se sella y sirve de pared para la embestida.
  - Si el compañero se queda fuera, se reagrupa dentro con un fundido discreto.
- **Cámara y presentación:**
  - Encuadre de cámara (5,6) con foco entre jugador y jefe y sacudidas suaves (se reducen con «reducir destellos»).
  - Primer encuentro: despertar, rugido y título, con breve bloqueo de controles. En los reintentos, solo un rugido corto.
- **Geometría:**
  - Pared orgánica a la derecha, unida a la isla pintada.
  - Dos membranas bajas para esquivar ondas y orbes.
  - Barrera vital translúcida al fondo.
  - Se oculta el rectángulo provisional «Aperture» de la escena.
  - Columna de tejido que oculta la costura del fondo en x ≈ −4.
- **Combate activo:** mientras la arena está sellada, el combate sigue activo aunque el jugador se pegue a una pared. Antes, junto a la pared derecha, el jefe dejaba de luchar.
- **Victoria:**
  - Animación de derrota, apertura de la entrada, disolución de la barrera vital y apertura de la membrana cooperativa si no se había estabilizado.
  - Breve diálogo de Cero y Kael sobre la luz verde.
  - Anomalía verde.
  - Bandera del jefe y guardado automático con reaparición antes de la arena.
- **HUD:** la barra del jefe muestra «GUARDIÁN DE LA BARRERA» y «NÚCLEO DESESTABILIZADO».

### 9.4 Efectos y sonido
- **`BossVfx2D`** (presupuesto de 220 partículas): polvo orgánico, escombros de tejido en la embestida, fragmentos de caparazón, chispas, anillos, marcas de aviso en el suelo y ondas.
- **Enemigos normales:** reutilizan fragmentos y polvo al morir y chispas al recibir daño.
- **`BossAudio2D`:** 16 sonidos sintetizados por código (originales, sin muestras de terceros) y dos bucles de combate que se mezclan con el ambiente del Acto I (que baja de volumen durante el combate).
  - **Dependencia para versión final:** una pasada de diseño sonoro profesional o con grabaciones con licencia verificable. La síntesis actual es funcional, no un mezclado final.

### 9.5 Pruebas
- **Resultado:** 23/23 aprobadas en Unity 6000.5.5f1 en modo batch (incluye 7 pruebas con Play Mode y las 21 anteriores), 0 errores de compilación, 0 excepciones ni avisos de DOTween en el log.
- **`Boss_FullEncounterRules`** comprueba:
  - presentación (invulnerable, controles bloqueados y luego liberados, música);
  - golpe al suelo: ninguna pérdida de vida durante toda la anticipación, daño en el impacto, ondas y recuperación;
  - parry que aturde en la embestida, daño ×1,5, inmunidad que impide encadenar, aturdimiento contra la pared;
  - salto que aterriza en el punto marcado y explosión con anticipación;
  - fase II única con invulnerabilidad, núcleo visible y cambio de música;
  - 3 orbes y entre 1 y 4 charcos que desaparecen;
  - 14 s de IA libre: ningún estado dura más de 6 s, partículas dentro del presupuesto, el compañero no recibe daño y se refugia o asiste;
  - daño de Cero y de Kael;
  - derrota: barrera abierta, bandera, guardado y anomalía.
- **Capturas reales de Unity:** con `INNER_ABYSS_CAPTURE_DIR`, la prueba guarda imágenes de la cámara del juego en cada momento clave y de la escena de la espada. Así se detectaron los fallos de escala, del rectángulo provisional y de la pared.

### 9.6 Pendiente
- **Centinela Inmunológico:** sigue siendo un recoloreado del jefe. Un diseño propio de calidad final necesita una ilustración dedicada por piezas (dependencia de arte). No se ha sustituido por un montaje de piezas para no presentarlo como definitivo.
- **Arte de origen del jefe:** es una sola ilustración en vista 3/4, lo que limita los giros grandes de torso y cabeza. Para la versión final conviene un set de piezas pintado en perfil.
- **Revisión visual pendiente en Game View:** lectura de cada ataque a velocidad real, ritmo de la música, sacudidas y HUD.
- **Sin verificar:** las victorias completas jugando solo con Cero y solo con Kael. Las pruebas verifican daño, parry y reglas, no una partida humana.


---

## 10. Increment 7 — Act I rebuild: prologue (14 Nov 2026) — IN PROGRESS, visual review pending

Recovery point: tag `recovery/pre-act1-rebuild` (commit `926bdf7`). Tests run on an **isolated copy** of the project (the user's Editor stays open; the original is never opened twice).

### 10.1 What was implemented
- **Organic terrain (`OrganicTerrain2D`):** solids and platforms are drawn as meshes with an irregular outline, cellular tissue texture, a glossy membrane rim along the walkable edge and a webbed belly underneath. Colliders unchanged. Vessels and the column replace the old tiled bars.
- **Depth (`DepthLayers2D`):**
  - The scene's painted backgrounds become endless planes, so their edges no longer show.
  - New generated planes: far organs and mid vessels.
  - Foreground layer at the screen edges that loses opacity near the player.
  - Distant heart as a landmark with its own parallax.
- **Ambient life:**
  - luminous polyps on tissue tops (with a light budget);
  - glow-mites that shy away from the player;
  - light shafts;
  - new sac and tendril art.
- **Prologue cinematic (`PrologueCinematic2D`):**
  - heartbeat in darkness;
  - fade over the organism;
  - camera journey and push-in on the capsule pulsing with the heart;
  - the capsule opens;
  - Cero struggles up, stumbles, looks at his hands and around;
  - control is handed over and his thoughts play.
  - Hold Jump to skip.
- **Reveal (`RevealMoment2D`):** in the Pozo de Ascenso the camera pulls back toward the heart. Not captured yet.
- **Meeting with Kael:**
  - Kael waits on a ledge, watching warily.
  - A Fragmento emerges behind the unarmed Cero; he backs away and falls.
  - Kael jumps down and kills it.
  - Hand, conversation and sword (as before), plus a test swing.
- **First cooperative puzzle** after the sword (plate + membrane).
- **Rig clips:** sleep, struggle, stumble, look at hands, look around, recoil, wary, test swing.
- **Audio:** synthesised heartbeat, swell and chime.

### 10.2 Tests
- 24/24 in Unity 6000.5.5f1 (batchmode on the isolated copy).
- New capture test: `Capture_PrologueAndWorld`.
- Intermittent: in one run a boss state lasted 6.07 s (limit 6 s). The test now reports which state it was if it happens again.

### 10.3 Honest visual assessment (from the Game View captures)
- **Better:** the flat rectangles and tiled bars are gone; the tissue reads as organic.
- **Not final:** the slabs are still regular blocks (flat tops, repeated texture, a cut corner rather than a living edge). Opening and wide shots still show platforms floating against the background. The new procedural art clashes in style with the scene's painted platforms. The sanctuary and other props are still provisional. The capsule is legible but simple.
- **Pending:** scene 5 (the reveal) has no capture; the timing and feel of the camera moves need the user's review.


---

## 11. Incremento 8 — Lenguaje del organismo vivo: prólogo, animación y mapa (15 nov 2026) — EN PROGRESO

Punto de recuperación: tag `recovery/pre-living-organism` (commit `ad6a022`). Las pruebas se ejecutan en una copia aislada del proyecto, porque el Editor del usuario permanece abierto.

### 11.1 Terreno (fase A, solo en el prólogo: x < 10)
- **Masa viva:**
  - La masa queda en penumbra, con la oscuridad integrada en la textura.
  - Una franja de luz superficial y un labio de carne fino con flecos irregulares.
  - Flancos con lóbulos y zarcillos colgantes bajo los voladizos.
  - Los bloques contiguos se fusionan en una sola masa, sin costuras.
- **Superficies anatómicas según su contexto:**
  - junto a una pared: rama vascular que nace de ella;
  - bajo un techo: nódulo celular suspendido por venas;
  - entre huecos: membrana tensada entre dos nudos.
  - Las plataformas pintadas de la escena dentro del prólogo se visten con el mismo lenguaje.
- **Cámaras anatómicas:** paredes de cavidad orgánicas alrededor de las habitaciones de las Cavidades del Despertar.
- **Fondo:**
  - Vasos sanguíneos diagonales en lugar de barras horizontales.
  - Se quitó la columna-bloque.
  - Planos de fondo más altos, para que no se vean sus bordes.

### 11.2 Animación de Cero y Kael
- **Crestas:** separadas de la cabeza como pieza propia; los originales se respaldaron fuera del proyecto.
- **Movimiento secundario con muelles amortiguados** en cresta, bufanda, capa, colas y faldones. Responde a la aceleración, a los cambios de velocidad vertical, a la rotación del torso y a los giros.
- **Clips nuevos o rehechos:**
  - reposo con respiración y cambio de peso;
  - reposo en alerta (cerca de enemigos o tras combatir);
  - caminar y correr con más peso;
  - arranque, frenado y giro;
  - impulso de salto, ápice y caída;
  - aterrizaje suave y fuerte;
  - tambaleo al encadenar golpes.

### 11.3 Prólogo
- **Toma inicial:** empieza sobre el organismo, con el corazón lejano y sin plataformas, y desciende hasta la cápsula.
- **Marcadores ocultos durante la cinemática:** barras de vida y marcador del personaje activo.

### 11.4 Mapa (fase B)
- **Nuevo `OrganicMapRenderer`:** registro topológico del organismo.
  - Cámaras irregulares tintadas por región, con membrana y brillo interior.
  - Venas curvas: pasaje, pasaje vertical, atajo abierto con pulsos (dorado) y pasaje secreto punteado.
  - Cámaras conocidas pero no visitadas con contorno discontinuo.
  - Secretos sugeridos junto a cámaras exploradas.
  - Checkpoints, santuarios, objetivo principal, protagonistas y marcadores.
- **Ya no dibuja colisiones ni plataformas.**

### 11.5 Pruebas
- 24/24 en Unity 6000.5.5f1 (modo batch, copia aislada).
- La prueba de capturas incluye ahora la revelación, secuencias de movimiento y el mapa con la interfaz.

### 11.6 Estado honesto
- **Funciona y se ve mejor:**
  - mapa orgánico;
  - toma inicial;
  - nódulos suspendidos, ramas y membranas;
  - continuidad del suelo.
- **Calidad visual todavía no final:**
  - las grandes masas siguen leyéndose como losas, porque la geometría de colisión del nivel es rectangular (necesita rediseño de la forma de las habitaciones, no solo de su vestido);
  - el arte es procedural, no ilustración.
- **Provisional:**
  - santuario (jaula cian);
  - checkpoints;
  - recolectables;
  - plataformas pintadas fuera del prólogo.
- **Animación:** solo verificada en capturas fijas; el movimiento real (springs, transiciones) requiere revisión del usuario en el Editor.
- **Fase C/D no iniciada.**
