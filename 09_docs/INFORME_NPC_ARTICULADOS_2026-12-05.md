# NPC articulados: aldea y Ciudad de Carne (2026-12-05)

**Estado:** implementado y probado en Unity (batchmode con Play Mode y capturas de la cámara del juego).
**Pendiente:** revisión humana en Game View a velocidad real.
**Fuente:** `09_docs/NPC_Redesign/` de Codex. No se modificó ningún PNG original.

## 1. Punto de recuperación

Tag `recovery/pre-npc-rigs` en 706f300, creado antes de cualquier cambio. No se hizo push.

## 2. Arte utilizado

`.claude/skills/character-rig/tools/prepare_npc_rigs.py` genera copias en `Resources/Npcs/Rig/`:
- reescaladas a unos 320 px por unidad;
- con mapas normales para la luz URP;
- con un único `npc_rigs.json` de 7 rigs.

**Aldea (55 piezas):**

| Personaje | Piezas |
|---|---|
| Luma | 16: 10 base, 5 de enfermedad y la flor lumen |
| Daren | 14 |
| Sira | 12 |
| Orven | 13 |

No se usan `Antenna_*_Optional` de Daren ni `Antenna_*` de Sira, porque sus cabezas ya traen antenas. Codex tampoco las compone.

**Ciudad (48 piezas):**

| Anatomía | Piezas |
|---|---|
| Citizen | 7 + 2 caras alternativas + 9 accesorios |
| Healer | 10 + 3 accesorios |
| Guard | 14 + 3 accesorios |

No se usan `Body_Blank` ni las cuatro variantes de cuerpo (`Adult_Tall`, `Adult_Broad`, `Child`, `Adult_Weary`). El propio Codex indica que su placa facial no encaja, y ninguna de sus composiciones las usa.

**Retratos:** los 36 se copian a:
- `Resources/Npcs/<Nombre>/expressions/<Ánimo>.png` (27 de la aldea);
- `Resources/Npcs/Rig/City/portraits/<Rol>.png` (9 de la ciudad).

Los `portrait.png` y `concept.png` anteriores se conservan como respaldo.

**Colocación:** cada pieza se coloca exactamente como en las composiciones de Codex (caja − 8 px y pivote local). La reconstrucción desde el JSON coincide con sus `Idle.png`.

## 3. Rigs de la aldea

Jerarquía de Codex. La raíz va en los pies y el arte mira a la derecha, como antes.

| Personaje | Jerarquía |
|---|---|
| Luma | Torso → manto, piernas, brazos, pétalo frontal, cabeza → antenas; flor lumen en la mano derecha |
| Daren | Torso → capa, muslos → pies, cuello → cabeza, hombros → brazos → manos |
| Sira | Torso → tres velos, brazos → manos, hombreras, pétalo del cuello → cabeza |
| Orven | Torso → cuatro hojas de capa, pies, brazos, cinturón, cabeza con barba → antenas |

## 4. Animaciones de la aldea

Cada animación tiene dos capas:
- una **postura**, que se suaviza hacia su objetivo (emociones y gestos), de modo que nunca salta;
- una **oscilación** encima (respiración, balanceo, paso).

**Luma**
- **Reposo:** respiración en cabeza y brazos, manto y pétalo con retraso, y antenas siempre vivas.
- **Saltitos:** los de siempre. Ahora recoge y abre las piernas, sube los brazos, el manto se queda atrás y las antenas latiguean al aterrizar.
- **Hablar:** cabeza y mano.
- **Emociones:**
  - alegría: brazos arriba;
  - tristeza: cabeza baja y antenas caídas;
  - preocupación: manos juntas y temblor;
  - curiosidad: cabeza ladeada.
- **Cuidar la flor:** ver el apartado 8.

**Daren**
- **Reposo vigilante:** la cabeza vigila el conducto.
- **Patrulla:** la de siempre, con piernas que andan, brazos en contrapaso y capa con retraso.
- **Hablar.**
- **Señalar o dar indicaciones:** brazo extendido hacia el interlocutor.
- **Peligro:** media guardia, brazo delantero arriba y capa recogida.
- **Postura protectora:** ver el apartado 6.

**Sira**
- **Flotación continua.**
- **Tres velos:** cada uno a su ritmo y nunca en fase; arrastran el movimiento de la flotación.
- **Pulsación:** del torso y de la luz del núcleo.
- **Hablar.**
- **Emociones:** tristeza (velos plegados) y preocupación (manos juntas).
- **Recuerdo:** las manos suben, los velos se abren y aparecen motas de luz.

**Orven**
- **Respiración lenta:** la cabeza y la barba van con retraso; las cuatro hojas de capa y el cinturón respiran desfasados.
- **Hablar y explicar:** la mano dibuja la explicación.
- **Descanso o cansancio.**
- **Sin tienda.**

## 5. Expresiones (retrato y cuerpo coherentes)

`Resources/Npcs/Rig/npc_cast.json` asigna un ánimo, y a veces un gesto, a cada una de las 30 líneas de los cuatro aldeanos. Se reconocen por su texto exacto, así que **ningún diálogo del nivel cambió**. Si una línea define su propio `mood`, ese tiene prioridad.

Al mostrarse una línea, `AbyssDialogueBox` hace dos cosas:
1. Elige el retrato de la expresión.
2. Avisa a `NpcSpeaker2D.CueLine`:
   - quien habla adopta la emoción y el gesto en el escenario;
   - el NPC de la conversación escucha las líneas de Cero y Kael.

Una línea sin entrada muestra la cara neutra (Neutral / Calm / Serene). Al terminar la conversación, la pose vuelve al reposo en un segundo.

**Ejemplos:**

| Personaje | Línea | Expresión y gesto |
|---|---|---|
| Luma | «¡Kael! ¿Trajiste…» | alegría y saludo |
| Luma | «…flor lumen que nunca he podido alcanzar» | tristeza |
| Daren | «Los Conductos Profundos…» | determinado y señala |
| Daren | «Tenemos problemas…» | preocupado, en guardia |
| Sira | «Recuerdos que…» | nostálgica, recuerdo |
| Orven | «…Mutágeno…» | explicando |

Las expresiones `Joy` de Daren y Sira (marcadas por Codex como «requiere validación narrativa») no se usan.

## 6. Estados preparados, sin activar

Ninguno de los dos estados se activa en la historia. El Acto I y el flujo del Acto III no cambian.
- **Luma enferma:** `NpcRig2D.SetIll(true)` funde las cinco piezas marchitas, ralentiza la respiración, baja la cabeza y los brazos y suprime los saltitos.
- **Daren protector:** `SetProtective(true)` abre la capa y el brazo sobre los demás y ensancha la postura.

## 7. Ciudad de Carne

Las 23 personas conservan su ID, posición, ruta, diálogo, línea repetida y condición. Cada una viste la anatomía, la cara y los accesorios de su rol (`npc_cast.json`):

| Rol | Personas | Aspecto y comportamiento |
|---|---|---|
| Guardia | Guardián del Pórtico, Vigía | Rig Guard con hombrera o cresta. Vigilante y planta los pies; se yergue cuando alguien llega. |
| Portador | Portadora, Portador, Portador del Barrio | Arnés y cara alerta. Recorre su ruta con las aletas remando, inclinado hacia la carga. |
| Ciudadano | Tejedora (bobina, manos que trabajan), Vecina del Eco (bufanda) | |
| Mercader | Mercader de Nódulos | Bolsa; ofrece un nódulo cada pocos segundos y al hablar. |
| Sanadora | Sanadora | Campana gelatinosa que pulsa como una medusa, tentáculos, núcleo que late y parpadeo. |
| Paciente | Habitante debilitado, cinco pacientes | Cara enferma, parche o velo. Descansan en el suelo, respiran despacio y tienen las antenas caídas; los dormidos se recuestan. |
| Cuidadora | 2 cuidadoras | Membrana de abrigo, inclinadas sobre los pacientes. |
| Familia | Dos adultos y el pequeño habitante | Abrigo; el pequeño, con gorro, rebota más. |
| Refugiado | 3 refugiados | Chal, cara enferma o alerta, acurrucados, con un escalofrío. |

**El desastre** (`FlagPresence2D`, sin cambios): se van 7 habitantes y aparecen 4 refugiados. El estado persiste al cargar la partida.

## 8. Compatibilidad con misiones y diálogos

- **Flor de Luma:** la recogida (`act1.quest.luma_flower`) y la entrega (`act1.quest.luma_flower.done`) no cambian.
  - Durante las líneas de la entrega, la flor aparece en la mano de Luma.
  - Después de la entrega, Luma la sostiene: la flor tiene su propio balanceo y halo, y cada 7 s ella la cuida.
- **Resto de misiones:** sin cambios en Daren (compuerta de los Conductos Profundos), Sira (núcleos de memoria y mapa) ni Orven (mutágeno y santuario).
- **Lógica sin tocar:**
  - flags de conversación;
  - líneas repetidas;
  - triggers;
  - `HealingAttempt2D` (sus tintes siguen funcionando: el rig solo toca el alfa).

## 9. Scripts

- **Nuevo `Scripts/Narrative/NpcRig2D.cs`:** un único componente para todos (7 anatomías) con poses por familia.
- **Nuevo `Scripts/Narrative/NpcCast2D.cs`:** lee `npc_cast.json` (aspecto por ID, ánimo y gesto por línea).
- **`NpcSpeaker2D.cs`:** ampliado, no reconstruido.
  - construye el rig primero; el warp del concept queda como respaldo;
  - pasa al rig el movimiento que ya calculaba;
  - registra quién habla (`Speaking`, `Find`, `CueLine`, `RolePortraitOf`);
  - mantiene la flor de Luma según su flag.
- **`AbyssDialogueBox.cs`:** `NpcFace` (expresión → retrato de rol → retrato único) y la llamada a `CueLine`.
- **Nuevo test:** `Editor/Tests/InnerAbyssNpcRigTests.cs`.

## 10. Rendimiento

| Ámbito | Rigs | Piezas | Coste por fotograma |
|---|---|---|---|
| Aldea | 4 | 55 | 0,037 ms los cuatro |
| Ciudad | 23 | 248 | 0,146 ms si todos estuvieran en pantalla |

- **Fuera de cámara:** los rigs no calculan pose (`ViewCull2D`); solo sigue la ruta.
- **Texturas:** unos 5,3 MB en disco con los mapas normales. Los sprites se comparten entre NPC del mismo rig y la misma altura.

## 11. Pruebas

Todo se ejecutó en Unity 6000.5.5f1 en batchmode con Play Mode.

**Tests nuevos** (`InnerAbyssNpcRigTests`), en verde en tres ejecuciones:

| Test | Comprobaciones | Contenido |
|---|---|---|
| `Npc_VillageArticulatedRigs` | 1–14 | Los cuatro con rig y todas sus piezas. Enfermedad, protección y flor apagadas al empezar. De pie en el suelo. Piezas que se mueven solas. Sira flotando con velos desfasados. Conversación con retrato Joy y cuerpo alegre. Cara neutra por defecto. Tristeza que baja la cabeza. Daren que señala y se pone en guardia. Recuerdo de Sira. Orven que explica y vuelve al reposo. Flor tras la entrega, con balanceo propio. Enfermedad que entra y sale. Postura protectora. Patrulla con piernas. Coste. |
| `Npc_CityArticulatedRoles` | 15–24 | 23 habitantes con ID, posición, anatomía, cara y accesorio. 9 roles distintos. Portadora que recorre su ruta remando. Guardia en el suelo. Mercader y Sanadora con retrato de rol. Paciente en el suelo con cara enferma. Desastre (se van 7 y aparecen 4 refugiados vestidos de su rol). Persistencia tras cargar. Coste. |

**Regresión de los Actos I–III:** 30 tests de 11 clases (Acto I smoke e integración, Acto II, Acto III, pulido del Acto III, compañero, rendimiento, entrega, enemigos, arreglos de playtest y NPC).
- **Resultado: 29/30.** El único fallo es `Map_ZoomStopsAtTheWholeMap_DragPans…`, que depende del entorno:
  - en batchmode **sin gráficos** falla siempre con el mismo valor, también con el código anterior;
  - **con gráficos** pasa, tanto con el código actual como con el de HEAD (comprobado restaurando temporalmente el archivo).
  - Este trabajo no toca el mapa.
- **`Guide_FollowsTheStory…` (test mío del 8ab9fff):** falló una vez de forma intermitente; esperaba un único `FixedUpdate` para que el enemigo se girara. Se endureció para esperar hasta 0,5 s manteniendo la velocidad, y pasó en dos ejecuciones seguidas. No cambió código del juego.

**Compilación:** `Assembly-CSharp` y `Assembly-CSharp-Editor` sin errores.

## 12. Capturas

`09_docs/review_captures/npc_rigs_2026-12-05/` contiene 21 capturas de la cámara del juego:
- **Aldea:**
  - los cuatro juntos;
  - Luma, Orven y Sira flotando, cada uno por separado;
  - Luma hablando (con la interfaz y el retrato Joy);
  - Daren dando indicaciones (con y sin interfaz), en peligro, protector y caminando;
  - Sira recordando;
  - Orven explicando;
  - Luma con la flor y Luma enferma.
- **Ciudad:**
  - ciudadano con portador;
  - guardias;
  - familia con paciente;
  - enfermería;
  - mercader y sanadora hablando (retratos de rol);
  - refugiados tras el desastre.

## 13. Limitaciones y commit

- **Revisión humana en movimiento:** las capturas son fotogramas.
- **Defectos que ya señalaba Codex** (no se repintó nada):
  - los codos y rodillas de Daren y las uniones de Sira se probaron con ángulos moderados;
  - los ciudadanos comparten la silueta esférica, y la variedad viene de accesorios, cara, tamaño y comportamiento;
  - solo Citizen tiene tres caras.
- **Retratos de la ciudad:** son uno por rol, no por emoción.

Commit local `bc6f6a4` en `Feature_MasterPlan2D` (sin push).
