# INNER ABYSS 2D — Progreso de desarrollo

**Documento vivo de seguimiento.** Se actualiza al cerrar cada fase o sesión. Resume qué está hecho, qué está probado, qué decidió el usuario y qué falta. Para el diseño manda `09_docs/GDD_INNER_ABYSS_2D_v4_0.md`; para el Acto II, `09_docs/Acto_2/INNER_ABYSS_Acto_II_Guion_y_Diseno_Produccion.md`.

**Última actualización:** 2026-12-11 (build Windows desde `37984936`, tras la segunda prueba `9b3d40b`)
**Rama:** `Feature_MasterPlan2D` · **Unity:** 6000.5.5f1 · URP 17.6.0 · PC Windows
**Copia canónica:** `A:\Unity_Projects\InnerAbyss2D` (los worktrees de `.claude/worktrees/` pueden estar desfasados)
**Entrega:** prevista el 3 de diciembre de 2026; desde entonces se sigue puliendo (rigs, IA, menú y guía). Build vigente en la tabla de abajo.

Leyenda: ✅ hecho y probado por tests automáticos · 🧪 falta prueba humana en Play Mode · 🟡 en curso · ⬜ pendiente · 🔴 bloqueado

---

## 1. Estado general por actos

| Acto | Estado | Notas |
|---|---|---|
| **I — Mar Carmesí** | ✅ contenido completo · 🧪 | 22 salas, prólogo P0–P8 con diálogos del GDD, aldea ilustrada, Sincronía, Centinela (articulado desde el 05/12). Falta partida humana completa y medir 40–50 min. |
| **II — Bosque Respirante** | ✅ contenido completo · 🧪 | 19 de 19 salas: zonas A, B, C y D jugables, con la Madre de las Esporas, la decisión Regenerar/Contener y el bestiario regional. Pendiente de pulido: arte en alta resolución. |
| **III — Ciudad de Carne** | ✅ contenido completo · 🧪 | 25 de 25 salas (C01–C25): Puertas, Distritos, Laboratorios, Umbral de los Registros y Distrito del Silencio; escenas 01–24; enemigos E31–E33; tres habilidades nuevas; **Guardián del Umbral**; la revelación del origen de Cero; el intento de cura y el desastre; cierre del acto (`Act3Completed`) ante la puerta del Acto IV. Enemigos E31–E35 (con el Nexo Infeccioso y el Autómata de Contención). Pendiente: partida humana completa, arte por piezas. |
| **IV — Santuario del Pulso** | ✅ implementado (8 de 8) · 🧪 | Completo de principio a fin: 22 espacios, inyección, decisión D2, dos rutas con persecución, el duelo en dos fases y los dos finales («La creación» / «El ciclo continúa») con «Revive la decisión». Suite completa 55/55 y build de Windows. Falta la prueba humana. |
| Enemigos, jefes y NPC | ✅ articulados · 🧪 | Rigs por piezas (arte de Codex) para los enemigos comunes de los cuatro actos, la Raíz Enferma, los jefes (Centinela, Madre de las Esporas, Guardián del Umbral) y los NPC de la aldea y la Ciudad de Carne (03–08/12). Finales con ilustraciones de tinta (06/12). |
| IA | ✅ mejorada · 🧪 | Enemigos comunes (vista, memoria, esporas), los cuatro jefes (con métricas de combates por bot) y el compañero Cero/Kael (reagrupación segura, energía propia, arrodillarse, estilos) (08–09/12). Abierto: el Guardián aún repite demasiado un ataque. |
| Menú y ayuda | ✅ implementado · 🧪 | Menú principal «Ante la cavidad» (maqueta 05 de Codex). Flecha guía corregida para toda la historia, flecha cian hacia las marcas del mapa, «GUÍA» en la pausa (10 temas) y 9 consejos de primera vez (09/12). Falta probar con teclado y mando físicos. |
| Música | ✅ integrada · 🎧 | 15 pistas de Kevin MacLeod (CC BY 4.0) por contexto: cuatro actos, tres jefes, duelo en dos fases, dos huidas y ambos finales. Baja en diálogo, cinemática, combate, pausa y muerte, y reanuda sin reiniciar. Créditos en el juego y en `09_docs/CREDITOS_MUSICA.md`. Desde el 30/11 el menú usa «Cryptic Sorrow» (reutilizada). Falta la escucha humana de la mezcla. |
| Build Windows | ✅ build vigente (2026-12-11) · 🧪 | `A:\Unity_Projects\InnerAbyss2D_Builds\Entrega_2026-12-11\InnerAbyss2D.exe` (fuera del repo), desde `37984936` con los archivos locales presentes: Success, permaneció abierto 45 s sin excepción en el log. Se conservan las entregas del 10/12. Compartir la carpeta completa, no solo el `.exe`. Falta jugarla en persona. Script: `.claude/skills/unity-validate/tools/build_windows.py`. |
| Tests automáticos | ✅ 129/133 · ⚠️ | Regresión amplia del 09–10/12 (todo salvo las métricas de IA): falla Sincronía (fallo previo); `Bugfix` adaptado a la regla del compañero y dos tests de rigs por tiempo de fotograma pasan al repetirlos. 7 tests QA nuevos. El test del mapa falla si se ejecuta sin gráficos. |
| Pendiente general | 🧪 | Partida humana completa con teclado y mando; escucha de la mezcla de sonido; duración de los actos. Arte provisional: fondos en alta resolución y la pareja del menú (arte conceptual en una capa). |

## 2. Puntos de recuperación (commits y etiquetas)

| Commit | Etiqueta | Contenido |
|---|---|---|
| `5fe3fa6` | `recovery/pre-act2` | Acto I completo en contenido |
| `5329aed` | `recovery/act2-zone-a` | Acto II, zona A (Raíces del Aliento) |
| `efdde6a` | `recovery/act2-zone-b` | Acto II, zona B (Copas Alveolares) + flor de Luma |
| `621d5dd` | `recovery/act2-zone-c` | Acto II, zona C (Membranas Marchitas) + arreglo de la entrada al Acto II |
| `05637ad` | `recovery/act2-zone-d` | Acto II, zona D (Madre de las Esporas, Membrana de la Elección) + muro invisible de x 90 retirado |
| `27ce77d` | `recovery/act3-districts` | Acto III, salas C01–C11 (incrementos 1 y 2) |
| `0298f1f` | `recovery/act2-bugfix` | Bestiario del Acto II, director de música, arreglos de bugs reportados (puertas, límites del mundo, control al morir, jefes que persiguen) |

Esta tabla recoge solo los primeros puntos. La lista completa (50 etiquetas; la última, `recovery/pre-guide-help`, del 09/12) se obtiene con `git tag -l "recovery/*" --sort=creatordate`; cada entrada de la bitácora nombra la suya.

Siempre fuera de los commits (a propósito): `09_docs/GDD_INNER_ABYSS_2D_v4_0.md`, los paquetes de Editor del usuario (Aura / MCP for Unity / Autopilot: `Packages/manifest.json`, `packages-lock.json`, `Packages/Aura/`, `.Aura/`) y el borrado sin confirmar de los atlas antiguos de piezas de Cero y Kael. Nunca push sin permiso.

## 3. Decisiones del usuario

| Fecha | Decisión |
|---|---|
| 2026-11-17 | El checkout principal es la versión final; se edita desde la terminal. |
| 2026-11-18 | Diálogos del prólogo según el GDD §5; P8 sin «late como yo». Aldea recompuesta con piezas recortadas de sus imágenes. Play arranca siempre desde el menú. Carpetas reorganizadas y archivado lo no usado (sin borrar). |
| 2026-11-18 | Sincronía (F); mecanismo doble del Acto I elegido por Claude: vesícula gemela en la Escalera de Conductos. |
| 2026-11-19 | Acto II como **ampliación de `SC_Act1_Prototype`** (no escena nueva). Arte de enemigos **recortado de las láminas**. **Crear** la misión opcional de la flor de Luma. Alcance del Acto II **completo por fases**. Un commit por fase con su aprobación. |

## 4. Acto I — resumen de lo hecho

- **Animación estilo Ori** (carrera, arranque, salto, ápice, caída; variantes `kael.*`), coyote time y buffer de salto.
- **Sincronía (F)** — `Scripts/Combat/Synchrony2D.cs`: se despierta tras `act1.coop.first_steps`; onda conjunta (daño y aturdimiento; el jefe no se aturde), recarga de 14 s con indicador en el HUD; mecanismos dobles `ISyncTarget2D` (vesícula gemela `SyncNode2D`, compuerta `sync`).
- **Aldea del Flujo** con piezas de las imágenes del usuario (`VillagePiece2D`, `Resources/Npcs/Village/`), santuario de pétalos, retratos de NPC en los diálogos.
- **Diálogos del GDD** en el prólogo P1–P8.
- **Enemigos**: ya no se atascan (reubican su territorio) ni caen sin fin.
- **Editor**: Play arranca en `SC_Boot` (`Editor/Tools/PlayFromMenu.cs`); scripts ordenados por dominio.
- Pendiente 🧪: partida humana completa, cronometrar, aprobar arte (zonas oscuras, muros de la arena, vesícula), altura de la repisa de Kael.

## 5. Acto II — Bosque Respirante

### 5.1 Cómo está construido
- Dentro de `SC_Act1_Prototype`, al este de la arena (x > 87). Tras el Centinela se abre la puerta `act2.door.breath_threshold`.
- Datos generados por scripts **idempotentes** en `.claude/skills/level-authoring/tools/`: `author_act2_zone_a.py` (etiqueta `_src: act2a`), `author_act2_zone_b.py` (`act2b`), etc. Se ejecutan en orden A → B → C… sobre `Resources/Levels/SC_Act1_Prototype.json`.
- Color propio de la región: texturas `World/Terrain/*_act2.png` (lila pulmón), elegidas por área (`terrain: "act2"`); fondo velado (`backdropMix`), zarcillos lilas (`tendrils`).
- Kit de arte del Acto II: 44 piezas recortadas de la lámina del chat (`Resources/Npcs/Village/act2/`), **baja resolución** → solo fondos y planos medios. 🔴 Falta la lámina original en alta resolución.

### 5.2 Zonas

| Zona | Salas | Estado | Contenido |
|---|---|---|---|
| A — Raíces del Aliento | A01–A04 | ✅ 🧪 | Panorámica de entrada (escena 01), vejiga respirante (02), corriente de aire `AirCurrent2D` (03), Refugio del Suspiro con santuario-loto (04). |
| B — Copas Alveolares | B01–B06 | ✅ 🧪 | Tronco (05), doble salto compartido + autoguardado (06), atajo-vejiga A04↔B02, Mirador (07), Puente de Membranas, Cámara del Eco Hueco secreta con núcleo de memoria (08). Flor de Luma (Acto I) y su recuerdo en el Mirador. |
| C — Membranas Marchitas | C01–C05 | ✅ 🧪 | Linde Marchito (09), foco infectado → **Infiltración** de Cero, gratis y solo en velos marcados (10), estación inmunitaria → **Corte purificador** de Kael, 2 de energía, limpia costras (11), falso «sanar» (12), **puzle de Sincronía** del Pulmón de las Sombras: conducto alto (Cero) + costra (Kael) + F juntos (13), Tejido Silencioso con el eco de Sira (14) y atajo con velo de espada al Mirador. Datos: `author_act2_zone_c.py` (`act2c`). |
| D — Corazón de Esporas | D01–D04 | ✅ 🧪 | Antesala con santuario y escena 15 (01); Cámara del Polen con plataforma que respira, tres corazones que laten a ritmos distintos y punto de control antes del jefe (02); **Trono de la Madre**: jefa `SporeMotherBoss2D` (03); **Membrana de la Elección** `MembraneChoice2D` (04): diálogo y guardado antes de elegir, dos altares (verde = Regenerar/Cero, cian = Contener/Kael) con confirmación, elección única y guardada, cierre del Acto II y apertura del conducto a la Ciudad de Carne (el conducto lleva ahora a la Ciudad de Carne). Datos: `author_act2_zone_d.py` (`act2d`). |

### 5.3 Madre de las Esporas (D03)
- Rig montado en tiempo de ejecución con 20 piezas recortadas de `ACTO2_Madre_Esporas_Rig_Concept.png` (`Resources/Npcs/Village/act2/boss/`, script `cut_mother.py`): raíces, 4 tentáculos, 6 pétalos, cuerpo, corona, 3 nódulos con su capullo, vainas de esporas. La lámina es de 1536×1024 sin capas: las piezas son de resolución media y no hay estados «quebrados» dibujados (se simulan con color y escala).
- Ciclo: dormida → despertar (sella el trono y mete al acompañante) → observar → aviso → ataque → **ventana**: los capullos se abren y los nódulos se pueden cortar → observar. Solo los nódulos reciben daño (7 cada uno, 21 en total = barra de vida); un nódulo roto no vuelve; la Sincronía daña al nódulo abierto más cercano y el Corte purificador de Kael hace 2.
- Ataques, todos avisados: lluvia de esporas por canales marcados (siempre con huecos), raíces que brotan de bulbos (una bajo el jugador), pétalo que barre a ras de suelo (se salta) y, en fase II, nube tóxica que se disipa con el Corte purificador.
- Fase II al 50 %, una sola vez, con transición invulnerable, tono enfermo y frases de la escena 18. Al morir: raíces y pétalos se relajan sin explosión, queda un brote, escena 19, guardado y se abren las raíces hacia D04.
- Reinicio completo al reaparecer (no se guarda daño parcial). Pendiente 🧪: equilibrio real (vida, ventanas, daño) en partida humana.

### 5.4 Bestiario regional (guion §6)
- Arte recortado de `ACTO2_Referencia_Bestiario.png` (rembg, `cut_creature.py`) en `Resources/Enemies/act2/` con mapas normales. Cada criatura reutiliza la IA probada de una especie del Acto I y sus animaciones (`clips` en `enemy_profiles.json`, perfiles `a2_*`); el campo `profile` del nivel elige el aspecto.
- Esporita Errante = «Espora Saltarina» (IA de parásito) · Cazador de Corrientes = «Infección Volátil» (parásito, variante nueva `hunter`: picado más rápido con aviso y recuperación más largos) · Guardián Alveolar = «Guardiana Alveolar» (IA inmunológica con escudo de pétalo) · Entidad de Esporas = «Espora Explosiva» (torreta enraizada) · Rastreador Fúngico (cazador de suelo) · Hongo Veloz = fragmento regional. El Fragmento del Acto I se mantiene en A02 como vínculo visual.
- **Raíz Enferma** (`DiseasedRoot2D`, entrada `diseased_root`): peligro fijo que avisa (bulbo verde y carril marcado), brota, se mantiene y se retira; un tajo durante el brote la retira antes; el Corte purificador de Kael la seca para siempre (guardado). 4 raíces en C01, C03, C05 y D02.
- Colocación: `author_act2_enemies.py` (`act2e`), se ejecuta después de A → B → C → D. A01 queda sin enemigos nuevos (es la llegada tranquila).

### 5.5 Pendiente del Acto II
- Madre de las Esporas y bestiario: piezas en alta resolución (las láminas son de 1536×1024), estados de nódulo quebrado dibujados, efectos de sonido propios.
- Rig por piezas de los enemigos regionales (ahora una sola imagen deformada por malla, como los del Acto I).
- Formas de roca más anatómicas (ahora parecen losas redondeadas).
- Zona C: el marchitamiento aún se lee poco (verdes de infección sutiles sobre el mismo lila); necesita su propio tono de terreno y flora enferma.
- Prueba humana de cada zona y del combate completo.

## 5b. Acto III — Ciudad de Carne (en curso)

Fuente: `09_docs/acto_3/INNER_ABYSS_Acto_III_Guion_Mapa_Claude.md` (guion v1.0) y `PROMPT_CLAUDE_ACTO_III.txt`. Las láminas de la carpeta son solo referencia (sus nombres de jefe y habilidades no son canon). Antes de empezar: etiqueta `recovery/pre-act3`.

### Incremento 1 — C01–C06 (2026-11-22)
- **Mapa:** al este de D04, mismo escenario. IDs estables `a3c01`…`a3c06` (área `city`), región «Puertas de la Ciudad» (x 307,6–347) y «Distritos Orgánicos» (desde 347), sector «Ciudad de Carne». Datos: `author_act3_zone_a.py` (`act3a`), se ejecuta después de los scripts del Acto II; quita el muro final de D04 y el aviso «en desarrollo».
- **Salas:** C01 Membrana de Ingreso (portal, vista de la ciudad) · C05 Cámara del Retorno (santuario, bajo C01, ascensor de vuelta) · C02 Pórtico de Vigilancia (dos guardias, brecha en la bóveda hacia C04) · C03 Ascensor Arterial (ascensor pulsante a ras de la pasarela y ruta alternativa trepando; válvula que abre el atajo a C05) · C04 Pasarela de Tránsito (puentes vasculares sobre la plaza) · C06 Plaza de los Filamentos (santuario, tejedora, dos portadores que recorren su ruta).
- **Bucles:** C01↔C05↔C03 (inferior, con atajo por válvula) y C02↔C04↔C03/C06 (superior). Marcadores de mapa hacia C07, C09 y C10 (siguiente incremento).
- **Escenas:** 01 `A3_ArrivalSeen`, 02 `A3_CityEntryAuthorized`, 03 (microinteracción y diálogos de habitantes), 05 `A3_CityHubVisited`; objetivos del pórtico y la plaza.
- **Arte:** piezas recortadas de las láminas (`cut_act3.py`) en `Resources/Npcs/Village/act3/` (arco-cueva, lámparas-seta, cápsulas, plataformas con goteo, puente de carne, ventana de laboratorio, panorámica lejana de la ciudad); habitantes `Npcs/Citizen` y `Npcs/CityGuard` con mapa normal (NPC con arte propio: campo `style`, altura `h` y ruta `x0`–`x1`); terreno `_act3` (vino y rosa). Música: contexto `CityOfFlesh` (procedural hasta tener pista).
- **Calidad (capturas):** buena lectura de portal, pórtico y plaza. Defectos conocidos: transición de color brusca entre el suelo del Acto II y el del III en x 307,6; la célula ciudadana es un recorte de una lámina pequeña (se ve algo blanda de cerca); las piezas de decorado no tienen mapa normal.
- **Test:** `InnerAbyssAct3Tests` (paseo desde D04 sin teletransportes, escenas, NPC ilustrados, ascensor hasta la pasarela, atajo por válvula, plaza, guardado).

### Incremento 2 — C07–C11 (2026-11-22)
- **Salas:** C07 Barrio de los Portadores (bajo la plaza; portadores con ruta, la familia del primer enfermo, escena 04) · C08 Mercado de Nódulos (mercader, escena 06 con variante si se ayudó a Luma; ascensor de portadores desde C07) · C09 Viviendas Suspendidas (trepada vertical entre cápsulas-vivienda; arriba, el laboratorio sellado que solo alcanzará el triple salto, escena 07) · C10 Canal del Pulso (bajo toda la ciudad: charcas de ácido cruzadas con membranas que laten; escotilla-atajo hacia C03 que se abre desde el canal) · C11 Enfermería Celular (sanadora, pacientes en cápsulas, escena 08 con recuerdo distinto según Regenerar/Contener).
- **Bucles nuevos:** C06↔C07↔C08 (ascensor), C05↔C10↔C07, C10↔C03 (escotilla), C04↔C09↔C08. Marcadores hacia C12 y C15.
- **Enemigos:** E31 Fragmento urbano (`a3_fragment`, IA de fragmento), E32 Patrullero Inmunológico (`a3_patroller`, IA inmunológica; su caparazón es el escudo: `shieldSprite: "none"`), E33 Cuchilla de Tejido (`a3_blade`, fragmento variante ágil). Arte recortado de las láminas con mapa normal en `Resources/Enemies/act3/`; sanadora en `Npcs/Healer`.
- **Madre de las Esporas:** además de no repetir ataque, el penúltimo pesa menos (evita el patrón A-B-A-B que apareció en un test).
- **Decorado:** nuevo tipo `cord` (cordón fino de ancho fijo) para colgar las membranas de la bóveda; los zarcillos escalaban también en ancho y tapaban la sala.
- **Datos:** `author_act3_zone_b.py` (`act3b`), después de `author_act3_zone_a.py`.

### Incremento 3 — C12–C17 (2026-11-22)
- **Salas:** C12 Descenso Sellado (velo inferior que Cero infiltra y ruta de mantenimiento por arriba, escena 09) · C13 Foso de las Muestras (puzle de Sincronía: Cero infiltra el velo de muestras, Kael contiene la presión con la válvula, ambos abren el esfínter; detrás, el cruce del laboratorio, escena 10) · C14 Archivo de Contención (fragmentos «Proyecto C-0», sin revelar la verdad, escena 11; santuario) · C15 Torre de la División (triple salto, escena 12; la cornisa alta lleva al laboratorio sellado de C09) · C16 Cámara de Ruptura (Ruptura orgánica, escena 13; el tejido frágil abre un atajo al foso) · C17 Sala de Intervenciones (Impacto de contención, escena 14; la placa fracturable cae a C16 y el anclaje abre la escotilla hacia el archivo).
- **Habilidades:** `ability.triple_jump` (Cero: 2 saltos extra; Kael conserva el doble). **Ruptura orgánica** (Cero, tecla 3, 2 de energía): carga de 0,38 s, estallido de radio 2,7 que rompe compuertas `fragile`, daña y empuja, y deja una marca verde. **Impacto de contención** (Kael, tecla 3, 2 de energía): picado si está en el aire, onda de radio 2,5 que quiebra placas `fracture`, despierta anclajes `anchor`, daña, empuja y aturde.
- **Sin bloqueos:** cada sala de habilidad se alcanza sin las otras dos; el laboratorio sellado de C09 queda fuera del doble salto y dentro del triple (comprobado con la altura de salto real). Las placas y anclajes no se sellan hasta el techo (no son pasos en un muro).
- **Datos:** `author_act3_zone_c.py` (`act3c`), después de A y B; abre la pared este de la enfermería y la de C09 a la altura del laboratorio.
- ~~Pendiente de pulido: parte alta de la Torre y Sala de Intervenciones vacías y oscuras; animación de la Ruptura~~ → resuelto en el pulido del 2026-11-22 (abajo).

### Pulido del Acto III (2026-11-22)
- **Salas oscuras (causa real):** el terreno fusionaba bloques contiguos con la misma altura superior en un único rectángulo; una pared alta y una bóveda fina acababan formando una masa maciza que tapaba la sala entera (C04, C09, Torre, Archivo, C16–C17). Ahora solo se fusionan si el rectángulo resultante no es mucho mayor que la suma de ambos (`LevelGeometry2D.BuildMasses`). Comparadas las capturas de los Actos I y II: sin cambios en su terreno.
- **Luz propia:** las lámparas, cápsulas y ventanas de laboratorio del Acto III emiten luz (`VillagePiece2D`); más mobiliario iluminado en la pasarela, las viviendas, la torre, el archivo y la Sala de Intervenciones.
- **Costura de color Acto II–III:** el portal de entrada se coloca sobre la línea donde el tejido del bosque pasa a ser de ciudad, por delante del borde del suelo.
- **Ruptura orgánica:** clips propios `rupture_charge` (encogido, manos al pecho) y `rupture_burst` (los brazos se abren).
- **Mapas normales** para todas las piezas de decorado del Acto III.
- **Segunda pasada:** techo de C17 más alto (la losa bajo el archivo baja de 8 a 4,4 u) y cordones que cuelgan los puentes de C04, la trepada de C03 y las plataformas del foso y el cruce de C13 (nada flota sin soporte).
- **Regresión corregida:** al añadir el decorado `cord`, los sacos, chozas y faroles de los Actos I–II se dibujaban como cordones (etiquetas `case` compartidas). Corregido.

### Incremento 4 — C18–C21 y Guardián del Umbral (2026-11-23)
- **Salas:** C18 Conducto de las Tres Llaves (pozo al que llegan todas las rutas del laboratorio: desde C16, C17, el pasillo del Archivo y el pasillo alto de la Torre; tres sellos —anclaje del fondo con el Impacto, membrana frágil con la Ruptura, válvula en una cornisa solo alcanzable con triple salto— y el esfínter de Sincronía del Umbral, escena 15) · C19 Antecámara (santuario, punto de control antes del jefe, escena 16) · C20 Arena del Guardián (suelo estable, dos repisas bajas) · C21 Registros del Origen (escena 18, solo tras vencer al Guardián; válvula que abre el túnel bajo la arena hacia la Antecámara).
- **Guardián del Umbral** (`ThresholdGuardianBoss2D`): duelista ~2× Cero, cuerpo y dos grupos de alas-cuchilla que giran desde los hombros (recortados de la lámina del mapa artístico, `split_guardian.py`). Ataques: corte de avance (línea marcada, espalda expuesta), caída perforante (la marca sigue al jugador y se fija antes de caer; nunca persigue después), cortes cruzados inversos (el segundo vuelve alto y por detrás), guardia (golpearla provoca un contraataque; esperar abre una ventana ×1,5) y, en fase II, la Ejecución del Umbral (aviso más largo la primera vez, carril en toda la arena, cuesta 2). Cierre: nunca cae antes de una última Ejecución desesperada; después queda abierto y el golpe final es normal (sin QTE). Vida 26. El parry de Kael lo aturde y la evasión de Cero lo atraviesa, con colisiones reales. Nunca ataca al compañero; sello de arena hasta el techo; se reinicia al reaparecer.
- **Defensa:** `ProtagonistDefense2D.SimulatedGuard` y `PressDefendNow()` (tests, escenas y futura IA del compañero).
- **Corregido:** en las arenas que sella el propio jefe (Madre de las Esporas y Guardián), un jugador pegado al sello quedaba 0,3 u fuera de los límites y el combate se congelaba; ahora la arena sellada mantiene el combate.
- **Datos:** `author_act3_zone_d.py` (`act3d`), después de A, B y C.
- **Pulido (2026-11-23):** estelas de corte como sprites aparte (arco en cada tajo, arco alto en el segundo corte cruzado, arco cian en el contraataque, estela larga en el corte de avance y en la Ejecución); los Registros del Origen con pantallas de laboratorio frías, cápsula de diseño humano y luz de archivo.
- **Limitación de arte:** el Guardián sale de una ilustración frontal, no de piezas dibujadas por separado (cabeza, brazos, piernas); las alas se animan por rotación y el cuerpo por inclinación y escala. Las piezas finales por articulación siguen pendientes de arte.

### Pulido: sonido, enemigos, mapa y rendimiento (2026-11-23)
- **Voz propia del Guardián** (`BossAudio2D`, sintetizada, sin samples de terceros): chirrido de hoja al avisar, silbido de tajo, voz resonante más aguda que el Centinela, grito ascendente de la Ejecución, tañido de guardia y voz que se apaga al morir. El test exporta los sonidos a WAV (`sound_*.wav` en la carpeta de capturas) para escucharlos.
- **Animación de enemigos:** los clips movían canales que los perfiles nuevos no tenían (púas y núcleo del Fragmento urbano y la Cuchilla, escudo del Patrullero, mandíbula y núcleo del Hongo Veloz del Acto II): ahora existen y el aviso se ve. Además, todos los enemigos con malla muestran un destello luminoso que late durante el aviso (el tinte rojo apenas se notaba sobre arte rosa o rojo).
- **Mapa:** la imagen rasterizada usaba 8 px/u con un máximo de 2048 px, así que desde x ≈ 187 (mitad del Acto II y todo el Acto III) se aplastaba contra el borde; ahora la resolución se adapta al tamaño del mundo. El mapa geográfico de pausa dibuja las 21 salas del Acto III en su sitio (comprobado con la imagen generada).
- **Rendimiento (modo batch, orientativo):** 22–23 fps de media tanto en el Acto I y II como en las salas del Acto III; el Acto III no es más pesado. Las cifras reales deben medirse en la build en el equipo del jugador.
- **Fallo real corregido:** tras un fotograma largo (carga, recolector de memoria) los «muelles» de inercia de brazos, cabeza y espada podían volverse inestables y dejar los ángulos en NaN, rompiendo el rig para siempre. Paso de tiempo limitado y recuperación si aparece un NaN (`CutoutAnimator2D`).
- **Test:** `InnerAbyssAct3PolishTests` (mapa, sonidos, avisos de enemigos con capturas, tiempos de fotograma).

### Incremento 5 — C22–C25, Distrito del Silencio (2026-11-23)
- **Salas:** C22 Calle del Eco (escena 19 y una línea según la decisión del Acto II, sin ramas; una **vena** lleva a ambos hasta la Enfermería Celular C11 y de vuelta) · C23 Jardines Marchitos (una familia pide ayuda, escena 20; terraza con mutágeno; cae a C24) · C24 Enfermería en Crisis (escena 21) · C25 Salida del Silencio (escenas 23 y 24, la ciudad detrás y la puerta hacia el Santuario del Pulso). Circuito C22↔C23↔C24↔C22; todos los escalones obligatorios son de un salto.
- **El intento de cura** (`HealingAttempt2D`, obligatorio y canon, no una elección): diálogo del guion → pulso de Cero (vuelven color, luz y un acorde de esperanza) → silencio y una grieta verde → «Funcionó... ¿Kael?» → la grieta se extiende por suelo y paredes, los enfermos se tiñen de verde, Kael sostiene en cian la salida oeste mientras los evacúan → «Lo sé. Pero tienes que parar.» El flag `A3_HealingAttemptDisasterComplete` se pone **solo al terminar** (atómico) y se guarda; si se sale a medias, la escena se repite entera.
- **Mundo alterado y persistente:** cada sala tiene versión sana y enferma (`FlagPresence2D`: entradas y decorado con `requiresFlag` / `hideFlag`): tiendas y cápsulas apagadas, membranas verdes, flor luminosa caída, grietas verdes y dos charcos de **plaga verde** (dañan, se saltan) en la enfermería; los enfermos y la familia desaparecen de sus salas y aparecen como refugiados en C22. Todo se reconstruye al cargar la partida.
- **Silencio:** en el distrito tras el desastre la música queda casi ausente (contexto `Silence`); el cierre suena con una frase inacabada del tema de amistad (`FriendshipPhrase`, sintetizada).
- **Orden del guion:** la salida hacia C25 se abre solo después de ver la ciudad en silencio en C22 (escena 22). La puerta del Acto IV queda cerrada con el aviso «Acto IV: en desarrollo»; el mapa sigue abierto.
- **Datos:** `author_act3_zone_e.py` (`act3e`), después de A–D.
- **Test:** caso 5 de `InnerAbyssAct3Tests` (escenas 19–24, vena, la cinemática completa con capturas, flag atómico, recarga desde el guardado, música, puertas).

### Pulido del Acto III tras el cierre (2026-11-23)
- **Recorrido de las 25 salas** (`Act3_Review_EveryRoom`): cada sala tiene suelo donde estar, se captura en tres puntos y se escribe un informe (`Logs/InnerAbyss_Act3Review.txt`) con enemigos, recogibles, personas, puntos de control y brillo. Encontró: solo 14 enemigos en toda la ciudad y tramos largos sin amenaza; las escotillas horizontales se dibujaban como un bloque rojo borroso de 2 u.
- **Escotillas horizontales** (`FlowDoor2D`): ahora una membrana plana del grosor de su colisión.
- **E34 Nexo Infeccioso** (variante `nexus` del organismo enraizado, arte recortado de la lámina de bestiario, solo como referencia): aviso largo y luminoso, ráfaga de tres esporas y charco de contagio verde donde estaba el objetivo; de cerca, un pulso que infecta el suelo a ambos lados. Golpearlo durante el aviso o la ráfaga la corta y lo deja aturdido. Cuatro en la ciudad (pasarela C04, viviendas C09, torre C15, jardines C23), nunca sobre un puzle ni al borde de una plataforma.
- **E35 Autómata de Contención** (variante `warden` del patrullero escudado): pesado, gira despacio (se le puede flanquear), fuerte de frente; alterna la embestida de escudo con un **pisotón** que lanza una onda por el suelo hacia ambos lados (se salta o se atraviesa con evasión) y deja una apertura larga. Dos (Canal del Pulso C10, junto al patrullero escudado; extremo este del Archivo C14), nunca sobre un puzle ni junto a un punto de control.
- **Ritmo:** 22 enemigos en lugar de 14 (`author_act3_pacing.py`, `act3p`); ninguno junto a santuarios, en la plaza, en la arena ni en el distrito tras el desastre.
- **Distrito del Silencio:** los Jardines Marchitos se ven marchitos (flora gris oliva e inclinada, membranas apagadas, manchas verdes en suelo, terrazas y paredes); manchas verdes en la Calle del Eco y membranas verdes en la enfermería tras el desastre.
- **Rendimiento (fallo real):** todo el mapa vive en una escena y cada enemigo de los tres actos deformaba su malla en cada fotograma aunque estuviera fuera de cámara; con 8 enemigos más, el fotograma subió lo bastante como para romper dos tests de movimiento del Acto I y de los laboratorios. Ahora un enemigo que ninguna cámara ve no se deforma (`WarpSprite2D`) y retoma su animación al entrar en pantalla.
- **El Nexo es de verdad enraizado:** no patrulla ni sale despedido al recibir golpes (posición horizontal fija); antes uno se caía de su plataforma.
- **Pendiente de arte:** los dos enemigos nuevos salen de figuras pequeñas de la lámina (≈ 80 px), animadas por deformación de malla; el arte final por piezas sigue pendiente, como en el resto del bestiario.

### Informe de prueba del usuario (2026-11-23/24)
- **Diálogos sin retrato:** solo Luma, Daren, Orven y Sira tenían `Npcs/<Nombre>/portrait.png`; el cuadro buscaba el retrato por el nombre exacto del hablante, así que 13 hablantes de los Actos II–III salían sin imagen («texto flotante»). Ahora cada habitante registra la carpeta de arte con la que se dibuja (`NpcSpeaker2D.ArtFolderOf`) y el cuadro temático usa su retrato; nuevos retratos recortados de su arte (`Citizen`, `CityGuard`, `Healer`). El registro de la Ciudad sigue sin retrato a propósito.
- **Compañero IA** (reproducido con `InnerAbyssCompanionTests`, rutas reales de la Ciudad con traza de decisiones):
  - nunca usaba su doble salto: el motor solo encolaba saltos de la IA desde el suelo, pero el planificador contaba con él → `CharacterMotor2D.TryAutomatedAirJump` y salto aéreo cerca del ápice;
  - se quedaba quieto con el siguiente punto de la ruta justo debajo de un saliente sólido (C22→C24) o justo encima (C15, C24→C25) → baja por el borde seguro manteniendo el lado elegido / sale de debajo para poder saltar;
  - encajado en la esquina de una plataforma (sin suelo, sin caer) no saltaba nunca → retrocede y lo intenta desde el suelo;
  - tras caerse de la ruta miraba un punto inalcanzable → vuelve al último punto pasado a su altura (historial de la ruta);
  - a 5–13 u del jugador y sin avanzar esperaba para siempre (el rescate solo actuaba a > 13 u o en estado «atascado») → vigilante de progreso: 4 s sin acercarse → reagrupe discreto;
  - al pasar de jugador a compañero heredaba memoria de navegación vieja → se borra al cambiar o al ser recolocado;
  - en combate solo golpeaba colocado al milímetro (los enemigos que saltan nunca lo dejaban) → golpea si ya está a su alcance; se acerca directo si está al mismo nivel; esquivaba cada aviso del Nexo justo cuando es su punto débil → ya no; no golpea a un escudado mientras gira.
  - Sin reagrupe: C22→C24, C24→C22, C24→C25, torre C15. Aún con reagrupe discreto (~4 s): las balsas de ácido de C10 (se cruzan con membranas temporizadas), el hueco de membranas apiladas de C22→C23 y una bajada de C18.
- **Enemigos:** al reaparecer en un punto de control solo los jefes y el puzle cooperativo se reiniciaban; los enemigos vivos seguían heridos, desplazados y con el ataque cargado junto al punto de control. Ahora vuelven a su sitio enteros y con un instante antes de atacar; los caídos siguen caídos (sin farmeo).
- **«There are no audio listeners in the scene» (×288):** `SC_Boot` y `SC_MainMenu` tienen cámara pero ningún AudioListener. `AudioListenerGuard2D` garantiza exactamente uno (el de la escena si lo trae; si no, uno propio que sigue a la cámara; apaga los sobrantes). Sin tocar escenas.
- **Mapa:** los nombres de región y de sala eran hijos del contenido del mapa y se escalaban con él, así que se solapaban igual a cualquier zoom. Ahora tienen tamaño constante en pantalla y se colocan por prioridad (región actual y salas cercanas primero); un nombre que chocaría espera a que el zoom los separe.
- Informativos: los avisos `[LevelGeometry2D] hid scene placeholder …` son registros de que se ocultaron sprites `TEMP_*` de la escena (no errores). La advertencia de Visual Studio viene de la preferencia del Editor que apunta a `C:\Program Files\Microsoft Visual Studio\18` (carpeta vacía): ajena al juego; se corrige en *Edit › Preferences › External Tools* eligiendo VS Code (instalado).

## 5c. Acto IV — Santuario del Pulso (en curso)

Fuente: `09_docs/Acto_4/` — guion de producción, mapa técnico de 22 espacios, referencia canónica de Cero y Kael, seis interiores pintados y tres hojas de producción (piezas de plataforma, piezas de decorado y cinco criaturas, con alfa real). Las láminas conceptuales con texto son solo referencia: contienen un jefe «El Núcleo», «El Director» y personajes (Lira, Varo, Nex) que **no son canon** (el jefe final es el duelo Cero contra Kael).

### Auditoría (incremento 1)
- **Encaja con el proyecto:** todo el juego vive en una escena con salas por datos, así que el Acto IV continúa al este de C25 (x ≥ 656), sin escenas nuevas. El guardado protegido previo a D2 ya existe (`SaveSystem.WriteFork` / `GameSession.SaveFork` / `Load(…, fromFork)` con test). Hay bloqueo de Tab (`SetSwitchingAllowed`) y un compañero «retenido» (`CompanionHeld`) reutilizable tras D2. La Sincronía y las compuertas dobles, la estructura de jefe duelista (Guardián del Umbral), los avisos legibles, la reducción de destellos y la escala de texto ya existen. El mapa solo dibuja salas visitadas, así que la ruta no elegida queda oculta sola.
- **Falta construir:** perfil global de finales (independiente de la ranura), persecuciones con derrumbe, duelo con los rigs de Cero/Kael como jefe, cinemáticas de los dos finales, menú «Revive la decisión», ocultar al compañero tras D2.
- **Incompatibilidad a señalar:** el guion supone que al final del Acto III «la Aldea del Flujo está enferma»; el Acto III construido no vuelve a la Aldea. El Acto IV lo evoca con ecos (no muestra a los aldeanos resucitados) y no lo contradice.
- **Arte:** las hojas no son rigs por piezas de Cero y Kael (son ilustraciones frontales); se mantienen los rigs actuales y la inyección se hará con capas superpuestas, como pide el guion.

### Incremento 2 — zona común IV00–IV06 (2026-11-24)
- **Arte de producción** (`cut_act4.py`): limpieza del halo rojo/magenta de las hojas, 63 piezas con nombre (`Npcs/Village/act4/`), 5 criaturas (`Enemies/act4/`), los seis interiores como fondos lejanos con parallax (`bg_1…6`) y el juego de terreno `_act4` (tono rosa de las hojas, brillo del Acto III). Mapas normales para todo.
- **Plataformas ilustradas:** una plataforma puede llevar `art` (pieza de la hoja) en lugar de la superficie generada, con el mismo colisionador y la parte pisable alineada (`GeoPlatform2D.art/artTop/artScale`).
- **Salas:** IV00 Umbral de la Ciudad Herida (IV-01: la cámara mira atrás, a la Ciudad) · IV01 Venas del Último Eco (subida, IV-02; un hueco baja a IV03) · IV02 Galería de las Espadas (IV-03: el grabado de las espadas hermanas, se examina con E) · IV03 Ventrículo Caído (bajada; la arteria de retorno despierta como atajo a IV04) · IV04 Puente de Resonancia (pulsos de presión a su ritmo, IV-04; costra que corta Kael, con el ventrículo como paso lateral; bucle IV01–02–04–03) · IV05 Cámara de los Ecos (IV-05 Aldea, IV-06 Bosque según D1 con línea neutra para partidas sin D1, IV-07 enfermería en sombras) · IV06 Torre de Sincronía (IV-08: ancla diastólica con el Impacto de Kael, válvula sistólica tras el velo con la Infiltración de Cero, y la Sincronía juntos). Todos los escalones obligatorios son de un salto.
- **Ecos** (`EchoInteractable2D`, entrada `echo`): se examinan con E, nunca son recursos; sus líneas eligen sección según D1.
- **Enemigos del Acto IV** (pocos y compuestos): Eco Inmunológico (escudado), Rastreador, Defensor Inyectado (élite opcional), Membrana Errante (voladora en su zona), Brote Infeccioso (enraizado).
- **Música:** contexto propio `Sanctuary` (procedural hasta tener pista).
- **Tests:** `InnerAbyssAct4Tests` (zona común completa) y conteo de salas del Acto IV en el test de núcleo; el test del cierre del Acto III ahora comprueba que la puerta del Santuario se abre.
- **Pendiente de este incremento:** revisión visual humana; el elevador del atajo usa el arte de los elevadores del Acto III.

### Incremento 3 — inyección y decisión D2, IV07–IV08 (2026-11-24)
- **IV07 Atrio de la Inyección:** la ventana de laboratorio y las cápsulas humanas injertadas en el tejido. IV-09 (registro, encuadre de cámara, `KaelInjectionDiscovered`) → IV-10 (Kael se la administra: oleada cian y magenta, tambaleo, rodilla; `KaelInjected`, guardado al terminar) → IV-11 (la discusión). La membrana hacia IV08 solo se abre con la inyección hecha, así que el guardado protegido siempre la incluye.
- **La inyección** (`KaelInjection2D`) es una capa sobre el diseño de Kael, no otro personaje: aura cian irregular de contención, grietas magenta en el torso y el brazo delantero que siguen al rig, y un temblor breve cada pocos segundos que no quita el control. Existe en las dos rutas mientras la partida tenga `KaelInjected`.
- **IV08 Dos Umbrales:** santuario gratuito; al entrar se escribe el guardado protegido previo a la decisión (`PreFinalChoiceSnapshot`, ranura aparte que un guardado normal no toca); IV-12. Dos umbrales rotulados (el de Cero en la cornisa alta, en verde; el de Kael abajo, en cian; ninguno se presenta como el correcto). Pasar cerca no decide nada: E abre una confirmación propia del juego («controlarás únicamente a … hasta el final; podrás revivir la decisión») con «Volver» seleccionado; Esc es «no».
- **Al cruzar:** se comprueba el guardado protegido, se fijan `FinalRouteCero`/`FinalRouteKael` + `FinalChoiceCommitted` y se guarda; IV-13 (la separación: el otro sale por su propia membrana; la de la ruta elegida se abre al terminar). Desde ahí, en esa partida: Tab y Sincronía desactivados, el compañero no está en el mundo ni en el HUD (sus datos de guardado se conservan) y solo se abre la membrana de la ruta elegida. Recargar mantiene la ruta; cargar el guardado protegido vuelve justo antes de decidir (base de «Revive la decisión», incremento 7).
- **C01 / K01:** solo los primeros metros de cada ruta, con marcador de bloqueo (incrementos 4 y 5).
- **Datos:** `author_act4_choice.py` (act4b), a ejecutar después de `author_act4_common.py`. Nuevos tipos de entrada: `injection_scene`, `final_snapshot`, `final_threshold`.
- **Tests:** `Act4_Injection_And_FinalChoice_IV07toIV08` (inyección y su capa, guardado protegido, pasar sin decidir, «Volver», «Cruzar», Tab, HUD, Sincronía, recarga y vuelta al guardado protegido).
- **Pendiente:** revisión visual humana. El gesto del brazo de Kael bloqueando a Cero (IV-11) queda en el diálogo; no tiene animación propia todavía.

### Incremento 4 — ruta de Cero «La creación», C01–C06 (2026-11-24)
- **Recorrido** (todo por encima de y 42; la ruta de Kael irá por debajo): C01 Conducto de Infiltración (dos membranas que solo atraviesa la Infiltración de Cero, IV-C01) → C02 Espina del Huésped (ascenso por apoyos de tejido: escalones de doble salto, una rama frágil y un último escalón que solo alcanza el triple salto; checkpoint al pie, IV-C02) · C03 Fosa de Mutación (opcional: se cae por el hueco del conducto o al fallar la espina; la membrana «restaurada» en verde enfermo, IV-C03, Mutágeno y subida de vuelta) → C04 Arteria Invertida (convergen C02 y C03; un muro frágil que abre la Ruptura) → C05 Derrumbe Verde (persecución, IV-C05) → C06 Antesala de la Espada (silencio, santuario gratuito, la espada hermana, IV-C06). B01 (el duelo) es el incremento 6.
- **Piezas que ceden** (`Crumble2D`, entrada `crumble`): una rama frágil cruje y cae al pisarla y vuelve a crecer a los pocos segundos (nunca bloquea); en una persecución, cada pieza tiembla, se aclara y sisea antes de caer.
- **Persecución por derrumbe** (`CollapseChase2D`, entrada `collapse_chase`): al entrar, el conducto se rompe detrás de Cero (cámara, sacudida, escombros, «No puedo detenerlo... ¡todavía no!»). El frente avanza a 3,4 u/s (Cero corre a 6,5), las piezas avisan ≈1,3 s antes, la cámara adelanta el encuadre en la dirección de la carrera. Si el frente la alcanza o cae al fondo: −1 de vida y vuelta al último checkpoint de la persecución (hay uno intermedio) con la misma ventaja de 7 u cada vez; reintentos ilimitados; si la vida se agota, el flujo normal de muerte reaparece en el mismo checkpoint. Al cruzar la meta: guardado con punto de reaparición posterior y el pasillo queda derrumbado (también al cargar); una derrota posterior no repite la persecución. No hay enemigos entre ese punto y el duelo.
- **Cámara:** `CharacterCameraTarget2D.Lookahead` (adelanto estable y suavizado).
- **Guardado:** al confirmar D2 también se rellena el campo propio de la partida `decisionActIV` (0 Cero / 1 Kael).
- **Datos:** `author_act4_cero.py` (act4c), después de `author_act4_choice.py`; sustituye el esbozo de C01 del incremento 3.
- **Tests:** `Act4_CeroRoute_C01toC06_GreenCollapse` (velos, escalones medidos contra el doble y el triple salto, rama que cae y vuelve, eco de la fosa, Ruptura, persecución: avance, aviso antes de caer, checkpoint intermedio, golpe con −1 de vida y la misma ventaja, piezas restauradas, meta, guardado, pasillo sellado, antesala, recarga después de la persecución). Acto IV + núcleo: 19/19.
- **Pendiente (ruta Cero):** revisión humana de la dificultad real de la persecución con mando y teclado (la velocidad se eligió por cálculo, no por playtest); la Infiltración no se usa dentro de la persecución (solo en C01) para no depender de energía a mitad de carrera.

### Incremento 5 — ruta de Kael «El ciclo continúa», K01–K06 (2026-11-24)
- **Recorrido** (por debajo del mundo de Cero; solo doble salto, ≤ 3,84 u por escalón): K01 Cámara de Contención (IV-K01, primera membrana de contención) → pozo → K02 Columnas del Pulso (subida alrededor de la columna radial con una membrana que exhala sobre la cornisa, IV-K02) · K03 Fosa de los Mandatos (opcional: el registro de la inyección, IV-K03, Mutágeno, pozo de vuelta) → K04 Anillo de Presión (costra del Corte purificador; ancla del Impacto que despierta la columna hacia el conducto, sin válvula alternativa) → K05 Derrumbe Cian (persecución, IV-K05) → K06 Último Respiro (santuario gratuito, IV-K06). B01 en el incremento 6.
- **Membranas de contención** (`PressureGate2D`, entrada `pressure_gate`): exhalan una onda de presión con aviso (se hinchan, brillan, sonido) a ritmo fijo. La barrera de Kael contra la onda abre la membrana 1,5 s; un parry, 2,8 s; una onda sin defender quita 1 de vida y empuja. Nunca se cierran sobre Kael. Primera vez: aviso en pantalla con la explicación.
- **Persecución cian:** el mismo sistema que la de Cero, más lenta (3,0 u/s, Kael corre a 5,6), con dos membranas en el camino; checkpoint intermedio antes de la primera.
- **Arreglos:** al cargar una partida tras D2, la reaparición coloca al protagonista de la ruta (antes colocaba siempre a Cero); `GeoMover2D.noLever` para elevadores que solo despierta otra mecánica.
- **Datos:** `author_act4_kael.py` (act4k), después de `author_act4_cero.py`. **Tests:** `Act4_KaelRoute_K01toK06_CyanCollapse`. Acto IV + núcleo: 20/20.
- **Pendiente:** revisión humana (ritmo de las ondas y de la persecución con mando).

### Incremento 6 — B01, el duelo Cero contra Kael (2026-11-24)
- **B01 · Cámara de las Espadas Hermanas** (x 1006–1040): suelo estable sin trampas, el corazón latiendo al fondo como presencia (no es un jefe), Cero entra desde la cornisa de C06 y Kael a ras de suelo desde K06; un sello cierra ambas entradas al empezar. Las 22 salas del Acto IV existen.
- **El rival es el otro protagonista de verdad** (`FinalDuel2D` / `DuelRival2D`): el compañero oculto desde D2 vuelve como rival con su propio rig, su espada y, Kael, la inyección; sin clones. Tab, la Sincronía y el retrato del compañero siguen apagados. Barra de jefe con subtítulo por fase.
- **Ruta Cero, Kael como jefe** — Fase I «Las espadas hermanas»: corte protector de dos tiempos, embestida con guardia (frente protegido, espalda expuesta al acabar), guardia anunciada (golpearla provoca su réplica; esperarla deja una apertura), golpe de suelo con ondas. Fase II «Mandato impuesto»: la grieta de la inyección se abre, barrera de contención más amplia (la espada rebota; Infiltración o Ruptura la rompen y lo aturden; o se espera), anillo de Impacto que recorre el suelo (se salta).
- **Ruta Kael, Cero como jefe** — Fase I «La movilidad aprendida»: embiste con corte marcado, caída en picado sobre una marca que se fija antes de caer, pulso infeccioso radial (la barrera lo para), infiltración breve entre dos puntos marcados. Fase II «Virus consciente»: aura y marcas verdes, línea de Ruptura anunciada, resonancia (dos embistes, nunca más).
- **Reglas comunes:** cada ataque tiene pose, color y sonido de aviso y una ventana de castigo; las colisiones son reales (guardia, parry y evasión del jugador funcionan); sin lectura de controles. Transición de fase única y breve (F02, una vez por partida). **F03:** el rival nunca cae antes del último choque (aviso más largo, embiste a través de la arena); sobrevivido, queda abierto y un golpe normal lo decide; sin QTE. Morir repite solo el duelo desde la boca de la arena, con todo reiniciado.
- **Guardado:** `FinalDuelWon`; la vida del rival no se guarda como la del protagonista.
- **Datos:** `author_act4_duel.py` (act4d), después de `author_act4_kael.py`. Entrada nueva `final_duel`. **Tests:** `Act4_Duel_CeroRoute_KaelIsTheRival`, `Act4_Duel_KaelRoute_CeroIsTheRival`. Acto IV + núcleo: 22/22.
- **Pendiente:** revisión humana del ritmo y la dificultad del duelo; las cinemáticas de caída y los finales son el incremento 7 (ahora el rival queda arrodillado y la partida se guarda).

### Incremento 7 — los dos finales y «Revive la decisión» (2026-11-24)
- **Final de Cero, «La creación»** (`FinalEnding2D`): FC-01 Kael intenta alzar la espada y Cero la desvía; FC-02 la mano tendida del Acto I en espejo, que Kael ya no puede tomar, y el golpe breve y sobrio bajo un velo (sin violencia gráfica); FC-03 Cero recoge la espada de Kael y sostiene las dos (imagen narrativa, no un arma nueva), la cámara muestra el corazón gastado; FC-04 montaje: vasos abandonados, la luz verde en los conductos, el último límite del organismo y el mundo humano como siluetas abstractas que se apagan, con «Quería ser aquello que los salvara»; FC-05 Cero solo con las dos espadas, pulso verde lejano, **FINAL — LA CREACIÓN**.
- **Final de Kael, «El ciclo continúa»**: FK-01 detiene el golpe automático del mandato; FK-02 le tiende la mano y Cero se deshace en luz verde, consciente hasta el final; FK-03 la inyección se calma, «Esta decisión... sí es mía», y sella los vasos centrales con toda la energía inyectada (se sacrifica, sin ambigüedad); FK-04 montaje: el núcleo late estable, los corredores de los actos anteriores se iluminan débilmente, la Aldea podría volver a crecer; FK-05 un laboratorio humano abstracto (monitores, siluetas lejanas, una cápsula con una muestra verde nueva: otra creación, nunca Cero), **FINAL — EL CICLO CONTINÚA**.
- **Pantalla final** (`AbyssEndingScreen`): velo, láminas del montaje con cruce, un subtítulo cada vez (respeta la escala de texto), título y menú final: **Revive la decisión** (carga el guardado protegido previo a D2 de esa ranura y despierta en los Dos Umbrales con los dos protagonistas y Tab), **Créditos** y **Menú principal**. Con «reducir destellos» los cortes van a negro en vez de a blanco.
- **Perfil global de finales** (`EndingsProfile`, `endings.json` junto a las ranuras, escritura atómica): `EndingCeroUnlocked` / `EndingKaelUnlocked`, independientes de la ranura; además la ranura guarda el final visto (`endingsCompleted`, `FinalEndingSeen`). El guardado protegido nunca se borra.
- **Reanudación:** si se cierra el juego entre el duelo y el final, al volver a B01 el final se reproduce desde FC-01 / FK-01.
- **Tests:** `Act4_Ending_CeroRoute_LaCreacion_AndReviveTheDecision`, `Act4_Ending_KaelRoute_ElCicloContinua`. Acto IV + núcleo: 24/24.
- **Pendiente:** revisión humana del ritmo de las cinemáticas; el menú principal aún no muestra qué finales están desbloqueados (el perfil ya existe); el montaje usa láminas generadas para el mundo humano y el laboratorio (formas abstractas, sin arte específico).

### Incremento 8 — pulido y QA (2026-11-24)
- **Menú principal:** línea «FINALES VISTOS · …» leída del perfil global de finales.
- **Tests:** perfil de finales (global, no se borra al eliminar una ranura, escritura atómica); la preparación de los tests del Acto IV marca el objetivo del Acto I ya cumplido (las capturas muestran el estado real).
- **Suite completa en Unity batchmode: 55/55** (Actos I–IV, núcleo, compañero, enemigos, jefes). Paquetes del usuario restaurados idénticos.
- **Build de Windows** regenerado con el Acto IV en `A:\Unity_Projects\InnerAbyss2D_Builds\Windows` (Build Finished, Result: Success).
- **TASKS:** F7-04 y F8-01 pasan a «En progreso» (implementados con tests; falta la prueba humana).
- **Pendiente para la revisión humana del Acto IV:** dificultad real de las dos persecuciones y del ritmo de las ondas de presión; ritmo y legibilidad del duelo en ambas rutas; ritmo de las cinemáticas de los finales; el gesto del brazo de Kael en IV-11 solo está en el diálogo; las láminas del mundo humano y del laboratorio son abstractas generadas. Observación ajena al Acto IV: el generador de oleadas del Acto I anuncia «SEÑAL INMUNE DETECTADA» si se salta desde el inicio de la escena a otra zona sin cargar partida (solo ocurre en los tests).

### Ayuda temporal para pruebas — «PROBAR UN ACTO» (2026-11-25)
- Botón **PROBAR UN ACTO** (esquina inferior derecha del menú principal) → lista de puntos de inicio: Acto I (desde el principio), Acto II (entrada del Bosque), Acto III (llegada a la Ciudad), Acto IV (IV00), Dos Umbrales (antes de D2), ruta de Cero (C01), ruta de Kael (K01), duelo de Cero (Antesala) y duelo de Kael (Último Respiro); interruptor de D1 (contener / regenerar) para los Actos III y IV.
- `ActSelect2D` prepara **siempre la ranura de pruebas** (nunca las del jugador): lo anterior queda vivido (las mismas listas de flags que usan los tests), se desbloquean las habilidades y poderes de los actos anteriores y se despierta en el punto elegido; en las rutas del Acto IV también se escribe el guardado protegido previo a D2 para que funcione «Revive la decisión».
- Test `ActSelect_StartsAnyActInTheTestSlot` (menú → Acto III, y Acto II, ruta de Kael, duelo de Cero; la ranura del jugador intacta). Build de Windows regenerado.
- **Temporal:** retirar antes de la versión final (botón en `AbyssMainMenu`, `Scripts/Gameplay/ActSelect2D.cs`).

### Ruta de Cero y final «La creación» — huida, duelo y epílogo (2026-11-25)
Encargo «ACTO IV: RUTA DE CERO Y FINAL «LA CREACIÓN»». Punto de recuperación: etiqueta `recovery/pre-cero-escape-v2`. Prioridad seguida: huida y checkpoints → duelo y expresiones de Kael → las siete escenas del epílogo.
- **Huida (C05 «Derrumbe Verde»), commit c2f680b:** el pasillo de 59 u pasa a **seis tramos conectados A–F (10 secciones encadenadas, ~564 u)** que cambian de dirección: A → primer colapso · B ↑ ascenso vascular · C1 → puente · C2 ↓ descenso de las membranas (trozos que caen con aviso) · D → Infiltración (velo denso) y Ruptura (pared frágil), nodos de energía · E1 ↑ ascensor y corriente · E2 ← · E3 ↓ · F1 ↓ el suelo cede (losas que se agrietan al pisarlas) · F2 ← la última carrera hasta la Antesala (C06, ahora al este de B01: las dos bocas del duelo son simétricas). Frentes de 2,9 a 4,8 u/s; checkpoint en cada cambio de tramo y a mitad de tramo; la energía se rellena al reintentar; mirada de cámara a cada nueva dirección y plano general al final. `CollapseChase2D` generalizado en secciones (`collapse_section`, `falling_hazard`, losas `crumble` sólidas). Persecución de Kael 3,0 → 3,6 u/s.
- **Escenas con dirección** (`CinematicScript2D`, `AbyssCinemaOverlay`): bandas de cine, primeros planos ilustrados que respiran y se acercan despacio, aspecto de recuerdo (velo claro) para la mano del Acto I, silencios (`#pause`), oleadas de la inyección (`#surge`), música (`#music`) y poses del rig (`#anim`). Las líneas de Kael con `mood` muestran su expresión. **Se omiten** manteniendo Esc / Intro / Start 0,8 s («Mantén Esc para omitir»): la escena cuenta como vista y el estado de la historia se aplica igual.
- **Antes del duelo (IV-C07 / IV-K07):** mismos diálogos del guion (no se sustituye ninguno; solo se añadieron pausas y expresiones): silencio y siluetas, «Te... veo» (agotamiento), la mano que intenta repetir el gesto del Acto I (recuerdo `pose_help_up`) y se cierra, la inyección («Contener...», pérdida de control), «Entonces... haz que se detenga» (dolor). Ruta Kael: tristeza, pérdida de control, determinación. F02 con dolor. Durante el combate: un primer plano pequeño de Kael en la esquina opuesta al rival en el choque final (no tapa la acción).
- **Expresiones de Kael** (12, `Resources/Characters/Kael/expressions`) y **poses** (11, `Resources/Cinematics/Kael`) recortadas de `09_docs/final kael` (rembg, cajas manuales); los bustos se refinaron (sin fragmentos vecinos, sin halo, ×2, borde suave, corte inferior difuminado).
- **Final de Cero en siete escenas** (`FinalEnding2D`, C1–C7, láminas en `Resources/Cinematics/LaCreacion`): C1 la caída de Kael (FC-01/FC-02 del guion, la mano tendida, el golpe bajo un velo, Kael se deshace en pétalos) · C2 las espadas hermanas (las dos en vertical, la lágrima) · C3 la liberación de la infección · C4 los científicos (sala, embrión, cápsula, monitor, alarma, estallido, pasillo vacío) · C5 las ciudades humanas (ciudad viva al atardecer → ruinas → panorama en tres capas con paralaje, «Quería ser aquello que los salvara») · C6 la caída del planeta · C7 Cero, el único superviviente (recuerdos y título **LA CREACIÓN** — «Cero sobrevive. Lo ha perdido todo.»). Pantalla final con planos en capas (escala y desplazamiento), fundidos cruzados, partículas (brasas, pétalos, ceniza, esporas) y pulso de alarma (suave con «reducir destellos»). Omitir el final deja el mundo como lo deja el final (espada recogida, Kael caído), guarda, desbloquea el final y muestra el menú; «Revive la decisión» intacto.
- **Textos nuevos (no están en el guion, marcados como propuesta):** los subtítulos de los científicos «La señal ya no responde a la contención.» y «Ya no podemos contenerlo.»; el subtítulo del título.
- **Tests:** `Act4_Duel_CeroRoute_KaelIsTheRival` (≥ 4 primeros planos de Kael en la escena, capturados), `Act4_Ending_CeroRoute_LaCreacion_AndReviveTheDecision` (C1…C7, ≥ 18 planos, capturas de cada plano), nuevo `Act4_Ending_CeroRoute_SkipKeepsStoryAndSave` (omitir la escena del duelo y el final a mitad de C4 conserva flags, guardado, final desbloqueado, espadas y título), la ruta de Cero recorre las 10 secciones de la huida.
- **Pendiente (revisión humana obligatoria):** duración real de la huida con mando (sin errores ronda 2,5–3 min; los 5–8 min del encargo dependen de reintentos: no verificado); dificultad y ritmo de los frentes; ritmo de la escena previa al duelo y del epílogo a velocidad normal (las capturas de los tests van aceleradas); no hay rampas ni plataformas inclinadas; la «ciudad viva» de C5 es una lámina pintada por código (siluetas al atardecer), no arte del usuario; los bustos proceden de una hoja de ~350 px por expresión y se ven algo blandos a pantalla completa.

### Ruta de Kael «El ciclo continúa» — huida, duelo y final en ocho escenas (2026-11-26)
Encargo «RUTA DEFINITIVA DE KAEL: EL CICLO CONTINÚA» + material de `09_docs/final kael_` (17 láminas). Punto de recuperación: etiqueta `recovery/pre-kael-route-v2`.
- **Arreglo en la huida de Cero (tramo E1):** entre el final de D (y 61) y el pie de la arteria (y 55) había un foso de 11 u sin salida en x 1158–1166; quien caía allí no llegaba al ascensor y el derrumbe lo alcanzaba (captura del usuario). Ahora es un escalón de 2,6 u; el ascensor espera más abajo (pausa 2,6 s) y siete repisas en zigzag (≤ 4,4 u) suben por la arteria aunque el ascensor esté arriba. El test lo recorría con teletransportes y no lo detectaba.
- **Huida de Kael (K05 «Derrumbe Cian»)**, `author_act4_kael_escape.py` (act4ke, se ejecuta el ÚLTIMO): del pasillo de 50 u a **seis tramos A–F en 12 secciones encadenadas (~900 u de recorrido)** por debajo del mundo de Cero (el sector crece hasta y −100 y x 1340): A «El santuario se rompe» (el pecho, la rodilla, el derrumbe; cinco bandas que ceden una tras otra → ← → ← →), B «Ascenso defensivo» (↑ repisas ≤ 3,4 u, estantes de descanso, vainas que escupen), C «Los puentes que desaparecen» (→ ruta alta de puentes que ceden por su peso o con el frente, ruta baja con membrana; se unen), D «Descenso fracturado» (↓ dos placas de Impacto, repisas que caen, un bolsillo lateral con energía, una corriente que le deja bajar controlado, más rápido que el frente), E «Purificación y contención» (→ dos costras de Corte purificador, membrana y ondas de barrera, un anclaje de Impacto que despierta la columna), F «La última contención» (↑ la gran onda y una corriente, ← la larga banda bajo el mundo de Cero con huecos para dash, nervaduras, vainas, ondas, costra y membrana; el anclaje despierta la última columna y Kael sube por el suelo de K06 mientras el conducto se derrumba detrás). Frentes de 2,3 a 4,3 u/s (adaptados a Kael), checkpoint en cada cambio de tramo y a mitad; nodos de energía antes de cada poder obligatorio y la energía se rellena al reintentar. Checkpoint automático y guardado en K06, antes del duelo.
- **Peligros nuevos** (`KaelEscapeHazards2D.cs`): `SpitPod2D` (vaina que escupe al personaje activo con aviso de 0,85 s: la guardia lo bloquea, un parry lo devuelve y da energía) y `CollapseWave2D` (onda del derrumbe con aviso que solo para la barrera; «gran onda» con temblor y aviso). Entradas `spit_pod` y `collapse_wave`.
- **La inyección** (`KaelInjection2D`): `Seize` (el mandato toma su cuerpo: energía cian que sube de la cadera a la espada, la espada tiembla, los ojos se vuelven cian, una pose del rig), `Regain`, `ChestPulse`, `Resume`. Nuevas animaciones del rig de Kael (`abyss_clips.json`): `clutch_chest`, `kneel_pain`, `resist_arm`, `rigid`, `rise_slow`, `heavy_breath`, `sword_plant`, `discharge_prepare`, `discharge`, `reach_down`, `hand_suspended`. Direcciones nuevas de escena: `#shot`, `#seize`, `#regain`, `#pulse`. La intro de una huida puede ser una escena con `#reveal` (antes/después de mostrar el derrumbe).
- **Antes del duelo (IV-K07):** plano general de la arena, Kael agotado, Cero, miradas y silencios, la inyección, Kael luchando con su espada, Cero que comprende, el último intento y el mandato que lo toma; diálogos del guion sin cambios.
- **Duelo, ruta de Kael:** nuevo ataque de Cero en fase II, `SkyDash` (triple salto visible, marca fijada en el suelo, picado en diagonal, aterrizaje abierto al castigo).
- **Final de Kael en ocho escenas** (K1–K8, láminas en `Resources/Cinematics/ElCiclo`, recortadas con `cut_kael_ending.py`): K1 la derrota de Cero (el mandato le obliga, detiene su brazo, la espada cae; FK-01) · K2 el último encuentro (de rodillas junto a Cero, el recuerdo de la mano del Acto I, ahora la tiende él; FK-02) · K3 Cero desaparece en seis pasos (la infección se suelta, la figura pierde consistencia, la mano se vuelve translúcida, Kael intenta sostenerla, las partículas suben, silencio) · K4 la recuperación de la voluntad (el mandato intenta tomarlo todo, el núcleo de energía, se levanta, recoge la espada; FK-03) · K5 el sacrificio (al centro del Núcleo, clava la espada, acumula, resiste el dolor, abre los brazos, barreras cian, purificación y disolución) · K6 el organismo se recupera (núcleo, corredores, Bosque, Aldea, nueva vida) · K7 los científicos · K8 la cápsula nueva (silueta y núcleo de luz, latido como el del Acto I, oscuridad, **EL CICLO CONTINÚA**). Omitible; guarda y desbloquea el final; «Revive la decisión» intacto.
- **Textos nuevos (propuesta, no están en el guion):** «La energía de contención recorre el organismo.» y «El Bosque Respirante vuelve a respirar.» Los demás subtítulos son los de FK-04/FK-05 ya presentes.
- **No usado del material:** las viñetas del planeta destruido y la versión «La contención» (Kael sobrevive) contradicen el encargo y el guion.
- **Ayuda de pruebas:** «PROBAR UN ACTO» ofrece también «Huida de Cero» y «Huida de Kael».
- **Rendimiento (afectaba a todo el juego):** cada peligro de las huidas (vainas, ondas, caídas de rocas) buscaba su sección con `FindObjectsByType` en cada frame. Con ~45 peligros, los frames se ralentizaban en todos los actos y fallaban tests sensibles al tiempo de los actos I y III (localizado por bisección del JSON). `CollapseChase2D.Find`/`InGroup` usan ahora un registro de secciones activas. Además, la cuadrícula de roca puede anclarse (`cave.anchorX/anchorY`) para que ampliar el mapa no desplace la roca de otros actos. Con la huida, el mundo tiene ~16 % más objetos (5212 componentes activos, 11 254 renderers) y, como todo el mapa vive a la vez, el frame subió de 12,1 a 14,3 ms (medido en modo batch); el test del compañero en la torre C15 empezó a fallar. La decoración animada (`DecorAnimator2D`, 2335 piezas) y las piezas de la Aldea (`VillagePiece2D`) ya solo se animan cerca de la cámara (`ViewCull2D`), igual que las motas: 12,3 ms con el mapa ampliado.

### Música de Kevin MacLeod y rendimiento a 60 fps (2026-11-27)
- **Música (CC BY 4.0, atribución obligatoria).** Las 15 pistas de Kevin MacLeod (incompetech.com) elegidas en `09_docs/Soundtrack_References/SOUNDTRACK_INDEX.md` se importan sin modificar, una copia por pista, en `Resources/Audio/Music/km_*.mp3`. Se reproducen en streaming, como Vorbis y sin precarga (`Editor/Tools/MusicImportRules.cs`). Los MP3 de `09_docs` siguen intactos. Las bandas sonoras comerciales son solo referencia y no se importan.
- **Asignación por contexto** (`MusicDirector2D`, que sigue siendo el único reproductor):
  - **Acto I:** Long Road Ahead; en la Aldea del Flujo, Ascending the Vale.
  - **Acto II:** Ascending the Vale en el Bosque; Fairytale Waltz en las Membranas y el Corazón de Esporas.
  - **Acto III:** Colorless Aura en la ciudad; Cryptic Sorrow en los Laboratorios. El Silencio tras el desastre sigue sin música.
  - **Acto IV:** Halls of the Undead en IV00–IV06. Rising Game en el Atrio, las rutas y las antesalas. Despair and Triumph tras la inyección, en los Dos Umbrales.
  - **Jefes:** Five Armies, The Descent y Division.
  - **Duelo:** Halls of the Undead en la fase I y Rising Game en la fase II.
  - **Huidas:** Feral Chase para Cero y Chase para Kael.
  - **Finales:** Cero con Despair and Triumph; Kael con At Rest en K1–K5 y Rains Will Fall en K6–K8.
  - **Propuesta:** el reparto Aldea/descubrimiento y el corte tensión/tragedia del Acto IV (x 802 y 852, bandera `KaelInjected`) los propuse yo; el índice no los fija.
- **Transiciones** que responden a eventos reales:
  - La pista entra y sale con el combate de jefe; en la fase II de un jefe hay un breve hueco de volumen.
  - La música de huida va del aviso del derrumbe hasta 5 s después de la última sección.
  - Durante la muerte, la pista baja y queda congelada, así que el reintento no la reinicia.
  - También baja en pausa (35 %), diálogo (60 %), cinemática (75 %) y combate cercano (80 %).
  - En el menú principal se apaga.
  - Al volver a una región, su pista sigue donde iba; un cambio de sala no la reinicia.
  - El volumen sigue la opción MÚSICA.
- **Créditos:** la pantalla CRÉDITOS (`AbyssCredits.cs`) y `09_docs/CREDITOS_MUSICA.md` muestran título, autor, licencia y enlace de cada pista. Las 15 páginas de origen se comprobaron en navegador. Las pistas CC0 que se listaban antes nunca estuvieron en el proyecto.
- **Rendimiento (build de Windows, 1920×1080, RTX 3050 Laptop, i5-12450H):**
  - **Antes:** ~12,5 ms de CPU por frame (p95 hasta 21 ms) de los 16,7 ms disponibles. El Editor se quedaba sin margen.
  - **Causa:** el mundo entero está cargado a la vez. Unas 2600 piezas de decoración y de la Aldea tenían su propio `Update`, ~65 enemigos pensaban en cada paso de física, 80 sombras lanzaban rayos y las piezas del derrumbe se comprobaban fuera de cámara.
  - **Arreglo:** `ViewTicker2D` anima solo la decoración cercana a la cámara. Los enemigos lejanos duermen (`WaveEnemy2D.Dormant`; despiertan a 34 u o al entrar en cámara, con sentidos de ≤ 8 u). Las sombras, la animación de enemigos y las piezas frágiles no trabajan fuera de vista.
  - **Después:** ~7 ms de CPU (p95 7,7–8,9 ms) y 60 fps estables en los 8 puntos medidos: los cuatro actos, los Dos Umbrales, las dos huidas y el duelo.
  - **Pendiente de confirmar:** con la ventana en segundo plano hubo tirones aislados de ~0,5 s, sin relación con la CPU ni con el GC; falta comprobarlos jugando con la ventana activa.
- **Tests:**
  - `InnerAbyssMusicTests`: importación y tabla; en juego, los actos desde «PROBAR UN ACTO», salas sin reinicio, reanudar, cinemática, pausa, volumen, muerte y reintento, y menú. El audio suena de verdad en batchmode.
  - `InnerAbyssPerformanceTests`: el mundo fuera de cámara duerme.
  - Comprobaciones de música añadidas a los tests de los tres jefes, las dos huidas, el duelo y los dos finales.
- **Pendiente:** la escucha humana de la mezcla (volumen relativo de las 15 pistas, el bucle de cada una, la música bajo efectos y diálogos) y una pista para el menú principal, que ahora no tiene ninguna asignada.

### Efectos de sonido y visuales de las bibliotecas CC0 (2026-11-28)
- **Recursos:** 84 sonidos CC0 (Kenney, bart, EZduzziteh) en `Resources/Audio/Sfx/` y 13 hojas de efectos CC0 en `Resources/Fx/`. Las hojas se hicieron a partir de 9 recursos de la biblioteca y se convirtieron a blanco para teñirlas en el juego. Están descritas en `sfx_bank.json` y `fx_bank.json`, y se generan con `.claude/skills/enemy-boss-animation/tools/prepare_fx.py`.
- **Sistemas:**
  - `Sfx2D`: el único canal de efectos, con voces reutilizables, límite por señal, variación de tono, paneo y fondo de ambiente por acto.
  - `Fx2D`: efectos reutilizables, con límite de 80, nunca fuera de cámara y con «REDUCIR DESTELLOS» respetado.
  - `CharacterFeedback2D` y `EnemyFeedback2D`: responden a eventos reales, nunca a pulsaciones.
  - `ActAmbience2D`: burbujas (I), esporas (II), polvo y laboratorios (III), energía y latido (IV).
- **Integración:**
  - las señales de `BossAudio2D` usan muestras reales cuando existen;
  - las opciones tienen dos volúmenes nuevos, INTERFAZ y AMBIENTE;
  - la música no se tocó.
- **Detalle:** en `09_docs/SFX_VFX_REPORT.md`.
- **Pendiente:** la escucha humana de todos los sonidos y de la mezcla, y la lectura de los efectos a velocidad normal con mando.

### Pulido final y build de entrega (2026-11-30)
Encargo «Pulido final, integración selectiva y build de entrega». Punto de recuperación: etiqueta `recovery/pre-entrega` (`a411581`). Informe: `09_docs/INFORME_ENTREGA_2026-11-30.md`.
- **Recursos de la segunda colección (`09_docs/Visual_Audio_Enhancements/`):**
  - Integrados: barrera de Kael en bucle con apertura y cierre, medias lunas de los tajos, máscara de fundido para la desaparición de Cero, rugido del Centinela, respiración de la Madre y acentos de agua, hojas y viento.
  - Descartados: rugido de 7 s, respiración de 0,67 s, humo, máscaras de ruido y Shader Graph (importa sin errores, pero no hace falta).
- **Kael:**
  - `KaelWardVfx2D`: la burbuja dura exactamente lo que la barrera y se dibuja detrás de él.
  - Sacrificio K5: nueva liberación de contención (`ContainmentRelease`) en lugar de la desintegración.
- **Cero:** tajo verde ligero; en K3 se deshace en hebras (`SpriteMask` con `fx_melt`).
- **Menús:**
  - «PROBAR UN ACTO» solo en el Editor, builds de desarrollo o con `-innerabyss-actselect`.
  - A acepta y B vuelve en los menús; Esc y B cierran Opciones, Créditos y ranuras; B cierra pantallas en el juego.
  - Música del menú.
- **Pruebas:**
  - Suite completa del 30/11: 65/67, con todos los `InnerAbyssDeliveryTests` en verde.
  - Test de enemigos del Acto I: corregido. Contaba como atascados a los enemigos dormidos fuera de cámara.
  - Test de tentáculos del parásito: sigue intermitente con fps muy altos; ya lo era antes de la entrega.
    - Corregido el latigazo al girarse: la cuerda ahora se refleja con el sprite.
    - Queda una fuente sin identificar.
- **Rendimiento:** build con sonda, ya borrada: CPU de 7,1 a 8,1 ms por frame y 60 fps en 7 de 8 puntos; los tirones de unos 0,5 s coinciden con Windows bloqueado o la ventana sin foco.
- **Build de entrega:** `InnerAbyss2D_Builds/Entrega_2026-12-01/`, regenerada con la corrección de los tentáculos. Se conserva la del 30/11.
- **Pendiente:** partida humana con mando físico, navegación de la build y escucha de los sonidos nuevos. Revisar los tentáculos del parásito con un monitor de 144 Hz o más.

## 6. Errores encontrados y corregidos

| Fecha | Síntoma | Causa | Arreglo |
|---|---|---|---|
| 2026-11-17 | Costura horizontal en el fondo de la arena | La capa de primer plano repetía su textura al alejar la cámara | Se escala entera (`DeepBackdrop2D.cs`) |
| 2026-11-18 | Retrato negro al hablar con NPC | Solo Cero y Kael tenían retrato | Retratos recortados de las fichas |
| 2026-11-18 | Enemigos atascados o cayendo sin fin | Patrulla sin vuelta posible; zonas mortales solo para protagonistas | Reubicar territorio; muerte al caer |
| 2026-11-19 | La corriente no levantaba al personaje | La gravedad superaba la aceleración | La corriente compensa la gravedad |
| 2026-11-19 | El terreno del Acto II seguía rojo | El tinte por vértices no cambia el tono de una textura roja | Texturas `_act2` por región; bandas partidas por región |
| **2026-11-20** | **No se podía entrar al Acto II** | Al cruzar la arena tras el Centinela saltaba la pantalla de resultados del Acto I, bloqueaba el control y tenía «MENÚ PRINCIPAL» seleccionado | El cierre del Acto I es un aviso discreto + guardado, sin bloqueo (`Act1GameFlow2D.cs`); tests de regresión (Acto II y jefe) |
| **2026-11-20** | **Tras la puerta de la arena, un muro invisible frenaba al jugador (x ≈ 90)** | La escena original conservaba el límite «Right boundary» (x 90, 0,6 × 44) del Acto I; el test anterior teletransportaba y no lo detectó | Se desactiva desde los datos del nivel (`geometry.disable`, en `author_act2_zone_a.py`); el test de regresión ahora cruza A01 caminando, sin teletransportes |
| **2026-11-21** | **Las puertas y compuertas se podían saltar por encima** | Su muro tenía altura fija y no llegaba al techo | Al cargar, el muro crece hasta el primer techo sólido (`PassageSeal2D` en `FlowMechanisms2D.cs`); cortina de zarcillos visible en la parte añadida. También las entradas selladas de las dos arenas de jefe |
| **2026-11-21** | **Se podía salir del mundo** | Sin límites en los extremos (p. ej. el muro final de D04 solo llegaba a y 33) | Paredes invisibles en los extremos del mapa, techo y red de caída bajo todo (`LevelGeometry2D.WorldEdges`); vigilancia en `GameplayDirector2D`: fuera de todas las salas → vuelve al último suelo firme |
| **2026-11-21** | **Muerto, se seguía controlando al personaje con la pose de muerte** | Cambiar de personaje no comprobaba si el otro estaba caído (y terminar un diálogo reactivaba el cambio) | Un personaje caído siempre tiene el control bloqueado (`CharacterMotor2D.IsDowned`); no se puede cambiar a un cuerpo caído; vigilancia que inicia la secuencia de muerte si hiciera falta |
| **2026-11-21** | **Jefes fáciles que atacaban puntos fijos** | Centinela: puntería fijada al empezar el aviso. Madre: ciclo de ataques fijo | Centinela: re-apunta durante el aviso y bloquea al final, predice el movimiento, orbes al suelo del jugador (también en repisas), combos en fase II, menos espera; vida 18 → 22. Madre: elige el ataque según dónde estás y nunca repite, esporas que te siguen, raíces que persiguen, nueva **ráfaga de esporas** dirigida, doble barrido en fase II, ventanas más cortas |
| 2026-11-21 | El cuerpo caído se hundía en el suelo | La pose final de `death` bajaba 0,25 u además de girar | Pose elevada en `abyss_clips.json` |
| 2026-11-21 | Recuadros alrededor de los nódulos de la Madre | Las vainas `mother_pod_*.png` tenían fondo opaco y trozos vecinos | Recortadas de nuevo (solo la vaina, sin halo) |

## 7. Cómo validar

- **Tests (Unity cerrado):** `python .claude/skills/unity-validate/tools/run_unity_tests.py <carpeta> InnerAbyss2D 1` con el venv `C:/Users/jf745/.innerabyss_tools/venv`. Quita temporalmente Aura/MCP/Autopilot del manifest y lo restaura byte a byte. Capturas en `<carpeta>/captures`.
- **Con el Editor abierto:** crear `Library/InnerAbyss_RunTests.request`; resultados en `Logs/InnerAbyss_TestResults.txt` (con los paquetes de Editor activos, el test de enemigos puede fallar por tiempos).
- **Build Windows:** `build_windows.py <carpeta de logs> <exe>` en batchmode con el mismo cuidado del manifest → `A:\Unity_Projects\InnerAbyss2D_Builds\<Entrega_fecha>\InnerAbyss2D.exe`.
- Suite actual: unos **126 tests** (120 en la última regresión completa del 08/12, más 2 del menú y 4 de la guía del 09/12).
- Con capturas activadas (`… 1`) algunos tests de movimiento fallan por tiempo (cada captura ralentiza el fotograma); la referencia es la ejecución sin capturas (`… 0`).
- Ojo en los tests de Play Mode del Editor: `WaitForSeconds` no espera de verdad; usar esperas en tiempo real (`Wait`).

## 8. Bitácora de sesiones

### 2026-11-17 — Revisión inicial
Revisión del proyecto; arreglos visuales (arena, aldea, captura del jefe); animaciones estilo Ori.

### 2026-11-18 — Acto I cerrado en contenido
Retratos NPC, enemigos, Play desde el menú, carpetas, Sincronía + vesícula gemela, aldea ilustrada, diálogos GDD, build Windows. Commit `5fe3fa6`.

### 2026-11-19 — Acto II, zona A
Puerta de la arena, A01–A04, corriente de aire, texturas por región. Commit `5329aed`.

### 2026-11-20 — Acto II, zona B · arreglo de la entrada al Acto II
B01–B06, doble salto, atajo, Mirador, Eco Hueco, flor de Luma (commit `efdde6a`). Arreglado el bloqueo al entrar al Acto II. Zona C completa: Infiltración, Corte purificador, puzle de Sincronía, compuertas que se abren por acción en el sitio (velo denso = Cero, costra = Kael, esfínter gemelo = Sincronía con requisitos). Suite 29/29.
Después: retirado el muro invisible «Right boundary» que bloqueaba el paso justo tras la puerta de la arena.

### 2026-11-23 — Acto III, incremento 5 (cierre del acto)
Distrito del Silencio C22–C25: el intento de cura, el desastre persistente y la salida hacia el Acto IV.

### 2026-11-23 — Acto III, incremento 4
Umbral de los Registros C18–C21, Guardián del Umbral y la revelación del origen de Cero.

### 2026-11-22 — Acto III, incremento 3
Laboratorios Sepultados C12–C17, triple salto, Ruptura orgánica e Impacto de contención, compuertas frágiles, placas fracturables y anclajes.

### 2026-11-22 — Acto III, incremento 1
Salas C01–C06 de la Ciudad de Carne, habitantes ilustrados, terreno y música de la región. Con el visto bueno del usuario, incremento 2: C07–C11 y enemigos E31–E33.

### 2026-11-21 — Corrección de bugs reportados
Puertas selladas hasta el techo, límites del mundo, control bloqueado al morir, jefes que persiguen al jugador; además pose de muerte y vainas de la Madre. Test de regresión `InnerAbyssBugfixTests`; el test del jefe comprueba que el salto re-apunta.

### 2026-11-20 — Bestiario del Acto II, música, build
Bestiario regional (5 criaturas nuevas en escena, aspecto regional para 9 existentes y 4 Raíces Enfermas), director de música por contexto con créditos CC0, build de Windows. Tests: nuevo `InnerAbyssAct2BestiaryTests`; los tests que buscaban «el» jefe ahora eligen el Centinela.

### 2026-11-20 — Acto II, zona D
D01–D04: antesala, Cámara del Polen, **Madre de las Esporas** (jefa de 2 fases con 3 nódulos) y la **Membrana de la Elección**. Acto II completo en contenido. Test nuevo `InnerAbyssAct2ZoneDTests` (combate y elección de principio a fin).

### 2026-11-27 — Música de Kevin MacLeod y rendimiento
- **Música:** 15 pistas CC BY 4.0 integradas por contexto con créditos visibles.
- **Rendimiento:** la CPU por frame bajó de ~12,5 ms a ~7 ms en la build (60 fps estables).
- **Suite completa:** 59/61. El combate del compañero pasa aislado (inestable conocido). El test de atmósfera medía antes de que el teletransporte se reflejara; corregido, pasa.
- **Build de Windows:** ver `ESTADO_PROYECTO.md`.

### 2026-11-28 — Efectos de sonido y visuales
- Se integraron 84 sonidos CC0 y 13 hojas de efectos con un único canal para cada tipo (`Sfx2D` para el sonido, `Fx2D` para los efectos). Responden solo a eventos reales: movimiento, espada, defensa, poderes, enemigos, jefes, mecanismos, cinemáticas e interfaz. Cada acto tiene su ambiente.
- Opciones: dos volúmenes nuevos, INTERFAZ y AMBIENTE. La música no se tocó.
- Pruebas: la suite completa en batchmode pasó 63/63, incluidas las dos pruebas nuevas `InnerAbyssFxTests`.
- Rendimiento: medido en una build con sonda temporal (ya borrada). 60 fps estables en 8 puntos. La CPU sube de unos 7,0 a unos 7,8 ms por frame; con el presupuesto de efectos lleno se añaden 0,2 ms más.
- Build final de Windows: Success.
- Capturas en `09_docs/review_captures/sfx_vfx_2026-11-28/`. Informe en `09_docs/SFX_VFX_REPORT.md`.
- Pendiente: la escucha humana y la revisión a velocidad normal.

### 2026-11-28 — Mando: Sincronía y poderes
- **Botones nuevos:** la Sincronía no tenía botón de mando (los puzles de Sincronía eran imposibles con mando), y la elección de poder 1/2/3 tampoco. Ahora la Sincronía va en **LB** y los poderes en la **cruceta ← ↑ →**, botones que no usaba ninguna acción.
- **Cambios:**
  - 4 entradas nuevas en `Input/InnerAbyss2D.inputactions`; no se tocó ningún identificador existente.
  - Los avisos de la Sincronía dicen «F / LB».
- **Pruebas:**
  - El test nuevo `InnerAbyssInputTests` exige tecla y botón para cada acción de juego, sin dos acciones en el mismo botón.
  - `Synchrony_JointWave_DoubleMechanism_Recharge` abre la vesícula pulsando LB en un mando virtual.
- **Pendiente:**
  - probarlo con un mando físico;
  - que el HUD y los avisos muestren los botones del mando.

### 2026-11-30 — Pulido final y build de entrega
- **Integrado:** barrera de Kael en bucle, medias lunas de los tajos, fundido orgánico de Cero y liberación de contención en el sacrificio de Kael. Además, rugido del Centinela, respiración de la Madre y acentos de ambiente.
- **Menús y música:** menús con mando (A/B) y música del menú. «PROBAR UN ACTO» queda oculto en la build de entrega.
- **Build:** build de entrega generada y arrancada (`InnerAbyss2D_Builds/Entrega_2026-11-30/`).
- **Pruebas:**
  - Suite completa: 65/67.
  - Test de enemigos: corregido.
  - Tentáculos: intermitentes a fps muy altos, problema previo a la entrega y corregido en parte.
- **Detalle:** `09_docs/INFORME_ENTREGA_2026-11-30.md`.

### 2026-12-01 — Errores de la huida y del duelo de Kael (informe del usuario)
- **Hueco imposible en la cima del pozo F1.**
  - La corriente sube a Kael hasta y 25 en x 1318–1328, pero la banda de F2 empezaba en x 1300: quedaban 18 u de vacío sin repisa, imposibles con doble salto y dash.
  - Se añade el rellano que faltaba, `S(1300–1316,6, y 22)`; el frente de F1 ya terminaba en y 21,8 bajo él.
  - La repisa de descanso de y −6 se amplía hasta x 1316, a 2 u de la corriente.
- **Ascenso B.** Dos saltos en zigzag (6 u en horizontal y 3,4 u de subida) estaban al límite exacto del doble salto de Kael. Las repisas quedan a 3 u.
- **Errores visuales.** El arte de plataforma se escala por igual a lo ancho y a lo alto. El bulbo `plat_bud` (104×100 px), estirado a repisas de 6 a 11 u, se dibujaba como una mancha borrosa de la misma altura que tapaba la subida (cuatro repisas de B y una de F1). Ahora usan `plat_long`.
- **Objetivo equivocado en el HUD con «PROBAR UN ACTO».** Los flags de los actos anteriores no incluían los objetivos, así que el HUD mostraba «Llega a la Aldea del Flujo con Kael» en el Acto IV. Ahora se completan los 14 objetivos de los actos I–III.
- **Duelo final.**
  - El rival (Kael o Cero) tenía 28 de vida, casi lo mismo que el guardián del Acto III (26), y caía en 6–8 espadazos. Ahora tiene 48 y hacen falta unos 15–22.
  - «PROBAR UN ACTO» empezaba el Acto IV con la vida inicial (3). Ahora da las cápsulas de los actos anteriores: 7 de vida y 6 de energía, como en una partida completa. Los valores siguen siendo propuesta y falta probarlos jugando.
- **Pruebas.**
  - Test nuevo `Act4_KaelEscape_ClimbsOnFoot_B_And_F1Top_WakeF2`: con un mando virtual, sin teletransporte, sube las 8 repisas de B, llega desde la corriente de F1 al rellano y a la banda, y F2 se activa sola. Sin el rellano falla, que es el error que se reportó.
  - Acto IV completo, efectos, música, rendimiento y selector de actos: 17/17 en verde.
- **Pendiente.**
  - Las demás secuencias de la huida se revisaron por geometría (cada disparador queda en el camino natural), no recorriéndolas a pie.
  - Falta la prueba humana del duelo con la vida nueva.
  - La build `Entrega_2026-12-01` no incluye estos cambios.

### 2026-12-02 — Mapa, barras de vida de los enemigos y nombre del jefe (capturas del usuario)
- **Mapa (`AbyssMapScreen`, `MapSystem2D`).**
  - El zoom máximo hacia fuera es el mapa entero (`MinZoom`); antes llegaba a 0,7× y el mapa quedaba como una franja pequeña en un fondo oscuro. El acercamiento sigue en 4×.
  - El mapa no sale de la vista: cuando es más grande, sus bordes quedan como mucho 80 unidades dentro.
  - Arrastrar con el clic izquierdo desplaza el mapa; un clic sin mover pone una marca.
  - Máximo de 12 marcas, con aviso en la leyenda. No se ponen marcas fuera del mapa.
  - El clic derecho quita la marca bajo el cursor: el radio es el del icono en pantalla, no 2,5 unidades de mundo.
- **Barras de vida de los enemigos (`WorldHealthBar2D`).** Se colocan justo encima del cuerpo (0,45 u). El desfase fijo de los prefabs de oleada (2,55 u en el Macrófago) venía de un sprite antiguo y hacía flotar la barra un metro por encima. Los enemigos dormidos fuera de cámara se saltan.
- **Nombre del jefe en el HUD.** Una sola línea que reduce la letra si hace falta. «CENTINELA CARMESÍ · GUARDIÁN DE LA BARRERA» se partía y pisaba la barra.
- **Analizado sin cambios.**
  - La bola roja de las capturas es el nodo de vida de la cueva; la barra que se ve encima es la del Fragmento que patrulla al lado.
  - El enemigo «hundido» en la Aldea tiene el cuerpo en el suelo, pero su arte, más ancho, se mete en el escalón.
- **Descartado.** Hacer que el compañero se aparte cuando se superpone al protagonista. Con ese cambio, `Companion_HelpsInFightsSafely` falló 3 de 3 veces, con enemigos distintos (sin él pasó 1 de 1), y se retiró.
- **Pruebas.**
  - Test nuevo `Map_ZoomStopsAtTheWholeMap_DragPans_MarkersCapped_BarsOverBodies`.
  - En verde: mapa, nombres del mapa, enemigos colocados, jefe del Acto I, ambientación y reaparición de enemigos.
  - Compila sin errores.
  - Las pruebas del compañero se detuvieron a petición del usuario. En la última ejecución completa, «C15 torre» falló de forma intermitente, algo ya conocido.
- **Pendiente.** Comprobar el arrastre y las marcas con el ratón real en el Editor o en la build, y regenerar la build de entrega.

### 2026-12-03 — Rediseño del Centinela Carmesí y rebalanceo de mejoras
- **Centinela (`09_docs/Boss_Act1_Redesign/`).**
  - Un solo individuo en las dos fases. La fase I y la fase II comparten lienzo, rejilla de deformación y pose.
  - La transformación ya no funde dos ilustraciones:
    - el jefe se encoge;
    - las grietas brotan del pecho bajo la coraza cerrada;
    - las placas del pecho saltan como fragmentos reales;
    - la fase II se abre desde el núcleo con un frente de grietas.
  - En fase II queda más bajo e inclinado.
  - Combate, colliders y cajas de daño sin cambios.
  - Arte en `Resources/Enemies/v3`, generado con `prepare_sentinel_v3.py`.
- **Mejoras (`09_docs/Balance_Act1_Upgrades/`).**
  - Costes 4/8 (el árbol completo cuesta 72).
  - Acto mínimo por mejora: cuatro en el Acto I, cuatro en el II y cuatro en el III. Se comprueba en la compra, a partir de los flags de progreso.
  - Mutágeno accesible en el Acto I: de 36 a 27. Se conservan los IDs y las partidas guardadas.
- **Pruebas.** En verde los tests del jefe, núcleo (18), humo del Acto I y Sincronía; hay capturas en `09_docs/review_captures/centinela_2026-12-03/`.
- **Informe:** `09_docs/INFORME_CENTINELA_Y_MEJORAS_2026-12-03.md`.
- **Pendiente.** Ver la transición a velocidad normal y probar el árbol en un santuario de cada acto. Si hace falta más calidad, arte por capas con bisagras.

### 2026-12-03 — Pulido del Acto I: arena del Centinela, aldea tranquila, compañero, mapa y tiempo de carga
- **Arena del Centinela.**
  - Pasa de 8,3 u a 17,5 u (x 68–85,5). El jefe sigue esperando en x 82,6.
  - El checkpoint previo y los nodos de vida y energía pasan a la franja de transición (x 64–66).
  - El paralaje de los decorados lejanos de la aldea (plaza y terrazas) baja de 0,45 a 0,12, para que no asomen detrás del jefe.
  - La cámara de la arena encuadra un poco más (6,2).
- **Aldea tranquila.**
  - Ninguna oleada de la escena aparece entre x 40 y 87: aldea, franja y arena (`EnemyWaveSpawner2D.InQuietZone`). Dos oleadas lo hacían en la puerta de la aldea (x 43–47) y dentro de la arena (x 68–74).
  - Se quitaron los dos enemigos colocados a la salida de la aldea (x 64 y 66).
- **Escenas.** Mientras una escena o un diálogo bloquea al director (por ejemplo, al conocer a Kael), ningún enemigo prepara, embiste ni golpea.
- **Compañero.**
  - Ayuda en peleas a hasta 7 u del protagonista y 2,2 u de desnivel (antes, 4,5 y 1,6).
  - En reposo hace gestos cada 2,5–5 s y da algunos pasos a tu lado, sin salir de su distancia y sin acercarse a bordes ni peligros.
  - Los tests del compañero pasan, también los dos que antes eran intermitentes.
- **Mapa.**
  - El zoom más alejado encuadra lo explorado, no el organismo entero.
  - El mapa pintado se guarda entre aperturas y solo se repinta si hay salas nuevas visitadas.
- **Tiempo de carga.**
  - `LoadTiming2D` registra una línea por construcción del mundo: `[LoadTiming] world …`.
  - En el Editor bajó de 27,9 s a 8,6 s. Las cuevas tardaban 24 s:
    - el tinte de región se calculaba interpretando colores para unos 20 millones de vértices;
    - ahora se calcula una vez por columna, y la roca profunda se fusiona en tiras (de 17 s a 1,3 s);
    - el ruido del campo se calcula una vez por celda (de 5,7 s a 3,6 s).
  - Aspecto y colisiones de las cuevas sin cambios: la captura en reposo difiere en un 0,28 % de los píxeles.
- **Pruebas.** En verde: jefe, humo del Acto I, mapa (2), compañero (3), enemigos colocados y oleadas, e integración del Acto I (3). Capturas en `09_docs/review_captures/acto1_pulido_2026-12-03/`.
- **Pendiente.** Jugar la pelea en la arena nueva y medir la carga en la build.

### 2026-12-03 (tarde) — Arena sin encierros, compañero que no se paraliza, enemigos que salen de los hoyos, cargas más rápidas
- **Arena.** Con la membrana sellada, un protagonista que queda fuera (un golpe, una embestida) vuelve dentro (`BossArena2D.ReturnedInside`). El test nuevo `Boss_DeathInTheArena_WalkBackIn` muere en la arena, reaparece y vuelve a entrar andando con mando, y el jefe despierta de nuevo.
- **Compañero.**
  - Salta los charcos y peligros que caben en su salto, de hasta ~4,2 u. El límite antiguo de 3,2 u, medido desde su propio borde, lo dejaba parado ante una mancha de 2 u.
  - Si no puede pasar, tras 3 s se reúne contigo (`ForceSafeRejoin`).
- **Enemigos.** El que caía a un hoyo adoptaba el hoyo como su territorio para siempre.
  - Ahora recuerda su sitio original y, tras 2,5 s atrapado y sin combatir, salta de vuelta con un salto calculado.
  - Tras 3 intentos fallidos vuelve cuando no está en cámara.
- **Cargas.**
  - Cuevas en caché: el campo y las mallas de roca se reutilizan si las formas no cambian (huella independiente del orden). Las cargas siguientes de la misma sesión (continuar, probar un acto, volver del menú) bajan de 7,8 s a 1,6 s en el Editor.
  - Mapa: las salas que toca cada columna de píxeles se calculan una sola vez, y se pinta a 1200 px. La primera apertura pasa de 2,35 s a 1,05 s; reabrirlo sin explorar es instantáneo.
- **Pruebas.** En verde la arena (nuevo), el jefe completo, el compañero (2), enemigos colocados y hoyos, el mapa (2), el selector de actos y el humo del Acto I.
- **Pendiente.** La primera carga de la sesión sigue en ~7,7 s en el Editor; falta medirla en la build.

### 2026-12-03 (noche) — Guía de objetivos en toda la historia, mapa sin franja negra, enemigos fuera de las hondonadas
- **Guía de objetivos.**
  - Un paso que la historia ya dejó atrás deja de ser el objetivo. La subida opcional al Pozo seguía en el HUD después de conocer a Kael y mandaba al jugador de vuelta al inicio (la captura de la aldea).
  - La flecha sigue las salas: usa la ruta más corta por los enlaces abiertos del nivel (sin pasadizos secretos ni atajos cerrados) y apunta a la puerta de la sala siguiente. Antes apuntaba en línea recta a través de la roca.
  - Aparece al cambiar de objetivo (8 s), al cerrar el mapa, al reaparecer, al quedarse quieto 2,5 s y, si el destino está lejos, 3 s cada 18 s.
  - Cuando el destino entra en pantalla se ve una columna de luz dorada sobre él.
  - El HUD anuncia «NUEVO OBJETIVO» y la línea del objetivo brilla en dorado unos segundos.
  - Dos huecos de la ruta tenían un tramo sin objetivo: tras el doble salto (nuevo `act2.obj.mirador`) y tras la Torre de Sincronía (nuevo `act4.obj.beyond_sync`). Los textos son de guía, sin cambios de historia.
- **Opciones · Guía.**
  - FLECHA AL OBJETIVO: Automática, Siempre o Desactivada.
  - SEÑALES DEL MAPA: Todas, Solo el objetivo o Ninguna.
- **Mapa.**
  - La vista no pasa del borde del organismo; la franja negra a la izquierda de las Cavidades del Despertar desaparece. El zoom mínimo llena el ancho y el fondo toma el color del borde sin explorar.
  - Supr, Retroceso o el botón Y del mando borran todas las marcas propias.
  - Con mando, el stick o la cruceta mueven el mapa y los gatillos hacen zoom.
- **Enemigos en hondonadas.**
  - Antes, mirar al protagonista desde abajo contaba como combatir y cancelaba el rescate, y una hondonada donde el enemigo había nacido nunca contaba como trampa.
  - Ahora sale saltando: hacia su sitio si está por debajo, o por el borde más bajo (o hacia el jugador) si nació dentro. El borde alcanzado pasa a ser su territorio.
  - Al reaparecer el jugador, los enemigos vuelven a su sitio original, no al hoyo que habían adoptado.
  - Los parásitos voladores colocados muy bajos flotan al menos 1,6 u sobre el suelo.
- **Encuentro con Kael.** El Fragmento de la escena es guionizado y nunca se giraba hacia Cero: avanzaba y amagaba de espaldas, con la cola por delante. Ahora mira a Cero durante toda la escena, y cualquier enemigo guionizado mira hacia donde se mueve.
- **Pruebas.** En verde en Unity (batchmode): el test nuevo Guide_FollowsTheStory_MapStartsAtItsEdge_EnemiesLeaveHollows (sigue la ruta de la historia completa sin huecos, flecha y opción, mapa desde su borde, borrar marcas, salida de una hondonada, enemigo guionizado que mira a su presa), los dos del mapa, enemigos colocados, reinicio de enemigos al reaparecer, humo del Acto I (escena con Kael), enemigos/mundo/menús del Acto I y el menú con mando (opciones). No se lanzó la suite completa (~75 min).
- **Pendiente.**
  - Jugarlo a mano: la flecha en zonas con muchas salas superpuestas y la columna de luz en el Game View.
  - La nueva distribución del panel de Opciones con resolución real.

### 2026-12-04 — Madre de las Esporas articulada (rig por piezas de Codex)
- **Rig articulado.** `MotherRig2D` dibuja a la jefa del Acto II con 52 piezas sacadas de los 48 PNG de Codex:
  - base, dos ramas de raíz y cuatro tentáculos de tres segmentos;
  - seis pétalos con sus variantes marchitas;
  - torso, núcleo, corona y rostro de 8 expresiones;
  - nódulos de cuatro estados.
- **Combate intacto.** `SporeMotherBoss2D` conserva estados, ataques, hitboxes, los 7 PV por nódulo, las fases, la derrota, D04 y D1.
- **Animación por capas.**
  - Respiración y pétalos independientes; ondas de raíz de la base a la punta; latido del núcleo; mirada.
  - Anticipación y golpe de cada ataque existente.
  - Transformación gradual sobre el mismo cuerpo: dolor, contracción, desgarros, raíces retorcidas, núcleo verde, marchitez de fuera hacia dentro y postura agresiva.
  - Fase II irregular.
  - Derrota en ocho pasos, hasta el brote.
- **Uniones sin bocas ni huecos.** Cada segmento se desvanece sobre el siguiente. La base se hunde en el suelo.
- **Audio.** Nueva cue `boss.mother.gasp`, con `breath.ogg` (CC0) en la transformación.
- **Recuperación.** Tag `recovery/pre-mother-rig`. Informe: `09_docs/INFORME_MADRE_ESPORAS_2026-12-04.md`; capturas: `09_docs/review_captures/madre_v2_2026-12-04/`.
- **Pruebas.** 5/5 del Acto II en verde, incluidos el combate completo con D04 y D1 y el test nuevo del rig (0,014 ms por fotograma).
- **Pendiente.** Revisión humana en Game View a velocidad real y escucha del jadeo.

### 2026-12-04 — Guía paso a paso de las puertas de los dos (Sincronía)
- **Problema** (informe del usuario): en el Acto III no se sabía cómo abrir la puerta «de Kael y Cero juntos». El objetivo y la flecha solo señalaban la puerta final, no sus preparativos.
- **Cambio.** Las cuatro puertas gemelas (`kind: sync`) tienen ahora un objetivo por preparativo, que dice quién lo hace y con qué poder y tecla, y un paso final «Juntos ante …: sincronizaos (F / LB)»:
  - **Acto II, esfínter gemelo:** Infiltración de Cero por el conducto alto, Corte purificador de Kael en la costra.
  - **Acto III, Foso de las Muestras:** velo del fondo (Infiltración), válvula de presión.
  - **Acto III, Umbral:** anclaje (Impacto), membrana frágil (Ruptura), sello alto (triple salto).
  - **Acto IV, Torre de Sincronía:** ancla del suelo (Impacto), válvula sistólica tras el velo (Infiltración).
- **Orden libre.** Los objetivos tienen un campo `parallel`: los preparativos de una misma puerta se hacen en cualquier orden y la guía pasa al que falta.
- **Pruebas.** En verde `Guide_FollowsTheStory…` (historia completa sin huecos; la válvula hecha antes que el velo deja el velo como siguiente paso) y los 5 tests del Acto III.

### 2026-12-05 — Guardián del Umbral articulado (rig por piezas de Codex)
- **Rig.** `GuardianRig2D` dibuja al jefe del Acto III con 30 piezas de Codex:
  - pelvis, torso, cabeza, visor, núcleo y grietas;
  - brazos, piernas y alas de tres segmentos, con el lado trasero reflejado;
  - piernas con cinemática inversa y pies apoyados.
- **Combate intacto.** `ThresholdGuardianBoss2D` conserva 26 PV, las dos fases, los cinco patrones, las hitboxes y las ventanas.
- **Animación por estado:**
  - anticipación, golpe y recuperación de los cinco ataques;
  - guardia y contraataque;
  - reacciones al daño, sin interrumpir los ataques comprometidos;
  - transformación con alas en capullo y visor, núcleo y puntas de fase II sobre el mismo rig;
  - fase II más tensa;
  - derrota en siete pasos.
- **Arma de Codex.** No se añadió la espada: el Guardián corta con alas y brazos.
- **Recuperación.** Tag `recovery/pre-guardian-rig`. Informe: `09_docs/INFORME_GUARDIAN_UMBRAL_2026-12-05.md`; capturas: `09_docs/review_captures/guardian_v2_2026-12-05/`.
- **Pruebas.** Test nuevo `Act3_ThresholdGuardian_ArticulatedRig` (0,014 ms por fotograma) y 12/12 de regresión: Acto III, Centinela, Madre y bugfix del jefe.
- **Pendiente.** Revisión humana en movimiento y aprobación de la anatomía reconstruida por Codex.

### 2026-12-05 — Centinela Carmesí articulado (rig por piezas de Codex)
- **Rig.** `CrimsonSentinelRig2D` sustituye la "foto deformada" del jefe del Acto I por 46 piezas de los 50 PNG de Codex:
  - cuatro patas con cinemática inversa;
  - cuello y cabeza;
  - corazas;
  - núcleo, tres estados;
  - cinco membranas;
  - seis luces de ojo.
- **Combate intacto.** El jefe conserva 22 PV, las dos fases y los cinco patrones con sus tiempos, la hitbox, la arena y el guardado. `BossRigAnimator2D` lo usa con prioridad y conserva las imágenes v3/v2 como respaldo.
- **Animación:**
  - cinco ataques con anticipación, impacto (sincronizado con el evento del jefe) y recuperación;
  - transformación sobre el mismo cuerpo (fisuras, placas agrietadas, ocho fragmentos, apertura, núcleo expuesto, membranas deshilachadas);
  - derrota;
  - anomalía verde con el arte de Codex.
- **Retoques localizados en copias.** Uniones de patas difuminadas, borde suave de placas abiertas y halo de la anomalía eliminado.
- **Capa.** El jefe queda detrás de los protagonistas y delante de la membrana de la arena.
- **Recuperación.** Tag `recovery/pre-sentinel-rig`. Informe: `09_docs/INFORME_CENTINELA_ARTICULADO_2026-12-05.md`; capturas: `09_docs/review_captures/sentinel_v4_2026-12-05/`.
- **Pruebas.** Test nuevo `Boss_Sentinel_ArticulatedRig` y 11/11 de regresión (combate completo del Centinela, Acto I, Madre, Guardián).
- **Pendiente.** Revisión humana en movimiento.

### 2026-12-05 — NPC articulados: aldea y Ciudad de Carne (piezas de Codex)
- **Aldea.** `NpcRig2D` sustituye el concept deformado de Luma, Daren, Sira y Orven por las piezas separadas de `09_docs/NPC_Redesign`. Cada uno tiene su animación procedural:
  - **Luma:** saltitos con piernas y manto, emociones y cuidado de la flor lumen.
  - **Daren:** patrulla con piernas y capa, indicaciones, peligro y postura protectora.
  - **Sira:** flotación con tres velos desfasados y recuerdo con motas de luz.
  - **Orven:** respiración lenta, explicación y descanso.
- **Expresiones.** `npc_cast.json` asigna ánimo y gesto a las 30 líneas de los aldeanos por su texto exacto (los diálogos no cambian). El retrato del cuadro de diálogo, de los 27 de Codex, y el cuerpo en escena cambian juntos. Cara neutra por defecto.
- **Estados preparados sin activar.** Luma enferma (`SetIll`) y Daren protector (`SetProtective`), para el regreso a la aldea del Acto III.
- **Flor de Luma.** Tras la entrega, Luma la sostiene y la cuida. La misión no cambia.
- **Ciudad.** Los 23 habitantes usan las anatomías Citizen, Healer y Guard con la cara, los accesorios y el comportamiento de su rol (9 roles) y retrato de rol. Conservan ID, posición, ruta, diálogo y el desastre (se van 7, aparecen 4 refugiados, persiste al cargar).
- **Respaldo.** `NpcSpeaker2D` construye el rig primero y conserva el warp del concept como respaldo.
- **Coste.** Los rigs solo calculan pose en pantalla: 0,037 ms los cuatro aldeanos y 0,146 ms los 23 de la ciudad.
- **Recuperación.** Tag `recovery/pre-npc-rigs`. Informe: `09_docs/INFORME_NPC_ARTICULADOS_2026-12-05.md`; capturas: `09_docs/review_captures/npc_rigs_2026-12-05/`.
- **Pruebas.** `InnerAbyssNpcRigTests` (2 tests, comprobaciones 1–24) en verde. Regresión de los Actos I–III: 29/30. El fallo es el test del mapa, que solo falla sin gráficos, igual que con el código anterior.
- **Pendiente.** Revisión humana en movimiento. Los defectos de arte que señalaba Codex siguen sin repintar: codos y rodillas de Daren, velos de Sira y silueta compartida de los ciudadanos.

### 2026-12-06 — Finales rediseñados: ilustraciones de tinta de Codex
- **Cambio.** Las 15 escenas de `Final_Endings_Redesign` (C1–C7, K1–K8) sustituyen las láminas anime de los dos finales. Cada lámina anterior pasa a ser un encuadre lento (foco y zoom) sobre la escena de su etapa, con la misma duración, rótulos y sonidos.
- **Sin cambios.** Historia, diálogos, D2, duelos, guardado, desbloqueo, «Revive la decisión», omisión y música.
- **Mejoras de presentación:**
  - fundido cruzado opaco (el mundo ya no se transparenta);
  - reencuadre al cambiar el tamaño de pantalla;
  - rótulos con contorno, y franja oscura solo bajo el texto;
  - destellos y alarma roja sustituidos por fundidos a negro;
  - primeros planos tomados de las propias escenas, con borde difuminado;
  - C7 y K8 funden a negro antes del título.
- **Técnico.** C4 trae una franja vacía de 122 px que se recorta técnicamente. Las láminas se importan en BC7 de alta calidad sin mipmaps. Las anteriores quedan como respaldo automático.
- **Recuperación y documentación.** Tag `recovery/pre-endings-redesign`. Informe: `ACT4_CERO_ROUTE_REPORT.md` y `ACT4_KAEL_ROUTE_REPORT.md` (apartado del 06/12); capturas en `review_captures/endings_redesign_2026-12-06/`.
- **Pruebas.** Acto IV, entrega, música y rendimiento: 19/19, incluido el test nuevo a velocidad real.
- **Pendiente.** Revisión humana con sonido. Las partes jugables del final siguen en la arena roja.

### 2026-12-06 — Enemigos comunes del Acto I articulados (piezas de Codex)
- **Cambio.** `EnemyRig2D` sustituye la ilustración deformada de Fragmento, Macrófago, Inmunológico, Entidad de Esporas y Parásito por las 60 piezas de `Enemies_Act1_Redesign`, 12 por especie. Las poses siguen el estado real de `WaveEnemy2D`:
  - **Marcha:** avanza con la distancia recorrida, sin patinar.
  - **Ataques:** cada uno con anticipación, golpe y recuperación.
  - **Variantes del Fragmento:** visibles (blindada oscura con placa, ágil clara con aletas finas).
  - **Escudo:** sostenido por la mano del Inmunológico.
  - **Tentáculos del Parásito:** con inercia.
  - **Muerte:** el cuerpo se marchita por su cuenta.
- **Entidad de Esporas.** Se contrae, carga el bulbo, abre la corona sobre sus bisagras y lanza la semilla hasta el punto real del disparo; después se cierra. Al morir se marchita.
- **Uniones.** Los discos de corte de Codex se borran en las copias.
- **Sin cambios.** Mecánicas, estadísticas, hitboxes, IA, apariciones y oleadas.
- **Rendimiento.** 0,27 ms por fotograma para los 26 rigs.
- **Recuperación y documentación.** Tag `recovery/pre-act1-enemy-rigs`. Informe: `09_docs/INFORME_ENEMIGOS_ACTO1_ARTICULADOS_2026-12-06.md`; capturas en `review_captures/enemigos_acto1_articulados_2026-12-06/`.
- **Pruebas.** `InnerAbyssEnemyRigTests` (3) en verde y regresión del Acto I, jefes incluido el Centinela, enemigos, efectos y entrega en verde. El fallo aleatorio de la Madre pasa al repetirlo, y se corrigió el recuento de sonidos que no incluía su jadeo.
- **Problema de jugabilidad previo, corregido con autorización del usuario.** La espora de la Entidad nacía dentro de su propio cuerpo y se destruía al instante.
  - **Corrección:** ahora ignora a quien la dispara y vuela. Afecta también al Nexo del Acto III y a los brotes de los Actos II y IV.
  - **Pruebas:** regresión de enemigos y Actos I–IV en verde, y test de vuelo de la espora.
  - **Pendiente:** juzgar la dificultad en una partida humana.

### 2026-12-06 — Enemigos del Acto II y Raíz Enferma articulados (piezas de Codex)
- **Cambio.** `EnemyRig2D` (ahora con varias bibliotecas) sustituye la ilustración deformada de Esporita, Medusa, Guardián, Rastreador, Entidad Explosiva y Hongo por los 76 PNG de `Enemies_Act2_Redesign`. Las poses siguen el estado real de `WaveEnemy2D`; no hay una segunda IA.
  - **Esporita:** pétalos con ritmo propio y retraso.
  - **Medusa:** pulso de contracción y tentáculos desfasados.
  - **Guardián:** escudo hijo de la mano, siempre delante y con la inclinación de cada pose.
  - **Rastreador y Hongo:** pies plantados mediante IK, sin patinar (deriva medida 0,014 u).
  - **Entidad:** contracción → carga → brillo → apertura → proyectil del órgano al punto real del disparo.
  - **Hongo:** sombrero con inercia.
- **Raíz Enferma.** `DiseasedRootRig2D` dibuja un tallo continuo (una malla doblada por 5 articulaciones) que sale de su base, con piezas de Codex encima. `DiseasedRoot2D` conserva tiempos, carril, daño y purificación; el tentáculo antiguo queda como respaldo.
- **Uniones corregidas en copias.**
  - Guardián: escudo y brazo trasero.
  - Hongo: patas y apéndices que flotaban sueltos; el sombrero, sobre el tallo.
  - Entidad: base y pétalos.
  - Medusa: tentáculos.
  - Raíz: segmentos huecos sustituidos por el tallo continuo.
- **Sin cambios.** IA, salud, daño, velocidades, ataques, apariciones, hitboxes, recompensas, guardado, mapa, diálogos, música, la Madre de las Esporas y el Fragmento del Acto I.
- **Rendimiento.** 0,178 ms por fotograma para los 13 rigs del Acto II y 0,031 ms para las 4 raíces; 0 B de basura por fotograma.
- **Recuperación y documentación.** Tag `recovery/pre-act2-enemy-rigs`. Informe: `09_docs/INFORME_ENEMIGOS_ACTO2_ARTICULADOS_2026-12-06.md`; capturas en `review_captures/enemigos_acto2_articulados_2026-12-06/`.
- **Pruebas.**
  - `InnerAbyssEnemyRigAct2Tests` (2) en verde.
  - Regresión del Acto II (Madre incluida), enemigos del Acto I, comportamiento, efectos, rendimiento y compañero en verde.
  - Tres pruebas pasaron al repetirlas: una era un error mío ya corregido en la prueba del bestiario; las otras dos son inestables y ajenas.
- **Pendiente.** Partida humana con sonido y mando.

### 2026-12-06 — Enemigos del Acto III articulados (piezas de Codex)
- **Cambio.** `EnemyRig2D` sustituye la ilustración deformada de Fragmento Urbano, Patrullero, Cuchilla, Nexo y Autómata por 78 de los 80 PNG de `Enemies_Act3_Redesign`. Las extremidades lejanas comparten textura. Las poses siguen los estados reales:
  - **Fragmento:** cuatro patas plantadas mediante IK; salto y aterrizaje.
  - **Patrullero:** la coraza defiende, embiste y se abre.
  - **Cuchilla:** dos hoces independientes, cada una con inercia.
  - **Nexo:** contracción, carga, tres liberaciones (una por disparo real), pulso propio e interrupción que cancela la carga y abre la herida.
  - **Autómata:** guardia, embestida y pisotón; el pie aterriza en el origen real de las ondas (error 0,000 u).
- **Uniones corregidas en copias.** Bocas de tubo cerradas con tejido clonado (patas del Fragmento, cadera y pies de la Cuchilla, extremidades y hombros del Autómata); rótulas del Patrullero encajadas; tallo del Nexo continuo (tramo recto recortado y solapado); rodilleras en el Autómata; cola y garra lejana bien colgadas.
- **Sin cambios.** IA, estadísticas, hitboxes, apariciones, recompensas, Guardián del Umbral, Parásito del Acto I, C23 y Aldea del Flujo. `WaveEnemy2D` solo gana cuatro propiedades de lectura para los rigs.
- **Rendimiento.** 20 rigs (341 piezas) a 0,416 ms por fotograma, sin basura de memoria.
- **Recuperación y documentación.** Tag `recovery/pre-act3-enemy-rigs`. Informe: `09_docs/INFORME_ENEMIGOS_ACTO3_ARTICULADOS_2026-12-06.md`; capturas en `review_captures/enemigos_acto3_articulados_2026-12-06/`.
- **Pruebas.** `InnerAbyssEnemyRigAct3Tests` (2) en verde. Regresión del Acto III completa (8), enemigos de los Actos I y II, comportamiento, efectos y rendimiento en verde. La medida inestable de los tentáculos del Acto I pasó a ventana de tiempo.
- **Pendiente.** Partida humana. Repintado artístico definitivo de las uniones (el paquete de Codex es un rig de prueba). C23 y la Aldea del Flujo, en tareas aparte.

### 2026-12-07 — Acto II: esfínter gemelo (informe del usuario: «no hay forma de pasar»)
- **Causa.** Al tocar el esfínter gemelo (C04) se repetía siempre la pista completa («Cero debe infiltrar el conducto alto y Kael purificar la costra»), incluso con las dos tareas ya hechas. En la partida del usuario ambas estaban cumplidas y solo faltaba la Sincronía (F / LB), pero el mensaje lo enviaba a repetir tareas.
- **Corrección** (`WorldMechanisms2D.cs`). Con tareas pendientes, el mensaje nombra solo las que faltan. Con las dos hechas, pide sincronizarse junto al esfínter (F / LB). La lógica de apertura no cambia.
- **Pruebas.** `InnerAbyssTwinSphincterTests`: carga el estado de la partida real, con Kael activo en la misma escena de la captura. El mensaje es el nuevo y la tecla F abre el esfínter (LB también). Regresión del Acto II en verde.
- **Recuperación.** Tag `recovery/pre-twin-sphincter-fix`; commit d9ea938.

### 2026-12-07 — Build Windows con la última versión
- `A:\Unity_Projects\InnerAbyss2D_Builds\Entrega_2026-12-07\InnerAbyss2D.exe` (718 MB, fuera del repo), desde `ecf3bad`: incluye los enemigos articulados de los Actos I–III, los finales rediseñados y el arreglo del esfínter gemelo. Build Success; los paquetes de Editor se retiraron durante la build y se restauraron idénticos.
- Comprobación: arranca y sigue en ejecución 30 s sin excepciones en el registro (solo el arranque). Las builds anteriores (`Entrega_2026-11-30`, `Entrega_2026-12-01`, `Windows`) se borraron a petición del usuario para liberar espacio.
- Pendiente: recorrerla en persona.

### 2026-12-07 — C23: enemigos tras el desastre (hallazgo de la auditoría de Ciudad de Carne)
- **Qué ocurría (comprobado).** El Fragmento Urbano (x 609) y el Nexo Infeccioso (x 589) de C23 no tenían condición de bandera, y los enemigos colocados no admitían ninguna forma de desaparecer: después del desastre seguían en los jardines. La prueba nueva, con el JSON anterior, encuentra 2 enemigos donde el guion pide 0.
- **Guion.** Escena 20: corrupción acelerada en C23 antes del desastre. Escena 21: destrucción irreversible y evacuación. Escena 22, paseo por el distrito transformado: «ningún enemigo repetitivo para inflar tiempo». Eran los dos únicos enemigos del Distrito del Silencio.
- **Corrección.**
  - `LayoutEnemy2D.hideFlag` y los dos enemigos con `"hideFlag": "A3_HealingAttemptDisasterComplete"`.
  - Al cargar con la bandera, no se crean.
  - Si la bandera llega con ellos en el mundo, `StoryRetire2D` los retira en silencio solo fuera de cámara (nunca delante del jugador). No es una muerte: sin recompensa.
  - Sin cambios en estadísticas, IA, rigs ni otras salas.
- **Pruebas.**
  - `InnerAbyssC23AftermathTests` (2) en verde: antes y después del desastre, salir y volver, guardar y cargar a ambos lados, refugiados en C22, enfermería transformada persistente, y la bandera con el Nexo en pantalla.
  - Regresión del Acto III (8), rigs del Acto III (2) y compañero (2) en verde. Dos pruebas ajenas a C23 (torre C15 del compañero; secuencia del Fragmento en tiempo real) fallaron una vez y pasan al repetirlas.
- **Recuperación.** Tag `recovery/pre-c23-enemies`.

### 2026-12-07 — Acto III: regreso a la Aldea del Flujo (Luma enferma, Daren protector)
- **Qué faltaba.** El GDD v4 pide volver a la aldea tras el desastre: Luma enferma, Daren protegiendo a los demás, la aldea alterada. El juego iba de C22 a C25 sin pasar por allí.
- **Ruta.** Desde C22 hay una vena hasta la aldea. Aparece tras la escena 22 y se cierra con `Act4Entered`. Es el mismo mecanismo que C22 ↔ C11: el flujo verde baja por esas venas.
  - Llegan los dos juntos al lado este de la aldea.
  - Una boca de regreso junto a la barrera los devuelve a C22.
  - Enlace de atajo en el mapa tras usarla.
- **Escena.** `A3_VillageReturnSeen`: encuadre y 13 líneas, una sola vez y con autoguardado.
  - Cero carga con la culpa sin que nadie le acuse y Kael muestra su preocupación.
  - Orven señala el Santuario del Pulso. No repite la frase de la escena 23.
  - Nada de D2.
  - La conversación de salida de C25 y su objetivo esperan ahora a la aldea.
- **Los mismos NPC.** `NpcSpeaker2D.SetStoryState` actúa sobre las entradas del Acto I (sin segunda Luma ni segundo Daren).
  - Con la bandera del desastre, Luma activa `SetIll` (piezas marchitas, respiración lenta, en reposo) y Daren `SetProtective`: deja de patrullar y queda plantado entre la vena y los demás.
  - Líneas posteriores una vez cada uno, luego una frase breve con su ánimo en `npc_cast.json`.
- **Aldea.** Deterioro solo en el este con piezas duplicadas limpias y afectadas: casa gris verdosa, setas y faroles apagados, luz tenue, motas y membranas verdes, flores lumen mortecinas. El árbol corazón, el santuario y el oeste no cambian.
- **Banderas nuevas:** `act3.conduit.village`, `A3_VillageReturnSeen`, `act3.conduit.village_back` y `act1.npc.luma.after` / `act1.npc.daren.after`. Objetivos nuevos `act3.obj.village_vein`, `village` y `village_back`. El sistema de guardado no cambia.
- **Partidas antiguas.**
  - Entre las escenas 22 y 23: se les envía a la vena.
  - Pasadas de `Act3Completed`: no se les devuelve atrás.
- **Pruebas.**
  - `InnerAbyssVillageReturnTests` (2) en verde, con el desastre real y guardar y cargar.
  - Regresión de 29 pruebas (Actos I, III y IV, compañero, NPC, C23 y esfínter): dos fallos causados por el cambio, corregidos y repetidos en verde.
- **Capturas.** `09_docs/review_captures/regreso_aldea_2026-12-07/` (17).
- **Informe.** `09_docs/INFORME_REGRESO_ALDEA_2026-12-07.md`.
- **Recuperación.** Tag `recovery/pre-village-return`.
- **Pendiente.** Partida humana.

### 2026-12-08 — Enemigos del Acto IV articulados (piezas de Codex)
- **Los cinco enemigos comunes del Santuario del Pulso** (Eco, Rastreador, Defensor, Errante y Brote; 10 colocados) dejan la ilustración deformada y pasan a rig con las 80 piezas de `09_docs/Enemies_Act4_Redesign`.
  - Las extremidades del lado lejano reutilizan la textura, reflejadas y oscurecidas (`flip` / `shade`).
  - Codex dejó muchos segmentos sueltos; se encadenaron por sus bocas.
- **Eco.** Escudo sujeto al antebrazo por su bisagra: alto en la guardia, recogido al preparar, adelantado en el golpe, caído en la apertura.
- **Rastreador.** Cuatro patas con pies fijos en marcha diagonal. Fauces abiertas al preparar, abiertas en la embestida y cerradas al final.
- **Defensor.** Ramas con muelles retrasados, salto real del fragmento `agile`.
- **Errante.** Cuatro tentáculos de tres segmentos, cada uno a su ritmo (nunca al unísono), contracción y picado.
- **Brote.** Tallo que se recoge, carga, nódulos, membranas, y una boca de disparo nueva (variante localizada del saco de carga). La espora real sale de ella (0,2 u); la base no se mueve.
- **Contraste medido en sus 10 salas reales.**
  - Halo oscuro tenue en cuatro especies: mejora modesta del borde.
  - El Brote, sin halo.
  - Oscurecer al Defensor se probó, empeoraba y se descartó.
  - Defensor y Errante siguen siendo los menos legibles (pendiente de repintado artístico).
- **Sin cambios** en IA, estadísticas, hitboxes, apariciones, recompensas, rutas, D2, duelo, finales ni música.
- **Pruebas.**
  - `InnerAbyssEnemyRigAct4Tests` (2) en verde.
  - Regresión del Acto IV (12), selección de acto, rigs de los Actos I–III, enemigos del Acto I, C23 y aldea en verde.
- **Rendimiento.** 12 rigs del Acto IV (236 piezas): 0,3 ms y 0 B por fotograma.
- **Documentación.** Informe `09_docs/INFORME_ENEMIGOS_ACTO4_ARTICULADOS_2026-12-08.md`; capturas `09_docs/review_captures/enemigos_acto4_articulados_2026-12-08/`.
- **Recuperación.** Tag `recovery/pre-act4-enemy-rigs`.
- **Pendiente.** Partida humana y aprobación visual en movimiento.

### 2026-12-08 — IA de los enemigos comunes mejorada (sobre la auditoría de Codex)
- **Medido antes del cambio** (`InnerAbyssEnemyAIMetricsTests`):
  - Las esporas acertaban 0 de 27 disparos a un objetivo quieto: iban a 0,95 u/s, apuntaban a los pies y atravesaban el suelo.
  - Las esporas cruzaban paredes y se detectaba a través de ellas.
  - La ráfaga del Nexo quedaba suspendida.
  - Las recuperaciones `hunter`, `armored` y `warden` no aplicaban su multiplicador.
- **Ahora:**
  - Línea de visión: el terreno sólido la corta; las plataformas atravesables, no.
  - Memoria corta con investigación del último punto, dentro de su alcance.
  - Un cambio a un protagonista escondido no lo delata.
  - Ataques solo cuando pueden acertar; dirección bloqueada durante el aviso.
  - Máximo 2 ataques cuerpo a cuerpo a la vez por objetivo.
  - Esporas a 5-5,6 u/s con arco compensado, 2,6 s de vida, detenidas por el terreno: aciertan 18 de 18 disparos contra un objetivo quieto y se esquivan saltando.
  - Recuperaciones de las variantes corregidas.
  - Carácter propio por perfil en los Actos II–IV (tabla en el informe); Brote con adelanto limitado a 1,6 u.
- **Sin cambios** en salud, daño, jefes, compañero ni arte.
- **Pruebas.**
  - `InnerAbyssEnemyAITests` (4) y métricas.
  - Regresión completa: 93/97. Dos regresiones reales corregidas (compañero y fosa); un fallo previo ajeno (Sincronía); uno inestable (Boss).
  - Suites afectadas repetidas: 36/36.
- **Commits:** `107bea5` y `d9fe758`.
- **Documentación.** Informe `09_docs/INFORME_MEJORA_IA_ENEMIGOS_2026-12-08.md`.
- **Recuperación.** Tag `recovery/pre-enemy-ai`.
- **Pendiente.** Partida humana para juzgar la dificultad, sobre todo los tiradores.

### 2026-12-08 — IA de los cuatro jefes mejorada (sobre la auditoría de Codex)
- **Medido antes del cambio** (`InnerAbyssBossAIMetricsTests`, bots con 3 semillas):
  - La Madre abría casi todos sus nódulos en cada ventana y los golpes al cuerpo dañaban nódulos lejanos.
  - Atacar sin parar vencía al Centinela antes de morir.
  - La plataforma alta era un refugio frente al Guardián.
  - La Ejecución desesperada del Guardián podía bloquear el combate al pararla.
  - El duelo repetía ataques seguidos.
- **Ahora:** una etapa y un commit por jefe.
  - **Madre:** aperturas selectivas según el ataque, el capullo se cierra tras 3 cortes, se adapta a los nódulos rotos, combos tras la nube.
  - **Centinela:** caparazón contra golpes fuera de ventana, retroceso y pares de fase II.
  - **Guardián:** Ejecución desesperada acotada, guardia frontal y refleja, caída que perfora la columna, y la réplica guarda de frente sus primeros 0,34 s.
  - **Duelo:** enfriamientos y memoria, lectura de la posición del jugador, respuestas acotadas, pares de fase II y marca de SkyDash que sigue al jugador y se fija.
- **Sin cambios** en PV, daño, umbrales de fase ni tiempos de aviso.
- **Pruebas.**
  - Métricas reproducibles de 15 escenarios y una sonda.
  - Regresión completa: 110/113. Fallos: Sincronía (previo) y dos inestables que pasan aislados (compañero y rig del Acto II).
- **Commits:** `847dcb5`, `99a0246`, `a1db85e`, `11e7d5b`, `0eb2a78` y `c02a87b` (etapa E).
- **Documentación.** Informe `09_docs/INFORME_MEJORA_IA_JEFES_2026-12-08.md`.
- **Recuperación.** Tag `recovery/pre-boss-ai`.
- **Pendiente.**
  - Partida humana con Cero y Kael.
  - Atacar sin parar contra el Guardián casi no cambió.
  - Un lector perfecto tarda lo mismo, aunque recibe algo más de daño.

### 2026-12-08 — IA del compañero Cero/Kael mejorada (sobre la auditoría de Codex)
- **Reproducido antes del cambio:**
  - El reagrupamiento buscaba suelo desde 4 u por encima del jugador. Sobre ~247 posiciones de suelo del mapa, entre 27 y 33 colocaciones habrían sido inválidas: fuera de sala, tras una pared o en otro nivel.
  - Las órdenes de espera teletransportaban al punto sin validarlo.
  - Los golpes de enemigos y jefes ignoraban al compañero.
  - La energía era una sola reserva compartida.
  - Contra los jefes, el compañero casi no ayudaba.
  - Contra los voladores, el compañero hacía 0 de daño.
- **No reproducido:** la vida compartida. Ya era de cada uno; ahora la cubre una prueba.
- **Ahora:**
  - Un único punto valida todo reagrupamiento automático: 0 colocaciones inválidas. Si no hay punto seguro, no hay teletransporte. Tab durante un fundido ya no mueve al jugador.
  - Energía propia de cada protagonista (guardado v2 con migración segura de v1).
  - Regla de daño `ProtagonistBodies2D`: un golpe daña a cualquier cuerpo de protagonista que alcance.
  - El compañero a 0 PV queda arrodillado (`kneel_pain`). No actúa ni recibe más daño, no provoca derrota y Tab lo rechaza. Se levanta con 1 PV solo tras 3 s de calma real.
  - La placa cooperativa se cierra mientras su titular está caído y se reabre al levantarse.
  - Kael protege: guardia y parry ocasional (solo contra enemigos comunes). Cero esquiva: paso tipo dash. Ninguno de los dos acierta siempre.
  - Contra los voladores, el compañero usa el corte hacia arriba y un salto ofensivo limitado.
  - Con los jefes ayuda solo en aperturas reales: nódulos abiertos y alcanzables de la Madre, ventanas del Guardián, aturdimiento del Centinela. Solo mientras el jugador lucha y nunca rematando: un 13–30 % del daño en las pruebas.
  - Si el jugador no lucha, el compañero solo se defiende.
- **Sin cambios** en decisiones de IA de enemigos o jefes, el duelo final, la narrativa, los finales, los mapas, la música ni el arte. A enemigos y jefes solo se les tocó la resolución de daño.
- **Pruebas.**
  - `InnerAbyssCompanionAITests` (7).
  - Regresión completa: 115/120 (Sincronía preexistente; NPC inestables y dos pruebas propias corregidas que pasan aisladas).
- **Commits:** `a385f47`, `4a1f704`, `46de683` y `0d812e2` (documentación).
- **Documentación.** Informe `09_docs/INFORME_MEJORA_IA_COMPANERO_2026-12-08.md`; capturas en `09_docs/review_captures/companion_ai_2026-12-08/`.
- **Recuperación.** Tag `recovery/pre-companion-ai`.
- **Pendiente.**
  - Partida humana con Cero y con Kael activos.
  - Daño a voladores irregular en las pruebas.
  - Evasión de Cero irregular.
  - Cuánto castigan los jefes al compañero.

### 2026-12-09 — Menú principal «Ante la cavidad» (maqueta 05 de Codex)

- **Qué es:** el menú real (`AbyssMainMenu`) sigue ahora la maqueta `05_Ante_La_Cavidad`.
  - Cero y Kael, de espaldas, pequeños ante una gran cavidad orgánica.
  - El título arriba a la izquierda y la última partida arriba a la derecha.
  - Seis acciones en columna a la derecha, con foco de membrana y punto bioluminiscente.
  - Los finales vistos abajo a la derecha.
- **Fondo sin deformar:** la escena es una lámina de 1920 × 1080 que se escala de forma uniforme hasta cubrir la pantalla, también en 16:10.
- **Sin cambios:** acciones, nombres de botones, navegación de teclado, ratón y mando, lectura del guardado, paneles, música y `SC_MainMenu`.
- **Datos reales:**
  - La última partida muestra ranura, acto, tiempo (h:mm) y mutágeno.
  - Los finales se muestran como «n / 2».
- **Recursos:**
  - `Resources/UI/Abyss/MenuCavern/`, generados con `09_docs/menu_cavidad_2026-12-09/build_menu_cavern_assets.py` a partir de las fuentes de Codex.
  - La pareja es arte conceptual en una sola capa; queda provisional.
- **Pruebas:** `InnerAbyssMainMenuCavernTests` (2) y 7 pruebas anteriores del menú: 9/9.
  - Contraste de las acciones medido en el fotograma: entre 11:1 y 12,4:1.
  - Ningún texto se corta a 1920 × 1080, 1280 × 720 ni 1920 × 1200.
- **Documentación:**
  - Informe `09_docs/INFORME_MENU_CAVIDAD_2026-12-09.md`.
  - Capturas en `09_docs/review_captures/menu_cavidad_2026-12-09/`.
- **Recuperación:** tag `recovery/pre-cavern-menu`.
- **Pendiente:**
  - Prueba humana con teclado y mando físicos.
  - Fondo a mayor resolución.
  - Pose final de la pareja desde el arte canónico.
  - Unificar el formato del tiempo de juego con el panel de ranuras.

### 2026-12-09 — Señalización (flecha guía) corregida y ampliada; Guía del viaje y consejos

- **Reproducido:** fuera de una cámara la flecha apuntaba al destino atravesando roca.
  - Las «puertas» eran bordes de rectángulo, no aberturas.
  - Las venas de teletransporte se ignoraban.
  - Las cámaras solapadas del Derrumbe Cian mandaban de vuelta al principio.
  - Las marcas del mapa no guiaban a ningún sitio, y con el mando no se podían poner.
- **Ahora, la flecha:**
  - cámara con memoria y regla de salas que engloban otras;
  - puerta = vena o punto libre de roca del paso entre cámaras;
  - las rutas cerradas por la historia cuestan caro, en vez de prohibirse.
  - Medido sobre los 47 objetivos: 47 de 47 alcanzables y 0 puertas en roca. Apunta a roca 67 → 49 veces y en línea recta 29 → 12.
- **Flecha cian:** sigue la marca del mapa elegida.
  - Clic o A (retícula del mando) para marcar y seguir; X quita.
  - La marca se coloca sobre un santuario cercano.
  - Una línea en el HUD indica la dirección.
- **Pausa · «GUÍA»:** 10 temas (qué hacer ahora, controles, movimiento, combate, Cero y Kael, poderes, sincronía y barreras, santuarios, mutágeno, mapa).
  - Los poderes no despertados no se explican.
  - Esc o B vuelven a la pausa.
- **Consejos de primera vez:** 9 avisos, una vez por partida, guardados en `tipsSeen`, que es un campo nuevo compatible y no una bandera de la historia.
- **Pruebas:** `InnerAbyssGuideHelpTests` (4) y regresión de las áreas tocadas: 46 de 46.
- **Documentación:**
  - Informe `09_docs/INFORME_GUIA_Y_AYUDA_2026-12-09.md`.
  - Capturas en `09_docs/review_captures/guia_ayuda_2026-12-09/`.
- **Recuperación:** tag `recovery/pre-guide-help`.
- **Pendiente:** partida humana, sobre todo en las persecuciones del Acto IV, y mando físico.

### 2026-12-09/10 — Correcciones de la prueba humana (QA): jefes, sello alto, orientación, Tab y mapa

Informe completo: `09_docs/INFORME_QA_HUMANO_CORRECCIONES_2026-12-09.md`. Capturas: `09_docs/review_captures/qa_humano_2026-12-09/`.

- **A · Madre de las Esporas (reproducido y corregido):** tras morir, la arena podía quedar sellada con el jugador fuera. Ahora el combate se reinicia al reaparecer, hay 0,6 s de gracia antes de volver a enfrentarse y se libera si el protagonista queda fuera de la arena sellada. Probado con tres muertes, reentradas y victoria.
- **B · Guardián del Umbral:** solo combate dentro de su arena (mismo arreglo). Probado: sin daño en la entrada, reintento, liberación y victoria. No se reprodujo antes del arreglo.
- **C · Acto III, sello alto de C18 (reproducido y corregido):** la cornisa 484–490 @52,6 era sólida y el triple salto chocaba por debajo; ahora es un nódulo de un solo sentido. Un bot con mando virtual sube y libera el sello.
- **D · Orientación:** «Dónde / Hacia dónde / Necesitas / Camino cerrado / Ruta» en la GUÍA; PISTA de nivel 2 tras 2 min atascado.
- **E · Tutorial y Tab:** el primer consejo de una partida nueva explica el movimiento; mensajes al cambiar y al rechazar Tab; etiqueta COMPAÑERO / INCAPACITADO.
- **F · Incapacitación solo contra jefes** (`CompanionGrit2D`): fuera de los jefes un golpe letal deja al compañero en 1. Ya no se bloquea el cambio al levantarse.
- **G · Mapa:** zoom hasta 7×, centrar en ti (C / L3) y en el objetivo (O / R3), nombres según el zoom sin solapes.
- **Pruebas:** 7 tests nuevos en `InnerAbyssQaHumanTests`. Regresión amplia (133 tests) 129/133: `Bugfix` adaptado a la regla F (pasa), dos tests de rigs por tiempo de fotograma que pasan al repetirlos y Sincronía (fallo previo).
- **Build:** `Entrega_2026-12-09_qa` (Success; arranca 30 s sin errores; partidas reales intactas por MD5). Se conserva `Entrega_2026-12-09_guia`.
- **Commits:** `6137dc5` (A–C), `088aa69` (D–G) y el de documentación y capturas. Tag `recovery/pre-qa-humano`.
- **Pendiente:** partida humana con estas correcciones; caso concreto de la flecha si se repite; dos o tres líneas del encuentro entre Cero y Kael (cambio de diálogo, necesita aprobación).

### 2026-12-10 — Duelo final: el final aparecía tras dos golpes (corregido); objetivo de la huida de Cero

- **Duelo (reproducido):** cada cambio de recursos (un golpe que carga energía, un poder) devolvía al rival, que es el cuerpo del otro protagonista, la vida máxima de personaje. Pasaba de 48 a 3–5 y el choque final llegaba al segundo golpe, en las dos rutas. `OnResourcesChanged` ya no toca cuerpos fuera del equipo protagonista.
- **Huida de Cero:** el objetivo de la huida estaba después del del duelo. El HUD mostraba el duelo durante la huida y «Encuentra la muestra biológica» (prototipo) en el duelo. Ahora el orden es el correcto y ya no se recurre a los objetivos del prototipo.
- **Pruebas:** `Act4_Duel_RealSwordHitsKeepTheRivalsHealth_{Cero,Kael}Route`, con espada real y mando virtual. Con el código anterior el rival queda en 3/3; con el arreglo, en 38/48 y 33/48 tras 5 golpes. Clase del Acto IV 15/15 y tests de objetivos y guía 11/11.
- **Build:** `Entrega_2026-12-10_duelo` (Success; arranca 30 s sin errores; partidas reales intactas por MD5).
- **Commit:** `9f5eaee`, etiqueta `recovery/pre-duel-health-fix`.
- **Pendiente:** recorrer la huida de Cero a pie con un bot o en persona; ahora solo está comprobada su geometría.


### 2026-12-10 — Encuentro de Cero y Kael: quién es Kael (líneas aprobadas por el usuario)

- Tres líneas nuevas en `act1.dialogue.awakening` y una cambiada:
  - Kael dice que defiende el organismo;
  - Cero pregunta si él podría ser «una de esas cosas»;
  - Kael lo juzgará por sus actos;
  - la espada es «la hermana de la mía».
- `SisterSwordCeremony2D` las coloca de pie, antes de sacar la espada.
- **Prueba:** `Qa_Meeting_KaelSaysWhoHeIsBeforeTheSword` (12 líneas en orden, avanzadas con A). Siguen pasando el Smoke del Acto I, la captura de la ceremonia y los tests del núcleo.
- **Build:** `Entrega_2026-12-10_encuentro`.
- **Commit:** `0102263`, etiqueta `recovery/pre-meeting-lines`.
- **Pendiente:** copiar las líneas al GDD v4.0 (archivo del usuario) y escucharlas en la partida humana.

### 2026-12-10 (tarde) — Segunda prueba humana: flecha inicial, sello C18, subida B de Cero, caras retiradas

- **Flecha del inicio:** el Pozo deja de ser un paso de la historia (es opcional). La flecha va hacia la Cueva Inferior.
- **C18:** escalón de un solo sentido a 49,3; el sello se alcanza con dos dobles saltos.
- **Huida de Cero, tramo B:** escalones de +4 y cornisa superior de un solo sentido. Antes, un escalón de +5,8 y una losa sólida sobre el último apoyo impedían subir.
- **Acto IV:** se quitan las caras pintadas de Kael y las ilustraciones de primer plano en las escenas, el duelo y el diálogo (otro estilo). Se mantienen los planos en tinta de los finales.
- **Sin reproducir (falta más detalle del usuario):**
  - «la huida no se activa si no voy al fondo»: la A se activa a 8 m de la entrada;
  - «error en la pelea final con Cero»: un minuto de duelo real sin errores.
- **Pruebas:** 5 tests nuevos o actualizados; clase del Acto IV 19/19 (Kael, intermitente una vez); áreas tocadas 52/52.
- **Build:** `Entrega_2026-12-10_prueba2`.
- **Commit:** `9b3d40b`, etiqueta `recovery/pre-playtest-1210`.

### 2026-12-11 — Build Windows con el estado local vigente

- Proyecto revisado en `Feature_MasterPlan2D`, HEAD `37984936`; sin cambios nuevos de gameplay en esta tarea. Se conservaron los archivos locales preexistentes sin commit.
- Build Windows `Entrega_2026-12-11`: `Build Finished, Result: Success`; tres escenas activas (Boot, MainMenu, Act1_Prototype), 217 archivos del reproductor, 764 005 296 bytes.
- Prueba corta: el ejecutable permaneció abierto 45 s, inicializó gráficos y entrada sin excepción registrada. No se jugó la campaña ni se repitió la suite de tests.
- `Packages/manifest.json` y `packages-lock.json` quedaron idénticos a sus copias previas al build (SHA-256). Logs fuera de la carpeta de entrega: `A:\Unity_Projects\InnerAbyss2D_Builds\Build_Logs_2026-12-11\`.
