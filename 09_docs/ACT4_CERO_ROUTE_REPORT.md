# INNER ABYSS — Acto IV: ruta de Cero y final «La creación» — informe (2026-11-25)

Encargo: «ACTO IV: RUTA DE CERO Y FINAL «LA CREACIÓN»» y, del usuario, «el tramo donde se destruyen avanza demasiado lento: un poco más de velocidad y más largo» y «las imágenes de `09_docs/final kael` para las animaciones del final».
Rama `Feature_MasterPlan2D`. Punto de recuperación previo: etiqueta `recovery/pre-cero-escape-v2`. Commits: `c2f680b` (huida) y el commit de este informe (escenas, duelo y epílogo).

> Estado: **implementado y verificado con tests automáticos y capturas del motor. No es calidad final declarada**: la revisión jugable y visual humana sigue siendo obligatoria (ver «Problemas pendientes»).

## 1. Resumen
1. **Huida rehecha** (prioridad 1): el pasillo recto de 59 u pasa a **seis tramos conectados A–F**, con 10 secciones encadenadas y unas 564 u de recorrido. El recorrido sube, baja y cambia de sentido, con frentes más rápidos (2,9–4,8 u/s) y un checkpoint en cada cambio de tramo y a mitad de tramo. Al reintentar se rellena la energía. Hay trozos que caen con aviso, losas que se agrietan al pisarlas y una mirada de cámara hacia cada nueva dirección. La persecución de Kael pasa de 3,0 a 3,6 u/s.
2. **Duelo y expresiones de Kael** (prioridad 2):
   - La escena previa al duelo usa ahora un sistema de escena con dirección: bandas de cine, silencios, primeros planos ilustrados de Kael (12 expresiones recortadas de la hoja), el recuerdo del Acto I (la mano tendida) y la oleada de la inyección.
   - En el choque final aparece un primer plano pequeño de Kael. Va en el lado contrario al rival y bajo el HUD, así que no tapa la acción.
3. **Epílogo de Cero en siete escenas** (prioridad 3):
   - C1 La caída de Kael
   - C2 Las espadas hermanas
   - C3 La liberación de la infección
   - C4 Los científicos
   - C5 Las ciudades humanas
   - C6 La caída del planeta
   - C7 Cero, el único superviviente, y el título **LA CREACIÓN**

   La pantalla final se monta con planos en capas: escala y desplazamiento lentos, paralaje en la ciudad, fundidos cruzados, partículas y un pulso de alarma (suave con «reducir destellos»).
4. **Escenas omitibles:** se omiten manteniendo pulsado Esc, Intro o Start durante 0,8 s. Omitir conserva la historia, el guardado y el final desbloqueado. «Revive la decisión» sigue intacto.

## 2. Archivos modificados
**Huida (c2f680b):**
- `Scripts/Level/CollapseChase2D.cs`: secciones, `FallingHazard2D` y `Crumble2D` sólido o frágil.
- `Scripts/Level/LevelLayout2D.cs`: entradas `collapse_section` y `falling_hazard`.
- `Scripts/Boss/FinalDuel2D.cs`: sello este, entradas simétricas.
- `Scripts/Gameplay/ActSelect2D.cs`.
- `.claude/skills/level-authoring/tools/author_act4_escape.py` (nuevo, act4e, se ejecuta el último).
- `author_act4_kael.py`.
- `Resources/Levels/SC_Act1_Prototype.json`.
- Tests: `InnerAbyssAct4Tests.cs` e `InnerAbyssCoreTests.cs`.

**Escenas, duelo y epílogo (este commit):**
- **Nuevos:**
  - `Scripts/Narrative/CinematicScript2D.cs`: escena desde datos con direcciones `#pause`, `#closeup`, `#clear`, `#surge`, `#music` y `#anim`, más la omisión.
  - `Scripts/UI/Abyss/AbyssCinemaOverlay.cs`: bandas, primeros planos, recuerdo e insertos durante el combate.
- **Modificados:**
  - `FinalEnding2D.cs`: final de Cero en C1–C7 y `Skip()`.
  - `AbyssEndingScreen.cs`: planos en capas, partículas, alarma y rotación de capa.
  - `AbyssDialogueBox.cs`: evento `LineShown` y retratos por expresión.
  - `DialogueTrigger2D.cs`: `DialogueLine2D.mood`.
  - `AbyssUiRoot.cs`: capa `Cinema`.
  - `FinalDuel2D.cs`: escena previa con `CinematicScript2D`, secciones `##`, `CutIn`.
  - `author_act4_duel.py`: líneas con expresiones y pausas.
  - `SC_Act1_Prototype.json`: solo cambian las líneas del duelo.
- **Arte (recortado de `09_docs/final kael`):**
  - `Resources/Characters/Kael/expressions/`: 12 expresiones.
  - `Resources/Cinematics/Kael/`: 11 poses.
  - `Resources/Cinematics/LaCreacion/`: 22 láminas, 3 capas de paralaje y `city_living`, que es una lámina pintada por código.
- **Herramientas:**
  - `cut_final_kael.py`.
  - `paint_living_city.py`.
- **Tests:**
  - `InnerAbyssAct4Tests.cs`.
  - `InnerAbyssAct1IntegrationTests.cs`: solo el límite de tiempo.
- **Documentación:**
  - `PROGRESO_DESARROLLO.md`.
  - `TASKS_INNER_ABYSS_2D.md`.
  - Este informe.
  - Capturas en `09_docs/review_captures/acto4_ruta_cero_2026-11-25/`.

## 3. Mapa de la huida (C05 «Derrumbe Verde» → C06 «Antesala de la Espada»)
| Tramo | Sala | Dirección y lugar | Frente | Checkpoints |
|---|---|---|---|---|
| A · El primer colapso | a4c05a | → x 920–982 | 4,6 u/s | `esc_a`, `esc_a_mid` |
| B · Ascenso vascular | a4c05b | ↑ pozo x 980–1006 (y 51→114) | 2,9 u/s | `esc_b`, `esc_b_mid` |
| C1 · El puente | a4c05c | → puente a y 106 | 4,8 u/s | `esc_c`, `esc_c_mid` |
| C2 · Descenso de las membranas | a4c05c | ↓ conducto x 1080–1104, cavidad, trozos que caen | 3,6 u/s | `esc_c2` |
| D · Infiltración y ruptura | a4c05d | → x 1104–1168 | 4,3 u/s | `esc_d`, `esc_d_mid` |
| E1 · La arteria invertida | a4c05e | ↑ x 1166–1194, ascensor y corriente hasta y 126,5 | 3,1 u/s | `esc_e`, `esc_e_mid` |
| E2 | a4c05e | ← a y 124 | 4,6 u/s | `esc_e2_mid` |
| E3 | a4c05e | ↓ x 1106–1132 | 3,7 u/s | — |
| F1 · El suelo cede | a4c05f | ↓ losas frágiles a y 80 | 4,0 u/s | `esc_f` |
| F2 · El último salto | a4c05f | ← banda inferior a y 40, hasta C06 (sección final) | 4,8 u/s | `esc_f2`, `esc_f2_mid` |

C06 (x 1042–1074) es un santuario gratuito. Restituye recursos y no hay enemigos entre él y el duelo. Se encuentra al este de B01, de modo que las dos bocas del duelo son simétricas.

## 4. Habilidades por tramo
| Tramo | Exige / invita a |
|---|---|
| A | Carrera, salto, dash sobre los huecos |
| B | Doble y triple salto en vertical (alcance ≈ 4,6 / 6,9 u); el frente sube por debajo |
| C1 | Carrera y dash a lo largo del puente |
| C2 | Caída controlada; esquivar trozos que caen (aviso de 0,9 s); rebote con golpe hacia abajo sobre el brote |
| D | Foso con losas que se desmoronan, abertura alta de 6 u (triple salto), **Infiltración** (velo denso, pasiva, sin coste), 2 nodos de energía y **Ruptura** (pared frágil, 2 de energía) |
| E1 | Ascensor y corriente de energía; saltos entre repisas |
| E2–E3 | Carrera de vuelta; bajada con dash en el aire |
| F1 | Las losas se agrietan al pisarlas y caen: hay que seguir bajando |
| F2 | Abertura de 6 u, hueco de dash, velo de Infiltración (alto 11, no se puede saltar), nodos y Ruptura final |

## 5. Capturas
Están en `09_docs/review_captures/acto4_ruta_cero_2026-11-25/` (JPEG, motor en batchmode):
- **Huida:** `huida_01_a_intro` … `huida_12_pullback`, con los seis tramos y el plano general final.
- **Duelo:** `duelo_intro_closeup_1–4` (agotamiento, recuerdo del Acto I, pérdida de control, dolor), `duelo_phase2` y `duelo_final_tell` (inserto de Kael durante el choque final).
- **Epílogo:** `final_C1` … `final_C7`, cada plano (`final_C4_shot_lab_*`, `final_C5_shot_city_*`, `final_C6_shot_planet_*`…), `final_final` (título y menú), `final_credits` y `final_skipped` (estado tras omitir).

Las capturas del epílogo se tomaron con el final acelerado ×4–5: algunas muestran fundidos a medias. Los nombres de algunas capturas corresponden al plano detectado justo antes del fundido.

## 6. Resultados de tests (Unity 6000.5.5f1, batchmode)
- **Suite completa:** 57 casos, 55 pasaron y 2 fallaron, ambos fuera del Acto IV:
  - `Act1_NoImpossibleMandatoryJumpsAndSecretsNeedFutureAbilities` superó su límite de 10 min. Recorre todo el mapa, y el mapa creció con la huida. Ahora tarda 813 s; el límite sube a 25 min. Vuelto a ejecutar: **pasa**.
  - `Act3_CityGates_C01toC06` falló una comprobación de tiempo (el portador se movió 0,05 u en 2 s). Vuelto a ejecutar por separado: **pasa**. Es una prueba sensible al tiempo, no relacionada con este trabajo.
- **Tests clave del encargo:**
  - `Act4_CeroRoute_*` recorre las 10 secciones de la huida.
  - `Act4_Duel_CeroRoute_KaelIsTheRival` exige 4 o más primeros planos en la escena.
  - `Act4_Ending_CeroRoute_LaCreacion_AndReviveTheDecision` comprueba C1…C7, 18 o más planos, el título, el guardado y «Revive la decisión».
  - `Act4_Ending_CeroRoute_SkipKeepsStoryAndSave` (nuevo) omite la escena del duelo y el final a mitad de C4, y comprueba que se conservan la historia, el guardado y el final desbloqueado.
  - `Act4_Ending_KaelRoute_ElCicloContinua`.
- **Después de la suite** se ajustaron la posición del inserto del duelo y los bordes de los bustos. Se volvieron a pasar los 3 tests del duelo y el final de Cero: **3/3**.
- **Build de Windows:** ver §8.

## 7. Lista de comprobación manual (pendiente de hacer con mando o teclado)
- [ ] Recorrer la huida de C05 a C06 sin teletransportes. Medir la duración real (sin errores se estima en 2–3 min; el objetivo del encargo, 5–8 min, depende de los reintentos) y comprobar que ningún salto sea de memoria.
- [ ] En cada tramo, que el frente se vea antes de alcanzar a Cero y que la cámara deje ver el suelo siguiente.
- [ ] Morir en cada tramo: se reaparece en el checkpoint del tramo, con la energía rellenada y sin quedar bloqueado.
- [ ] Escena previa al duelo a velocidad normal: ritmo de silencios y primeros planos. Omitirla con Esc mantenido.
- [ ] Duelo: el inserto de Kael en el choque final no tapa el aviso ni al rival.
- [ ] Epílogo completo a velocidad normal: ritmo, legibilidad de subtítulos y alarma con «reducir destellos».
- [ ] Omitir el epílogo a mitad: título, menú, «Revive la decisión» y «FINALES VISTOS».

## 8. Problemas pendientes
- **La duración de la huida no está verificada con un jugador.** Una pasada sin errores ronda los 2–3 min; los 5–8 min del encargo solo se alcanzan con reintentos. Si hace falta, el siguiente paso es otro tramo o frentes más lentos en los tramos verticales.
- No hay rampas ni plataformas inclinadas: el terreno de colisión es de cajas.
- La «ciudad viva» de C5 es una lámina pintada por código (siluetas al atardecer, ventanas encendidas), no arte del usuario.
- Los bustos de Kael proceden de una hoja de unos 350 px por expresión. Se ampliaron ×2 y se suavizaron los bordes, pero a pantalla grande se ven algo blandos.
- La lámina del recuerdo `kael_reach_light` se muestra como un panel rectangular, porque es una viñeta del storyboard.
- **Textos nuevos que no están en el guion (propuesta):**
  - «La señal ya no responde a la contención.»
  - «Ya no podemos contenerlo.»
  - El subtítulo del título: «Cero sobrevive. Lo ha perdido todo.»

  Los diálogos del guion (IV-C07, IV-K07, F02, FC-01/FC-02) no se sustituyeron: solo se añadieron pausas y expresiones.
- Las capturas de la huida se toman con teletransportes del test, y a veces no muestran el frente.
- El aviso «SEÑAL INMUNE DETECTADA» que aparece en algunas capturas es un artefacto conocido de los tests (el generador de oleadas del Acto I).
- `PROBAR UN ACTO` sigue siendo una ayuda temporal.

## Rediseño visual de los dos finales (2026-12-06)
**Fuente:** `09_docs/Final_Endings_Redesign/` de Codex: 15 escenas de tinta y aguada desaturada, 1672×941. Los originales no se modificaron.
**Recuperación:** tag `recovery/pre-endings-redesign` (07f07fa).
**Alcance:** solo la presentación. Este apartado sirve para las dos rutas; el informe de Kael remite aquí.

**Qué no cambió:**
- la historia, los diálogos y el orden de las etapas (C1–C7, K1–K8);
- la elección D2, los duelos y sus 48 PV;
- el guardado, el desbloqueo y el registro del final;
- «Revive la decisión» y la omisión de la cinemática;
- la música: la eligen las marcas de etapa, que no cambiaron.

### Importación
- **Copias en `Resources/Cinematics/Finales/`**, generadas por `.claude/skills/cutout-animation/tools/prepare_ending_plates.py`:
  - se recorta 1 fila para que las medidas sean múltiplos de 4 (1672×940) y así puedan comprimirse;
  - **C4 traía una franja lisa de 122 px abajo, sin imagen:** se conservan las 816 filas con dibujo.
- **Recortes con borde elíptico suave** (`Finales/Crops/`, 9 recortes) para los primeros planos.
- **Importación** (`Editor/Tools/EndingPlateImportRules.cs`):
  - BC7 de alta calidad, resolución completa (máx. 2048) y sin mipmaps;
  - filtro bilineal;
  - alfa solo en los recortes.
- **Carga:** bajo demanda, como antes.
- **Respaldo:** las láminas anteriores (`LaCreacion/`, `ElCiclo/`, `Kael/pose_*`) siguen en Resources. `FinalEnding2D.RedesignAvailable` vuelve a ellas solo si falta alguna escena nueva.

### Montaje
- **Encuadre:** cada lámina anterior pasa a ser un encuadre lento sobre la escena nueva de su etapa, con la misma duración, rótulo y sonido. `AbyssEndingScreen.ShotLayer.Frame` define foco y zoom.
- **Proporción:** la imagen siempre cubre la pantalla con su proporción. El foco se limita sobre el tamaño real para no mostrar nunca un borde, y se reencuadra si la pantalla cambia de tamaño (ventana, resolución).
- **Planos:**
  - Cero: C1 1, C2 1 (además del plano de las empuñaduras), C3 4, C4 8, C5 4, C6 3, C7 4.
  - Kael: K1 1, K2 4, K3 3, K4 1, K5 4, K6 7, K7 4, K8 1.
- **Movimientos:**
  - acercamientos de 1,0 a 1,1–1,3 en planos abiertos;
  - detalles a 1,5–2,6: el cristal roto, la puerta forzada, las manos, el brote;
  - alejamientos en C5, C6 y C7.
  - En C6 el plano parte de los focos de infección y se aleja hasta mostrar la región con la costa y la ciudad aún en pie; después se oscurece.
- **Fundidos:**
  - **Fundido cruzado opaco** (mejora general de `AbyssEndingScreen`): la lámina que sale queda entera bajo la que entra hasta que esta termina de aparecer. Antes, a mitad de fundido, se veía el mundo rojo a través de las dos.
  - Los destellos blancos (C3, K5) pasan a fundidos a negro.
  - En C4 se quita el pulso rojo de alarma.
  - Las partículas de colores (brasas, esporas verdes, pétalos) se cambian por polvo gris o desaparecen.
  - En K6 el montaje queda sobre negro.
- **Cierre de C7:** permanece sobre la ilustración hasta el final, sin volver a la arena:
  1. Cero solo, casi inmóvil;
  2. el recuerdo de Kael (C1 en gris azulado);
  3. su línea «...», en la misma forma que su línea de C5 («Cero: «...»»);
  4. un tenue pulso verde;
  5. fundido a negro y título.
- **Cierre de K8:** la cápsula también funde a negro antes del título. Antes el título aparecía sobre la imagen aún visible.
- **Primeros planos:** en ambos finales usan regiones de las escenas nuevas con borde difuminado, en lugar de la hoja de expresiones de Kael y las poses pintadas.
  - Las líneas de los finales se dicen sin `mood`, para que no aparezca el primer plano grande de estilo anime.
  - El cuadro de diálogo conserva el retrato normal de Kael y los textos no cambian.
- **K6:** sus siete rótulos se muestran sobre siete encuadres de K6. Los fondos del juego que se usaron en una primera prueba (`far_organs`, `far_terraces`) se descartaron por su rosa saturado.

### Rótulos
- **Legibilidad:** el texto lleva un contorno oscuro suave, y la franja translúcida solo aparece bajo un rótulo, de modo que una imagen sin texto se ve entera.
- **Comprobado** en capturas sobre el laboratorio claro y la calle gris: se leen y no tapan rostros, manos ni espadas.
- **Textos:** no se reescribió ninguno.

### Revisión artística de las 15 escenas
- **Coherencia:**
  - Las 15 comparten tinta, tramado y paleta apagada.
  - C5 y C7 son la misma calle (C7 añade a Cero).
  - C1–C3 y K1–K6 comparten el santuario.
- **Identidad:** Cero es esbelto, marfil y oliva; Kael es más corpulento, marfil y óxido. Ninguno parece una persona de anime.
- **C6:** se lee como **focos localizados** en el río y las carreteras, con la mayor parte de la ciudad intacta. No es una invasión total ni contradice la progresión (calle parcialmente afectada → región con focos). La curvatura del horizonte sugiere gran altitud, pero sin el planeta rojo anterior. **Aprobada** con esa observación.
- **K8:** la muestra nueva es una criatura serpentiforme, no humanoide, claramente distinta de Cero.
- **Defectos señalados:**
  - la franja de C4 (resuelta con un recorte técnico);
  - en K1 la hoja de la espada de Kael es más pálida que en K2–K4;
  - en K7 los científicos son pequeños (se resuelve con el encuadre a 1,9).
- **Texto incrustado:** no se ve.

### Pruebas (Unity 6000.5.5f1, batchmode con Play Mode)
- **Batería del Acto IV y regresión:** 19/19, en 4 clases:
  - `InnerAbyssAct4Tests` (13): rutas, D2, duelos, los dos finales completos y omitidos, y «Revive la decisión»;
  - `InnerAbyssDeliveryTests` (3), con el flujo de guardado;
  - `InnerAbyssMusicTests` (2);
  - `InnerAbyssPerformanceTests` (1).
- **Comprobaciones nuevas en los tests de final:** las escenas C1–C7 y K1–K8 se muestran en orden y no aparece ninguna lámina ni primer plano retirados.
- **Test nuevo `Act4_Endings_RealTimeSequence`:** ambos finales a velocidad real (Cero 136 s, Kael 153 s), con un fotograma por segundo.

### Capturas
`09_docs/review_captures/endings_redesign_2026-12-06/` reúne capturas reales de la cámara del juego a 1280×720, con la interfaz:
- **Las 15 escenas:** `C1…C7_gameview`, `K1…K8_gameview`.
- **Momentos concretos:** primer plano en C1, rótulos de C4 y C5, «...» y título de C7, y la cápsula y el título de K8.
- **Secuencias a velocidad real:** `secuencia_tiempo_real_cero/kael` (un fotograma cada 2 s).
- **Comparación:** `comparacion_antes_despues.png`, láminas retiradas frente a las nuevas por etapa. Es una comparación de archivos, no de Game View.

**Artefactos de captura** (no ocurren en el juego): la captura pone la interfaz a 1 unidad de la cámara, así que algunas siluetas del primer plano del mundo y la espada caída aparecen delante en ciertos bordes.

### Pendiente
- **Revisión humana en Game View a velocidad real**, con sonido.
- **Contraste entre estilos:** las partes jugables dentro del final (rigs en la arena, diálogos) siguen sobre la arena roja del Acto IV, saturada frente al tono de las láminas. El cuadro de diálogo usa los retratos de interfaz de siempre.
- **Planos de transición:** una sola imagen por etapa cubre los momentos que antes tenían láminas propias, como el laboratorio «antes» del fallo o la ciudad viva.
