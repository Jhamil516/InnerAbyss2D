# Madre de las Esporas — rig articulado (2026-12-04)

**Estado:** implementado y probado en Unity (batchmode, EditMode + Play Mode simulado). **Pendiente:** revisión humana en Game View a velocidad normal y escucha del audio.
**Fuente:** `09_docs/Boss_Act2_Redesign/Production_Assets/` (48 PNG de Codex; no modificados).
**Recuperación:** tag `recovery/pre-mother-rig` (8ab9fff), antes de cualquier cambio.

## 1. PNG importados

- **47 texturas derivadas** en `Assets/_InnerAbyss2D/Resources/Npcs/Village/act2/boss_v2/` (7,9 MB frente a unos 50 MB de los originales) y `mother_rig.json`.
- Las genera `.claude/skills/enemy-boss-animation/tools/prepare_mother_v2.py`, que es reproducible.
- **Proceso por pieza:**
  - recorte de márgenes vacíos;
  - remuestreo a ~160 px por unidad, el tamaño al que se ve en juego (sin parpadeo al reducir y con un repositorio más ligero);
  - alfa real conservado.
- **Usadas:**
  - las 8 expresiones;
  - los 6 pétalos y sus 6 variantes marchitas;
  - 3 segmentos de raíz y sus 3 variantes infectadas;
  - 3 segmentos de tentáculo;
  - la base y la base infectada;
  - torso, masa posterior, corona, núcleo y núcleo infectado;
  - el brillo del núcleo;
  - los 4 estados de nódulo y la grieta de nódulo;
  - el desgarro de pétalo;
  - los restos de pétalo y el impacto de nódulo.
- **No usadas:**
  - `Venas_Infeccion_Experimental.png`: Codex lo marca como no aprobado (mancha verde amplia);
  - `Espora_Proyectil.png` y `Nube_Toxica.png`: los proyectiles y la nube actuales conservan su arte, sus hitboxes y su legibilidad. Están preparados como `fx_espora_proyectil` y `fx_nube_toxica` para una sustitución posterior revisada en Game View.

## 2. Piezas y 3. jerarquía final

```text
Madre de las Esporas (SporeMotherBoss2D + MotherRig2D, SortingGroup orden 2: siempre detrás de los protagonistas, 3–5)
├─ Roots (suelo)
│  ├─ base (+ base_infected encima, mismo transform)
│  ├─ root_l / root_r            → proximal → intermedia → punta (cada una hija de la anterior; + variante infectada)
│  ├─ tentacle_ul / ur / ll / lr → proximal → intermedia → punta
│  └─ Nodule 2 (inferior; collider r 0,72 en (0, 0,95), sin cambios)
└─ Upper body (0, 4,3)
   ├─ posterior
   ├─ petal 0–5 (sup. izq/der, lat. izq/der, inf. izq/der; + marchito; los laterales con desgarro)
   ├─ torso · core (+ infectado) · core_glow
   ├─ crown
   ├─ Face (8 expresiones en el mismo ancla)
   └─ Nodule 0 / Nodule 1 (laterales, colliders en (±1,75, −0,55), sin cambios)
```

- **Total:** 52 piezas.
- **Origen de la colocación:** la composición de Codex (`assemble_previews.py`) a 124 px/u, anclada de modo que los nódulos laterales caen exactamente en sus hitboxes actuales.
- **Pivotes:**
  - pétalos: punta real del tallo, medida en el alfa;
  - segmentos: entrada del tubo;
  - corona y torso: su base;
  - rostro: el cuello;
  - nódulos: su centro.
- **Verificación:** visor en Python con la misma matemática y capturas reales de Unity.

## 4. Animaciones (todas procedurales en `MotherRig2D.Tick`, sobre el estado real del combate)

- **Reposo:**
  - respiración lenta del cuerpo superior (escala y altura) y de la masa posterior, con retraso;
  - cada pétalo con su propia fase, ritmo y amplitud;
  - raíces y tentáculos con una onda de la base a la punta: la punta oscila más y más tarde;
  - latido bioluminiscente del núcleo sincronizado con la luz y el halo;
  - el rostro sigue al protagonista con una inclinación discreta.
- **Lluvia de esporas y ráfaga:** la corona se alza y se hincha y los pétalos superiores se abren. En la ráfaga, la corona retrocede con cada disparo; las esporas salen de `CrownPoint`, que es la corona nueva.
- **Raíces:**
  - aviso: las cadenas del lado del protagonista se contraen (de la base a la punta), la base se aplasta y el suelo tiembla;
  - golpe: latigazo hacia ese lado.
- **Barrido de pétalos:**
  - aviso: los pétalos del lado elegido se alzan uno tras otro (lateral, inferior y superior) y el cuerpo se inclina;
  - golpe: barren hacia fuera y abajo y vuelven;
  - fase II: el segundo lado barre a los 0,6 s, como en la lógica existente.
- **Nube tóxica (fase II):** la corona se comprime y expulsa, y el núcleo se intensifica.
- **Ventana vulnerable:** los pétalos se abren, el cuerpo baja y el rostro muestra agotamiento.
- **Dolor:** al golpear un nódulo, el rostro hace la mueca de dolor, el cuerpo se encoge hacia el lado contrario y los pétalos de ese lado tiemblan.
- **Rostro:** Neutral, Preparación (aviso), Ataque (activo), Dolor (golpe o inicio de la transformación), Agotamiento (ventana o derrota), Furia/Infección (fase II), Derrota. Cada cambio es un fundido de 0,14 s sobre la expresión anterior, sin salto.
- **Hitboxes y tiempos de los ataques:** sin cambios. Los peligros, marcas y daño son los de `SporeMotherBoss2D`.

## 5. Nódulos

- **Cuatro estados**, con el arte de Codex en el mismo lienzo y registro:
  - cerrado;
  - abierto (en la ventana);
  - dañado (abierto y con menos de 7 PV);
  - destruido.
- **Transiciones:** cada cambio es un fundido de 0,16 s y abrirse o recibir un golpe provoca un pequeño "pop".
- **Daño persistente:** un capullo cerrado que ya recibió golpes muestra la grieta.
- **Destruido es para siempre:** no se reabre en fase II. Solo vuelve a cerrado al reiniciarse el combate (respawn), igual que su vida.
- **Sin cambios:** posición, collider, 7 PV y lógica.

## 6. Transición a fase II (`PhaseShift`, los 2,6 s existentes, mismo rig)

| Momento | Qué pasa |
|---|---|
| 0–0,25 s | Se detiene; la expresión es de dolor |
| 0,2–1,2 s | El cuerpo se contrae y los pétalos tiemblan |
| 0,55 s | Aparecen los desgarros (sonido de membrana) |
| 0,8 s | Las raíces se retuercen, con chispas verdes (crujido de raíces) |
| 0,9–1,8 s | El núcleo pasa a infectado; luz y halo viran de cian a verde |
| 1,05–1,6 s | La base pasa a infectada |
| 0,95–1,8 s | Las raíces pasan a infectadas, de la base a la punta |
| 1,15 / 1,4 / 1,65 s | Los pétalos se marchitan de fuera hacia dentro: laterales, superiores, inferiores. Respiración nueva (`boss.mother.gasp`) y caen restos |
| 2,25 s | Gruñido; recupera el movimiento con una postura más baja, tensa e inclinada hacia el protagonista |

Rostro, cuerpo y nódulos no cambian de sitio. Las piezas son las mismas 52, verificado en el test.

## 7. Fase II

- Respiración irregular con dos frecuencias.
- Pétalos más bruscos (ruido añadido).
- Raíces más amplias y rápidas.
- Núcleo inestable (parpadeo).
- Rostro de furia con destellos de infección cada 4–7 s.
- Chispas verdes moderadas.
- Los avisos de ataque son los mismos.

## 8. Derrota (`Dying`, los 3,4 s existentes)

1. Agotamiento.
2. Los pétalos pierden fuerza uno a uno y caen.
3. Restos de pétalo.
4. Las raíces y tentáculos se recogen.
5. El núcleo se apaga.
6. El cuerpo se hunde en el tocón y el rostro pasa a derrota.
7. Esporas cian y rosa.
8. En fase II, el verde se retira del tejido marchito; no hay curación.
9. Brote final (el existente).

Se conservan intactos la apertura hacia D04, la despedida, el guardado y la decisión D1.

## 9. Correcciones artísticas (localizadas, sin cambiar la identidad)

- **Bocas de tubo abiertas en las uniones** (el problema principal según Codex): el final de cada segmento se desvanece en su último 14 % sobre el segmento siguiente, dibujado justo debajo, y la entrada de cada segmento se suaviza un 8–10 % bajo el anterior. Resultado: tubo continuo sin anillos ni huecos, comprobado también con 14° por articulación.
- **Base hundida en el suelo:** la base se disuelve entre −0,15 y −0,85 u bajo el suelo, de modo que las raíces entran en la tierra en lugar de pintarse sobre la roca.
- **Luz propia:** la luz rosa propia del jefe se bajó de 0,55 a 0,28 porque quemaba el tejido bajo la luz roja del trono.

## 10. Archivos

- **Nuevos:**
  - `Scripts/Boss/MotherRig2D.cs` (rig, animación y `MotherFlash2D`);
  - `Resources/Npcs/Village/act2/boss_v2/*` (47 texturas y el JSON);
  - `Resources/Audio/Sfx/Enhancements/Spore_Mother/breath.ogg` (CC0, de `09_docs/Visual_Audio_Enhancements`);
  - `prepare_mother_v2.py`.
- **Modificados:**
  - `Scripts/Boss/SporeMotherBoss2D.cs`:
    - construye el rig si existe el arte; si no, el recorte antiguo sigue como respaldo y para comparar;
    - nódulos de cuatro estados;
    - avisa al rig de golpes y reinicios;
    - expone el tiempo de estado al rig.
  - `Resources/Audio/Sfx/sfx_bank.json`: nueva cue `boss.mother.gasp`.
  - `Editor/Tests/InnerAbyssAct2ZoneDTests.cs`: test nuevo y capturas.
- **Sin prefab:** la Madre siempre se construyó en código, así que no se tocó ningún prefab ni escena. El arte antiguo `Resources/Npcs/Village/act2/boss/` sigue intacto.

## 11. Pruebas

Unity 6000.5.5f1, batchmode, **5/5 en verde**:

- `Act2_SporeMother_ArticulatedRig` (nuevo):
  - el rig se construye: 52 piezas y 6 cadenas;
  - en reposo, los pétalos no giran igual entre sí;
  - las puntas de los tentáculos oscilan ≥1,4 veces más que su base;
  - rostro: Neutral, Preparación (aviso), Ataque, Dolor (golpe);
  - las raíces del lado del jugador se contraen en el aviso;
  - nódulos: abierto (1), dañado (2), destruido (3), y siguen destruidos al cerrarse la ventana y en fase II;
  - transformación: mezcla parcial a mitad y completa al final, el mismo rig, las mismas piezas, el rostro en su sitio (≤0,45 u) y los nódulos en sus anclajes;
  - rostro de fase II: Furia o Infección;
  - coste: 0,014 ms por fotograma;
  - derrota: Agotamiento, luego Derrota, núcleo apagado, brote, y `act2.boss_defeated` guardado.
- `Act2_ZoneD_SporeMotherAndChoice` (el combate completo con el rig nuevo):
  - los ataques dañan;
  - los nódulos solo reciben daño abiertos, con un corte de espada real y con el Corte purificador de Kael;
  - fase II al 50 %;
  - la nube se disipa;
  - derrota, brote y puerta a D04 abierta;
  - D1 Regenerar y fin del Acto II.
- `Bugfix_DoorsBoundsDeathAndBossAim`, `Act2_ZoneA_BreathingForest` y `Act2_Bestiary_RootsAndMusic`.

Sin errores nuevos en consola (el runner falla ante cualquier error o excepción registrada). No se lanzó la suite completa de 68 pruebas.

## 12. Capturas de Game View

Están en `09_docs/review_captures/madre_v2_2026-12-04/`, renderizadas por la cámara del juego en Unity, sin HUD:

- reposo de fase I y primer plano del rostro;
- aviso y golpe de raíces;
- nódulo abierto, dañado y destruido;
- inicio y mitad de la transformación;
- reposo de fase II y barrido de fase II;
- derrota (debilitamiento y colapso) y brote.

## 13. Pendiente y diferencias con el concepto

- **Revisión humana en Game View** a velocidad real: suavidad de las animaciones, lectura del barrido de fase II y escucha del nuevo jadeo.
- **Proporciones:** iguales que en la composición de Codex. Torso más estrecho y cuello más marcado que en los conceptos `Madre_Fase1/2_Concepto.png`, como ya señalaba `Quality_Report.md`. Se respetaron los hitboxes en lugar de agrandar el cuerpo.
- **Uniones:** las de raíces y tentáculos se resolvieron con fundidos. Un artista podría pintar tapas de articulación para curvas extremas. Con los ángulos usados no se ven huecos en las capturas.
- **Rostro en fase II:** conserva el rosado del arte de Codex (no existe una variante marchita del rostro).
- **Arte sin integrar:** el proyectil y la nube nuevos (por legibilidad de combate) y las venas experimentales (no aprobadas).
- **Brote:** sigue siendo `flora_leaf.png`. Codex no pintó un brote nuevo.
