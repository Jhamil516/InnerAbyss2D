# Enemigos comunes del Acto I articulados (2026-12-06)

**Estado:** implementado y probado en Unity (batchmode con Play Mode y capturas de la cámara del juego).
**Pendiente:** revisión humana en Game View a velocidad real.
**Fuente:** `09_docs/Enemies_Act1_Redesign/Production_Assets/` de Codex. Los 60 PNG no se modificaron.
**Recuperación:** tag `recovery/pre-act1-enemy-rigs` (9e6b00f).

## 1. PNG utilizados

Se usan los **60**: 12 por especie, todos montados en su rig. No se usaron como piezas las composiciones ni las hojas de origen.

Las copias están en `Resources/Enemies/act1_rig/<especie>/`, con mapa normal, y las genera `.claude/skills/enemy-boss-animation/tools/prepare_act1_enemy_rigs.py`:
- **Montaje:** reconstruye exactamente el de Codex: cada pieza encajada en su caja, centrada y con su pivote.
- **Resolución:** reescala a 230 px por unidad.
- **Correcciones de unión** (apartado 4).

El `__pycache__` que Codex no pudo borrar se eliminó: estaba fuera de `Assets`, así que nunca entró en Unity, y no está en el commit.

## 2. Piezas por rig

Cada especie tiene 12 piezas, siempre con alguna capa condicional:

| Especie | Jerarquía | Capas condicionales |
|---|---|---|
| Fragmento | Torso → cuello, cabeza → mandíbula, dos patas de dos segmentos, aletas, cola | Armadura (variante blindada); aletas ágiles, que sustituyen a las dorsales |
| Macrófago | Torso → cuello → cráneo → mandíbula y ojo, dos patas de dos segmentos, placa dorsal, apéndice | Membrana de alerta |
| Inmunológico | Torso → cabeza, núcleo, placa; brazo del escudo de tres segmentos (hombro → antebrazo → escudo), brazo lejano, dos piernas | — |
| Entidad de Esporas | Base → raíces, tallo → corona izquierda y derecha, dos pétalos y bulbo | Bulbo cargado con núcleo; semilla de disparo |
| Parásito | Cuerpo → cresta, ojo, membrana ventral, cuatro aletas, dos tentáculos, puntas de cola | Membrana de picado, que sustituye a una aleta |

## 3. Animación

- **Componente único:** `EnemyRig2D` sirve a las cinco especies y lee la jerarquía de `enemy_rigs.json`.
- **Integración:** `EnemyAnimator2D` lo construye en lugar de la ilustración deformada cuando el perfil declara `"rig"`. Solo los cinco perfiles del Acto I lo declaran. La deformación anterior nunca se aplica a la vez y queda como respaldo si falta el arte.
- **Origen de los datos:** el rig solo **lee** `WaveEnemy2D`: estado de la IA, aviso, velocidad, variante y `NextAttackIn`, una propiedad de solo lectura nueva. No mueve el cuerpo, no decide ataques y no toca colliders ni estadísticas.
- **Capas de animación:** cada pieza combina una postura que se suaviza hacia su objetivo (estados) con una oscilación encima (respiración, paso, aleteo).
- **Paso sin patinar:** la fase de la marcha avanza con la distancia recorrida, así que las patas no se deslizan.
- **Muerte:** el cuerpo se separa del enemigo, que se destruye a los 0,9 s como antes, y se marchita por su cuenta en 1,5–2,1 s:
  - pérdida de tensión y colapso;
  - color apagado;
  - fundido final.
- **Estados cubiertos:** reposo, patrulla, alerta, anticipación, ataque, recuperación, daño, bloqueo, giro, apertura del Inmunológico y muerte.

## 4. Uniones

Las piezas de Codex traen **discos de corte planos** en los extremos. En las copias se borran con borde suave, de modo que en cada unión la pieza vecina cubre la silueta:
- en el Macrófago, por detección automática (verificada pieza a pieza);
- en Fragmento, Inmunológico y Esporas, con un borrado de centro y radio colocados a mano.

**Otros ajustes:**
- El apéndice del Macrófago estaba montado al revés (el extremo cortado hacia fuera) y se refleja.
- El tallo de las Esporas queda detrás de la base y solapa con ella.
- Un test comprueba que ninguna pieza visible se separa de su padre en todas las especies colocadas.

## 5. Entidad de Esporas

- **Anclaje:** la base queda fija. Respira, con raíces y pétalos ondulando cada uno a su ritmo.
- **Carga previa:** con el jugador detectado, el bulbo se llena a medida que se acerca el siguiente disparo (`NextAttackIn`).
- **Carga del disparo (los 0,4 s reales de la IA):**
  1. el tallo se contrae;
  2. aparece el bulbo cargado con su núcleo brillante;
  3. la corona se abre **sobre sus propias bisagras** y los pétalos se separan;
  4. los zarcillos se tensan.
- **Disparo:** la semilla de Codex sale del bulbo y viaja hasta el **punto exacto** donde `Shoot()` crea la espora (0,45 u hacia delante, 1,25 u de altura). El origen lógico no se movió.
- **Recuperación:** el bulbo se apaga y la corona se cierra.
- **Muerte:** el tallo se dobla, la corona cae, el bulbo se oscurece y los zarcillos se recogen.

## 6. Fragmento y Macrófago

| | Fragmento | Macrófago |
|---|---|---|
| Altura | 1,05 u | 1,45 u |
| Silueta | Baja, larga y ligera | Maciza, de fauces grandes |
| Paso | Rápido, amplitud 22° | Pesado, amplitud 16°, postura baja |
| Anticipación | Agazapado sobre las patas traseras | Frena, hunde los hombros, despliega la membrana de alerta y abre las fauces |
| Ataque | Salto con mandíbula abierta | Embestida con la cabeza dirigida al objetivo |
| Recuperación | Aterriza sobre las patas delanteras | Masa vencida |

**Variantes del Fragmento** (misma silueta, escala solo visual; el collider no cambia):
- **Blindada:** placa de armadura, tono más oscuro y un 5 % más grande.
- **Ágil:** aletas finas, tono claro y un 6 % más pequeña.

## 7. Escudo del Inmunológico

- **Sujeción:** el escudo es hijo de la mano (`Brazo_Delantero_Antebrazo`). Se desplazó para que su dorso cubra la mano, así que se ve sostenido y no flotando, y se mantiene casi vertical aunque gire el brazo.
- **Poses:**
  - defensa: escudo delante del cuerpo;
  - preparación: escudo recogido y hombro cargado;
  - golpe: escudo y hombro lanzados;
  - apertura (cuando `ShieldLowered`): escudo caído e inclinado, con el pecho al descubierto;
  - daño: escudo desviado.

## 8. Tentáculos del Parásito

- **Simulación anterior:** el perfil `parasite` del Acto I ya no usaba la simulación de cuerdas (`ParasiteTentacles2D`); la conservan los perfiles `parasite_jelly` y similares. El test de articulación sigue en verde.
- **Tentáculos nuevos:** los dos PNG funcionan como **muelles amortiguados** que arrastran la inercia del cuerpo, con un balanceo propio.
- **Sin duplicados:** nunca se muestran las dos versiones a la vez (el test lo comprueba).
- **Picado:** el cuerpo se orienta hacia la trayectoria, las aletas se pliegan y la membrana de picado sustituye a la aleta delantera.

## 9. Scripts y recursos

- **Nuevo `Scripts/Enemies/EnemyRig2D.cs`.**
- **`EnemyAnimator2D.cs`:** construye y conduce el rig (`Rig`); conserva la deformación como respaldo; el brillo de aviso es más pequeño y tenue.
- **`WaveEnemy2D.cs`:** solo la propiedad de solo lectura `NextAttackIn`.
- **`Resources/Enemies/enemy_profiles.json`:** clave `"rig"` en `fragment`, `macrophage`, `immune`, `spore` y `parasite`.
- **`Resources/Enemies/act1_rig/`:** 60 piezas, sus mapas normales y `enemy_rigs.json`.
- **Tests:**
  - nuevo `InnerAbyssEnemyRigTests`;
  - `InnerAbyssEnemyBehaviourTests` acepta piezas con mapa normal además de la malla deformada;
  - `InnerAbyssFxTests` cuenta el sonido de la Madre añadido el 04/12.

## 10. Pruebas (Unity 6000.5.5f1, batchmode)

**`InnerAbyssEnemyRigTests` (3 tests, comprobaciones 1–20):**
- Los 15 enemigos del Acto I colocados están articulados, con 12 piezas y mapas normales, hitboxes y barras de vida intactas.
- Los 2 Fragmentos de `CeroHasSisterSword` esperan al flag y aparecen articulados.
- Estados reales de la IA:
  - Fragmento: detecta, persigue, prepara, salta y se recupera; daño, muerte y variantes.
  - Macrófago: prepara con la membrana y embiste.
  - Inmunológico: defensa, preparación, golpe y apertura.
  - Esporas: carga 1,00, apertura 1,00, disparo, semilla y cierre.
  - Parásito: patrulla, prepara y pica con su membrana.
- Uniones cerradas, combate múltiple y coste.
- Secuencias a velocidad real.

**Regresión:** 31 tests de 13 clases, cubriendo:
- Acto I (humo e integración);
- comportamiento y articulación de enemigos;
- jefes, incluido el **Centinela Carmesí** con su combate completo;
- arreglos de playtest, compañero, rendimiento y entrega;
- bestiario del Acto II, efectos y correcciones.

En la primera pasada 29/31. Los dos fallos no venían de este trabajo:
- **Variedad de ataques de la Madre de las Esporas:** es aleatoria y pasó al repetirla.
- **Recuento de sonidos:** el test no contaba el `breath.ogg` que añadí el 04/12; ya está corregido. Al repetir los tests de efectos, otro test de esa clase falló una vez de forma intermitente y luego pasó dos veces seguidas.

**Consola:** sin errores (el marco de tests falla ante cualquier error registrado).

## 11. Capturas

`09_docs/review_captures/enemigos_acto1_articulados_2026-12-06/` reúne capturas de la cámara del juego:
- **Fragmento:** reposo, anticipación, salto, daño y muerte; variantes ágil y blindada.
- **Macrófago:** anticipación y embestida.
- **Inmunológico:** defensa, preparación, golpe y apertura.
- **Entidad de Esporas:** cerrada, cargando, abriéndose, disparando, recuperándose y muriendo.
- **Parásito:** patrulla y picado.
- **Combate múltiple:** dos capturas en los Conductos.
- **Velocidad real:** `tiempo_real/` (53 fotogramas cada 0,1 s) y la hoja `secuencias_tiempo_real.png`.

## 12. Rendimiento

| Medida | Valor |
|---|---|
| Rigs | 26 (Acto I y fragmentos de otros actos con el mismo perfil) |
| Piezas | 312 |
| Coste de todos los rigs | 0,26–0,28 ms por fotograma |
| Texturas | unos 2,1 MB en disco, incluidos los mapas normales |

- **Cámara:** fuera de cámara (margen de 8 u) no se calcula ninguna pose.
- **Sin asignaciones por fotograma:** las piezas y los sprites se comparten.

## 13. Problemas pendientes

- **Fallo de jugabilidad previo, corregido el mismo día con autorización del usuario.** `WaveEnemy2D.Shoot` creaba la espora solapada con la cápsula de la propia Entidad de Esporas, y `EnemyProjectile2D` se destruía al tocar ese collider `Hostile`: ningún disparo de espora llegaba a viajar.
  - **Corrección:** el proyectil ignora los colliders de quien lo dispara (`Physics2D.IgnoreCollision`). Daño, velocidad, cadencia, origen y el resto de colisiones no cambian.
  - **Afecta también** a las esporas de otros actos que usan el mismo `Shoot`: el Nexo del Acto III y los perfiles `a2_burst` y `a4_sprout`.
  - **Verificación:**
    - `InnerAbyssEnemyRigTests` comprueba que la espora sale y vuela (2,33 u, hasta alcanzar a Cero);
    - regresión de enemigos, Actos I–IV (incluidas las esporas de los Actos II–IV), compañero y rendimiento: 37/38. El único fallo era la medición de mi propio test, que miraba la espora durante solo 0,2 s; se corrigió y pasa 3/3.
  - **Captura:** `spore_disparo_en_vuelo.png`.
  - **Pendiente:** juzgar la dificultad en una partida humana, ahora que las esporas sí golpean.
- **Arte de Codex, pendiente de revisión humana:**
  - superficies ocultas sin pintar, por lo que los ángulos se limitaron;
  - halos menores en algunos bordes;
  - la variedad de color de los Fragmentos.
- **Inmunológico:** la apertura se lee, pero el escudo sigue cubriendo las piernas.
