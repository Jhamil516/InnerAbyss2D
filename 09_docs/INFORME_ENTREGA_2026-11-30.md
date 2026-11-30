# INNER ABYSS 2D — Pulido final, integración selectiva y build de entrega (2026-11-30)

**Rama:** `Feature_MasterPlan2D` · **Punto de recuperación previo:** etiqueta `recovery/pre-entrega` (commit `a411581`) · **Entrega:** 3 de diciembre de 2026.

Este informe separa lo comprobado con tests y capturas de Unity de lo que necesita una persona jugando y escuchando.

## 1. Recursos nuevos integrados (de `09_docs/Visual_Audio_Enhancements/`)

Los originales no se tocaron. `prepare_fx.py` genera las hojas y copia los audios elegidos.

| Recurso | Uso en el juego | Archivo generado |
|---|---|---|
| Campo de fuerza en bucle, 33 cuadros (zookeeper, CC0) | Burbuja cian de la Barrera de contención de Kael. Dura lo que dura la barrera y se dibuja detrás de Kael. | `Resources/Fx/fx_ward_loop.png` |
| Hoja de barrera, 25 cuadros (gfroad, CC0) | Apertura (invertida) y cierre de la barrera. También forma parte del sacrificio de Kael. | `fx_ward_open.png`, `fx_ward_close.png` |
| Cortes de alta resolución, Jab y Leap (MetaShinryu, CC0) | 6 medias lunas para los tajos: Cero verde y rápido, Kael carmesí y más ancho, Corte purificador cian. | `fx_cut.png` |
| Máscara de fundido, 15 cuadros (Screaming Brain Studios, CC0) | Desaparición de Cero en el final de Kael: el cuerpo se deshace en hebras. | `fx_melt.png` |
| `roar_02.ogg` (rubberduck, CC0) | Rugido de criatura superpuesto al rugido sintetizado del Centinela Carmesí. | `Sfx/Enhancements/Crimson_Sentinel/` |
| `ghostbreath.flac` (qubodup, CC0) | Respiración de la Madre de las Esporas en las pausas entre ataques (cada 6–9 s). | `Sfx/Enhancements/Spore_Mother/` |
| `loop_bubbles_02.ogg` y `loop_water_02.ogg` (rubberduck, CC0) | Acentos ocasionales del ambiente del Acto I, junto al latido. | `Sfx/Enhancements/Act_01/` |
| `moving_leaves_stereo.ogg` (Augmentality) y `short_wind_sound.wav` (remaxim), CC0 | Acentos ocasionales del ambiente del Acto II. | `Sfx/Enhancements/Act_02/` |

## 2. Recursos descartados

- **`monster_roar.wav`:** dura 7,2 s y su rugido sostenido ocupa unos 4 s; el rugido del Centinela dura 1,6 s.
- **`breath.ogg`:** dura 0,67 s; se prefirió `ghostbreath`, más lento.
- **`Smoke30Frames.png`:** no había una necesidad concreta sin efecto que lo justificara antes de la entrega.
- **Máscaras `Dissolve_Mask`:** ruido de píxeles de 128 px que se lee como digital, no orgánico. Para Cero se eligió la máscara Melt.
- **`TextureDissolveShader.shadergraph` (MIT):**
  - Se probó aislado en Unity 6000.5.5f1: importa sin errores, es compatible y tiene 1 pasada.
  - No se integró porque el fundido se resolvió con `SpriteMask`, sin shader nuevo.
  - Copia de prueba y sonda borradas; no se cambió la configuración de render.

## 3. Kael

- **Barrera de contención:** `KaelWardVfx2D`, nuevo.
  - Burbuja en bucle detrás de él, con el anillo antiguo como borde tenue.
  - Aparece en 0,12 s y se apaga en los últimos 0,22 s, sincronizada con la duración real de la barrera.
  - Apertura y cierre con la hoja de barrera, translúcidos y detrás de él.
  - La duración, el coste de energía y la anulación de daño no cambian.
- **Tajos:** media luna carmesí, de 0,2 s; el Corte purificador es cian.
- **Sacrificio (K5):** `ContainmentRelease`, nuevo; sustituye a la desintegración con otro color.
  1. Su barrera se levanta y se cierra a su alrededor.
  2. El cuerpo se llena de luz cian.
  3. La barrera se pliega en una línea y la energía sale en anillos crecientes.
- **Muerte de Kael en el final de Cero:** no cambia. Conserva su identidad de pétalos rojos.

## 4. Cero

- **Tajos:** media luna verde, ligera, de 0,15 s.
- **Desaparición en «El ciclo continúa» (K3):** a los pasos existentes (motas verdes y mano translúcida) se suma una máscara de fundido: el cuerpo se deshace en hebras verticales mientras suben las partículas. La máscara solo afecta a Cero.

## 5. Menús, mando y música

- **«PROBAR UN ACTO»:**
  - Solo aparece en el Editor, en builds de desarrollo o con `-innerabyss-actselect`.
  - En la build de entrega no se muestra.
  - Las escenas y herramientas internas se conservan.
- **Mando en menús:**
  - A acepta (`UI/Submit` → `<Gamepad>/buttonSouth`).
  - B vuelve (`UI/Cancel` → `<Gamepad>/buttonEast`).
  - La cruceta y el stick navegan.
  - En el menú principal, B y Esc cierran Opciones, Créditos y las ranuras. Antes Esc no los cerraba.
  - En el juego, B cierra la pantalla superior (pausa, mapa…), igual que Start y Esc.
  - LB (Sincronía) y la cruceta (poderes) no cambian.
- **Música del menú:** se reutiliza «Cryptic Sorrow» de Kevin MacLeod, ya autorizada y acreditada. No se descargó nada y las pistas de los actos no cambian.

## 6. Pruebas automáticas (Unity 6000.5.5f1, batchmode)

- **Suite completa:** se lanzó tras la build y **se detuvo a petición del usuario** cuando iba por los primeros tests del Acto I. Llegó a compilar todo el proyecto, tests incluidos, sin errores. La última suite completa en verde es la del 28/11 (63/63), anterior a estos cambios.
- **Tests dirigidos en verde el 30/11** (sobre el código final o casi final):
  - `InnerAbyssInputTests`, `Fx_BanksLoadWithTheirImportSettings`, `Fx_GameplayFeedbackFollowsRealEvents`;
  - `Music_EachTrackImportedOnceStreamedAndMapped`, `Music_FollowsActsRoomsPauseDeathVolumeAndMenu`;
  - `Act4_Ending_KaelRoute_ElCicloContinua` (repetido tras corregir el fundido) y `Act4_Ending_KaelRoute_SkipKeepsStoryAndSave`;
  - `Delivery_KaelBarrier…` y `Delivery_SaveFlow…`.
- **Sin ejecutar en su versión final:** `Delivery_MainMenu_GamepadAcceptBackNavigate`.
  - Su parte de mando (cruceta, A abre Opciones y ranuras, B las cierra) pasó en las ejecuciones anteriores.
  - El cierre de Créditos con B se añadió después y no se ha ejecutado.
  - Los demás tests de la suite (Actos I–III, jefes, compañero, ruta de Cero…) no se repitieron tras estos cambios.
- **`InnerAbyssDeliveryTests`, nuevo, 3 tests:**
  1. Menú con mando virtual: la cruceta navega, A abre Opciones, ranuras y Créditos, B los cierra, y suena la pista del menú.
  2. Barrera de Kael: visible durante toda la barrera y detrás de su rig, el bucle avanza y se apaga con ella. Además, los cortes no sobreviven al tajo y B cierra la pausa.
  3. Guardado completo:
     - Nueva partida con el mando en la ranura 1, que se guarda al empezar.
     - Checkpoint registrado y reaparición en él.
     - Guardado en santuario.
     - Cambio a Kael sin alterar historia, poderes ni punto de reaparición.
     - Vuelta al menú y Continuar, que reaparece en el santuario con Kael.
- **Tests ampliados:**
  - Final de Kael: fundido de Cero hasta el último cuadro, liberación de contención y nada que quede después.
  - Mando: Submit y Cancel en teclado y mando.
  - Bancos: 90 sonidos y las 5 hojas nuevas.
  - Música: pista del menú.
- **Ya cubiertos por la suite:**
  - D1 y D2 con guardado protegido, ambos finales registrados y «Revive la decisión».
  - Las huidas exigen ascensos, descensos y cambios de dirección:
    - Cero: al menos 2 ascensos, 3 descensos y 2 tramos hacia el oeste;
    - Kael: al menos 3 ascensos, 1 descenso y 3 cambios de dirección;
    - en ambas, cada escalón se alcanza con doble salto.
  - Jefes, compañero, combate, parry y Sincronía.
- **Capturas reales de Game View:** `09_docs/review_captures/entrega_2026-11-30/` (barrera, cortes, fundido, liberación y Continuar con Kael).

## 7. Build de Windows

- **Ubicación:** `A:/Unity_Projects/InnerAbyss2D_Builds/Entrega_2026-11-30/InnerAbyss2D.exe`, 563 MB. La build anterior en `Windows/` no se tocó.
- **Resultado:** `Build Finished, Result: Success`. Escenas: SC_Boot, SC_MainMenu y SC_Act1_Prototype. Incluye los cambios del mando. `manifest` y `lock` restaurados idénticos.
- **Arranque:** el ejecutable inicia en D3D12 (RTX 3050), carga las escenas sin excepciones (`Player.log`) y sigue vivo.
- **No se pudo comprobar:** la navegación interactiva. Windows estaba bloqueado: la captura muestra la pantalla de bloqueo y el sistema denegó las pulsaciones. Falta comprobarla en persona.
- **Rendimiento (medición nueva):** build aparte con sonda temporal, borrada después; misma máquina, 1920×1080, Ultra.
  - **Primera pasada:** 60 fps en 7 de 8 puntos, con CPU de 7,1 a 8,1 ms por frame; con el presupuesto de efectos lleno, 7,4–7,7 ms.
  - **Tirones:** un tirón aislado de 239 ms en la huida de Cero, sin recolector de basura.
  - **Segunda pasada:** varios tirones de unos 500 ms. La CPU no cambió, así que coincide con la sesión bloqueada o la ventana sin foco, ya observado el 27–28/11.
  - **Pendiente:** confirmar con la ventana activa.

## 8. Revisión humana necesaria

1. Partida completa con teclado y con un **mando físico**: los cuatro actos, ambos finales, huidas y jefes.
2. **Navegación del menú en la build** con teclado y mando: Nueva partida, Continuar, Opciones, Créditos y Salir.
3. **Escucha:**
   - el rugido nuevo del Centinela, la respiración de la Madre (nivel y timbre) y los acentos de agua, hojas y viento;
   - la pista del menú y la mezcla general.
4. **A velocidad normal:**
   - la barrera, sobre todo la apertura (¿se lee bien?, ¿tapa algo?);
   - las medias lunas (¿encajan con las espadas?);
   - el fundido de Cero y el sacrificio de Kael.
5. **Rendimiento:** con la ventana activa, para descartar los tirones de 0,5 s.

## 9. Pendientes conocidos

- **Repetir la suite completa** (unos 80 min, con Unity cerrado) antes de dar la entrega por cerrada.
- Añadir a los créditos del juego los autores CC0 de la segunda colección (no es obligatorio en CC0). No se hizo para no cambiar código después de la build.

- El HUD y los avisos muestran solo teclas (F, 1–3, «pulsa E»).
- Con teclado virtual, en el Editor no se pueden probar Enter y Esc del menú: el Input System solo entrega teclado con la Game View enfocada. Se prueban con mando virtual y en la build.
- Falta el arte definitivo por capas de Cero y Kael (F3, bloqueado) y siguen las demás carencias listadas en `INVENTARIO_IMPLEMENTADO_2026-11-28.md` §13.
- El compañero aún se reagrupa en 3 pasos, y la prueba del compañero en C15 falla a veces.
