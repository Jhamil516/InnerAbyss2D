# Enemigos comunes del Acto IV articulados (Santuario del Pulso) — 2026-12-08

Origen: `09_docs/Enemies_Act4_Redesign/` (Codex), con 80 piezas, 52 composiciones, 5 hojas y 7 comparativas. Ninguno de esos PNG se ha modificado.

Recuperación: tag `recovery/pre-act4-enemy-rigs` (= `9782c17`). Rama `Feature_MasterPlan2D`.

## Perfiles y comportamientos comprobados

| Perfil | Enemigo | IA real (`WaveEnemy2D`) | Colocados |
|---|---|---|---:|
| `a4_echo` | Eco Inmunológico | Centinela inmune: guardia, preparación, golpe y apertura | 2 |
| `a4_crawler` | Rastreador del Santuario | Macrófago: preparación, embestida y recuperación | 2 |
| `a4_defender` | Defensor del Santuario | Fragmento `agile`: agacharse, salto corto y aterrizaje. Sin IA de élite | 1 |
| `a4_drifter` | Errante del Santuario | Parásito flotante: contracción, picado y regreso a su zona | 1 |
| `a4_sprout` | Brote Infeccioso | Torreta de esporas: aviso de 0,4 s, disparo del proyectil existente y recuperación | 4 |

## 1. PNG utilizados por enemigo
- **Piezas de Codex.** Se usan las 16 de cada especie (80/80). No se excluyó ninguna.
- **Lado lejano.** Se reutiliza la misma textura en hueso propio, sin PNG duplicado: reflejada (`flip`) y oscurecida (`shade`), como en la composición de Codex.
- **Variante propia.** Una sola copia retocada: `Saco_Carga_Abierto`, la boca de disparo del Brote (ver punto 9).
- **Resultado.** 81 texturas en `Resources/Enemies/act4_rig/` (3,9 MB), cada una con su mapa normal (`make_normals.py`). Las ilustraciones completas `Resources/Enemies/act4/*` se conservan como respaldo.

## 2. Piezas de cada rig
| Rig | Piezas | Instancias del lado lejano |
|---|---:|---|
| Eco | 22 | brazo, antebrazo y garra; muslo, pierna y pie (sin reflejar) |
| Rastreador | 21 | pata delantera baja y garra; pata trasera completa (reflejadas) |
| Defensor | 19 | muslo, pierna y pie ramificado (sin reflejar) |
| Errante | 22 | dos tentáculos de 3 segmentos (reflejados) |
| Brote | 17 | — (+ la boca abierta) |

## 3. Animaciones implementadas
Todas siguen el estado real de la IA: no hay segunda IA ni temporizadores propios que cambien el ritmo de ataque.
- **Común:** reposo con respiración, movimiento, alerta, preparación, ataque, recuperación, daño (destello) y muerte (el cuerpo se separa del enemigo y cae por sí solo).
- **Eco:** guardia, giro, preparación, golpe y apertura vulnerable. El escudo sigue al brazo.
- **Rastreador:** marcha de cuatro patas con pies fijos al suelo (IK) en diagonal. Preparación: pecho abajo y fauces abiertas. Embestida: patas lanzadas y fauces abiertas que se cierran al final. Frenado.
- **Defensor:** marcha de dos patas con pies fijos. Agacharse, salto (pierna cercana recogida, la lejana arrastrada), aterrizaje y caída hacia atrás al morir.
- **Errante:** flotación, pulso del núcleo, aletas desfasadas, contracción (domo apretado, aletas recogidas), picado inclinado según la trayectoria y recuperación.
- **Brote:** reposo, carga, apertura, disparo, retroceso, recuperación y cierre. La muerte dobla el tallo sobre la raíz.

## 4. Correcciones de pivotes
- **Codex dejó segmentos sueltos.** Su montaje de revisión tenía tubos uno al lado del otro y piernas y tentáculos separados del cuerpo. Se encadenaron con `ATTACH`: cada pieza se coloca por su boca real sobre la de su padre, y esa boca pasa a ser la articulación. Así se montaron el Defensor (piernas, brazos y ramas), el Rastreador (cuatro patas y la cola) y el Errante (cuatro tentáculos).
- **Eco: montaje de Codex conservado.** Encadenado extremo con extremo, sus piernas y su brazo salían demasiado largos (lección ya aprendida en el Acto III). Se conserva el montaje de Codex con los pivotes movidos a las articulaciones dibujadas: bola de la cadera, bocas de rodilla y tobillo, hombro, codo, muñeca y bisagra del escudo.
- **Brote: pivotes desplazados.** El tallo inferior gira sobre la raíz, el superior dentro del inferior y el bulbo sobre su base.
- **Lado lejano.** El Eco y el Defensor lo usan sin reflejar: Codex lo reflejaba, y un pie o una garra reflejados apuntaban hacia atrás. El Rastreador y el Errante lo usan reflejado (patas abiertas y tentáculos variados).
- **Prueba.** Ninguna pieza visible se separa de su padre en reposo ni en las poses de guardia, golpe y apertura.

## 5. Ajustes del escudo
- **Sujeción.** El escudo es hijo del antebrazo y gira sobre su bisagra (el soporte del borde interior, no el centro de la placa). Su inclinación en el mundo es la de la pose: la del brazo se compensa.
- **Poses calculadas.** Se eligieron con cinemática directa sobre las articulaciones reales del JSON y se midieron en el motor (centro de la placa, en u):
  - guardia: alto y delante (altura 0,89, frente 1,09);
  - preparación: recogido hacia la cabeza;
  - golpe: el más adelantado (1,22);
  - apertura: caído (altura 0,49) y girado −55° sobre la bisagra.
- **Siempre delante.** Queda en el lado al que mira el Eco en las cuatro poses.
- **Sin cambios de lógica.** Defensa, hitbox y escudo lógico de la IA no se tocan.
- **Distinto de los actos anteriores.** Escudo cian curvo enorme sobre un cuadrúpedo bajo con garras.

## 6. Patas y mandíbulas
- **Rastreador.** Cuatro patas con IK de dos huesos y garra nivelada, en marcha diagonal: 20 pasos en la prueba y deriva máxima de un pie apoyado 0,000 u.
  - Sus patas son diagonales y largas. Con el adelanto de la marcha, o al retroceder en la preparación, quedaban fuera de alcance y el pie resbalaba (hasta 0,041 u).
  - Solución, solo para este rig: el destino del paso se limita al 88 % del alcance, y la pata pisa al estirarse más del 90 % o al quedar demasiado plegada.
- **Mandíbulas.** La inferior baja sobre su bisagra y la superior se eleva un poco. Abierta 28° en la preparación, 30-31° durante la embestida, y se cierra al final.
- **Eco y Defensor.** También apoyan los pies con IK: deriva 0,000.

## 7. Movimiento del Defensor
- **Ramas con muelles.** Dosel, placa dorsal, rama del brazo lejano, apéndice colgante y mano ramificada siguen al cuerpo con muelles amortiguados, cada uno con su rigidez: se retrasan y rebotan.
- **Medido.** Retraso máximo de las ramas 9,8°; recorrido de la rama lejana 18,8° y de la placa dorsal 11,2°.
- **Salto.** El de su IA real (fragmento `agile`), sin ataques nuevos ni hitboxes independientes.
- **Color.** Ya no se aclara como la variante «agile» (solo existe en esa variante). Se probó un valor más oscuro, pero empeoró la medida de contraste en su sala real (borde 0,081 → 0,061) y se descartó.

## 8. Simulación del Errante
- **Cadenas.** Cuatro tentáculos de tres segmentos con muelles amortiguados. Cada cadena tiene frecuencia, arrastre y rigidez propios, y cada segmento sigue con retraso al de arriba, así que la onda baja hacia las puntas.
- **Medido.** La correlación máxima entre dos tentáculos (curvatura de su segmento medio) quedó en 0,52-0,77 según la pasada: nunca se mueven al unísono.
- **Postura.** Codex dibujó los tentáculos de lado; el segmento proximal se gira para que cuelguen.
- **Una sola simulación.** La de cuerdas antigua (`ParasiteTentacles2D`) solo existe en la ruta de ilustración y el perfil no la define. La prueba comprueba que no aparece.
- **Zona sin cambios.** Patrulla y correa de vuelta (zona + 0,4 u) no se tocan; la prueba verifica que su `Home` no cambia.

## 9. Apertura de disparo del Brote
- **Problema.** Codex avisó de que `Organo_Disparo` parecía una corona sensorial, no una boca. Se mantiene como corona sensorial, que se agita al cargar.
- **Boca nueva.** Variante localizada `Saco_Carga_Abierto`: copia del saco de carga de Codex con un poro carmesí irregular y vertical y un labio cian húmedo. Una primera versión, redonda y negra, parecía un ojo y se rehízo.
- **Secuencia** (sigue a la IA):
  1. el tallo se recoge y se curva;
  2. el bulbo y el saco se hinchan y brillan;
  3. los nódulos de la raíz laten;
  4. las membranas se abren hacia fuera;
  5. el pétalo frontal se aparta y el saco se funde con su boca abierta.
  - En el disparo, el bulbo se inclina hacia delante y retrocede con el golpe. Luego todo se cierra.
- **Medido en el disparo real.** Boca abierta al 100 %. La distancia entre la boca y el punto donde `WaveEnemy2D.Shoot` crea la espora es de 0,20-0,21 u. La base no se mueve (0,000).
- **Sin cambios.** Proyectil, cadencia y daño.

## 10. Contraste en fondos reales
- **Medida.** Cada uno de los 10 enemigos colocados se capturó en su propia sala real del Santuario. Se midió el contraste del borde: el paso de luminancia entre el cuerpo y el píxel de la sala justo al lado.
- **Corrección moderada.** Un halo oscuro muy tenue detrás del cuerpo (glow existente, alfa 0,5, color casi negro). No es un contorno ni un color nuevo. Va en Eco, Rastreador, Defensor y Errante.
- **Mejora con halo.** Borde del Eco 0,068 → 0,072, Defensor 0,079 → 0,082, Errante 0,063 → 0,067 y Rastreador 0,069 → 0,071. Es una mejora modesta; nunca empeora en esas cuatro especies.
- **Sin halo en el Brote.** Lo hacía ligeramente peor sobre sus raíces oscuras, y su bulbo luminoso ya es lo más legible de los cinco.
- **Valoración visual.** El Eco y el Rastreador se leen bien. El Brote destaca por su bulbo. El Defensor (ramas finas carmesí) y el Errante siguen siendo los menos legibles: en su sala el Errante queda en parte detrás de una silueta oscura de primer plano del decorado. Para mejorarlos sin cambiar la dirección artística haría falta repintar valores en el arte: es una decisión artística pendiente.

## 11. Scripts y recursos modificados
| Archivo | Cambio |
|---|---|
| `Scripts/Enemies/EnemyRig2D.cs` | Librería `act4_rig`; `flip` y `shade` por pieza; las cinco poses; patas IK; muertes; halo; alcance de paso del Rastreador |
| `Resources/Enemies/enemy_profiles.json` | `"rig"` en los cinco perfiles `a4_*` (nada más) |
| `Resources/Enemies/act4_rig/` | 81 texturas + 81 normales + `enemy_rigs.json` (nuevo) |
| `.claude/skills/enemy-boss-animation/tools/prepare_act4_enemy_rigs.py` | Preparador nuevo (lee la tabla `SPECS` de Codex) |
| `Editor/Tests/InnerAbyssEnemyRigAct4Tests.cs` | Pruebas nuevas (2) |

**No se tocaron:**
- IA, salud, daño, velocidades, frecuencia de ataque, hitboxes y colliders;
- apariciones, recompensas, guardado, rutas, persecuciones, D2, duelo, cinemáticas, finales y «Revive la decisión»;
- música, jefes y otros actos.

No se añadió la Membrana Errante.

## 12. Resultados de pruebas
Unity 6000.5.5f1 en batchmode, Play Mode real.
- **`InnerAbyssEnemyRigAct4Tests` (2/2 en verde):**
  - Censo de los 10 colocados: rig, piezas, normales, misma IA y variante, hitbox idéntica a la de la especie sin perfil, barra de vida, sin malla deformada ni cuerdas duplicadas.
  - Contraste de los 10 en sus salas reales.
  - Escudo del Eco en las cuatro poses y su IA real (preparación, golpe, apertura).
  - Patas y fauces del Rastreador y su embestida real.
  - Ramas y salto real del Defensor.
  - Aletas, tentáculos no sincronizados y picado real del Errante.
  - Carga, contracción, apertura, boca en el disparo real, espora real y base inmóvil del Brote.
  - Daño (destello, barra de vida) y muerte de los cinco.
  - Velocidad real, varios a la vez y coste.
- **Regresión (en verde):**
  - Acto IV: 12 pruebas, entre ellas tramo común, ruta de Cero, ruta de Kael, huida a pie, inyección y decisión D2, duelos de las dos rutas, los dos finales con «Revive la decisión», omitir conservando guardado y la secuencia en tiempo real.
  - Selección de acto.
  - Rigs de los Actos I (3), II (2) y III (2) y enemigos colocados del Acto I.
  - C23 (2) y regreso a la aldea (2).
  - En esa pasada falló solo una comprobación de la prueba nueva (ventana de medida de la rama del Defensor más corta que su periodo). Se corrigió la ventana y la prueba se repitió en verde.
- **Consola.** El Test Runner falla ante cualquier error o excepción: no hubo ninguno.
- **Partida humana.** No se ha hecho; estas son pruebas automáticas y capturas del motor.

## 13. Capturas de Game View
Carpeta `09_docs/review_captures/enemigos_acto4_articulados_2026-12-08/` (46 imágenes, cámara del juego en el motor; no son composiciones de Codex):
- **Eco:** reposo, defendiendo, preparando el golpe, atacando, recuperación vulnerable, daño y muerte.
- **Rastreador:** reposo, caminando, preparando la embestida, embistiendo, daño y muerte.
- **Defensor:** reposo, preparando el salto, atacando, daño y muerte.
- **Errante:** flotando, contracción, picado, daño y muerte.
- **Brote:** reposo, cargando, disparando, recuperándose, daño y muerte.
- **Fondos reales:** los 10 colocados en sus salas (`fondo_real_*`).
- **Varios a la vez:** `varios_en_pantalla` y `varios_en_pantalla_combate`.
- **Velocidad real:** una hoja por especie (`secuencia_tiempo_real_*`, fotogramas cada 0,1 s alrededor del ataque), revisadas para comprobar que las articulaciones no se separan.

## 14. Rendimiento
- **Coste.** 12 rigs del Acto IV (236 piezas) cuestan 0,27-0,31 ms por fotograma en conjunto, con 0 B de basura por fotograma (medido en el editor).
- **Fuera de cámara.** Se calcula pose solo en pantalla, como en los actos anteriores; la IA sigue igual.
- **Texturas.** Una por pieza; el lado lejano reutiliza la del lado cercano.

## 15. Limitaciones pendientes
- **No es arte final aprobado.** Es el paquete de prueba de Codex:
  - en giros amplios del Defensor pueden verse cavidades de hombro y codo;
  - con el espejo, la iluminación pintada queda invertida en el lado lejano del Rastreador y del Errante.
- **Contraste de Defensor y Errante.** Suficiente pero bajo; mejorarlo requiere repintar valores.
- **Boca del Brote.** Su variante es un retoque técnico, no pintura final.
- **Variedad de los Brotes.** Los cuatro se ven iguales: no hay variantes de daño pintadas.
- **Aprobación humana.** Falta la partida humana y la aprobación visual en movimiento.

## 16. Commit local
Se indica en `PROGRESO_DESARROLLO.md` y en el registro de Git. Sin push.
