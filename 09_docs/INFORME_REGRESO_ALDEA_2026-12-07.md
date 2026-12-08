# Acto III · Regreso a la Aldea del Flujo — 2026-12-07

Corrección narrativa pedida por el GDD v4: la línea 148 («Retorno a Aldea del Flujo: Luma enferma, Daren protege a otros…») y las líneas 97–98 y 290. El juego construido salía de C22 hacia C25 sin pasar por la aldea (diferencia ya anotada en `ESTADO_PROYECTO.md` y en PROGRESO).

Recuperación: tag `recovery/pre-village-return` (= `e7a4d27`). Rama `Feature_MasterPlan2D`.

## 1. Ruta elegida
- **C22 · Calle del Eco → Aldea del Flujo** por una vena (`vein_conduit`, mecanismo ya existente). La boca está en el extremo este de C22, x 595,2. Aparece con `A3_CityAftermathSeen` y desaparece con `Act4Entered`.
- **Justificación.** Desde C22 la aldea queda a unas 540 unidades, con todo el Acto II de por medio. Volver a pie obligaría a recorrer decenas de salas vacías, justo lo que el encargo pide evitar. La vena repite el precedente de C22 ↔ C11 (`act3.conduit.echo`): una arteria de la propia ciudad. Además está motivada por la historia, porque el flujo verde del desastre baja por esas venas hasta la aldea, como cuenta Daren.
- **Sin elementos nuevos.** No hay teletransporte genérico, portal ni escena Unity nueva. Se reutilizan el viaje, el bloqueo de control y el ajuste de cámara de `VeinConduit2D`.
- **Llegada.** La pareja llega junta al lado este de la aldea (x 59,7).
- **Regreso.** La boca de vuelta (`act3.conduit.village_back`, x 61) aparece después de la escena, junto a la barrera, y devuelve a la pareja a C22 (x 593,8). Desde allí se sigue el camino de siempre hacia C24 y C25.
- **Mapa.** Enlace `a3c22 ↔ village` de tipo atajo, visible después de usar la vena (igual que la de C11).

## 2. Activación de la escena
- **Escena.** `A3_VillageReturnSeen`, una secuencia `reveal` ya existente: encuadre de la aldea y después la conversación.
- **Condición.** Requiere `A3_CityAftermathSeen`, que exige a su vez `A3_HealingAttemptDisasterComplete`. Antes del desastre no se activa nunca (comprobado).
- **Disparador.** Está en x 58,4, un paso al oeste de la llegada. La escena empieza con la primera pisada en la aldea, no en el instante de llegar.
- **Una sola vez.** La bandera se fija al empezar la escena y se autoguarda al terminar. Si se abandona a mitad, se vuelve al guardado anterior y la escena se repite entera; no se pierde.
- **Sonido.** El latido (`Heartbeat`). Sin música épica; la música de la aldea es la de su contexto.
- **Escena 23 condicionada.** La conversación de salida de C25 (`A3_ExitConversationSeen`) ahora requiere `A3_VillageReturnSeen`. No se puede saltar la consecuencia y la escena 23 llega después, como cierre.

## 3. Luma
- **La misma Luma del Acto I.** Misma entrada `act1.npc.luma`, mismo `NpcSpeaker2D` y mismo `NpcRig2D`. No hay segunda versión ni controlador duplicado.
- **Desde el desastre:**
  - `SetIll(true)`: las cinco piezas marchitas de Codex (Head_Ill, Torso_Ill, Mantle_Wilted y las dos antenas caídas) sustituyen a las sanas con un fundido.
  - Respiración más lenta (ritmo 0,55) y emoción `Weak`.
  - Sin saltitos: reposa en el suelo.
- **Expresión.** Retratos `Weakness`, `Illness` y `Hope`.
- **Tono.** No es monstruosa, no se cura y no muere.
- **Corrección incluida.** Al detener los saltos, la fase quedaba congelada a media altura y Luma flotaba (visible en la primera captura). Ahora reposa en el suelo: altura del cuerpo 0,000 en la prueba.

## 4. Daren
- **El mismo Daren** (`act1.npc.daren`). Con `SetProtective(true)` usa la postura protectora existente: brazo lejano y capa abiertos sobre los demás, postura ancha.
- **Deja de patrullar.** Queda plantado en su puesto (x 56,8), entre la vena del este y Luma y Orven, mirando al este. Medido: 0,00 u de desplazamiento en 2,5 s.
- **Ánimo.** Retratos `Vigilant`, `Worried`, `Sad` y `Determined`. Preocupado y firme; nunca enemigo de Cero.

## 5. Diálogos (nuevos, en español)
**Escena** (13 líneas): Daren, Kael, Daren, Daren, Cero, Luma, Cero, Luma, Kael, Daren, Orven, Kael, Luma.
- **Cero carga la culpa** sin que nadie le culpe: «Lo siento. Yo solo quería curarlos... y el flujo se volvió esto.»
- **Kael se preocupa:** «Querías ayudar. Pero esto no se va a detener solo.»
- **Deterioro de la aldea:** las luces que se apagan y el flujo verde por las venas.
- **Necesidad de continuar.** Orven: «Si existe una respuesta, late en el Santuario del Pulso.» No repite la frase de Kael de la escena 23, que sigue en C25.
- **Luma:** dos ecos del Acto I, los «nombres» que iba a enseñarle y «cuando se apagaron las luces la otra vez». Termina con «Volved... ¿sí?».

**Después de la escena** (una vez cada uno, con línea breve de repetición después):
- **Luma:** «Daren no me deja salir de casa…» y, al repetir, «Estoy bien... solo un poco cansada…».
- **Daren:** «Vigilo la vena del este…» y, al repetir, «Seguid adelante. Aquí aguantaremos.» (gesto `Protect`).
- **Orven:** solo línea de repetición, que nombra el Santuario del Pulso.

Ninguna línea anticipa la decisión D2. Los tres textos repetidos llevan su ánimo en `npc_cast.json`, el mecanismo que ya existía.

## 6. Recursos visuales reutilizados
- **Patrón.** Piezas duplicadas: versión limpia con `hideFlag` y versión afectada con `requiresFlag` sobre `A3_HealingAttemptDisasterComplete`, igual que en C22–C24.
- **Deterioro localizado en el este** (por donde entró el flujo):
  - la casa-hoja de x 58,6, gris verdosa;
  - las dos setas luminosas, apagadas;
  - dos faroles retirados (las luces que se apagaron);
  - la luz cálida central, más tenue;
  - el conducto del techo, verde amarillento;
  - motas cálidas reducidas al oeste y motas y luz verdes en el este;
  - dos membranas colgantes verdes y dos bulbos caídos (`act2/hang_membrane_a/c`, `act2/flora_bulbs`);
  - las flores lumen de Luma, mortecinas.
- **Sin cambios:** el árbol corazón, el santuario, las casas del oeste, Sira y la plaza alta. La aldea conserva su identidad.
- **Sin recursos nuevos.** No hay arte, rigs ni sonidos nuevos.

## 7. Banderas nuevas
| Bandera | Se fija | Uso |
|---|---|---|
| `act3.conduit.village` | Al usar la vena de C22 | Objetivo, mapa (atajo), boca de regreso |
| `A3_VillageReturnSeen` | Al empezar la escena (autoguardado al terminar) | Condición de `A3_ExitConversationSeen` y de `act3.obj.exit` |
| `act3.conduit.village_back` | Al usar la vena de regreso | Objetivo de regreso |
| `act1.npc.luma.after`, `act1.npc.daren.after` | Al terminar la conversación posterior | Paso a la línea breve |

**Objetivos nuevos:**
- `act3.obj.village_vein`: «Sigue el flujo verde: la vena del este de la Calle del Eco baja hacia la Aldea del Flujo».
- `act3.obj.village`: «Busca a Luma y a Daren en la Aldea del Flujo».
- `act3.obj.village_back`: «Vuelve por la vena a la Calle del Eco».

**Objetivos modificados.** `act3.obj.exit` requiere ahora `A3_VillageReturnSeen`. `act4.obj.sanctuary` no cambia: sigue después de `Act3Completed`. La selección de acto (`ActSelect2D`) da por hechas las tres banderas nuevas al empezar en el Acto IV.

## 8. Guardado
- **Sin cambios en el sistema global de guardado.** Las banderas son cadenas de `GameSession`, como todas las demás.
- **Partidas antiguas:**
  - Entre la escena 22 y la 23: el siguiente objetivo es la vena y la escena 23 espera. Sin bloqueo.
  - Pasadas de `Act3Completed`: ningún objetivo las devuelve atrás y la puerta al Acto IV sigue abierta. La aldea es visitable mientras no exista `Act4Entered`.
  - Con `Act4Entered`: la vena de C22 se cierra.

## 9. Archivos
| Archivo | Cambio |
|---|---|
| `Scripts/Narrative/NpcSpeaker2D.cs` | `SetStoryState` sobre el mismo NPC: líneas y pose desde una bandera, Daren que mantiene el puesto, Luma enferma en reposo |
| `Scripts/Level/LevelLayout2D.cs` | Campos `stateFlag / stateLines / stateRepeat / statePose` de la entrada npc |
| `Scripts/Gameplay/ActSelect2D.cs` | Tres banderas nuevas en el grupo del Acto III |
| `Resources/Levels/SC_Act1_Prototype.json` | Dos venas, la escena, tres objetivos, el enlace, el estado de Luma, Daren y Orven, y el decorado deteriorado |
| `Resources/Npcs/Rig/npc_cast.json` | Ánimo de las tres líneas de repetición |
| `Editor/Tests/InnerAbyssVillageReturnTests.cs` | Nuevo (2 pruebas) |
| `Editor/Tests/InnerAbyssAct3Tests.cs` | El recorrido del Acto III pasa por la aldea antes de C25 |
| `09_docs/review_captures/regreso_aldea_2026-12-07/` | 16 capturas |

**No se tocaron:**
- los rigs de enemigos ni la corrección de C23 (`e7a4d27`);
- los finales;
- el Acto IV;
- el sistema de guardado;
- escenas, prefabs ni Input Actions.

## 10. Pruebas
Todas las pruebas son automáticas, en Unity 6000.5.5f1 en batchmode y en Play Mode real. Compilación: Assembly-CSharp y Assembly-CSharp-Editor sin errores.

**`InnerAbyssVillageReturnTests`: 2/2 en verde** (ejecución final), con el desastre real de C24 y la escena 22 real.

| # | Comprobación | Resultado |
|---|---|---|
| 1 | Aldea antes: 6 piezas limpias, 0 deterioradas, sin venas | OK |
| 2 | Luma sana y Daren en su puesto antes | OK |
| 3 | Desastre real y después: la misma Luma y el mismo Daren (misma instancia) cambian de estado | OK |
| 4 | Escena 22 → objetivo de la vena | OK |
| 5 | Objetivos: `aftermath` → `village_vein` → `village` → `village_back` → `exit` → `act4.obj.sanctuary` | OK |
| 6 | Ruta: la vena lleva a los dos juntos (Cero 59,7 y Kael 58,8) | OK |
| 7 | El disparador no actúa antes del desastre; actúa con un paso en la aldea | OK |
| 8 | Luma: piezas marchitas visibles, en reposo (altura 0,000) | OK |
| 9 | Daren protector: postura, 0,00 u de patrulla, mirando al este | OK |
| 10 | Las 13 líneas, los cuatro personajes hablan, se menciona el Santuario y no se repite la escena 23; conversaciones posteriores una vez y luego línea breve | OK |
| 11 | No se repite: ni al volver a cruzar el disparador ni después de cargar | OK |
| 12 | Identidad: un solo Luma, Daren y Orven en el mundo | OK |
| 13 | Guardar y cargar: el autoguardado de la escena restaura bandera, vena, Luma enferma, Daren protector y deterioro | OK |
| 14 | Sin duplicados de NPC ni de escena | OK |
| 15 | Cooperación: el cambio a Kael funciona en la aldea; los dos viajan juntos | OK |
| 16 | Camino al Acto IV: regreso por la vena, escena 23, `Act3Completed`, puerta del Pulso abierta | OK |
| 17 | Sin D2: `FinalRoute2D.Committed` falso, sin `act4.snapshot.d2` ni `Act4Entered` | OK |
| 18 | Errores de consola: el Test Runner falla ante cualquier `LogError` o excepción y no hubo ninguno | OK |

Partidas antiguas (`Village_OldSavesAreNeverBlocked`):
- Entre las escenas 22 y 23: se envía al jugador a la vena.
- Pasada de `Act3Completed`: no se le devuelve atrás y el Acto IV sigue abierto.
- Con `Act4Entered`: la vena se cierra.

**Regresión** (29 pruebas: Actos I, III y IV, compañero, NPC, C23 y esfínter gemelo):
- **27/29 en la primera pasada.** Fallaron dos, ambas por este cambio:
  - `Act3_Silence_C22toC25`: el recorrido nuevo usaba la posición antigua del disparador.
  - `Npc_VillageArticulatedRigs`: el estado narrativo revertía un `SetIll` llamado directamente. Ahora solo actúa cuando cambia la bandera.
- **Repetición tras corregir:** esas dos y las dos de la aldea en verde (5/5 con `Npc_CityArticulatedRoles`).
- **En verde a la primera:** Act1 (3), Act3 (las otras 5 de 6, rig del Guardián incluido), Act4 (12, incluidos ambos finales y la secuencia en tiempo real), selección de acto (1), C23 (2), compañero (2), NPC de la ciudad (1) y esfínter gemelo (1).

**Sin partida humana.** No se jugó la secuencia a mano.

## 11. Capturas (`09_docs/review_captures/regreso_aldea_2026-12-07/`)
Capturas en motor (cámara del juego; las que llevan diálogo incluyen la interfaz):
- `01` / `02`: la aldea antes del desastre, con Luma y Daren sanos.
- `03`: la vena en C22.
- `04`: C25 esperando la aldea.
- `05`: la llegada.
- `06`: el encuadre de la escena.
- `07`: Cero y Kael durante la conversación, con Daren hablando.
- `08` / `09`: Luma enferma, sola y con su retrato `Weakness`.
- `10`: la culpa de Cero.
- `11`: Daren protegiendo.
- `12`: el estado después de la escena.
- `13` / `14`: las conversaciones posteriores.
- `15`: después de cargar.
- `16`: la vena de regreso.
- `17`: el paso por la aldea dentro del recorrido completo del Acto III.

## 12. Pendiente
- **Partida humana.** No se ha jugado a mano: las pruebas automáticas recorren la secuencia completa, pero no sustituyen una partida humana.
- **Ritmo y lectura de la escena** con mando y teclado reales.
- **Visibilidad del deterioro.** Es deliberadamente local. Si se quiere más contraste, se puede ajustar el tinte.
- **Membranas colgantes.** Quedan sobre el encuadre habitual y no se ven en las capturas tomadas.

## 13. Commit
Commit local en `Feature_MasterPlan2D`, mensaje «Act III: return to the Aldea del Flujo — ill Luma, protective Daren, vein route». Sin push. Solo los archivos de esta tarea. Los cambios ajenos que ya había en Git (atlas borrados, `ESTADO_PROYECTO.md`, paquetes Aura, carpetas de entrada de `09_docs`) no se incluyen.
