# Enemigos del Acto III articulados (2026-12-06)

Los cinco enemigos regionales de Ciudad de Carne pasan de ilustración deformada (*warp*) a cuerpos articulados hechos con las piezas de Codex (`09_docs/Enemies_Act3_Redesign/Production_Assets`).

- **Qué no cambia:** cerebro, estadísticas, hitboxes, apariciones, recompensas y lógica de ataque, que siguen siendo los de `WaveEnemy2D`.
- **Qué cambia:** solo el cuerpo visible.
- **Punto de recuperación:** tag `recovery/pre-act3-enemy-rigs` (8a49321).
- **PNG originales de Codex:** no se modifican. Las correcciones se hacen sobre copias en `Resources/Enemies/act3_rig/`.
- **Arte anterior:** queda como respaldo automático.

## 1. PNG utilizados

Se usan 78 de los 80 PNG.

| Perfil | Enemigo | PNG usados | IA real (sin cambios) | En el mapa |
|---|---|---|---|---|
| `a3_fragment` | Fragmento Urbano | 16/16 | Fragmento (salto corto), 4 PV | 6 |
| `a3_patroller` | Patrullero Inmunológico | 16/16 | Centinela sin escudo de mano, 7 PV | 2 |
| `a3_blade` | Cuchilla de Tejido | 15/16 | Fragmento `agile`, 5 PV | 4 |
| `a3_nexus` | Nexo Infeccioso | 15/16 | Torreta `nexus` (ráfaga de 3, pulso, interrupción, contagio), 6 PV | 4 |
| `a3_automaton` | Autómata de Contención | 16/16 | Centinela `warden` (giro lento, guardia, embestida, pisotón con ondas), 12 PV | 2 |

**Excluidos:**

- **`Hoz_Derecha_Alternativa`:** la variante descartada de la hoz delantera. Codex indica que nunca debe montarse junto a la otra hoz.
- **`Tallo_Medio` del Nexo:** es un tubo acodado con dos bocas abiertas y un agujero lateral que rompía cualquier curva. Su hueso existe, pero se dibuja con la sección recta de `Tallo_Inferior` (ver §7).

**Instancias lejanas:** las extremidades del lado lejano reutilizan el mismo PNG como huesos propios (`"src"` en el JSON); no hay PNG duplicados:

- **Patrullero:** muslo, pierna, pie y garra.
- **Autómata:** brazo, antebrazo, mano, codera, muslo, pierna y pie, más dos rodilleras hechas con `Codo_Rodilla`.

## 2. Piezas (huesos) por rig

| Rig | Huesos | Texturas | Normales |
|---|---|---|---|
| Fragmento | 16 | 16 | 16/16 |
| Patrullero | 20 | 16 | 20/20 |
| Cuchilla | 15 | 15 | 15/15 |
| Nexo | 16 | 15 | 16/16 |
| Autómata | 25 | 16 | 25/25 |

**Generación.** Lo genera `.claude/skills/enemy-boss-animation/tools/prepare_act3_enemy_rigs.py`, que lee las tablas de Codex directamente de su `build_package.py`.

**Normales.** Se generaron con `make_normals.py`: relieve redondeado, orientación estándar del proyecto e iluminación URP 2D comprobada en las capturas.

## 3. Animaciones implementadas

Todas siguen el estado real del controlador; no hay una segunda IA.

**Fragmento Urbano.**

- **Reposo:** respiración, placas, cola con muelle y mandíbula.
- **Marcha:** cuatro patas plantadas mediante IK en grupos diagonales, con pasos en arco; el cuerpo baja con cada paso.
- **Ataque:** alerta, preparación agachado, salto (patas delanteras alcanzan y traseras se lanzan), aterrizaje y recuperación.
- **Daño y muerte:** se encoge con el golpe; al morir pierde el equilibrio, se vuelca y el ojo se cierra.

**Patrullero Inmunológico.**

- **Reposo:** guardia defensiva con respiración, coraza y labio en movimiento y órgano cian.
- **Marcha:** patrulla con dos patas plantadas y brazos en contrapunto.
- **Defensa:** la coraza frontal se cierra hacia delante y abajo, el labio sella y la cabeza se recoge; vibra al recibir el bloqueo.
- **Embestida:** preparación (cuerpo atrás, coraza comprimida, garra apoyada), embestida (torso y coraza al frente, garras empujan) y apertura posterior (coraza levantada, cuerpo blando a la vista).
- **Daño y muerte:** las placas vibran con el golpe; al morir la coraza resbala y el cuerpo se desploma.
- **Sin escudo de mano:** no se crea ninguno.

**Cuchilla de Tejido.**

- **Reposo:** agresivo, con las hoces a ángulos distintos y cada una con su propio ritmo y muelle de inercia.
- **Alerta:** las hoces se abren.
- **Ataque:** preparación (bases atrás, hojas alzadas, patas comprimidas) y salto con las dos hoces barriendo una tras otra, sin hitbox nueva.
- **Recuperación y daño:** las hoces pierden tensión.
- **Muerte:** las hoces caen sin desprenderse y el cuerpo se hunde entre las patas.

**Nexo Infeccioso.** Ver §8.

- **Reposo:** la vesícula pulsa, el tallo se mece por tramos y las membranas, zarcillos y conductos ondulan desfasados; el ojo explora.
- **Muerte:** la vesícula se apaga y se hunde, y el tallo colapsa tramo a tramo.

**Autómata de Contención.**

- **Reposo:** núcleo pulsante y respiración pesada.
- **Marcha:** pasos con peso; el cuerpo cae en cada paso y los brazos contrapesan.
- **Giro lento:** la cabeza gira antes que las placas.
- **Guardia:** hombreras y placa pectoral al frente, antebrazos alzados.
- **Embestida:** preparación (hombros encogidos, brazo armado) y embestida (torso y brazo lanzados).
- **Pisotón:** ver §8.
- **Recuperación vulnerable:** placas caídas, brazos colgando y cabeza baja.
- **Daño y muerte:** al morir las rodillas ceden y el cuerpo cae entero, con las placas pegadas.

**Daño (todas las especies):** el golpe aplica daño real y el cuerpo destella. Las especies ligeras pasan además a su estado `hurt`.

**Muertes:** el cuerpo se separa del enemigo, que desaparece como antes, y cae por su cuenta. Las recompensas y las condiciones de derrota no cambian.

## 4. Correcciones artísticas (en copias)

| Herramienta | Qué corrige |
|---|---|
| `CLOSE` | Bocas de tubo huecas cerradas clonando el propio tejido de la pieza con borde suave: patas, torso y cola del Fragmento; caderas y pies de la Cuchilla; antebrazo, mano, muslo, pierna y pie del Autómata, sus hombreras y los agujeros de hombro del torso |
| `TRIM` y `SRC_OVERRIDE` | Tallo del Nexo (§7) |
| `ATTACH` (mueve todo el subárbol) | Patas del Fragmento colgadas de sus encajes; rótulas del Patrullero encajadas en el extremo de cada segmento (la composición de Codex las dejaba sueltas); vesícula sobre el embudo del tallo; cola del Autómata en la cadera (Codex la dejaba junto al brazo) |
| `PIVOT` | Cuchilla y Autómata: pivote en la boca cerrada de cada segmento |
| `PARENT` | Garra lejana del Patrullero en su antebrazo lejano (colgaba del brazo delantero); zarcillos del Nexo en las membranas; herida en la vesícula |
| `FLIP` | La cola del Fragmento entra en el cuerpo (estaba al revés) |
| Rodilleras | `Codo_Rodilla` también en las rodillas del Autómata |
| Flexión de reposo | Con patas casi rectas el IK no tenía margen: el cuerpo se asienta un poco y los pies tienen recorrido para no patinar |

## 5. Patas del Fragmento

- **Bocas cerradas:** las ocho piezas de pata y los dos encajes del torso tenían bocas huecas. Se cierran clonando el tejido de la propia pieza.
- **Uniones:** cada muslo cuelga por su boca cerrada de un encaje del torso (las patas cercanas delante del cuerpo, las lejanas detrás). Cada pie cuelga del collar inferior de su muslo y se dibuja detrás de él, que cubre la unión.
- **Marcha:** cuatro patas con IK de dos huesos y pies plantados en el mundo. Deriva medida al caminar: 0,000 u (32 pasos).

## 6. Cadera de la Cuchilla

- **Por qué no se encadenan:** encadenar muslo, pierna y pie de punta a punta alargaba las patas hasta descomponer la figura.
- **Solución:** se conserva la colocación compacta y solapada de Codex. Cada segmento gira sobre su boca superior cerrada, que queda dentro del segmento de encima, así la cadera y las rodillas no se abren al doblarse.
- **Orden de dibujo:** las piernas se dibujan detrás de sus muslos y los pies detrás de sus piernas.
- **Ajuste del cierre:** un cierre que tomaba muestra de una zona transparente dejaba una mancha oscura; se eliminó.
- **Poses extremas:** comprobadas en el salto, la preparación y la muerte. Deriva de pies: 0,017–0,025 u.

## 7. Tallo del Nexo

- **El problema:** los tres tramos de Codex son tubos con bocas abiertas en ambos extremos (y el medio, acodado, con un agujero lateral).
- **Tramos inferior y medio:** usan la sección recta de `Tallo_Inferior` con las bocas recortadas y los extremos difuminados al 12 %. Se solapan un 60 % y se doblan por sus articulaciones, así que la curva se lee continua.
- **Tramo superior:** el embudo de Codex, sin su boca inferior, sostiene la vesícula. La vesícula cuelga ahora de ese embudo y arrastra consigo ojo, membranas, conductos y saco.
- **Zarcillos:** cuelgan del borde de las membranas.
- **Ángulos:** los giros por tramo son pequeños (de 1,5° a 4° en reposo; hasta 24° solo al morir).

## 8. Sincronía de los ataques

El rig lee el controlador mediante cuatro propiedades nuevas de solo lectura en `WaveEnemy2D`, que no modifican ninguna lógica: `NexusPulseTell`, `NexusShotsLeft`, `NextIsStomp` y `EngagedTarget`.

**Ráfaga del Nexo** (aviso de 0,8 s):

1. La vesícula se contrae.
2. El tallo se tensa y los conductos apuntan.
3. El ojo se orienta hacia el objetivo.
4. El saco de carga se llena y late cada vez más rápido.
5. La membrana de emisión se abre.
6. Tres liberaciones por el conducto frontal (patada del conducto y aleteo de la membrana), una por cada disparo real: cuando `NexusShotsLeft` baja. Las esporas reales salen de la boca del código, a la altura del conducto.
7. La vesícula se relaja y el cuerpo recupera la postura.

Medido: contracción 1,00, carga 1,00, apertura 1,00 y 3 esporas mostradas para 3 disparos.

**Pulso cercano** (aviso de 0,6 s): un gesto distinto. El tallo baja y se recoge, apéndices y conductos se pliegan y la vesícula se hincha. Al liberarse, membranas, zarcillos y conductos se abren radialmente junto al anillo de efecto existente.

**Interrupción.** En el fotograma en que el controlador incrementa `InterruptedBursts`:

- la carga y la apertura caen a 0;
- se abre `Herida_Interrupcion` en la vesícula;
- la vesícula se encoge, el tallo retrocede y el ojo se entrecierra.

Comprobado: carga por debajo de 0,05 tras el golpe y ningún disparo mostrado en el segundo siguiente.

**Pisotón del Autómata:**

1. En la preparación (`NextIsStomp`), el peso pasa a la pierna lejana.
2. La pierna cercana sube 0,76 u por IK hacia el centro.
3. En el instante en que la IA cuenta el pisotón (`Stomps`), el pie baja exactamente al origen real de las ondas: centro del cuerpo, línea de suelo del colisionador. Error medido: 0,000 u.
4. `Onda_Pisoton` acompaña a las ondas existentes durante 0,45 s.
5. Sigue la recuperación vulnerable.

**Sin cambios:** ondas, alcance, tiempos y daño.

**Embestidas y saltos:** suceden en el estado `attack` real. Las anticipaciones caben en el aviso real de cada especie y las recuperaciones siguen `recover` y `exposed`.

## 9. Scripts y recursos modificados

| Archivo | Cambio |
|---|---|
| `Scripts/Enemies/EnemyRig2D.cs` | Biblioteca `act3_rig`; `src` compartido; poses y muertes de las cinco especies; pies con tercer hueso nivelado; pisotón (`StompFoot`); las embestidas de los portadores de coraza no se tratan como salto; métricas para pruebas |
| `Scripts/Enemies/WaveEnemy2D.cs` | Solo cuatro propiedades de lectura (ninguna lógica cambia) |
| `Resources/Enemies/enemy_profiles.json` | `"rig"` en los cinco perfiles `a3_`; la deformación *warp* queda como respaldo |
| `Resources/Enemies/act3_rig/` (nuevo) | Piezas corregidas, normales y `enemy_rigs.json` |
| `.claude/skills/enemy-boss-animation/tools/prepare_act3_enemy_rigs.py` (nuevo) | Generador |
| `Editor/Tests/InnerAbyssEnemyRigAct3Tests.cs` (nuevo) | Pruebas de este encargo |
| `Editor/Tests/InnerAbyssAct3Tests.cs` | Acepta cuerpo articulado o *warp* |

**Sin cambios:** SFX, VFX, música, el Guardián del Umbral, el Parásito del Acto I, la aparición en C23 y la Aldea del Flujo.

## 10. Pruebas (Unity 6000.5.5f1, batchmode con gráficos)

**`InnerAbyssEnemyRigAct3Tests` (2/2 en verde).**

`Act3Enemies_ArticulatedRigs` cubre:

- **Censo:**
  - 18 enemigos regionales colocados (6 Fragmentos, 2 Patrulleros, 4 Cuchillas, 4 Nexos, 2 Autómatas), cada uno con su rig, sus piezas y sus normales;
  - IA y variante intactas;
  - hitboxes iguales que antes, incluidas las de Nexo (1,1 × 2,3) y Autómata (1,2 × 2,1);
  - barras de vida, sin *warp* compitiendo ni escudo de mano;
  - los 3 Parásitos reutilizados conservan su rig del Acto I.
- **Por especie:**
  - Fragmento: camina (32 pasos, pies sin deriva), se agacha, salta y aterriza.
  - Patrullero: la coraza se cierra en la defensa, se adelanta en la embestida y se abre tras ella.
  - Cuchilla: las dos hoces se mueven por separado.
  - Nexo: respira y se mece en reposo; ráfaga de tres esporas sincronizada; interrupción con la carga cancelada; pulso cercano.
  - Autómata: guardia, embestida y pisotón con el pie en el origen de las ondas; recuperación.
  - Todas: daño real con destello y muerte.

`Act3Enemies_RealTimeAndCost` cubre:

- secuencias a velocidad real del Nexo, el Autómata (hasta su pisotón), el Fragmento y la Cuchilla;
- las cinco especies juntas en pantalla;
- coste y memoria.

**Regresión (misma sesión):**

- **En verde, 18 de 19:**
  - las ocho pruebas del Acto III: puertas C01–C06, distritos, laboratorios, Umbral y Guardián, Silencio, Guardián del Umbral articulado, *polish* (incluidos el Nexo y el Autómata originales: interrupción, contagio, pisotón y ondas) y revisión de todas las salas;
  - enemigos de los Actos I y II articulados;
  - comportamiento de enemigos y Parásito articulado;
  - efectos (2);
  - rendimiento.
- **El fallo restante:** la medida del balanceo de tentáculos del Parásito del Acto I (prueba de la tarea anterior) contaba 40 fotogramas y dependía del framerate. Pasó a una ventana de 1,2 s y la prueba pasa.
- **Consola:** ningún error nuevo; solo el aviso de licencia del entorno.

**Correspondencia con las comprobaciones 1–21 del encargo:**

| Comprobaciones | Dónde se cubren |
|---|---|
| 1–4 | Censo, piezas, proporciones (capturas) |
| 5–12 | Una sección por especie |
| 13–17 | Hitboxes, daño, muerte, barras y apariciones |
| 18 | Parásitos reutilizados |
| 19 | `Act3_ThresholdGuardian_ArticulatedRig` y `Act3_Threshold_C18toC21_Guardian` |
| 20 | Consola |
| 21 | Coste y fotogramas |

## 11. Capturas reales

`09_docs/review_captures/enemigos_acto3_articulados_2026-12-06/` contiene 35 PNG del Game View de Unity y `tiempo_real/` (107 JPG, un fotograma cada 0,1 s).

| Tema | Capturas |
|---|---|
| Fragmento | `fragmento_reposo`, `_caminando`, `_preparando_salto`, `_saltando`, `_dano`, `_muerte` |
| Patrullero | `patrullero_reposo`, `_defendiendo`, `_preparando_embestida`, `_embistiendo`, `_expuesto`, `_dano`, `_muerte` |
| Cuchilla | `cuchilla_hoces_desplegadas`, `_preparando`, `_atacando`, `_dano`, `_muerte` |
| Nexo | `nexo_reposo`, `_cargando`, `_disparando`, `_interrumpido`, `_pulso_acumulando`, `_pulso_liberando`, `_dano`, `_muerte` |
| Autómata | `automata_reposo`, `_defendiendo`, `_preparando_pisoton`, `_pisoteando` (con las ondas reales bajo el pie), `_recuperandose`, `_dano`, `_muerte` |
| Grupo | `varios_en_pantalla`, `varios_en_pantalla_combate` |
| Tiempo real | `tiempo_real/rt_nexo_*` (ráfaga), `rt_automata_*` (embestida y pisotón), `rt_fragmento_*`, `rt_cuchilla_*` |

## 12. Rendimiento (Editor, batchmode)

- **20 rigs del Acto III (341 piezas):** 0,416 ms por fotograma para todos juntos y 0 B de basura por fotograma.
- **Fuera de cámara:** no se anima ningún rig.
- **Texturas:** se comparten entre instancias de la misma especie y entre extremidades cercanas y lejanas.
- **Materiales:** no se crean materiales nuevos.
- **Varios en pantalla:** con las cinco especies, un fotograma medio dura unos 8,8 ms en el Editor en batch. Los picos coinciden con las capturas síncronas.

## 13. Pendiente y limitaciones

- **Partida humana:** falta juzgar el conjunto a velocidad real, con sonido y con mando.
- **Pintura definitiva:** Codex declaró su paquete como «rig de prueba condicionado». Las bocas se cierran clonando tejido, no con pintura nueva. A distancia de juego se leen cerradas, pero un repintado artístico de las uniones daría el acabado final.
- **Textura del tallo del Nexo:** conserva las vetas naranjas y verdes del arte de Codex, más saturadas que la vesícula.
- **Postura del Autómata:** la flexión de reposo lo deja algo agachado (pesado). La pierna que pisotea se lee mejor a velocidad real que en una captura fija.
- **Efectos provisionales:** `Herida_Interrupcion` y `Onda_Pisoton` son los de Codex; ambos acompañan a los efectos existentes del proyecto y no los sustituyen.
- **Fuera de este encargo**, como se pidió: la aparición de enemigos en C23 y el regreso a la Aldea del Flujo.

## 14. Commit

Commit local en `Feature_MasterPlan2D`, sin push. Incluye solo los archivos de este encargo; queda fuera la carpeta de entrada `09_docs/Enemies_Act3_Redesign/`.
