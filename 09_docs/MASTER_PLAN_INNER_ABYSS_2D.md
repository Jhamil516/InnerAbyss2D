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

### 4.7 Próximo incremento propuesto (requiere tu autorización para tocar escena e input)

- **BASE-03 Checkpoints en sitio:** `Checkpoint2D` (trigger) + respawn de ambos protagonistas en el último checkpoint **sin recargar la escena** (se conservan muestra, oleadas y enemigos derrotados). Necesita colocar 3–4 checkpoints en `SC_Act1_Prototype` (edición de escena).
- **BASE-04 Defensa:** remapear `Gameplay/Defend` a K + clic derecho (conservando GUID/ID); parry temporizado de Kael y evasión precisa de Cero.
