# INNER ABYSS — Acto IV: ruta definitiva de Kael «El ciclo continúa» — informe (2026-11-26)

**Encargo:** «RUTA DEFINITIVA DE KAEL: EL CICLO CONTINÚA», más dos peticiones del usuario:
- usar todo el material de `09_docs/final kael_` (17 láminas);
- «la plataforma para subir y bajar no aparece» en la huida de Cero.

Rama `Feature_MasterPlan2D`. El punto de recuperación previo es la etiqueta `recovery/pre-kael-route-v2`. El commit es el de este informe.

> **Estado:** implementado y verificado con tests automáticos y capturas del motor. No se declara calidad final: falta la revisión jugable y visual humana (ver §9).

## 1. Resumen de cambios
- **Huida de Cero, tramo E1 (arreglo).** Entre el final de D (y 61) y el pie de la arteria (y 55) había un foso de 11 u sin salida (x 1158–1166). Quien caía allí ya no llegaba al ascensor y el derrumbe lo alcanzaba, que es lo que muestra la captura del usuario.
  - El foso pasa a ser un escalón de 2,6 u.
  - El ascensor espera 2,6 s abajo.
  - Siete repisas en zigzag (≤ 4,4 u) permiten subir aunque el ascensor esté arriba.
- **Huida de Kael, nueva.** Seis tramos A–F conectados, en 12 secciones de derrumbe encadenadas y ~900 u de recorrido; la anterior medía 50 u. Combina ascensos, descensos, cambios de dirección y una ruta alta y otra baja. Las habilidades defensivas son obligatorias y los poderes tienen siempre energía a mano.
- **La inyección.** Nuevas pérdidas de control:
  - energía cian que recorre el cuerpo hasta la espada;
  - la espada que tiembla;
  - los ojos que cambian;
  - una pose impuesta (resistir el brazo, rigidez o la mano en el pecho);
  - la recuperación del control y la recaída.
- **Animaciones nuevas en el rig de Kael (11):** `clutch_chest`, `kneel_pain`, `resist_arm`, `rigid`, `rise_slow`, `heavy_breath`, `sword_plant`, `discharge_prepare`, `discharge`, `reach_down` y `hand_suspended`.
- **Escena antes del duelo (IV-K07).** Cubre los nueve momentos del encargo, con láminas y primeros planos. Los diálogos del guion no cambian.
- **Duelo.** Cero tiene un nuevo ataque en fase II, `SkyDash`: triple salto visible, marca fijada en el suelo, picado en diagonal y aterrizaje abierto al castigo.
- **Final de Kael en ocho escenas (K1–K8).** Se puede omitir sin romper la partida; guarda y desbloquea el final, y «Revive la decisión» sigue intacto.
- **Selector temporal «PROBAR UN ACTO».** Añade «Huida de Cero» y «Huida de Kael».

## 2. Archivos y escenas modificados
- **Escena:** `SC_Act1_Prototype` (sin cambios en el `.unity`). Los datos están en `Resources/Levels/SC_Act1_Prototype.json`. Orden de los scripts de datos: … → `author_act4_kael.py` → `author_act4_duel.py` → `author_act4_escape.py` → `author_act4_kael_escape.py`, que va siempre el último.
- **Código nuevo:** `Scripts/Level/KaelEscapeHazards2D.cs`, con `SpitPod2D`, `SpitShot2D` y `CollapseWave2D`.
- **Código modificado:**
  - `KaelInjection2D.cs`: `Seize`, `Regain`, `ChestPulse`, `Resume`, ojos y temblor de la espada.
  - `CinematicScript2D.cs`: direcciones `#shot`, `#seize`, `#regain` y `#pulse`.
  - `CollapseChase2D.cs`: la intro puede ser una escena, con `#reveal`.
  - `LevelLayout2D.cs`: entradas `spit_pod` y `collapse_wave`.
  - `WorldMechanisms2D.cs`: columnas `ride` que esperan al jinete.
  - `CollapseChase2D.cs` (rendimiento): `Find`/`InGroup` usan un registro de secciones activas en lugar de `FindObjectsByType`. Cada vaina, onda y caída de rocas pregunta en cada frame si su sección está en marcha. Con las ~45 de las dos huidas, eso eran ~45 búsquedas por toda la escena en cada frame, en cualquier parte del juego. Los frames se ralentizaban en todos los actos, y Cero se quedaba parado en tests sensibles al tiempo: humo del Acto I, velo de muestras y ascensor del Acto III. Se localizó por bisección del JSON de nivel.
  - `CaveTerrain2D.cs`: ancla opcional de la cuadrícula de roca (`anchorX`/`anchorY` en los ajustes de cueva). Al bajar el mapa hasta y −80, el origen de la cuadrícula se había desplazado 0,05 u, y los bordes de la roca de todos los actos cambiaban por una fracción de celda. El ancla mantiene la retícula de antes, así que ampliar el mapa ya no mueve la roca de otros actos. No era la causa de los fallos; es una protección.
  - `DecorAnimator2D.cs`, `VillagePiece2D.cs` (rendimiento): la decoración animada (2335 piezas) y las piezas de la Aldea solo se animan cerca de la cámara (`ViewCull2D`, nuevo, en `DecorAnimator2D.cs`), como ya hacían las motas. La huida añade ~16 % de objetos a un mundo que vive entero a la vez. El frame había subido de 12,1 a 14,3 ms (sonda temporal en modo batch, ya borrada), y el compañero fallaba la torre C15 del Acto III. Con el recorte: 12,3 ms con el mapa ampliado.
  - `InnerAbyssCompanionTests.cs`, `InnerAbyssAct2ZoneDTests.cs` (solo tests): elegían «el primer enemigo» o «una nube cualquiera» en un orden que Unity no garantiza, y con más objetos en la escena empezaron a elegir casos imposibles (un macrófago detrás de un muro cerrado; una nube fuera del alcance del corte). Ahora eligen el caso que la prueba quiere comprobar. No cambia nada del juego.
  - `FinalDuel2D.cs`: `SkyDash`.
  - `FinalEnding2D.cs`: final K1–K8 y omisión.
  - `ActSelect2D.cs` y `AbyssMainMenu.cs`: los dos puntos nuevos y una lista más compacta.
- **Animación:** `Resources/Characters/abyss_clips.json`, con 11 clips añadidos y el resto intacto.
- **Arte:** `Resources/Cinematics/ElCiclo/`, 42 láminas recortadas de `09_docs/final kael_`.
- **Herramientas:**
  - `author_act4_kael_escape.py` (nuevo);
  - `author_act4_kael.py` (retira el K05 antiguo y abre el suelo de K06);
  - `author_act4_duel.py` (escena IV-K07);
  - `author_act4_escape.py` (arreglo de E1);
  - `cut_kael_ending.py` (nuevo).
- **Tests:**
  - `InnerAbyssAct4Tests.cs`:
    - la ruta de Kael recorre las 12 secciones;
    - el duelo de Kael comprueba la escena y `SkyDash`;
    - el final de Kael comprueba K1–K8;
    - test nuevo de omitir el final de Kael;
    - ayudas `ImpactAt` y `CutAt`.
  - `InnerAbyssCoreTests.cs`: tipos nuevos y espacios del Acto IV.

## 3. Nuevo mapa de la persecución (K05 «Derrumbe Cian»)
Va de la columna de K04 (x 927, y 35.8) al suelo de K06 «Último Respiro» (x 982–990, y 37.8), al que se llega desde abajo. Todo queda por debajo del mundo de Cero: el sector crece hasta y −100 y x 1340.

| Tramo | Secciones | Dirección y lugar | Frente | Checkpoints |
|---|---|---|---|---|
| A · El santuario se rompe | a1–a5 | → ← → ← →, cinco bandas (35.8 / 22 / 8 / −6 / −20), x 926–1004 | 3,6–4,2 u/s | `kesc_a`, `kesc_a_mid` |
| B · Ascenso defensivo | b | ↑ x 1004–1030 (−20 → 10.6) | 2,3 u/s | `kesc_b`, `kesc_b_mid` |
| C · Los puentes que desaparecen | c | → x 1030–1160, ruta alta (≈ y 10) y baja (y 0), unión en x 1148 | 3,9 u/s | `kesc_c`, `kesc_c_mid` |
| D · Descenso fracturado | d | ↓ x 1160–1192 (3.2 → −70), bolsillo lateral (x 1192–1210) | 2,6 u/s | `kesc_d`, `kesc_d_mid` |
| E · Purificación y contención | e | → y −70, x 1192–1300 | 2,5 u/s | `kesc_e`, `kesc_e_mid` |
| F · La última contención | f1, f2, f3 | ↑ x 1300–1330 (−40 → 22) · ← y 22, x 1300 → 990 · ↑ x 982–990 hasta K06 | 2,6 / 4,3 / 2,8 u/s | `kesc_f`, `kesc_f2`, `kesc_f2_mid` |

La última sección guarda la partida y sella el conducto; el checkpoint automático queda en K06, antes del duelo. Morir en el duelo nunca obliga a repetir la persecución, porque se reaparece en la boca de la arena.

## 4. Resumen de las seis secciones y habilidades
| Tramo | Qué pasa | Habilidades |
|---|---|---|
| A | Escena inicial: pulso cian en el pecho, la mano al pecho, la rodilla, el latido que rompe la cámara y el derrumbe revelado. Kael pierde el brazo un instante («¡No dejaré que decidas por mí!» / «Cumplir protocolo.») y recupera el control. Después, cinco bandas que ceden una tras otra, con suelos agrietados, fragmentos que caen y luces que parpadean. | Carrera, salto, caída controlada |
| B | Repisas ≤ 3,4 u con estantes de descanso. Vainas que escupen proyectiles con aviso de 0,85 s y trozos que caen. | Doble salto, dash, **guardia/bloqueo**, **parry** (devuelve el proyectil y carga energía) |
| C | Puentes que ceden por su peso (vuelven a crecer) o con el frente. Si caes, la ruta baja te recoge; tiene una membrana de contención y vainas. | Carrera, salto, dash, **barrera** (ruta baja) |
| D | Placa de Impacto en la boca del pozo y otra a −34. Repisas que caen, vainas, un bolsillo lateral con energía y una corriente que le deja bajar controlado, más rápido que el frente. | **Impacto de contención** ×2, guardia, dash |
| E | Dos costras, una membrana y ondas del derrumbe. Un anclaje despierta la columna del pozo este, que espera a que te subas. | **Corte purificador** ×2, **barrera/parry**, **Impacto** (anclaje) |
| F | F1: la **gran onda** (solo la barrera la resiste) y una corriente hacia arriba. F2: 310 u bajo el mundo de Cero, con huecos que exigen dash, nervaduras, vainas, ondas que vienen de frente, una costra y una membrana. F3: un anclaje despierta la última columna; Kael sube al suelo de K06 y el conducto se derrumba detrás, con plano general, la música bajando y latidos. | Dash, doble salto, parry, Corte, Impacto, barrera |

Hay energía antes de cada poder obligatorio (dos nodos junto a cada placa, costra y anclaje), y reintentar la rellena. No hace falta ninguna mejora opcional.

## 5. Las ocho escenas del final
1. **K1 · La derrota de Cero.** Cero de rodillas y Kael agotado. La inyección le impone otro golpe (brazo que se levanta solo, energía por el cuerpo, primer plano de pérdida de control). Kael detiene su brazo y la espada cae. La cámara se acerca despacio. Diálogo FC-01 del guion: «No me arrepiento de haberte conocido.» / «Ni yo.»
2. **K2 · El último encuentro.** Kael se arrodilla junto a Cero (primeros planos de los dos). Aparece el recuerdo del Acto I: la mano tendida. Ahora es Kael quien la tiende y Cero intenta alcanzarla. Diálogo FK-02 del guion.
3. **K3 · Cero desaparece**, en seis pasos:
   1. la infección se desprende en motas verdes;
   2. la figura pierde consistencia;
   3. la mano se vuelve translúcida antes que el resto;
   4. Kael intenta sostenerla;
   5. las partículas verdes y blancas suben;
   6. Cero desaparece.

   Kael queda arrodillado con la mano suspendida, en silencio.
4. **K4 · La recuperación de la voluntad.** La inyección intenta tomarlo todo (mano al pecho, ira contenida). Kael la contiene. Se ve su núcleo de energía. Mira hacia donde estaba Cero, se levanta despacio y recoge la espada. Diálogo FK-03 del guion: «Esta decisión... sí es mía.»
5. **K5 · El sacrificio.** Kael va al centro del Núcleo y clava la espada. Siguen la acumulación, la resistencia al dolor, la apertura de brazos, la descarga, las barreras cian que se expanden y la purificación. Kael se disuelve en luz cian: es una decisión, no un accidente.
6. **K6 · El organismo se recupera.** La energía recorre el organismo y el núcleo late estable. Los corredores se iluminan débilmente, el Bosque respira, la Aldea podría volver a crecer y aparece nueva vida. No es una recuperación perfecta.
7. **K7 · Los científicos.** El exterior del laboratorio, monitores que confirman que el organismo sobrevivió y la investigación que sigue.
8. **K8 · El ciclo continúa.** Una cápsula nueva en silueta con un núcleo de luz, sin revelar a la criatura. Un latido como el del Acto I, oscuridad y el título **EL CICLO CONTINÚA**.

No se muestra el planeta destruido ni a Kael sobreviviendo.

## 6. Animaciones y expresiones
- **Rig de Kael (clips nuevos):**
  - respirar con dificultad (`heavy_breath`);
  - sujetarse el pecho (`clutch_chest`);
  - resistirse a la inyección (`resist_arm`, `rigid`);
  - caer de rodillas (`kneel_pain`);
  - intentar levantar la espada (`resist_arm` / `sword_raise`);
  - extender la mano (`hand_suspended`, `offer_hand`);
  - sostener a Cero (`reach_down`);
  - levantarse (`rise_slow`);
  - clavar la espada (`sword_plant`);
  - preparar y liberar la descarga (`discharge_prepare`, `discharge`);
  - desintegrarse (disolución en partículas).
- **Expresiones** (primeros planos): agotamiento, preocupación, determinación, dolor, ira contenida, pérdida de control, tristeza, arrepentimiento y última mirada (de la hoja de expresiones ya integrada). Alivio, serenidad y resolución salen de las viñetas de `final kael_`.
- **Arte que haría falta para ir más allá.** Las referencias no son piezas de rig, y el rig actual no deforma la cara: no tiene párpados, boca ni mirada articulada. Las expresiones se resuelven con primeros planos ilustrados. Hacer gestos faciales en el propio rig exigiría arte nuevo por capas: cabeza con ojos, párpados y boca separados, y una mano abierta o cerrada como piezas.

## 7. Capturas
Están en `09_docs/review_captures/acto4_ruta_kael_2026-11-26/` (JPEG, motor en batchmode):
- **Huida:** `huida_*` (A pecho y rodilla, A1–A5, B y bloqueo, C y ruta baja, D y corriente, E, membrana y columna, F1 y gran onda, F2 y membrana, F3, plano final).
- **Duelo:** `duelo_*` (los ocho planos de la escena, `SkyDash`, inserto del choque final).
- **Final:** `final_K1` … `final_K8` y sus planos, título y omisión.

En los tests el final corre acelerado ×4–5, así que algunas capturas muestran fundidos a medias. Las capturas de la huida se toman con teletransportes del test.

## 8. Resultados de pruebas
Tests EditMode/PlayMode en Unity 6000.5.5f1 en modo batch (Unity cerrado), con el JSON y el código de esta entrega. La suite completa son 58 tests y unos 72 minutos.

| Tanda | Resultado | Qué mostró |
|---|---|---|
| Suite completa n.º 1 | 52/58 | Seis fallos fuera del Acto IV: humo del Acto I, velo de muestras y ascensor del Acto III, zona D del Acto II y los dos del compañero. |
| Repetición aislada de los 6 | 3/6 | Humo, velo y ascensor fallaban también aislados, así que eran reales. |
| Bisección del JSON de nivel | — | Causa: las entradas `spit_pod`/`collapse_wave` (búsqueda por toda la escena en cada frame). |
| Tras el registro de secciones | 5/5 | Act1_SmokeSuite, Act3_Labs, Act3_CityGates y las dos huidas del Acto IV. |
| Suite completa n.º 2 | 56/58 | Quedan Act2_ZoneD y la ruta del compañero (torre C15). |
| Sonda de frame (temporal) | 12,1 → 14,3 ms | Mapa del HEAD frente al mapa ampliado: la decoración animada de todo el mundo. |
| Tras el recorte por vista | 12,3 ms · 2/2 | Ruta del compañero sin reagrupar en C15. |
| Suite completa n.º 3 | 55/58 | Act2_ZoneD y los dos del compañero. Aislados: ZoneD y la ruta pasan; el combate falla 2/2. |
| Sonda de colliders (temporal) | geometría idéntica | El macrófago `a4_crawler` elegido tiene delante el muro frágil `act4.c04.rupture_wall`. El test elegía la primera instancia en un orden no definido. |
| Tests del compañero corregidos | 2/2 | El test salta instancias con una pared delante y prueba otra del mismo tipo. |
| Act2_ZoneD con los 4 tests que lo preceden | 5/5 | El test tomaba una nube tóxica cualquiera (puede haber dos); ahora comprueba la que se formó junto a Kael. En esa secuencia corta el fallo antiguo no se reprodujo, así que la causa es probable, no demostrada. Queda confirmarlo en la próxima suite completa. |

Tests del Acto IV, todos verdes en la suite n.º 3:
- `Act4_KaelRoute_K01toK06_CyanCollapse` (la huida completa, 168 s);
- `Act4_Injection_And_FinalChoice_IV07toIV08`;
- `Act4_Duel_KaelRoute_CeroIsTheRival`;
- `Act4_Ending_KaelRoute_ElCicloContinua`;
- `Act4_Ending_KaelRoute_SkipKeepsStoryAndSave`;
- los de la ruta de Cero y `ActSelect_StartsAnyActInTheTestSlot`.

**Build de Windows:** «Build Finished, Result: Success».

Los tests no sustituyen una partida: recorren la huida con teletransportes y aceleran el final. La duración real con mando sigue sin medirse (§9).

## 9. Limitaciones y pendientes
- **Duración real de la huida sin verificar con mando.** Mide ~900 u con unas 12 paradas obligatorias (placas, costras, anclajes, membranas, gran onda). Una primera pasada competente debería rondar los 5 minutos, en el extremo bajo del objetivo de 5–8.
- **Colisiones rectangulares.** El terreno de colisión es de cajas, sin pendientes; las formas orgánicas son visuales (bordes, arcos, raíces).
- **Decorado escaso.** Algunas zonas quedan oscuras y con poco decorado: fondo de D y banda F2.
- **Viñetas pequeñas.** Las láminas vienen de viñetas de ~300–550 px ampliadas, y se ven algo blandas a pantalla completa.
- **Material contradictorio no usado.** Varias viñetas de `final kael_` muestran el planeta destruido o una versión en la que Kael sobrevive («La contención»). Contradicen el encargo y el guion, así que no se usaron.
- **Textos nuevos (propuesta, no están en el guion):**
  - «La energía de contención recorre el organismo.»
  - «El Bosque Respirante vuelve a respirar.»
- **Sin Timeline ni Cinemachine.** Las escenas usan el sistema propio del proyecto: cámara por código, `CinematicScript2D` y pantalla de planos.
- **«PROBAR UN ACTO»** sigue siendo una ayuda temporal.

## Correcciones del 2026-12-01 (informe del usuario)
- **Huida.**
  - Faltaba el rellano en la cima del pozo F1; se añade en y 22, x 1300–1316,6.
  - Las repisas del ascenso B quedan a 3 u: antes, 6 u + 3,4 u estaban al límite del doble salto.
  - Las repisas anchas usan `plat_long` en lugar del bulbo `plat_bud` estirado.
- **Duelo.** `DuelRival2D.MaxHealth` pasa de 28 a 48. «PROBAR UN ACTO» da las cápsulas de vida y energía de los actos anteriores y completa sus objetivos.
- **Test a pie con mando virtual:** `Act4_KaelEscape_ClimbsOnFoot_B_And_F1Top_WakeF2`. Detalle en `PROGRESO_DESARROLLO.md` (bitácora del 01/12).

## Rediseño visual de los finales (2026-12-06)
Las 15 ilustraciones de Codex sustituyen a las láminas anime en los dos finales. El detalle común está en `ACT4_CERO_ROUTE_REPORT.md`, apartado «Rediseño visual de los dos finales».

**Ruta de Kael (K1–K8):**

| Etapa | Planos |
|---|---|
| K1 | Su brazo detenido |
| K2 | Rostros, los dos, la mano tendida y el contacto; el recuerdo de la mano como primer plano difuminado |
| K3 | Las manos, Cero deshaciéndose y Kael |
| K4 | Rostro y pecho como primeros planos; la mano cerrándose sobre la espada |
| K5 | El núcleo, la espada clavada, el hilo cian y la entrega, con fundido a negro en lugar de destello |
| K6 | Siete encuadres de K6 con sus siete rótulos, de las cicatrices al brote |
| K7 | Pasillo, mesa con el rótulo, los científicos y el tejido tras el cristal |
| K8 | Acercamiento lento y frío a la cápsula de la muestra nueva; fundido a negro y título |

Se conservan los latidos y la música del epílogo. Pruebas: 19/19 (los finales en orden, omitidos y a velocidad real).
