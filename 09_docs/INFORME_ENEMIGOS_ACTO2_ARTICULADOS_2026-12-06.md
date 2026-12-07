# Enemigos del Acto II articulados (2026-12-06)

Seis enemigos regionales del Bosque Respirante y la Raíz Enferma pasan de ilustración deformada (malla *warp*) a cuerpos articulados hechos con las piezas de Codex (`09_docs/Enemies_Act2_Redesign/Production_Assets`).

- **Qué no cambia:** cerebro, estadísticas, hitboxes, apariciones y lógica de daño, que siguen siendo los de `WaveEnemy2D` y `DiseasedRoot2D`.
- **Qué cambia:** solo el cuerpo visible.
- **Punto de recuperación:** tag `recovery/pre-act2-enemy-rigs` (46c75fa).
- **PNG originales de Codex:** no se modifican. Las correcciones se aplican a copias generadas en `Resources/Enemies/act2_rig/`.

## 1. PNG utilizados

Se usan los 88 PNG del paquete: 12 por especie, 16 del Guardián y 12 de la Raíz.

| Perfil | Enemigo | PNG | IA real (sin cambios) | Apariciones en el mapa |
|---|---|---|---|---|
| `a2_sporeling` | Esporita Errante | 12 | Parásito (vuela y se lanza en picado) | 3, más 1 que espera a la Madre de las Esporas |
| `a2_volatile` | Medusa Volátil | 12 | Parásito, variante `hunter` | 3 |
| `a2_guardian` | Guardián Alveolar | 16 | Centinela (bloqueo, golpe con el escudo, apertura) | 2 (uno `armored`) |
| `a2_tracker` | Rastreador del Bosque | 12 | Macrófago (embestida) | 1 |
| `a2_burst` | Entidad Explosiva | 12 | Torreta de esporas (proyectil) | 1 |
| `a2_mushroom` | Hongo del Bosque | 12 | Fragmento (salto), variante `agile` | 3 (uno espera al doble salto) |
| Raíz Enferma | peligro ambiental | 12 | `DiseasedRoot2D` | 4 |

**Piezas que no se usan como sprite:** los cuatro segmentos del tallo de la Raíz (`Segmento_Proximal`, `_Medio_A`, `_Medio_B`, `_Distal`).

- **Motivo:** son tubos curvos huecos. Apilados como piezas rígidas, enseñaban sus bocas abiertas (huecos circulares) y se partían en cada curva, que es justo lo que el encargo prohíbe.
- **Sustituto:** un tallo continuo cuya textura es una copia de `Segmento_Medio_A` desenrollada a lo largo de su línea central, con las dos bocas recortadas y reflejada una vez para ganar longitud (ver §6).
- **Resto de la Raíz:** las otras ocho piezas se usan tal cual.

Las proyecciones estáticas de Codex (`References/`, `Compositions/`) solo sirvieron de referencia; no se presentan como capturas.

## 2. Piezas por rig

| Rig | Piezas | Con mapa de normales |
|---|---|---|
| Esporita | 12 | 12 |
| Medusa | 12 | 12 |
| Guardián | 16 | 16 |
| Rastreador | 12 | 12 |
| Entidad | 12 | 12 |
| Hongo | 12 | 12 |
| Raíz | 8 sprites + 1 malla continua | 9 |

Detalles de algunos rigs:

- **Entidad:** incluye una capa de carga (`Venas_Carga`) y la espora visual (`Espora_Proyectil`).
- **Raíz:** incluye el destello de impacto y el fragmento marchito.

**Generación.** Lo genera `.claude/skills/enemy-boss-animation/tools/prepare_act2_enemy_rigs.py`, que reconstruye la composición de Codex en unidades de figura. Añade al JSON dos campos nuevos:

- `tipX/tipY`: el punto más bajo de cada pieza, es decir, el apoyo del pie.
- `centerX`: la articulación del cuerpo. El rig se centra en ella y no en la caja que estiran el escudo o la cola, así el colisionador queda bajo el cuerpo.

## 3. Animaciones

Todas leen el estado real de la IA (`AnimationState`, `IsTelegraphing`, velocidad, variante y `NextAttackIn`). No hay una segunda IA. Cuando una anticipación no cabe en el tiempo real, se adapta la duración visual y no la mecánica.

Cada pose combina dos capas: una postura que se suaviza hacia su objetivo y una oscilación encima. Los muelles amortiguados (`Spring`) dan el movimiento secundario.

- **Esporita:**
  - Cada pétalo bate con su propio ritmo y va con retraso respecto al cuerpo: subir lo empuja hacia abajo y avanzar lo barre hacia atrás.
  - Patitas y cola cuelgan; los ojos parpadean (solo los ojos).
  - Anticipación: pétalos plegados y ojos abiertos. Picado: cuerpo inclinado hacia la trayectoria y pétalos barridos.
  - Ninguna escala de la imagen completa; la prueba lo verifica con una desviación de 0,000.
- **Medusa:**
  - Pulso de natación: contracción rápida y liberación lenta, con los pétalos traseros un instante después.
  - Los dos tentáculos cortos tienen ritmos y muelles distintos y nunca van a la par. Cuelgan de las puntas de los pétalos inferiores.
  - La cola es una onda viajera; la punta va un tiempo por detrás.
  - Anticipación (variante `hunter`): contraída y sostenida, con la cola enroscada.
- **Guardián:** ver §5.
- **Rastreador:**
  - Pies plantados mediante IK de dos huesos: cuatro patas en grupos diagonales y pasos en arco.
  - El cuerpo se hunde un poco con cada paso.
  - Anticipación: se agacha sobre sus patas y alza la placa dorsal. En la embestida las patas se extienden.
- **Entidad Explosiva:** ver §7.
- **Hongo:**
  - El sombrero va sobre el tallo con inercia: se retrasa en las aceleraciones y rebota al aterrizar.
  - Respira con las láminas y las membranas.
  - Dos patas plantadas con IK. Anticipación agachado y salto con las patas estiradas.
- **Muertes:** el cuerpo se separa del enemigo, que se destruye a los 0,9 s como antes, y se marchita por su cuenta:
  - los voladores caen girando;
  - el Guardián deja caer el escudo con la mano;
  - el Rastreador abre las patas;
  - la Entidad pierde la carga y la corona cae;
  - el Hongo se vuelca.
- **Daño:** cada cuerpo destella al recibir un golpe. Las especies ligeras pasan además a su estado `hurt`; el Guardián no, porque su IA no se tambalea con un golpe de 1.

## 4. Pivotes y uniones corregidos (copias, nunca los originales)

| Corrección | Detalle |
|---|---|
| **Guardián: escudo** | La hoja de Codex miraba hacia atrás. Se refleja la copia (`FLIP`) y se coloca con su anilla de agarre dentro del hueco de la mano (`ATTACH`); ese punto pasa a ser su pivote. |
| **Guardián: brazo trasero** | Colgaba en tres bultos sueltos. Ahora el codo va dentro del pomo del brazo y la muñeca en el extremo del antebrazo. |
| **Hongo: patas y apéndices** | Codex los había dejado flotando alrededor del cuerpo, como tubos huecos sueltos. Los muslos cuelgan por su boca de los lóbulos de la cadera, las pantorrillas de la parte baja del muslo (dibujadas detrás) y los apéndices de los costados del tallo. Las bocas se difuminan (`FADES`). La copia del muslo delantero se refleja para que avance, porque en Codex las dos patas iban hacia atrás. |
| **Hongo: sombrero** | Pasa a ser hijo del tallo (en Codex ambos colgaban de la raíz y el sombrero se habría quedado flotando). |
| **Entidad** | La base de raíces se baja 46 px para que toque el saco. Los pétalos inferiores nacen del saco y no de la corona, así la corona sube sola. |
| **Medusa** | Los tentáculos cortos cuelgan de los pétalos inferiores. |
| **Discos de corte** | Solo se borran automáticamente en las piezas verificadas (`AUTO_CAPS`). En el resto, la detección confundía ojos, motas del sombrero y brillos de pétalos. |
| **Patas casi rectas (Rastreador, Hongo)** | Plantadas tal cual, el IK no tenía margen y los pies patinarían. El cuerpo se asienta en una flexión de reposo (cadera a 0,76 de la pierna) y cada pie se apoya donde la pierna queda a 0,82 de su longitud. |
| **Pasos robustos** | El destino del paso se recalcula cada fotograma y una pata fuera de alcance da el paso enseguida. Así, un fotograma largo no deja el pie detrás del cuerpo. |

## 5. Escudo del Guardián (prioridad)

- **Siempre en la mano.** El escudo es hijo de `Mano_Frontal`: sigue al brazo, nunca flota y nunca atraviesa el cuerpo.
- **Inclinación.** La muñeca compensa la cadena del brazo, así que la hoja muestra exactamente la inclinación que pide cada pose.
- **Poses:**

  | Pose | Brazo y hoja |
  |---|---|
  | Guardia | Codo recogido, antebrazo alzado, hoja pegada delante del pecho (ya no extendida como un garrote) |
  | Bloqueo | Hoja más alta, delante del pecho y la cabeza; vibración al recibir el golpe |
  | Anticipación del golpe | Hoja recogida contra el cuerpo y hombro cargado |
  | Golpe | Brazo y hoja lanzados al frente |
  | Apertura | Hoja bajada y girada (−55°), pecho abierto |
  | Golpeado | Hoja caída |

- **Comprobado en las seis poses:**
  - el agarre sigue en la mano;
  - el centro de la hoja queda por delante del torso (más de 0,15 u);
  - la inclinación real coincide con la de la pose (menos de 6°);
  - el bloqueo eleva la hoja y el golpe la adelanta más de 0,2 u.
- **Sin cambios:** la lógica de bloqueo (`ModifyIncomingDamage`) y las hitboxes no se tocan.
- **Escudo antiguo:** el escudo separado de la versión *warp* ya no se crea cuando hay rig, y la prueba verifica que no aparece.

## 6. Raíces

`DiseasedRootRig2D` (nuevo, `Scripts/Level/`) dibuja el cuerpo; `DiseasedRoot2D` lo mueve sin cambiar sus tiempos, disparador, carril, daño ni purificación.

**Construcción.**

- **Tallo:** una sola malla continua de 32 filas, doblada por cinco articulaciones cuyas curvas se reparten a lo largo de él. No hay segmentos rígidos sueltos, huecos circulares ni puntas separadas.
- **Grosor:** se estrecha suavemente de la base a la punta.
- **Emergencia:** el tallo sale deslizándose de la base anclada y vuelve a entrar en ella. No se escala (no hay efecto telescopio) y nunca se dibuja por debajo del suelo.
- **Piezas de Codex encima:**
  - la base;
  - el cuerno de la punta, con su boca difuminada y el pivote en esa boca;
  - el brote de aviso;
  - las dos membranas, que aletean con el tallo;
  - las fisuras, que brillan sobre la base (sobre un tallo fino quedaban colgando en el aire);
  - el destello de impacto;
  - el fragmento marchito.

**Estados.**

| Estado | Cuerpo |
|---|---|
| Reposo | Solo asoma la punta con el brote, balanceándose |
| Aviso: contracción y anticipación | Se enrosca hacia atrás, tiembla y el brote se hincha |
| Erupción: extensión | Latigazo hacia arriba y hacia el carril, curva a curva de la base a la punta |
| Sostén: ataque | Arqueada sobre el carril, con temblor; destello en el cuerno |
| Retracción: recuperación | Cae con la punta retrasada |
| Marchita (corte purificador de Kael) | Doblada, gris, con el fragmento en el suelo |

**Ajustes de lectura.**

- El resplandor del aviso sigue ahora al brote y se limita a 0,9 u para que la bioluminiscencia siga siendo moderada.
- Altura extendida medida: 1,92 u. El carril llega a 2,6 u; el cuerno y el brote la completan.

**Datos medidos.**

- Giro máximo entre filas vecinas: 4,9° (el límite es 8°).
- Cambio máximo de grosor entre filas: ×1,029.
- La raíz hiere a Cero dentro de su carril y no fuera.
- Sin arte, vuelve el sprite antiguo del tentáculo.

## 7. Entidad Explosiva: sincronía con el disparo real

Su ataque es un **proyectil**, no una autodestrucción: la espora real de `WaveEnemy2D.Shoot` vuela (más de 0,5 u comprobado). La secuencia sigue la IA de la torreta: detección mientras corre el enfriamiento, preparación de 0,4 s, disparo en un paso de física y recuperación.

| Fase | Cuerpo |
|---|---|
| Reposo | El saco respira y pétalos y membranas ondulan fuera de fase |
| Precarga (últimos 1,4 s de enfriamiento) | El saco empieza a apretarse y las venas a llenarse |
| Contracción (primera mitad de la preparación) | El saco se hunde en las raíces, la corona se aprieta y pétalos y membranas se cierran |
| Carga y brillo | La capa `Venas_Carga` se enciende y el órgano late cada vez más rápido |
| Apertura (segunda mitad) | La corona sube sobre su articulación, los cuatro pétalos se abren sobre las suyas y las membranas se separan |
| Disparo | La espora visual sale del `Nucleo_Brillante` en el último 38 % de la preparación y llega a la boca real (facing · 0,45; 1,25) en el instante del disparo; retroceso del saco y la corona |
| Recuperación | Se cierra despacio y las venas se apagan |

- **Orden medido** (segundos desde que Cero entra en rango): contracción 0,58 → apertura 0,78 → disparo 0,94.
- **Sin escalado:** el saco no se anima con escala (desviación 0,000). Los pétalos recorren 37° sobre sus articulaciones.
- **Sin cambios:** velocidad, daño y cadencia del proyectil.

## 8. Scripts y recursos

| Archivo | Cambio |
|---|---|
| `Scripts/Enemies/EnemyRig2D.cs` | Varias bibliotecas (`act1_rig/`, `act2_rig/`) con `PathOf`, y centrado en `centerX`. Poses de las seis especies del Acto II y sus muertes. Pies plantados con IK (`PlantFeet`, `SolveLeg`, flexión de reposo). `FlySeed`, `Spring`, `ShieldTilt`, `Contraction`, `Flashing`, `Footsteps`, `MaxPlantedDrift`. |
| `Scripts/Level/DiseasedRootRig2D.cs` (nuevo) | Cuerpo articulado de la Raíz. |
| `Scripts/Level/DiseasedRoot2D.cs` | Crea y mueve el rig, mantiene el sprite antiguo como respaldo, destello al corte y marchitamiento. |
| `Resources/Enemies/enemy_profiles.json` | `"rig"` en los seis perfiles `a2_`. La deformación *warp* queda como respaldo y no compite: no se crea cuando hay rig. |
| `Resources/Enemies/act2_rig/` (nuevo) | Piezas, normales y `enemy_rigs.json`; `a2_root/Tallo_Continuo.png` con sus normales. |
| `.claude/skills/enemy-boss-animation/tools/prepare_act2_enemy_rigs.py` (nuevo) | Generador; con `--preview` dibuja las poses de reposo con sus articulaciones. |
| `Editor/Tests/InnerAbyssEnemyRigAct2Tests.cs` (nuevo) | Pruebas de este encargo. |
| `Editor/Tests/InnerAbyssAct2BestiaryTests.cs` | Acepta cuerpo articulado o *warp*. |

**Sin cambios:** SFX y VFX (se reutilizan) y música.

## 9. Pruebas (Unity 6000.5.5f1, batchmode con gráficos)

**`InnerAbyssEnemyRigAct2Tests` (2/2 en verde).**

`Act2Enemies_ArticulatedRigs` cubre:

- **Censo:**
  - 13 enemigos regionales activos más la Esporita que espera a la Madre;
  - el Hongo del doble salto aparece al activarse el flag;
  - piezas y normales correctas;
  - hitboxes y barras de vida intactas;
  - sin escudo flotante ni *warp* compitiendo;
  - el Fragmento del Acto I reutilizado conserva su rig del Acto I;
  - las 4 raíces son articuladas y sus carriles no cambian.
- **Cada especie con su IA real:** reposo, movimiento, anticipación, ataque, daño y muerte, con las métricas de §3–§7.
- **Raíces:** reposo → aviso → erupción → sostén → retracción, daño dentro del carril y marchitamiento por el corte de Kael.

`Act2Enemies_RealTimeAndCost` cubre:

- secuencias a velocidad real (un fotograma cada 0,1 s) de la Entidad, el Guardián y el Rastreador;
- las seis especies juntas en pantalla;
- coste por fotograma y memoria.

**Regresión** (misma sesión, mismo Unity):

- **En verde a la primera (11):**
  - Acto II: Zona A, Zona D y Madre de las Esporas, incluido su rig articulado;
  - enemigos del Acto I: tiempo real, escaramuza y coste;
  - comportamiento de enemigos;
  - Parásito articulado;
  - efectos (2);
  - rendimiento con el mundo dormido fuera de cámara;
  - el compañero en combate.
- **Fallaron en la primera pasada y pasan al repetirlos (3):**
  - `Act2_Bestiary_RootsAndMusic`: un `else` sin llaves en mi adaptación de la prueba; corregido.
  - `Act1Enemies_ArticulatedRigs`: el balanceo de los tentáculos se mide en 40 fotogramas y depende del framerate. El código del Parásito no se tocó.
  - `Companion_FollowsRealRoutesWithoutRegroup`: un reagrupamiento en la torre C15 del Acto III, sin relación con este cambio, que es solo visual.
- **Consola:** ningún error nuevo; solo el aviso de licencia del entorno.

**Correspondencia con las comprobaciones 1–20 del encargo:**

| Comprobaciones | Dónde se cubren |
|---|---|
| 1–4 | Censo, piezas, normales y siluetas (capturas) |
| 5–11 | Una sección por especie y la raíz |
| 12–17 | Hitboxes, barras, daño, muerte y apariciones |
| 18 | Fragmento reutilizado (censo) y `InnerAbyssEnemyRigTests` |
| 19 | Madre de las Esporas: pruebas del Acto II (ZoneD) |
| 20 | Sin errores nuevos y coste |

## 10. Capturas

`09_docs/review_captures/enemigos_acto2_articulados_2026-12-06/` contiene 48 PNG del Game View real y `tiempo_real/` (49 JPG).

| Tema | Capturas |
|---|---|
| Esporita | `esporita_reposo`, `_ataque`, `_dano`, `_muerte` |
| Medusa | `medusa_reposo`, `_contraida`, `_anticipacion`, `_ataque` |
| Guardián | `guardian_reposo`, `_defensa`, `_anticipacion`, `_ataque`, `_expuesto`, `_golpeado`, `_patrulla` |
| Rastreador | `rastreador_reposo`, `_caminando`, `_ataque` |
| Entidad | `entidad_reposo`, `_cargando`, `_contraccion`, `_apertura`, `_disparo`, `_recuperacion` |
| Hongo | `hongo_reposo`, `_movimiento`, `_anticipacion`, `_salto` |
| Raíz | `raiz_reposo`, `raiz_doblada_anticipacion`, `raiz_recta_extension`, `raiz_ataque`, `raiz_recuperacion`, `raiz_golpea_en_su_carril`, `raiz_marchita` |
| Grupo | `varios_en_pantalla`, `varios_en_pantalla_combate` |
| Tiempo real | `tiempo_real/rt_entidad_*`, `rt_guardian_*`, `rt_rastreador_*` |

## 11. Rendimiento (medido en el Editor, batchmode)

- **13 rigs del Acto II (164 piezas):** 0,178 ms por fotograma para todos juntos y 0 B de basura por fotograma.
- **4 raíces:** 0,031 ms y 0 B.
- **Sin trabajo fuera de cámara:** fuera de cámara no se anima ningún rig (la raíz conserva su última pose mientras su lógica sigue funcionando).
- **Materiales:** no se crean materiales nuevos; se reutiliza el material de sprite existente, con un `MaterialPropertyBlock` en la malla del tallo.
- **Varios en pantalla:** con las seis especies, un fotograma medio dura 7,7 ms en el Editor en batch. El peor fotograma (≈ 220 ms) coincide con las capturas síncronas de la prueba y no es representativo.

## 12. Pendiente y limitaciones

- **Partida humana:** falta juzgar el conjunto a velocidad real, con sonido y con mando. Las capturas y las pruebas no sustituyen esa revisión.
- **Silueta de la Medusa:** es grande (unas 2,6 u de ancho con cola), como la ilustración anterior. Su hitbox sigue siendo la del Parásito.
- **Textura del tallo de la Raíz:** está reflejada una vez para ganar longitud, y en el centro se ve un patrón simétrico de venas.
- **Escudo separado antiguo (`act2/leaf_shield`):** sigue en `Resources` como respaldo de la versión *warp*.

## 13. Commit

Commit local en `Feature_MasterPlan2D`, sin push. Incluye solo los archivos de este encargo: scripts, recursos `act2_rig`, perfiles, pruebas, herramienta, nota de la skill, informe, PROGRESO y capturas. Quedan fuera:

- la carpeta de entrada `09_docs/Enemies_Act2_Redesign/`;
- los cambios previos ajenos del usuario.
