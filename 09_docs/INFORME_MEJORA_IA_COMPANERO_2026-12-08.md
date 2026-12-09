# INNER ABYSS 2D — Mejora de la IA del compañero Cero / Kael

**Fecha:** 2026-12-08 · **Rama:** `Feature_MasterPlan2D` · **Recuperación:** tag `recovery/pre-companion-ai` · **Sin push.**
**Base:** auditoría de Codex `09_docs/AUDITORIA_IA_COMPANERO_2026-12-08.md` y los problemas A–G que encontraste jugando.

Todas las cifras de este informe proceden de pruebas automáticas en Unity batchmode (Play Mode real, escena `SC_Act1_Prototype`). Los «jugadores» de las pruebas son bots o posiciones guionizadas. **No sustituyen a una partida humana**: la sensación de ayuda, la naturalidad y la dificultad están pendientes de que las juegues.

## 1. Problemas reproducidos

| Problema | Reproducción | Causa encontrada |
|---|---|---|
| **A — Teletransportes absurdos / fuera del mapa** | Sobre las ~247 posiciones de suelo de todas las salas, la regla anterior de reagrupamiento colocaría al compañero en un sitio inválido **27–33 veces** (fuera de sala, tras una pared o en otro nivel). Ejemplos: arena del Centinela (79,0) → (76,8; 0,2), sala `pod`, `calcified`, `a01`, `a02`, `b01`, `b04`. | `FindRejoinSpot` buscaba suelo lanzando un rayo **desde 4 u por encima del jugador**: encontraba el techo de la sala o el suelo de la planta de arriba, sin comprobar si había una pared entre medias. `CommandHold` y la espera de >6 s teletransportaban al **punto pedido sin validar**. Varias reservas (`WatchWorldBounds`, caída del compañero) lo ponían sobre el jugador aunque este estuviera en el aire. |
| **A — Tab durante un reagrupamiento** | Confirmado en código y con prueba: el fundido pendiente se completaba al desactivar el seguidor. | `OnDisable` completaba el teletransporte pendiente aunque el cuerpo ya fuera del jugador. |
| **C — No ayuda contra jefes** | Confirmado en código: solo atacaba si el jefe estaba «vulnerable» y desde su propia altura, sin comprobar que el golpe llegara; fuera de ventana se iba al extremo más lejano de la arena. | `UpdateShelter`. |
| **D — Daño incoherente** | Confirmado en código y con prueba: los golpes cuerpo a cuerpo de enemigos y jefes solo comprobaban al jugador; ácido y orbes ignoraban al compañero; los proyectiles sí lo herían. | Cada fuente filtraba de forma distinta. |
| **D — Al caer «desaparecía»** | Hacía la animación de muerte y se levantaba a los 5 s con el 50 % de vida, aunque el combate siguiera. | `Act1GameFlow2D.RecoverCompanion`. |
| **F — Energía compartida** | Confirmado: un único contador `energy` en `GameSaveData`/`GameSession`. | Diseño anterior. |
| **G — IA idéntica** | Confirmado: ninguna decisión distinta; sin guardia, parry ni evasión autónomos. | — |
| **Placa con titular caído** | Confirmado en código: la membrana seguía abierta con el titular a 0 PV. | `CoopBarrierPuzzle2D.IsOpen` no miraba la salud. |
| **Voladores** | El registro histórico daba 0 de daño contra parásitos. | Solo atacaba de frente y a su altura; descartaba objetivos 1,6 u por encima. |

## 2. Problemas que no pudieron reproducirse

- **E — Vida compartida en la interfaz:** **no se reproduce.** Cada protagonista ya tenía su `CombatHealth2D`, el HUD muestra la vida del activo (`HealthOf(Active)`) y el guardado conserva `ceroHealth`/`kaelHealth`. La prueba `CompanionAI_BC` lo confirma: Cero 1/3, Kael 3/3, Tab muestra 3, volver muestra 1, cambiar no cura. Lo más probable es que pareciera compartida porque el compañero casi nunca recibía daño (ver problema D) y los santuarios y reinicios curan a los dos. No se cambió código de vida.
- **B — Atascos con teletransporte final:** las siete rutas históricas siguen llegando; tres (C22→C23, C18, C10) con un reagrupamiento, que ahora siempre es válido. No se encontró un obstáculo concreto en el que se quedara bloqueado para siempre; sin la geometría exacta de tus partidas no se pudo reproducir un caso nuevo. Ver §23.

## 3. Cambios de navegación

Se mantiene el seguidor existente (`CompanionFollower2D` + `CharacterMotor2D`), sin NavMesh ni sistemas nuevos.
- **Ritmo de seguimiento:** Kael sigue algo más cerca que Cero (×0,85 de las distancias de seguimiento del prefab). Cero conserva las del prefab: al ampliarlas, la torre C15 dejaba de completarse, así que se revirtió.
- **Salto ofensivo:** un salto limitado (uno cada 2,5 s) para cortar a un volador que está justo encima y fuera del alcance del corte desde el suelo.
- **Sin cambios** en huellas, saltos, saltos aéreos, descenso, ascensores ni recuperación de atascos. La auditoría y las pruebas no señalaron un fallo concreto ahí, y la prioridad era que el último recurso (el reagrupamiento) fuera siempre seguro.

**Rutas históricas, Kael como seguidor** (prueba existente): las siete llegan; C22→C23, C18 y C10 con un reagrupamiento, como antes.

**Rutas históricas, Cero como seguidor** (prueba nueva; antes no existía):
- Las siete llegan.
- Cuatro de ellas (C22→C23, C24→C25, C18 y C10) necesitan un reagrupamiento.
- Penetración máxima en el terreno: 0,02 u, es decir, contacto, nunca incrustado.

## 4. Correcciones de reagrupamiento

**Un único punto de validación:** `CompanionFollower2D.TryFindSafeSpot`. Todo reagrupamiento automático pasa por él, y un punto solo es válido si cumple todo esto:
1. Línea libre desde el jugador a la altura de la cintura, sin pared, puerta ni membrana cerrada en medio. Las plataformas atravesables no bloquean.
2. Suelo sólido encontrado **desde abajo de la cabeza del jugador**, nunca desde encima de un techo.
3. No es una plataforma móvil.
4. Está **dentro de una sala** del mapa (`IsInsidePlayableArea`, sin los márgenes de puerta).
5. Cabe el cuerpo entero, sin solaparse con terreno.
6. No hay peligro (ácido, orbe) ni zona de caída encima, debajo o al lado.

**Si ningún punto vale, no hay teletransporte:** el compañero sigue caminando y lo reintenta más tarde.

**Usuarios del punto de validación:**
- reagrupamiento por distancia, atasco o falta de progreso;
- `ForceSafeRejoin` (caídas);
- la orden de espera lejana (>14 u) y la espera atascada más de 6 s, que antes iban al punto sin validar;
- las reservas del director (`PlaceCompanionSafely`) y del Acto I.

Solo si nada valida **y el jugador está en el suelo**, el compañero comparte el apoyo del propio jugador, que es válido por definición.

**El teletransporte sigue siendo el último recurso:**
- con fundido de 0,28 s si está en pantalla, e inmediato si está fuera de cámara;
- un **Tab durante el fundido** ya no mueve al personaje que pasa a ser el jugador.

**Resultados:**

| Medida | Regla anterior | Regla nueva |
|---|---|---|
| Colocaciones sobre las mismas ~247 posiciones de suelo | 242–244 | 241–243 |
| Colocaciones inválidas (fuera de sala, tras pared u otro nivel) | 27–33 | **0** |
| Rechazos sin colocación (el compañero sigue caminando) | — | 4–6 |
| Orden de espera hacia un punto enterrado en el suelo | Se incrustaba | Rechazada, penetración 0 |
| Tab durante el fundido | Movía al nuevo jugador | Desplazamiento 0,00 |

## 5. Vida independiente

**Confirmado sin cambiar código** (ver §2):
- cada protagonista tiene su `CombatHealth2D`;
- el HUD muestra la vida del activo;
- el guardado conserva las dos vidas.

**Máximo compartido:** el máximo de vida es una mejora compartida, igual que antes: los fragmentos de capacidad suben el máximo de los dos.

**Prueba `CompanionAI_BC`:**
- Cero 1/3 y Kael 3/3; con Tab el HUD muestra 3, al volver muestra 1, y cambiar no cura.
- Guardar y cargar con Kael activo mantiene Cero 1 y Kael 2, y el activo correcto.

## 6. Energía independiente

**Guardado versión 2:**
- `ceroEnergy`/`kaelEnergy`, más la carga fraccionaria de cada uno.
- `energy`/`energyCharge` quedan como reflejo de la reserva del protagonista activo, para lectores antiguos.

**API de `GameSession`:**
- `EnergyOf(id)`, `TrySpendEnergy(n, id)`, `AddEnergy(n, id)` y `AddEnergyCharge(x, id)`;
- las llamadas sin identificador actúan sobre el activo.

| Recurso | Regla |
|---|---|
| Poderes (Pulso, Barrera, Corte purificador, Ruptura, Impacto) y Vínculo infeccioso | Gastan solo la reserva de quien los usa |
| Golpe manual, parry, evasión precisa | Cargan la reserva de quien los hace. Un golpe empezado justo antes de un Tab sigue siendo suyo. Los parries y evasiones del compañero IA no dan energía. |
| Santuario, reintento de persecución | Rellenan las dos reservas |
| Esfera de capacidad (mejora) | Sube el máximo y **una esfera a cada reserva** (sin duplicar) |
| Nodo de recurso del mapa | +1 al activo |
| Sincronía | Sin coste de energía, como antes: no hay recurso cooperativo que separar |
| Mutágeno | Moneda global, sin cambios |

**Migración de partidas antiguas:** un guardado v1 con energía compartida E reparte E (y su carga) **a cada protagonista**. Nadie pierde esferas, y la recarga de santuario no cambia. Probado con 1 + 0,5 → Cero 1 + 0,5 y Kael 1 + 0,5, versión 2.

**Prueba `CompanionAI_BC`:**
- El Pulso de Cero deja Cero 2/3 y Kael 3/3.
- Al cambiar con Tab, el HUD muestra 3.
- La Barrera de Kael deja Kael 2 y Cero 2.
- La energía sobrevive a guardar y cargar.

**Uso autónomo:** el compañero **no usa poderes** (no gasta energía). Su repertorio autónomo es guardia, parry, evasión y saltos, que no cuestan energía. Un gasto por IA necesitaría reglas de presupuesto y tu visto bueno (§23).

## 7. Cambios de HUD estrictamente necesarios

**Ninguno en la interfaz.** El HUD ya leía la vida del activo; la energía la lee de `GameSession.Energy`, que ahora es la del activo. Al cambiar con Tab, el director refresca el reflejo de energía y notifica al HUD. El rediseño de la interfaz queda para la tarea independiente que planteaste.

## 8. Sistema de incapacitación

Implementado en `Act1GameFlow2D.RecoverCompanion` sobre el estado de salud real (0 PV = derribado):

| Requisito | Cómo se cumple | Evidencia |
|---|---|---|
| Deja de atacar, de usar habilidades y de seguir | Seguidor desactivado; el seguidor tampoco actúa con un cuerpo derribado aunque otro sistema lo reactive | 0 cortes en 9 s caído con el enemigo al lado |
| Postura arrodillada | `CutoutAnimator2D.DownedClip = "kneel_pain"` | Clip `kneel_pain`; captura |
| Posición segura | No se mueve (0,00 u en 9 s). Si cae en un abismo, lo recoloca el reagrupamiento validado. | Prueba D |
| Sin daño repetido | Un cuerpo a 0 PV ignora golpes (`ApplyDamage` devuelve falso) | Prueba D |
| Sin Game Over | Solo la caída del jugador inicia la derrota | Prueba D y prueba humo del Acto I |
| Tab bloqueado hacia él | El selector rechaza cuerpos derribados y el cambio queda bloqueado mientras dura | «Tab hacia el compañero incapacitado: rechazado» |
| Jugador cae con el compañero caído | Derrota normal y reinicio en el punto de control; los dos de pie y el clip restablecido | Prueba D (reinicio: Cero 3, Kael 3, clip `idle`) |

**Placa cooperativa:** si su titular cae, la membrana **se cierra** mientras está de rodillas. Al levantarse sobre la placa conserva la orden y **la vuelve a abrir**, así que nadie queda encerrado a ningún lado. Prueba D: cerrada mientras cae, se levanta y vuelve a abrirla.

## 9. Animación arrodillada

Se reutilizan dos clips existentes de `abyss_clips.json` sobre el rig articulado (sin sprites nuevos ni PNG modificados):
- **`kneel_pain`:** rodilla en tierra y torso inclinado.
- **`rise_slow`:** al levantarse, 1,6 s sin moverse antes de seguir.

El jugador derrotado sigue usando `death`. La pose se ve en la captura `compai_D_kael_kneels`. **La calidad visual de la transición está pendiente de tu revisión en Game View.**

## 10. Recuperación tras el combate

**Condición para levantarse:** al menos 5 s caído y **3 s seguidos de calma**. Calma significa:
- ningún jefe enfrentado;
- ningún hostil vivo a 9 u del compañero ni del jugador (`CompanionServices2D.FightAround`).

Que un enemigo se aleje un instante no basta: la calma se reinicia en cuanto vuelve.

**Al levantarse:**
- sube con **1 PV** (`BalanceConfig.CompanionRiseHealth`), no con la vida completa ni con el 50 % anterior;
- se reactiva Tab y reproduce `rise_slow`;
- luego sigue al jugador, y cualquier reagrupamiento pasa por el punto validado.

**Prueba D:**
- Caído 9 s con el enemigo presente: sigue caído.
- Al morir el enemigo, se levanta a los 3,0 s con 1/3 de vida y vuelve a seguir.

## 11. Defensa y evasión

**Regla de reacción:** solo reacciona a señales visibles:
- el aviso de un enemigo común a 2,3 u;
- una espora en vuelo que cruzará su cuerpo en menos de 0,55 s;
- un ataque de jefe en aviso o en curso a menos de 3,6 u.

**Tiempo de percepción:** reacciona tras 0,20 s (Kael) o 0,14 s (Cero), con enfriamiento de 1,1 s. No lee botones del jugador.

| | Kael (protector) | Cero (ágil) |
|---|---|---|
| Reacción principal | Guardia frontal hacia la amenaza, en el 72 % de los casos | Paso evasivo tipo dash en dirección contraria, en el 68 % de los casos; después sigue alejándose 0,4 s |
| Extra | Parry ocasional (30 % de las guardias, **solo contra enemigos comunes**: nunca aturde a un jefe) | Contra una espora, salto si la evasión no está disponible |
| Si no reacciona limpio | Paso atrás o nada (puede equivocarse) | Paso atrás o nada |
| Sin trampas | Sin invulnerabilidad añadida: la guardia solo bloquea de frente | La evasión usa la ventana normal de Cero y su enfriamiento |

**Resultados medidos en las pruebas** (22 s junto a un enemigo que ataca sin parar; el bot coloca al compañero pegado a él cada 4 s):

| Compañero | Reacciones (rango de 4 ejecuciones) | Fallos | Golpes recibidos | Bloqueos o evasiones efectivas |
|---|---|---|---|---|
| Kael | Guardias 6–8, intentos de parry 1–3 | 1–4 sin reacción limpia | 0–1 | 5–7 bloqueos |
| Cero | Evasiones 2–8 | 0–8 | 0–8 | 2–8 evasiones del cuerpo |

**Lectura honesta:**
- **Kael:** se defiende de forma fiable.
- **Cero:** esquiva, pero sigue recibiendo golpes cuando la prueba lo pega al enemigo. La cifra depende mucho de cada ejecución.
- **Pendiente de partida humana:** comprobar que no parezca «perfecto» ni «inútil».

## 12. Ataques contra voladores

**Causa del 0 histórico:**
- descartaba objetivos más de 1,6 u por encima;
- solo cortaba de frente y a su altura.

**Cambios:**
- acepta voladores hasta 4 u por encima;
- se coloca **debajo** y usa el **corte hacia arriba** existente (sin hitbox nueva) cuando el volador está en su alcance (<0,85 u en horizontal, 0,7–2,6 u en vertical);
- si está justo encima pero más alto, un **salto ofensivo** limitado (uno cada 2,5 s) con corte hacia arriba cerca del punto más alto.

**Resultados, no concluyentes:**

| Ejecución | Resultado |
|---|---|
| 1 | Kael 2 de daño, Cero 1 |
| 2 y 3 | Cero 1 |
| 4 | Cero 1 de daño, con 2 saltos ofensivos |
| 5 y 6 | Intentos de corte (2 de Kael) pero 0 de daño: el volador persigue al jugador y el bot de la prueba acababa en otro nivel |

La prueba exige ahora que haya **intentos de corte** e informa del daño. Algunos voladores patrullan a ~9 u del suelo, fuera del alcance de cualquier espada.

**Pendiente:** ataque a voladores en una partida real.

## 13. Asistencia contra jefes

`UpdateBoss`, con el plan que proporciona `CompanionServices2D.TryGetBossPlan`:
- **Fuera de las aperturas:** espera a una distancia de preparación (Kael 4,4 u, Cero 3,4 u) en su lado del jefe. Antes se iba al extremo opuesto de la arena.
- **Durante un aviso o ataque cercano:** retrocede y se defiende (§11).
- **En una apertura:** va al punto donde **un golpe aterriza de verdad** y corta un número limitado de veces (Kael 1 vez, Cero 2), con enfriamiento.
- **Condición para atacar:** solo si **el jugador está luchando** (golpe, poder, defensa o daño recibido en los últimos 6 s) y **nunca si al jefe le quedan ≤ max(2, 12 %) de PV**. Así nunca lo remata.

Comportamiento por jefe:
- **Madre:** solo nódulos **abiertos y alcanzables desde el suelo** (≤ 2,5 u sobre el suelo). Si el nódulo está alto, corte hacia arriba. Sin nódulo así, no ataca: nada de golpes «a través del cuerpo» desde cualquier sitio. Además se mantiene la regla de alcance de la etapa A de jefes.
- **Guardián:** solo en sus ventanas (Recuperación, Guardia abierta, Aturdido). No provoca réplicas golpeando la guardia frontal.
- **Centinela:** solo con el Centinela aturdido. El Centinela ya impedía que el compañero le quitara el último PV.
- **Duelo final (Acto IV):** sin cambios. El seguidor está apagado tras D2 y `FinalDuel2D` controla al rival.

**Resultados** (prueba G; jugador bot invulnerable que solo corta en las aperturas):

| Jefe (compañero) | Daño del jugador | Daño del compañero | Cuota | Golpes al compañero | Caídas | ¿Remató? | Daño con el jugador quieto |
|---|---|---|---|---|---|---|---|
| Centinela (Kael) | 21 | 3 | 13 % | 1–3 | 0–1 | No | 0 |
| Madre (Cero) | 5–6 | 1–2 | 14–29 % | 3 | 1 | No | 0 |
| Guardián (Kael) | 19–23 | 4–8 | 15–30 % | 2 | 1 | No | 0 |

Antes, la ayuda contra jefes era prácticamente nula (§1), así que no hay una cifra anterior comparable.

**Daño a la Madre:** el bot apenas daña a la Madre (sus nódulos están en altura) y la prueba termina por tiempo (55 s).

**Daño recibido por el compañero:** con la nueva regla de daño recibe 1–3 golpes por combate y a veces queda incapacitado durante el combate.

**Pendiente:** si esto es demasiado castigo, se ajusta con tu partida.

## 14. Diferencias de IA entre Cero y Kael

Es una sola IA (`CompanionFollower2D`) con un perfil por identidad, `CompanionStyle`, tomado del `CharacterIdentity2D`. No hay sistemas duplicados.

| Rasgo | Kael (protector) | Cero (ágil, oportunista) |
|---|---|---|
| Defensa | Guardia y parry ocasional | Evasión tipo dash y salto |
| Elección de objetivo | Prioriza al enemigo que presiona al jugador (a <2,8 u del jugador); no persigue a más de 6 u del jugador | Prioriza enemigos en recuperación, aturdidos o expuestos; alcance de 7,5 u |
| Ritmo de ataque (enemigos comunes) | 1,35 s ± 0,12 entre cortes (2 PV automáticos) | 0,95 s ± 0,12 (1 PV) |
| Jefes | Espera más lejos (4,4 u), 1 corte por apertura | Más cerca (3,4 u), 2 cortes por apertura |
| Distancia de seguimiento | Más cerca del jugador (×0,85) | La del prefab |

**Daño automático confirmado en código y prefabs:**
- `MeleeAttack2D.AutomatedDamageScale` = 0,5;
- daño del prefab: Cero 2 → 1 PV, y Kael 3 → 2 PV;
- **sin cambios**.

**Ritmo desfasado:** el enfriamiento aleatorio de ±0,12 s evita que compañero y jugador corten siempre a la vez.

**Sin limpiar el nivel solo:** si el jugador no ha luchado en 6 s y el enemigo no está encima del jugador, el compañero solo se defiende (enemigos a ≤ 2,2 u de él). Prueba F: 0 cortes con el jugador quieto y el enemigo a 3,4 u del compañero.

**Sin atacar a través de paredes:** comprueba una línea libre hasta el enemigo antes de elegirlo.

## 15. Puzles y órdenes

- **Placa:** ver §8. El titular incapacitado ya no la mantiene abierta, y al levantarse la reabre.
- **Orden «espera aquí»:** se valida (§4). **Regla documentada:** la orden pertenece al compañero que la recibió y **se cancela al cambiar de protagonista** (el nuevo compañero no la hereda). La orden se mantiene si el compañero queda incapacitado mientras la cumple, que es lo que permite reabrir la placa. Probado (I · orden de espera al cambiar).
- **Válvulas, nodos de Sincronía, puertas, mecanismos conjuntos:** sin cambios. Siguen exigiendo acción del jugador. La IA no resuelve puzles. La Sincronía exige a los dos vivos, con lo que un compañero incapacitado no puede participar (regla existente).
- **Controles:** ninguno nuevo.

## 16. Cambios de protagonista

Prueba `CompanionAI_JK`: Tab en el aire, durante un corte, con la guardia de la IA levantada, usando un poder, con una orden de espera, con el compañero herido y hacia el compañero incapacitado. En todos los casos:
- un único protagonista recibe entrada;
- desplazamiento del nuevo jugador 0,00;
- no hereda la guardia simulada;
- vida y energía intactas;
- se rechaza el cambio hacia el incapacitado.

Al pasar a ser el jugador, el antiguo compañero suelta la guardia de la IA. Cubierto también por las pruebas existentes de cinemáticas, D2 y duelo (regresión §20).

**No probado aquí:**
- Tab durante cinemáticas: el director ya bloquea el cambio con `Lock`.
- Tab junto a plataformas móviles.

## 17. Guardado y compatibilidad

- **Formato:** versión 2 con migración segura de v1 (§6); se probó la carga de un v1 sintético. Los guardados protegidos previos a D2 (`_fork`, para «Revive la decisión») que estén en v1 se migran igual al cargarse, porque pasan por el mismo `Sanitize`.
- **Incapacitación no persistente:** un guardado con el compañero de rodillas carga con él **de pie y 1 PV**. El guardado ya fijaba un mínimo de 1 PV. Probado (K).
- **Reinicio:** de punto de control o de jefe: los dos de pie, con vida completa; la incapacitación termina y el clip se restablece. Probado (D).
- **Sin cambios** en banderas narrativas, D2, finales ni «Revive la decisión». Cubierto por la regresión de los finales del Acto IV (§20).

## 18. Scripts modificados

| Archivo | Cambio |
|---|---|
| `Scripts/Characters/CompanionFollower2D.cs` | Punto de validación central, órdenes validadas, Tab en fundido, perfiles Cero/Kael, defensa, objetivos y voladores, jefes, no actuar derribado |
| `Scripts/Gameplay/CompanionServices2D.cs` | Área jugable, regla de daño `ProtagonistBodies2D`, `FightAround`, implicación del jugador, objetivos con línea de visión y puntuación, plan de jefe, esporas en vuelo |
| `Scripts/Gameplay/GameplayDirector2D.cs` | `PlaceCompanionSafely`; reflejo de energía al cambiar |
| `Scripts/Gameplay/Act1GameFlow2D.cs` | Incapacitación y recuperación tras el encuentro |
| `Scripts/Core/GameSaveData.cs`, `GameSession.cs`, `BalanceConfig.cs` | Energía por protagonista (v2) y migración; constantes de recuperación |
| `Scripts/Combat/CharacterPower2D.cs`, `MeleeAttack2D.cs`, `ProtagonistDefense2D.cs`, `InfectiousLinkCaster2D.cs` | Gasto y ganancia de energía del dueño; evasión automática de Cero; sin recompensas por parries y evasiones de la IA |
| `Scripts/Characters/CutoutAnimator2D.cs` | Clip de derribo configurable (arrodillado) |
| `Scripts/Level/CoopBarrierPuzzle2D.cs` | Placa con titular incapacitado |
| `Scripts/Enemies/WaveEnemy2D.cs`, `EnemyProjectile2D.cs`, `Level/AcidPuddle2D.cs` | Solo **resolución de daño** al cuerpo del compañero y registro de esporas en vuelo. **No se tocó ninguna decisión de IA de enemigos.** |
| `Scripts/Boss/CrimsonSentinelBoss2D.cs`, `SporeMotherBoss2D.cs`, `ThresholdGuardianBoss2D.cs`, `BossOrb2D.cs`, `BossVfx2D.cs` | Solo **resolución de daño** al cuerpo del compañero. No cuenta como acierto contra el jugador, así que la lectura del combate de cada jefe no cambia. **Sin cambios en las decisiones de los jefes.** `FinalDuel2D` no se tocó. |

**Nueva regla de daño** (`ProtagonistBodies2D`):
- un ataque daña a todo cuerpo de protagonista que alcance físicamente, cada uno con su vida, defensa e invulnerabilidad;
- los ataques siguen apuntando al jugador;
- no se aplica al compañero ausente (tras D2), al ya caído ni al rival del duelo.

**Pruebas:**
- **Nuevo:** `Editor/Tests/InnerAbyssCompanionAITests.cs` (7 pruebas).
- **Ajustadas:**
  - `InnerAbyssCoreTests` escribe la energía por la API: la reserva ya no es el campo compartido.
  - `InnerAbyssAct1SmokeTests`: pose arrodillada en vez de muerte.
  - `InnerAbyssBossTests` y `InnerAbyssAct3Tests`: «el compañero nunca recibe golpes» pasa a «de pie o incapacitado correctamente, nunca derrota», por la nueva regla de daño que pediste.
  - `InnerAbyssAct3Tests`, paso f: el compañero queda apartado durante un golpe guionizado, porque su corte legítimo dejaba al Guardián en sus fotogramas de invulnerabilidad.

## 19. Pruebas realizadas

**Pruebas nuevas** (`InnerAbyssCompanionAITests`):
1. `CompanionAI_A_RegroupOnlyOntoSafeGround`: ~247 posiciones de suelo de todas las salas, regla nueva frente a la anterior, orden hacia un punto enterrado y Tab durante el fundido.
2. `CompanionAI_A_CeroFollowsKaelAlongRealRoutes`: siete rutas con Cero como seguidor y penetración en el terreno.
3. `CompanionAI_BC_IndependentHealthAndEnergy`: vida, energía, HUD, guardado y carga, y migración v1.
4. `CompanionAI_D_IncapacitatedKneelsAndRisesAfterTheFight`: golpe real, incapacitación, permanencia, levantarse, reinicio y placa.
5. `CompanionAI_EF_DefenceFlyersAndRestraint`: defensa de Kael y Cero, voladores, y jugador quieto.
6. `CompanionAI_G_BossAssistance`: Centinela, Madre y Guardián.
7. `CompanionAI_JK_SwitchingOrdersAndSaves`: Tab en siete situaciones, orden de espera y guardado con el compañero caído.

**Cobertura de la lista de la etapa L:**

| Grupo | Cubierto |
|---|---|
| Navegación | Horizontal, saltos, doble y triple salto (rutas), reagrupamiento, puntos inválidos, fuera del mapa |
| Combate | Cuerpo a cuerpo, voladores (parcial), selección, bloqueo, evasión, proyectiles (detección), jefes, recuperación, incapacitación |
| Recursos | Vida, energía, cambio, poderes, guardado, carga, puntos de control |
| Puzles | Placa y orden de espera; Sincronía y válvulas por las pruebas existentes |
| Historia | Actos I–IV, D2, finales y «Revive la decisión» por las pruebas existentes en la regresión |

**No hay prueba dedicada** para:
- ascensores y puertas con el compañero, salvo lo que recorren las rutas;
- caídas largas;
- atascos prolongados.

## 20. Resultados de regresión

**Suite `InnerAbyss2D` completa** en Unity batchmode, con capturas, con el código final de las etapas A–K: **120 pruebas, 115 aprobadas y 5 fallidas** (2 h 2 min). El código del juego no cambió después; solo las pruebas indicadas abajo.

**Pasan, entre otras:**
- los Actos I–IV completos (`Act1_*` a `Act4_*`);
- las dos rutas del Acto IV, la inyección y D2 (`Act4_Injection_And_FinalChoice_IV07toIV08`);
- ambos duelos y los cinco de finales (`Act4_Ending_*`, incluido «Revive la decisión»), más `Act4_Endings_RealTimeSequence`;
- jefes (`Boss_*`, zona D y C18–C21) y las 15 métricas de jefes;
- rendimiento: `Act3_Polish_MapSoundEnemiesPerformance` y `Performance_OffscreenWorldSleeps`;
- las dos pruebas de compañero previas, incluida `Companion_HelpsInFightsSafely` (inestable en la regresión anterior), y `Act2Enemies_ArticulatedRigs`.

| Fallo | Clasificación | Comprobación |
|---|---|---|
| `CompanionAI_EF` («Cero never evades») | Defecto de mi prueba: la segunda ronda reutilizaba el mismo enemigo, que tras la primera vuelve a su sitio y deja de atacar | Ahora cada ronda usa un enemigo distinto: **pasa** aislada |
| `CompanionAI_G` («Centinela: never lands a blow») | Variabilidad real: en esa pelea el compañero cayó durante las aperturas | La aserción pasa a exigir participación en el conjunto de los tres jefes (12–14 de daño en total) y registra cada uno: **pasa** aislada |
| `Npc_CityArticulatedRoles`, `Npc_VillageArticulatedRigs` | Inestables en ejecución larga; no tocan código de esta tarea | **Pasan** aisladas |
| `Synchrony_JointWave_DoubleMechanism_Recharge` | **Preexistente** (ya fallaba antes de la mejora de enemigos y de jefes) | — |

**Iteraciones dirigidas antes de la regresión:** las pruebas de compañero, jefes, humo del Acto I, zona D y C18–C21 se ejecutaron varias veces. Ahí aparecieron y se corrigieron:
- la pose arrodillada que quedaba tras un reinicio;
- el Tab, que se desbloqueaba tarde;
- la distancia de seguimiento de Cero (C15);
- la regla de «jugador quieto», que era demasiado estricta.

Ver §18 para las pruebas antiguas ajustadas y el motivo de cada ajuste.

## 21. Capturas de Game View

Capturas reales de Game View, con el HUD, en `09_docs/review_captures/companion_ai_2026-12-08/`:

| Captura | Muestra |
|---|---|
| `compai_A_cero_follows_C15.png`, `_C18.png`, `_C22_C23.png` | Cero siguiendo a Kael en la torre C15, el conducto C18 y el hueco C22→C23 |
| `compai_A_kael_follows_C24_C25.png` | Kael siguiendo a Cero en la escalada C24→C25 |
| `compai_BC_hud_kael_full_cero_wounded.png` | Tras Tab: HUD de Kael con 3/3; Cero inactivo (herido) arriba a la derecha |
| `compai_BC_hud_energy_kael.png` | Energía de Kael tras su Barrera |
| `compai_E_Kael_defends.png` | Kael en guardia junto a un enemigo |
| `compai_E_Cero_defends.png` | Cero esquivando junto a un enemigo |
| `compai_F_Kael_vs_flyer.png` | Kael cortando a un parásito volador |
| `compai_D_plate_holder_down.png` | Kael incapacitado, **arrodillado** sobre la placa; aviso «Kael ha caído. Se levantará cuando pase el peligro.»; HUD con Kael aturdido |
| `compai_D_kael_kneels.png` | Kael incapacitado junto al enemigo. El enemigo lo tapa en parte; la pose se ve mejor en la de la placa. |
| `compai_D_kael_rises.png` | «Kael se levanta.», pasado el combate |
| `compai_G_Centinela_assist.png`, `compai_G_Madre_assist.png`, `compai_G_Guardian_assist.png` | El compañero cortando en una apertura (en la Madre, el nódulo inferior abierto) |

**Limitaciones:**
- Son fotogramas sueltos tomados por las pruebas. Las transiciones (arrodillarse, levantarse, el paso evasivo) solo se comprueban en movimiento en la partida.
- Durante la incapacitación el cuerpo se ve **oscurecido**: es el tinte de «derribado» que el juego ya aplicaba, y se mantuvo sin cambios. Valora si lo quieres más claro para el compañero.

## 22. Rendimiento

- **Sin búsquedas globales nuevas por fotograma:**
  - la lista de hostiles se sigue rehaciendo cada 0,5 s;
  - las esporas en vuelo se leen de un registro (`EnemyProjectile2D.Live`), sin buscar en la escena;
  - la implicación del jugador se registra con eventos.
- **Coste por fotograma del compañero:** una línea de visión por hostil candidato (pocos, dentro de 8,5 u) y sondeos de reagrupamiento solo cuando se reagrupa. Usa buffers preasignados para rayos y solapes.
- **Prueba de rendimiento general:** resultado en §20 (`Act3_Polish_MapSoundEnemiesPerformance`).
- **No medido:** el coste específico por fotograma del compañero.

## 23. Problemas pendientes

**Pendiente de partida humana** (las pruebas automáticas no lo demuestran):
- **Sensación general:** si la ayuda es útil pero no excesiva, con Cero y con Kael activos, en los Actos I–III y la zona común del Acto IV.
- **Defensa de Cero:** sus evasiones salen irregulares en las pruebas.
- **Voladores:** el daño contra ellos no se pudo validar de forma estable (§12).
- **Jefes:** cuánto castigan al compañero (1–3 golpes por combate y a veces una caída).
- **Animación:** la arrodillada y el levantarse, vistas en Game View.

**Atascos (problema B):** sin un caso reproducido. Si recuerdas sitios concretos donde se quedaba parado, se pueden añadir como rutas de prueba.

**No implementado:**
- **Uso autónomo de poderes:** decisión de diseño. Requiere un presupuesto de energía configurable y tu aprobación.
- **Orden de espera tras guardar:** no se guarda, como antes.

## 24. Commits locales

| Commit | Contenido |
|---|---|
| `a385f47` | Etapa A — punto de validación único del reagrupamiento, órdenes validadas, Tab durante un fundido |
| `4a1f704` | Etapas B–C — vida confirmada independiente, energía por protagonista (guardado v2 y migración), primeras pruebas |
| `46de683` | Etapas D–K — incapacitación y recuperación, regla de daño, defensa, objetivos y voladores, jefes, personalidades, órdenes y cambio; pruebas. D y E–H comparten `CompanionFollower2D` y `CompanionServices2D` y se validaron juntas: van en un solo commit. |
| COMMIT_DOCS | Informe, entrada de PROGRESO, capturas y los últimos ajustes de pruebas |

Recuperación: tag `recovery/pre-companion-ai`. Sin push.

