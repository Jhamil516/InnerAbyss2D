# INNER ABYSS 2D — Informe de mejora de IA, estrategia y dificultad de los jefes (2026-12-08)

Base: auditoría de Codex `09_docs/AUDITORIA_IA_JEFES_2026-12-08.md`. Rama `Feature_MasterPlan2D`, punto de recuperación `recovery/pre-boss-ai` (= `e98b5fc`). Sin push.

**Qué es evidencia y qué no.** Todas las cifras de este informe proceden de pruebas automáticas en Unity 6000.5.5f1 (batchmode, Play Mode real con los rigs, colisiones y daño del juego) con **bots**, no con personas. Los bots golpean con la espada real (`MeleeAttack2D.TryAttack`) desde posiciones plausibles y con un retraso de reacción, pero esquivan teletransportándose (idealizado) y la prueba les restaura la vida para medir el combate entero. **La dificultad percibida no está validada**: requiere que una persona juegue los cuatro combates (§15).

---

## 1. Problemas encontrados (verificados antes de cambiar código)

Línea base medida sobre el código original (3 combates por escenario con semillas distintas; §13). Hipótesis de la auditoría y su resultado:

| # | Hallazgo | Estado tras medir |
|---|---|---|
| 1 | Madre: abre **todos** los nódulos tras **cada** ataque | **Confirmado.** Un bot que castiga cada ventana la vence en 21,6–25,7 s con 4–5 ventanas; 2,25 nódulos abiertos por ventana; 5–5,7 de daño por ventana. |
| 2 | Madre: un golpe al **cuerpo** durante la ventana se desviaba al nódulo abierto más cercano, estuviera donde estuviera | **Encontrado en Play Mode** (no estaba en la auditoría): un tajo desde el suelo dañaba los nódulos superiores; el compañero también. Anulaba la posición de los nódulos. |
| 3 | Madre: la selección ignora los nódulos rotos | Confirmado en código. |
| 4 | Centinela y Guardián reciben daño durante idle, anticipación y ataque | **Confirmado y medido:** atacando sin parar, el Centinela cae en 9,2 s (Cero) y 6,2 s (Kael); el Guardián en 14,3 s (Cero) y 9–10 s (Kael). |
| 5 | Guardián: la Ejecución desesperada interrumpida podría alargarse | **Confirmado como bloqueo real**: con un parry en cada aviso, el Guardián quedó 40 s a 1 PV sin poder morir (6 parries, ningún golpe con efecto). |
| 6 | Guardián: plataforma alta segura frente a la Caída perforante | **Confirmado:** un jugador quieto en la plataforma lo vence en 50,8 s recibiendo solo 2,7 golpes (todos de Ejecución); la caída aterriza en el suelo, bajo él. |
| 7 | Guardián: la guardia bloquea desde cualquier dirección | Confirmado en código; la pose y el brillo de guardia son **frontales** (antebrazos y alas cruzados delante, brillo en ese lado). |
| 8 | Duelo: sin enfriamientos por técnica; repetición | **Confirmado:** el Cero rival repite la técnica inmediata un 20,8 % frente al bot lector. |
| 9 | Duelo: `ResetEncounter` conserva memoria (`last`, `beforeLast`, `resonanceSecond`, `nextFinalAt`) | Confirmado en código (el campo `phaseScenePlayed` no se usa). Corregido (§2.4). |
| 10 | Duelo: la marca de SkyDash se fija al empezar el aviso | Confirmado en código. Cambiado a «sigue y luego se fija» como la del pogo (§9). |
| 11 | Centinela: cargas fáciles de provocar contra la pared | **No reproducido en la línea base** (0 choques). Tras el retroceso nuevo sí apareció (1 choque frente al lector); se acotó (§2.1). |
| 12 | Plataformas altas seguras frente a la Madre | No confirmado: la volea y la lluvia ya alcanzaban al bot en el ascensor (6,7 golpes de media). |

---

## 2. Cambios por jefe

### 2.1 Centinela Carmesí (`CrimsonSentinelBoss2D.cs`, commit `99a0246`)
- **Caparazón contra golpes fuera de ventana.** Fuera de recuperación y aturdimiento, 2 puntos de daño en 3 s endurecen el caparazón 2,5 s (chispas y sonido metálico): los golpes siguientes se desvían y responde al protagonista que tiene al lado con la explosión (o el golpe). Cuenta daño, no golpes: así cubre la espada de Kael (3 por golpe). Las recuperaciones y los aturdimientos siguen siendo ventanas completas.
- **Jugador en la plataforma a su lado:** la explosión pasa a ser una opción (alcanza la plataforma; el golpe no).
- **Memoria de fallos:** un ataque cercano que falla dos veces pierde peso; dos fallos seguidos lo hacen **retroceder** (como máximo cada 6 s) para abrir carril a la carga o al salto; si el golpe sigue fallando entra la explosión.
- **La pared enseña:** tras chocar, durante 15 s solo carga por carriles largos (≥7 u); en fase II frena y derrapa si el jugador ya lo ha esquivado y la pared está cerca.
- **Pares de fase II** (anunciados, máximo dos): orbes que fijaron a un jugador en altura → salto; carga que pasó de largo junto al jugador → golpe. Se conserva el par golpe → salto/carga existente.
- Conservado: 22 PV, cinco familias de ataque, aturdimiento por parry, choque contra pared, avisos, reinicio y narrativa.

### 2.2 Madre de las Esporas (`SporeMotherBoss2D.cs`, commit `847dcb5`) — prioridad principal
Ver §6. Además: la selección se adapta a los nódulos rotos, castiga los ataques que fallan, encadena combos en fase II y sus pausas se acortan a medida que pierde nódulos.

### 2.3 Guardián del Umbral (`ThresholdGuardianBoss2D.cs`, commit `a1db85e` + ajuste de la réplica en la etapa E)
- **Bloqueo corregido:** una interrupción de la Ejecución desesperada la reinicia con su aviso completo; la segunda lo deja agotado («El Guardián se quiebra») y el siguiente golpe termina el combate. Sonda: muere a los 3,1 s tras 2 parries (antes, nunca).
- **Guardia frontal y giro con retraso** (§7).
- **Guardia refleja:** fuera de sus ventanas, 2 puntos de daño en 3 s lo hacen pasar a guardia (como máximo cada 3,5 s; nunca durante la Ejecución). Golpear la guardia provoca la réplica.
- **Réplica:** durante sus primeros 0,34 s mantiene la guardia frontal (no se intercambian golpes contra su contraataque); la recuperación posterior es la apertura.
- **Caída perforante:** la marca sigue también a un jugador en una plataforma y el descenso atraviesa toda la columna marcada.
- **Ejecución estratégica:** peso alto contra un jugador lejano o en altura, bajo de cerca; enfriamiento 11 s (antes 9).
- **Persecución de fase II:** si los cortes cruzados fallan y el jugador se aleja >3,2 u, sigue el corte de avance con su aviso completo (máximo cada 6 s).
- Conservado: 26 PV, umbral de fase, daño 2 de la Ejecución, rig, avisos, narrativa.

### 2.4 Duelo final (`FinalDuel2D.cs` / `DuelRival2D`, commit `11e7d5b`)
Ver §8 y §9. Común a los dos rivales: enfriamiento por técnica, memoria de las tres últimas, lectura de la posición del jugador, respuestas acotadas a la presión, recuperaciones que se cortan tras 3 golpes, pares de fase II y reinicio completo de la memoria. Conservado: 48 PV, choque final, D2, protagonista elegido, bloqueo del cambio, finales, cinemáticas, checkpoint, reintento desde la entrada y «Revive la decisión».

---

## 3. Selección de patrones

| Jefe | Antes | Ahora |
|---|---|---|
| Centinela | Pesos por distancia/altura, penaliza último y penúltimo | + memoria de fallos (×0,6 tras 2 fallos), retroceso tras 2 fallos seguidos, explosión contra jugador alto y cercano, carril largo tras chocar, respuesta del caparazón |
| Madre | Pesos por cercanía/altura; nunca dos veces seguidas | + raíces rotas: erupción ×0,5 y lluvia ×1,3; cada nódulo lateral roto: volea ×1,25; jugador en ascensor: lluvia ×1,4; ataque que falló dos veces ×0,5 |
| Guardián | Pesos por distancia/altura; Ejecución siempre que esté lista | Ejecución según distancia/altura; guardia refleja; persecución en fase II |
| Duelo | Pesos por distancia/altura; penaliza la última | + enfriamiento por técnica, memoria de 3, lectura de posición (aire/lejos), respuestas a la presión, técnica básica si todo está en enfriamiento |

**Ninguna IA lee botones**: todas leen posiciones, distancias y el daño que reciben.

## 4. Fase II (cambio de estrategia, distinto en cada jefe)

- **Centinela:** pares orbes → salto y carga fallida → golpe; frena en lugar de estrellarse si ya fue esquivado.
- **Madre:** la nube tóxica deja de ir sola: encadena raíces (jugador en el suelo), volea (en el ascensor) o lluvia (raíces rotas). Las aperturas se reducen a un capullo: la lluvia abre el lateral alejado del jugador y el barrido el de su lado. Una nube nueva nunca se apila sobre otra.
- **Guardián:** persigue con el corte de avance a quien sale de los cortes cruzados, gira la guardia más rápido (0,2 s) y elige la Ejecución por posición.
- **Duelo:** Kael carga y remata con el corte protector, y pasa de la cúpula al anillo; Cero encadena dash saltado → pogo y pogo junto al jugador → pulso. Los enfriamientos bajan un 20 %.

## 5. Vulnerabilidad

| Jefe | Antes | Ahora |
|---|---|---|
| Centinela | Daño en idle, aviso y ataque sin límite | Ídem, pero 2 de daño fuera de ventana endurecen el caparazón 2,5 s. Ventanas completas: recuperación y aturdimiento (×1,5) |
| Madre | Todos los nódulos 2,5/2,0 s tras cada ataque; golpes al cuerpo desviados al nódulo más cercano | 1–2 nódulos según el ataque; 3 cortes por capullo y ventana; golpes al cuerpo solo a ≤2 u de un capullo abierto (3,4 u para poderes y ondas) |
| Guardián | Daño en acecho, aviso, ataque y réplica | Ídem, pero 2 de daño fuera de ventana provocan guardia refleja; la réplica guarda de frente sus primeros 0,34 s. Ventanas: recuperación, guardia abierta (×1,5) y aturdimiento (×1,5) |
| Duelo | Daño en casi todos los estados | Ídem, pero 3 de daño fuera de ventana, o 3 golpes en una recuperación, provocan una respuesta (guardia de Kael o infiltración de Cero) |

Nunca hay invulnerabilidad permanente: en todos los casos la ventana siguiente llega con su anticipación.

## 6. Nódulos de la Madre

- **Aperturas por ataque** (fase I / fase II):

  | Ataque | Fase I | Fase II |
  |---|---|---|
  | Lluvia | 0 y 1 (laterales) | El lateral alejado del jugador |
  | Volea | 0 y 1 | 0 y 1 |
  | Raíces | 2 (inferior) | 2 |
  | Barrido | El lateral de su lado y el 2 | El lateral de su lado |
  | Combo con nube | — | Los del ataque que sigue, más el 2 |

- **Accesibilidad garantizada:** un capullo vivo cerrado 2 ventanas seguidas se abre en la siguiente; una ventana nunca abre «nada» mientras viva un nódulo. Destruir uno no dificulta alcanzar los demás.
- **Cierre de dolor:** un capullo se cierra tras 3 cortes en la misma ventana (chispas, anillo rosado y sonido de desvío). El resto de la ventana es para otro capullo abierto, lo que exige moverse.
- **Golpes al cuerpo:** solo cuentan desde ≤2 u del capullo abierto (3,4 u para poderes y ondas). El Corte purificador de Kael sigue dañando 2 a un nódulo abierto a su alcance y disipando nubes.
- **Visuales:** el rig ya mostraba cada nódulo por separado (cerrado, abierto, dañado, destruido). La prueba del rig comprueba que tras las raíces solo el inferior se ve abierto y tras la volea los laterales.
- **Ambos protagonistas** la vencen con la espada (Cero y Kael, 3 de 3 combates cada uno; §13).

## 7. Guardia del Guardián

**Decisión: regla direccional**, porque es lo que comunica su arte: la pose de guardia cruza antebrazos y alas delante del núcleo y el brillo de guardia aparece en el lado frontal. Además es coherente con la guardia frontal de Kael rival.
- **Golpe frontal:** réplica, como antes.
- **Golpe por detrás:** entra con daño normal y el Guardián gira al instante.
- **Para que no sea trivial:** solo gira la guardia hacia un jugador situado detrás tras 0,35 s (0,2 s en fase II).

Medición: en los combates del bot spam todos los golpes a la guardia fueron frontales (el bot no rodea), así que no se midió la vía trasera en combate libre. La prueba C18–C21 (golpe frontal → réplica; esperar → apertura ×1,5) pasa.

## 8. Kael rival (el jugador controla a Cero)

- **Selección:**
  - Contra un jugador en el aire, sus técnicas de suelo (golpe de suelo, anillo, carga) pesan ×0,45 y el corte protector ×1,5, porque su segundo tiempo es alto.
  - Contra un jugador lejano, la carga con escudo pesa ×1,8.
- **Defensa inteligente pero engañable:**
  - Su guardia sigue siendo **frontal** y temporal.
  - La levanta como respuesta solo si recibe 3 de daño fuera de sus ventanas, o 3 golpes en una recuperación (que entonces se corta), y como máximo cada 5 s.
  - No bloquea automáticamente: rodearlo o esperar a la apertura de guardia (×1,5) sigue funcionando.
- **Enfriamientos:**

  | Técnica | Enfriamiento (s) |
  |---|---|
  | Corte protector | 1,6 |
  | Carga | 3,5 |
  | Guardia | 3,5 |
  | Golpe de suelo | 4 |
  | Cúpula | 8 |
  | Anillo | 6 |

  En fase II, ×0,8.
- **Pares de fase II:** carga que se detiene junto al jugador → corte protector; cúpula → anillo.

## 9. Cero rival (el jugador controla a Kael)

- **Solo técnicas existentes** en `FinalDuel2D`: corte con dash, caída pogo, pulso infeccioso, infiltración, ruptura, resonancia, SkyDash y choque final.
- **Selección:**
  - Contra un jugador en el aire, pogo, SkyDash y pulso pesan ×1,5; dash y ruptura ×0,5.
  - Contra un jugador lejano, dash, infiltración y SkyDash pesan ×1,5.
- **Respuesta a la presión:** se escabulle por infiltración, con los dos puntos marcados; es su forma de «defenderse».
- **SkyDash:** la marca sigue al jugador durante el 55 % del aviso (a 8 u/s como máximo) y después se fija con un destello; la caída nunca rastrea tras fijarse. Antes, la marca quedaba fijada desde el primer instante.
- **Enfriamientos:**

  | Técnica | Enfriamiento (s) |
  |---|---|
  | Dash | 1,8 |
  | Pogo | 3,5 |
  | Pulso | 4 |
  | Infiltración | 6 |
  | Ruptura | 5 |
  | Resonancia | 7 |
  | SkyDash | 7 |

  En fase II, ×0,8.
- **Pares de fase II:** dash que el jugador salta → pogo; pogo que cae junto al jugador → pulso.

## 10. Combos (reglas de justicia)

- Todos los pares conservan la anticipación completa del segundo ataque: señal visual, sonora y de marca.
- Longitud máxima 2 (Madre, Centinela, Guardián y duelo). El encadenamiento no se reinicia con el segundo ataque.
- Frecuencia acotada: Guardián y duelo, como máximo uno cada 5–6 s. Centinela, uno por decisión.
- Después del par llega su recuperación normal (la ventana).
- Ningún combo rastrea tras fijar su marca.
- Frecuencia medida (combos por combate, media): Madre 0,3–1,0; Centinela 0,3–1,0; Guardián 1,3 (lector); duelo Kael 1,3–1,7. Cero rival: 0, porque el bot lector no salta el dash ni deja caer el pogo a su lado (§15).

## 11. Parámetros antes / después

| Parámetro | Antes | Después |
|---|---|---|
| Madre: nódulos abiertos por ventana | Todos los vivos | 1–2 según el ataque (+ anti-inaccesibilidad) |
| Madre: cortes por capullo y ventana | Sin límite (enfriamiento de 0,2 s) | 3 |
| Madre: alcance de un golpe al cuerpo | Sin límite | 2 u (3,4 u poderes/ondas) |
| Madre: pausa entre ataques | 1,1 / 0,65 s | × (1 − 0,1 × nódulos rotos) |
| Centinela: daño libre fuera de ventana | Ilimitado | 2 en 3 s, luego caparazón 2,5 s |
| Centinela: carril mínimo de carga | 3,5 u | 3,5 u (7 u durante 15 s tras chocar) |
| Guardián: daño libre fuera de ventana | Ilimitado | 2 en 3 s, luego guardia refleja (cada ≥3,5 s) |
| Guardián: guardia | Omnidireccional | Frontal; giro hacia atrás 0,35 / 0,2 s |
| Guardián: enfriamiento de Ejecución | 9 s | 11 s |
| Guardián: interrupciones de la Ejecución desesperada | Ilimitadas (bloqueo) | 2 |
| Duelo: enfriamiento por técnica | Ninguno | 1,6–8 s (×0,8 en fase II) |
| Duelo: daño libre fuera de ventana | Ilimitado | 3 en 3 s, luego respuesta (cada ≥5 s) |
| Duelo: marca de SkyDash | Fija desde el inicio | Sigue el 55 % del aviso y se fija |

**Sin cambios:** PV (22 / 21 / 26 / 48), daño de los ataques, umbrales de fase, tiempos de anticipación.

## 12. Pruebas ejecutadas

Todas en Unity batchmode (Play Mode).
- **`InnerAbyssBossAIMetricsTests` (nuevo, commit `0eb2a78`):** 15 escenarios × 3 combates con bots, más la sonda `BossProbe_Guardian_DesperateInterrupted`.
- **Pruebas funcionales actualizadas:**
  - **`Act2_ZoneD_SporeMotherAndChoice` (aperturas):** la lluvia abre los laterales; un capullo cerrado desvía un tajo real; las raíces abren el inferior, que alcanza la espada real.
  - **`Act2_ZoneD_SporeMotherAndChoice` (cortes y nube):** 3 cortes y el capullo se cierra; la nube encadena un combo y el Corte purificador disipa la nube y daña un nódulo abierto.
  - **`Act2_ZoneD_SporeMotherAndChoice` (final):** derrota, brote, puerta, guardado y elección D04.
  - **Prueba del rig de la Madre:** estados visuales por nódulo.
  - **`Boss_FullEncounterRules`:** los golpes guionizados esperan también al caparazón.
- **Pruebas que pasan sin cambios:** `Boss_DeathInTheArena_WalkBackIn`, `Boss_Sentinel_ArticulatedRig`, `Act3_Threshold_C18toC21_Guardian`, `Act3_ThresholdGuardian_ArticulatedRig`, `Act4_Duel_CeroRoute_KaelIsTheRival`, `Act4_Duel_KaelRoute_CeroIsTheRival` y los cinco de finales del Acto IV (`Act4_Ending_*`, `Act4_Endings_RealTimeSequence`).
- **Ronda «después»:** 31/31 pasan (ver ejecución en §16). La regresión completa de la etapa E se detalla abajo.

Cobertura de las pruebas 1–25 del encargo:

| # | Requisito | Evidencia |
|---|---|---|
| 1 | Activación | Zona D, BossTests, C18–C21 y duelos: el jugador entra, se sella la arena y aparece la barra |
| 2–3 | Selección y repetición | Métricas: secuencias, repetición AA/ABA y combos (§13) |
| 4 | Fase II | Las cuatro pruebas funcionales y las métricas (instante de fase II) |
| 5 | Sincronía de animación | Pruebas de rig de Madre, Centinela y Guardián (sin cambios en el rig), más los estados visuales de nódulo |
| 6–7 | Hitboxes y daño | Raíces bajo el jugador, cortes cruzados y Ejecución (cuesta 2), golpes reales de espada |
| 8–9 | Defensa y parry | Evasión de Cero durante el corte y parry de Kael que aturde (C18–C21); guardia de Kael en duelo |
| 10 | Proyectiles | Volea (Bugfix_DoorsBoundsDeathAndBossAim, pasa en la etapa A) y orbes (BossTests) |
| 11–12 | Recuperaciones y vulnerabilidades | Métricas con desglose de daño por estado |
| 13 | Interrupciones | Parry al Guardián; sonda de la Ejecución desesperada |
| 14 | Muerte | Muerte de los cuatro en pruebas funcionales y 3/3 en cada escenario de métricas |
| 15 | Reinicio por derrota | `Boss_DeathInTheArena_WalkBackIn` y reintento del duelo (finales) |
| 16 | Limpieza de peligros | Reinicios que limpian peligros (prueba existente del Centinela) |
| 17 | Persistencia de la derrota | Banderas y guardado tras la Madre, el Guardián y el duelo |
| 18–19 | Cero y Kael | Escenarios de los dos protagonistas |
| 20 | Sin ataques inesquivables | Bot lector: 0–7 golpes recibidos por combate esquivando avisos (idealizado) |
| 21–25 | Duelo: reintento, D2, guardado previo a D2, «Revive la decisión» y ambos finales | Pruebas `Act4_Ending_*` y `Act4_Duel_*` |

**No cubierto por estas pruebas:** golpes por detrás a la guardia del Guardián en combate libre, y la percepción humana de los combos y avisos.

### Regresión completa (etapa E)

Suite `InnerAbyss2D` completa en Unity batchmode, con el código final (incluido el ajuste de la réplica), 2026-12-08:
- **113 pruebas, 110 pasan, 3 fallan.** Duración: 1 h 56 min.
- Pasan todas las de jefes (`Boss_*`, `BossMetrics_*`, `BossProbe_*`), zona D, C18–C21, duelos, finales, guardado, mapas, rendimiento (`Act3_Polish_MapSoundEnemiesPerformance`) y Actos I–IV.
- **Fallos, ninguno en código tocado por este trabajo:**
  - **`Companion_HelpsInFightsSafely`** («el compañero no ataca» a un SporeWisp). Repetida aislada: **pasa**. Ya falló en la regresión de la IA de enemigos con otro enemigo, así que es inestable en ejecuciones largas.
  - **`Act2Enemies_ArticulatedRigs`** («el destello de impacto en el cuerno»). Repetida aislada: **pasa**. Es un fallo de tiempo, sin relación con jefes.
  - **`Synchrony_JointWave_DoubleMechanism_Recharge`** («y los aturde»). **Preexistente:** ya fallaba antes de la mejora de IA de enemigos y vuelve a fallar aislada.
- El manifiesto y el lockfile de paquetes quedaron idénticos tras la ejecución.

## 13. Métricas reales

Media de 3 combates (rango). Bots:
- **Lector:** esquiva leyendo avisos y castiga ventanas.
- **Spam:** ataca sin parar a distancia de espada.
- **Alto:** se queda en una plataforma o ascensor.
- **Suelo:** castiga cada ventana de la Madre.

Vida del protagonista en estas pruebas: 3 PV, sin mejoras. «Golpes» son los golpes recibidos por el bot (la prueba le restaura la vida).

| Escenario | Duración antes | Duración después | Golpes antes | Golpes después | Repetición AA antes → después | Combos después |
|---|---|---|---|---|---|---|
| Madre · Cero suelo | 23,3 (22,6–23,9) s | 37,0 (34,6–38,9) s | 9,0 | 13,0 | 0 → 0 % | 0,3 |
| Madre · Cero alto | 21,6 (20,9–21,9) s | 33,2 (29,4–38,1) s | 6,7 | 7,7 | 0 → 0 % | 0,3 |
| Madre · Kael suelo | 25,7 (23,4–27,4) s | 41,5 (39,1–44,0) s | 9,0 | 17,7 | 0 → 0 % | 1,0 |
| Centinela · Cero spam | 9,2 (9,0–9,4) s | 14,2 (13,9–14,6) s | 3,3 | 6,0 | 22 → 27 % | 0,3 |
| Centinela · Kael spam | 6,2 (5,9–6,4) s | 8,5 (8,5–8,5) s | 2,0 | 4,0 | 0 → 33 % | 0 |
| Centinela · Cero lector | 23,7 (21,6–25,4) s | 23,9 (20,7–25,9) s | 1,3 | 2,0 | 19 → 20 % | 1,0 |
| Centinela · Cero alto | 18,3 (14,2–26,4) s | 19,4 (15,8–22,1) s | 6,3 (2–10) | 3,7 (3–4) | 0 → 10 % | 1,0 |
| Guardián · Cero spam | 14,3 (13,9–15,0) s | 14,3 (13,5–14,9) s | 5,0 | 5,7 | — → 13 % | 0 |
| Guardián · Kael spam | 9,0 y 10,0 s (2 combates válidos) | 10,0 (10,0–10,1) s | 3 y 4 | 3,0 | — → 0 % | 0 |
| Guardián · Cero lector | 27,8 (26,9–29,5) s | 27,4 (26,6–28,1) s | 1,3 | 2,7 | 14,5 → 3,3 % | 1,3 |
| Guardián · Cero alto | 50,8 (44,5–56,5) s | 69,7 (58,5–81,9) s | 2,7 | 16,3 | 20 → 10 % | 0 |
| Duelo · Kael rival · lector | 34,5 (33,6–35,1) s | 39,5 (35,3–42,3) s | 1,3 | 2,3 | 9,4 → 0 % | 1,7 |
| Duelo · Kael rival · spam | 41,5 (36,3–44,5) s | 60,7 (57,9–63,7) s | 12,7 | 15,0 | 10 → 1,7 % | 1,3 |
| Duelo · Cero rival · lector | 42,1 (41,4–42,9) s | 41,6 (40,0–42,8) s | 4,7 | 6,3 | 20,8 → 10,4 % | 0 |
| Duelo · Cero rival · spam | 22,7 (20,6–26,9) s | 26,1 (23,7–29,5) s | 8,3 | 9,0 | 13,9 → 8,9 % | 0 |

Otras medidas:

| Medida | Antes | Después |
|---|---|---|
| Madre: nódulos abiertos por ventana | 2,25 | 1,4–1,8 |
| Madre: daño por ventana | 5,7 | 3,2–3,8 |
| Madre: ventanas por combate | 4–4,7 | 6–7 |
| Centinela: tajos desviados por el caparazón por combate (spam y alto) | — | 3–11 |
| Ejecución desesperada parada con parries | Sin fin (40 s a 1 PV) | Muere a los 3,1 s tras 2 parries |
| Guardián: golpes al jugador en plataforma | 2,7 (todos de Ejecución) | 16,3 (la caída alcanza la columna) |

**Lectura honesta de las cifras:**
- **Lo que cambió claramente:**
  - La Madre exige el doble de ventanas.
  - Atacar sin parar ya **no compensa** contra el Centinela: con 3 PV, tanto Cero (6 golpes) como Kael (4) mueren antes de ganar.
  - La plataforma del Guardián ha dejado de ser un refugio.
  - El Kael rival castiga mucho más a quien ataca sin parar.
  - La repetición inmediata del duelo bajó a la mitad o menos.
- **Lo que cambió poco:**
  - El tiempo de un jugador que lee perfectamente apenas varía (Centinela 23,9 s, Guardián 27,4 s, Cero rival 41,6 s), pero ahora recibe más golpes (+0,7 a +1,6 por combate). Es un aumento moderado de presión, no de duración.
  - **Atacar sin parar contra el Guardián casi no cambió:** Cero 5,0 → 5,7 golpes en 14,3 s; Kael 3–4 → 3,0 en 10,0 s. El ajuste de la réplica (la réplica desvía los golpes frontales en sus primeros 0,34 s) no movió la cifra. Con 3 PV el bot de spam muere igualmente, pero el Guardián no castiga más que antes este estilo. Queda como punto a revisar con partida humana.
  - La repetición del Golpe del Centinela a corta distancia sigue en torno al 20 %, porque es su única herramienta de cerca, aunque ahora se alterna con la explosión y el retroceso.
- **Rendimiento:** no se midió coste por fotograma específico de los jefes. Los cambios son decisiones en eventos y en `Update` sin búsquedas nuevas por fotograma, salvo `FindObjectsByType<MotherSporeCloud2D>` al anunciar una nube (≤2 objetos). El resultado de la prueba de rendimiento general está en §12 (regresión).

## 14. Capturas de Game View

Capturas automáticas de la regresión de la etapa E (código nuevo), en la carpeta de capturas de la ejecución (1451 imágenes, no versionadas). Revisadas:
- `mother_v2_05b_roots_window` (nueva: tras las raíces solo se abre el capullo inferior; los laterales quedan cerrados), `act2_d03_window`, `act2_d03_roots`, `act2_d03_cloud`, `act2_d03_phase2` — Madre;
- `boss_02_slam_telegraph`, `boss_07_burst_telegraph`, `boss_08b_opened` — Centinela;
- `act3_c20_riposte`, `act3_c20_parried`, `act3_c20_fall_mark`, `act3_c20_desperate`, `act3_c20_execution_tell` — Guardián;
- `act4_b01_kael_skydash` (marca de SkyDash bajo el jugador), `act4_b01_cero_tell`, `act4_b01_kael_pulse`, `act4_b01_*_phase2` — duelo.

Muestran los avisos, la ventana selectiva de la Madre, la guardia, la réplica y la Ejecución del Guardián, y los avisos del duelo. **No sustituyen** a la revisión humana en Game View de los combos y la lectura de las aperturas.

## 15. Pendiente

- **Partida humana** de los cuatro combates con Cero y con Kael. Comprobar sobre todo:
  - que las aperturas selectivas de la Madre se leen bien;
  - que el sonido y las chispas del caparazón del Centinela y de la guardia refleja del Guardián se entienden;
  - que los pares de fase II tienen salida;
  - que la marca de SkyDash es clara.
- **Dificultad con mejoras de vida:** con más PV (mejoras de capacidad), atacar sin parar contra el Guardián sigue siendo viable. Las métricas usan 3 PV.
- **Rutas no medidas en combate libre:** los golpes por detrás a la guardia del Guardián, y los combos del Cero rival (dash saltado → pogo, pogo junto al jugador → pulso), que el bot no provoca.
- **Bots idealizados:** esquivan por teletransporte; la cifra de «golpes recibidos» del lector es un mínimo optimista.

## 16. Commits

| Commit | Contenido |
|---|---|
| `847dcb5` | Etapa A — Madre de las Esporas |
| `99a0246` | Etapa B — Centinela Carmesí |
| `a1db85e` | Etapa C — Guardián del Umbral |
| `11e7d5b` | Etapa D — Duelo final |
| `0eb2a78` | Métricas reproducibles y sonda |
| `c02a87b` | Etapa E — ajuste de la réplica del Guardián, informe y PROGRESO |

Recuperación: tag `recovery/pre-boss-ai`. Sin push.
