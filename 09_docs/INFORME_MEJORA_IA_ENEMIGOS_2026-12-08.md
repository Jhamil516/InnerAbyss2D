# Mejora de la IA de los enemigos comunes — 2026-12-08

**Base.** Auditoría de Codex `09_docs/AUDITORIA_IA_ENEMIGOS_2026-12-08.md`. Ningún hallazgo se dio por bueno sin medirlo antes en Unity.

**Recuperación.** Tag `recovery/pre-enemy-ai` (= `46f7a63`). Rama `Feature_MasterPlan2D`, sin push.

**Fuera del alcance (sin tocar):** jefes, duelo final, IA del compañero, narrativa, D1/D2, finales, guardado, checkpoints, persecuciones, cinemáticas, misiones, NPC, música, arte, salud y daño. Se conservan los rigs, las hitboxes y la corrección de C23.

**Antes de empezar:**
- Se comprobó que `WaveEnemy2D` no había cambiado desde la auditoría (último cambio: 6/12).
- Se ejecutó una pasada de referencia de 15 suites con enemigos: 32 de 33 en verde. `Synchrony_JointWave_DoubleMechanism_Recharge` ya fallaba antes de cualquier cambio («and staggers them»).

## 1. Problemas confirmados (medidos con el código original)
`InnerAbyssEnemyAIMetricsTests` repite las mismas escenas antes y después: suelo abierto de IV03 y bloques creados para la prueba.

| Hallazgo de la auditoría | Medido antes del cambio |
|---|---|
| Esporas con alcance insuficiente (0,95 u/s, gravedad 0,12, 5 s, tiro autorizado hasta 8 u) | **Peor de lo previsto: 0 impactos de 27 disparos** contra un objetivo quieto a 4, 6 u, 8 u y en cornisa +2 u. La espora apuntaba a los pies, caía y **atravesaba el suelo**: hasta 16 u de caída en 5 s y un avance horizontal máximo de 4,7 u. |
| Las esporas ignoran la geometría | 4 de 5 esporas atravesaron una pared. El tirador disparaba sin ver al objetivo. |
| Sin línea de visión | Un Fragmento detectaba y perseguía a través de una pared (Patrol → Detect → Chase). |
| Sin memoria | Al salir del radio volvían a patrullar al instante. |
| Selección del protagonista activo | Al cambiar a Kael escondido tras una pared, el Fragmento lo localizaba igualmente (Chase → Detect → Chase). |
| `burstLeft` del Nexo suspendido | **Confirmado:** al alejarse el objetivo quedaron 2 esporas pendientes, que salieron a los 0,75 s de volver, sin aviso previo. |
| Recuperación `hunter` del Parásito | 0,56 s, cuando debía ser 0,55 × 1,25. |
| Recuperación del golpe `armored` del Centinela | 1,06 s, cuando debía ser 1,05 × 1,3. |
| Recuperación del golpe `warden` del Autómata | 1,06 s (su pisotón sí aplicaba la escala: 1,89 s). |
| Sin coordinación | Con 4 Fragmentos alrededor del jugador nunca hubo más de 2 ataques a la vez (0 % del tiempo con 3 o más). Sin límite explícito, pero **sin saturación observada**: se añadió una salvaguarda, no una corrección. |
| 21 perfiles, cinco familias | Confirmado en código. |

## 2. Arquitectura implementada
- **Sin reescritura.** Se amplía la máquina de estados existente de `WaveEnemy2D`: no hay árbol de comportamiento, aprendizaje automático ni una segunda IA.
- **Piezas nuevas:**
  1. Percepción con línea de visión y caché de 0,1 s.
  2. Memoria corta e investigación.
  3. Reglas de «¿puede acertar este ataque?» por familia.
  4. Permiso local de ataques cuerpo a cuerpo.
  5. Puntería con compensación del arco y adelanto opcional limitado.
  6. Una tabla de carácter por perfil regional (`ApplyProfileTuning`).
- **Estados.** Se reutilizan los que ya existen (`Detect`, `Chase`, `Block`, `Windup`…). Los rigs representan las decisiones nuevas sin cambios.

## 3. Detección
- **Línea de visión** desde el «ojo» de cada enemigo (la copa en los tiradores) hasta el cuerpo del protagonista.
  - **Bloquean:** el terreno sólido, las paredes y las puertas cerradas.
  - **No bloquean:** plataformas atravesables (`usedByEffector`), triggers y actores.
  - **Coste:** un `RaycastNonAlloc` cada 0,1 s por enemigo, sin asignaciones.
- **Se mantienen** el rango, la franja vertical y la correa territorial del volador.
- **Cambio de protagonista.** El nuevo activo también debe verse. Si está escondido, el enemigo busca la última posición en que vio al anterior, en lugar de conocer la del nuevo.

## 4. Persecución y pérdida del objetivo
- **Memoria.** 2 s en terrestres, 1,6 s en voladores y 1,2 s en tiradores (hasta 3 s en el Acto IV).
- **Terrestres.** Caminan hasta la última posición conocida, sin pasar de su alcance desde casa (zona + 4 u, mínimo 6 u) ni caer por cornisas. Allí miran alrededor y después vuelven a su ronda.
- **Voladores.** Derivan sobre ese punto dentro de su territorio.
- **Tiradores enraizados.** Vigilan en esa dirección sin moverse.
- **Medido:**
  - Un Fragmento llegó a 0,93 u del último punto, a 3,1 u de casa, y volvió a patrullar.
  - Un tirador no se movió (0 u).
- **Abandonos que se conservan:** el del Parásito (3,5 s) y el de bloqueo o atasco de los terrestres.

## 5. Proyectiles
`EnemyProjectile2D`:
- **Velocidad.** 5 u/s de base.
- **Arco compensado.** La gravedad 0,12 se mantiene y el lanzamiento apunta un poco más alto para compensarla. Un objetivo quieto se alcanza; uno que se mueve, salta o se cubre no. No hay seguimiento después del lanzamiento.
- **Vida.** 2,6 s, que cubren de sobra el tiro más largo.
- **Apunta al cuerpo**, no a los pies.
- **Terreno.** Se detiene contra el terreno sólido, con chispas; atraviesa las plataformas atravesables.
- **Sin disparos inútiles.** No se dispara sin línea despejada desde la boca, ni a más de 8,5 u. Si durante el aviso o la ráfaga se interpone una pared, ese disparo no sale.

## 6. Velocidades y alcances finales (medidos)
| Tirador | Velocidad | Aviso | Puntería | Objetivo quieto (4 / 6 / 8 u y +2 u) |
|---|---:|---:|---|---|
| Entidad de Esporas (I) | 5,0 u/s | 0,42 s | posición actual | 3/3, 3/3, 3/3, 3/3; vuelo 0,6 / 1,0 / 1,4 s |
| Entidad Explosiva (II) | 5,6 u/s | 0,52 s (más largo y visible) | posición actual | 3/3 a 7 u |
| Nexo Infeccioso (III) | 5,4 u/s | 0,82 s | posición actual en cada espora de la ráfaga | — |
| Brote Infeccioso (IV) | 5,6 u/s | 0,42 s | adelanto del 55 % del movimiento, tope 1,6 u | 3/3 a 7 u |

- **Esquiva.** Una espora lanzada al suelo falla si el objetivo sube fuera de su línea mientras vuela (0 de 1 en la prueba).
- **Brote.** Su adelanto se limita a 1,6 u: anticipa un paseo, pero nunca hace una predicción perfecta, y un cambio de dirección o un salto lo burlan.
- **Nexo.** Sin predicción: no hay pruebas de que su ráfaga de tres sea demasiado fácil.
- **Autómata.** Sus ondas de suelo no se han tocado.

## 7. Comportamiento por familia
- **Fragmento.**
  - Con el objetivo encima o debajo y fuera de alcance, espera cerca encarándolo, en vez de ir y venir bajo él.
  - Nunca gira durante el aviso.
  - Su adaptación al daño se conserva.
- **Macrófago / Rastreador.**
  - Solo embiste con el carril abierto (sin pared ni caída en toda la embestida).
  - La dirección queda fijada desde el aviso: si el objetivo salta a su espalda durante el aviso, embiste hacia donde miraba (medido: no gira, embiste a 7,1 u/s en la dirección original).
- **Centinela / defensores.**
  - Mientras espera su turno cerca y de frente, levanta el escudo (estado `Block`).
  - Lo demás se conserva: giro lento, bloqueo solo frontal, golpe tras dos bloqueos y escudo bajado después del golpe.
  - No bloquea indefinidamente.
- **Parásito / voladores.**
  - Solo pica con línea despejada y si el objetivo no está por encima.
  - Se conservan la correa territorial, la persecución corta y el regreso.
- **Espora / torretas.**
  - Siguen ancladas.
  - No disparan sin línea despejada ni fuera de su alcance efectivo.
  - El Nexo ya no deja ráfagas suspendidas, y su interrupción por golpe sigue funcionando (comprobada).

## 8. Diferencias por especie (medidas)
| Acto | Perfil | Carácter |
|---|---|---|
| I | los cinco | Valores base: enseñan detección, aviso, esquiva, recuperación y defensa |
| II | Esporita, Medusa | Suben por encima del objetivo antes de picar |
| II | Guardián Alveolar | Gira el escudo en 0,62 s |
| II | Rastreador del Bosque | Embiste desde 2,8 u |
| II | Entidad Explosiva | Espora más rápida, con aviso más largo y visible |
| II | Hongo | Memoria algo mayor |
| III | Fragmento Urbano, Cuchilla | Más alerta: +0,5 u de visión y 2,6 s de memoria |
| III | Patrullero | Defensivo: gira el escudo en 0,55 s |
| III | Nexo | Esporas a 5,4 u/s |
| III | Autómata | Sin cambios (ondas, giro lento) |
| IV | Eco | +1 u de visión, 3 s de memoria, gira el escudo en 0,50 s (Centinela: 0,70 s) |
| IV | Rastreador del Santuario | Embiste desde 2,76 u (Macrófago: 2,39 u) |
| IV | Defensor | Espera a que el objetivo aterrice: 0 saltos con el objetivo en el aire (el Fragmento del Acto III, 2) |
| IV | Errante | Pica siempre desde arriba (1,79 u por encima en la prueba) |
| IV | Brote | Adelanto limitado (punto 6) |

No se inventó un combo para la Cuchilla, una explosión para la Entidad Explosiva ni una IA de élite para el Defensor.

## 9. Coordinación
- **Límite.** Como máximo 2 ataques cuerpo a cuerpo preparándose a la vez contra el mismo objetivo, contando solo enemigos a menos de 10 u entre sí. Así, los de otra sala no se bloquean.
- **Espera.** El que no tiene turno mantiene la presión sin atacar y lo reintenta tras 0,3-0,7 s aleatorios: no hay un ritmo fijo.
- **Sin información compartida.** Los enemigos no comparten conocimiento del jugador; cada uno ve por sí mismo.
- **Medido:**
  - 4 Fragmentos: máximo 2 a la vez, 30 ataques en 14 s y ninguno se quedó sin atacar.
  - El límite no tuvo que intervenir (0 ataques retenidos), igual que antes del cambio.
  - Es una salvaguarda para encuentros más densos, no la corrección de un problema medido.

## 10. Inconsistencias corregidas
Las tres de la auditoría eran reales, y los comentarios de diseño del código prometían esos tiempos:

| Variante | Antes | Ahora |
|---|---:|---:|
| `hunter` (Medusa), recuperación del picado (×1,25) | 0,56 s | **0,70 s** |
| `armored` (Guardián), recuperación y escudo bajado tras el golpe (×1,3) | 1,06 s | **1,38 s** |
| `warden` (Autómata), recuperación del golpe de escudo (×1,35) | 1,06 s | **1,42 s** |

El Parásito normal (0,56 s) y el Centinela normal (1,06 s) no cambian.

## 11. Scripts modificados
- **`Scripts/Enemies/WaveEnemy2D.cs`:** percepción, memoria, decisiones, coordinación, puntería, recuperaciones y carácter por especie. Además, la alerta ya no frena a un enemigo en el aire y los saltos de escape de una fosa se completan.
- **`Scripts/Enemies/EnemyProjectile2D.cs`:** lanzamiento compensado, vida de 2,6 s y choque con el terreno.
- **Sin tocar:** `EnemyRig2D`, `EnemyAnimator2D`, `EnemyFactory2D` y los datos.

## 12. Pruebas nuevas
**`InnerAbyssEnemyAITests`** (4), en escena real con física real:
- **Visión, memoria y cambio:** pared, plataforma atravesable, objetivo perdido, tirador que no se mueve, cambio a un protagonista escondido.
- **Esporas:** alcance a varias distancias y alturas para tres tiradores, pared delante, pared que aparece en vuelo, esquiva saltando y anticipación limitada.
- **Combate:** ráfaga e interrupción del Nexo, recuperaciones de las variantes, embestida comprometida, coordinación y coste.
- **Carácter por especie:** velocidades y avisos, distancia de embestida, giro del escudo, picado desde arriba, espera al aterrizaje.

**`InnerAbyssEnemyAIMetricsTests`** (1): la medición reproducible de antes y después.

**Ajuste de prueba existente.** En `InnerAbyssEnemyRigAct4Tests`, Cero se coloca dentro del territorio del Errante (el montaje anterior dependía de la fase aleatoria de su patrulla). La correlación de sus tentáculos se mide ahora por velocidad angular: un fotograma largo en batch movía todos los muelles a la vez. El umbral no cambia.

## 13. Resultados de regresión
- **Referencia antes de tocar nada.** 15 suites con enemigos: 32 de 33 en verde.
- **Regresión completa tras las Fases A + C.** Todas las suites: **93 de 97**.
  - `Synchrony_JointWave_DoubleMechanism_Recharge`: ya fallaba en la referencia. No es de este trabajo.
  - `Boss_FullEncounterRules`: inestable. No se toca código de jefes, y pasó en las dos repeticiones.
  - `Companion_HelpsInFightsSafely`: **regresión real, corregida.** La regla de «carril abierto» exigía suelo continuo, y en el suelo orgánico de la sala del Macrófago del Acto I la sonda fallaba aunque Cero estuviera allí. El Macrófago no embestía y el compañero no recibía su apertura. Ahora solo una pared bloquea la embestida (la embestida ya se detiene sola en una cornisa).
  - `Guide_..._EnemiesLeaveHollows`: **regresión real, corregida.** Investigando la última posición vista, el enemigo saltaba fuera de la fosa pegado al muro. La alerta le frenaba en el aire y quedaba colgado de la esquina. Ahora la alerta solo frena a un enemigo en el suelo, y el salto de escape se completa hasta aterrizar.
- **Repetición de las suites afectadas** (IA nueva, compañero, correcciones de playtest, comportamiento, rigs de los cuatro actos, articulación, Actos II y III, jefes y bugfix): **36 de 36 en verde**.
- **No se tocaron pruebas para obtener verde**, salvo dos ajustes de montaje explicados en el punto 12, en la prueba del rig del Acto IV.
- **Partida humana.** No se ha hecho: ninguna de estas pruebas mide la dificultad percibida.

## 14. Métricas reales
Ver los puntos 1, 6, 8, 9 y 10. Además:
- **Distancias de detección:** Fragmento, Espora y Centinela detectan a 8-9,5 u en campo abierto (el paso de la prueba es 0,5 u).
- **Coste:**
  - 12 enemigos peleando: 6,8 ms por fotograma en el editor (batch).
  - Memoria: 0 B por fotograma, medido sobre todo el juego.

## 15. Capturas
No se añadieron capturas: el cambio es de comportamiento y no hay arte nuevo. Los rigs se validan en sus pruebas existentes, que siguen generando capturas.

## 16. Limitaciones pendientes
- **Dificultad percibida sin medir.** Las pruebas demuestran que los enemigos ven, recuerdan, aciertan y se coordinan como se diseñó, pero no que el juego resulte más interesante o justo. Hace falta jugarlo, sobre todo los tiradores, ahora sí peligrosos.
- **Sin salto intencional.** Los terrestres siguen sin saltar a plataformas para perseguir (no estaba pedido y requeriría animaciones).
- **Kael y la espora.** La espora puede alcanzar a Kael si se interpone. No se ha probado a mano bloquear o desviar esporas con su guardia.
- **Prueba frágil.** La correlación de tentáculos del Errante (rig del Acto IV) dio 0,73-0,87 en tres pasadas, con umbral 0,9.
- **Fallo ajeno.** `Synchrony_JointWave_DoubleMechanism_Recharge` ya fallaba antes de este trabajo.

## 17. Commits locales
- `107bea5`: Fase A + B (percepción, memoria, decisiones, coordinación, proyectiles, recuperaciones) y pruebas.
- `d9fe758`: Fase C (carácter por especie) y correcciones de la regresión.
- El commit de este informe y de PROGRESO.
