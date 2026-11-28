# INNER ABYSS 2D — Efectos de sonido y visuales (2026-11-28)

**Rama:** `Feature_MasterPlan2D` · **Respaldo previo:** commit `9c2a8b9`, etiqueta `recovery/pre-sfx-vfx`.

**Bibliotecas:** `09_docs/Sound_Effects_Library/` (86 audios CC0) y `09_docs/VFX_Library/` (112 PNG CC0). Los originales no se modificaron. Toda la integración es en tiempo de ejecución, sin cambios en escenas, prefabs, Input Actions ni paquetes. La música (`MusicDirector2D` y sus 15 pistas) no se tocó.

## Cómo funciona

- **`Sfx2D` (`Scripts/Gameplay/Sfx2D.cs`).** Es el único canal de efectos.
  - **Banco de datos:** `Resources/Audio/Sfx/sfx_bank.json`, con 74 señales; cada una define archivos, volumen, variación de tono, intervalo mínimo, voces y bus.
  - **Voces:** 14 de efectos y 3 de interfaz, reutilizables; si una señal supera sus voces, se reutiliza la más antigua.
  - **Repetición:** variación de tono ±2–10 % y nunca el mismo archivo dos veces seguidas.
  - **Posición:** paneo según el lado de la pantalla; fuera de cámara la señal se omite.
  - **Escenas:** al cambiar de escena se cortan los efectos.
  - **Ambiente:** reproduce el fondo de ambiente de cada acto.
  - **Integración con lo existente:**
    - las señales procedurales de `BossAudio2D` tocan su muestra cuando existe; algunas la sustituyen y otras la superponen, y las voces sintetizadas se conservan;
    - `Act1ProceduralAudio2D` ya no suena al pulsar teclas: lo hacen los eventos reales.
- **Buses:** MÚSICA (intacto), EFECTOS, INTERFAZ (nuevo) y AMBIENTE (nuevo), cada uno con su control en Opciones (`AudioSettingsStore`, `AbyssOptionsPanel`).
- **`Fx2D` (`Scripts/World/Fx2D.cs`).**
  - Hojas blancas teñidas en el juego: verde Cero, carmesí y cian Kael, y el color de cada enemigo.
  - Un único actualizador con reserva de renderers y límite de 80 efectos; material sin iluminación compartido.
  - Nunca se crean efectos fuera de cámara, y respeta «REDUCIR DESTELLOS».
  - Los efectos desaparecen solos y al cambiar de escena.
- **Componentes de respuesta:**
  - **`CharacterFeedback2D` (Cero y Kael):** solo responde a eventos reales. Movimiento, espada, defensa y poderes llegan a través de los eventos nuevos `CharacterMotor2D.Jumped/Dashed/Landed` y `CharacterPower2D.PowerEvent`.
  - **`EnemyFeedback2D` (enemigos y jefes):** sonido de avisos, impactos, armadura y derrota; chispas en el punto real de contacto.
  - **`ActAmbience2D`:** el ambiente de cada acto.
- **Importación:** `Editor/Tools/FxImportRules.cs`. Sonidos cortos: mono y descomprimidos al cargar. Fondos de 5 s: comprimidos en memoria. Hojas de efectos: sin mipmaps y con bordes limpios.
- **Herramienta reproducible:** `.claude/skills/enemy-boss-animation/tools/prepare_fx.py` copia los sonidos, genera las hojas y escribe los dos bancos.

## 1. SFX importados

84 de 86 archivos, copia byte a byte, en `Assets/_InnerAbyss2D/Resources/Audio/Sfx/` con la estructura de la biblioteca:

- 6 de personajes, 14 de movimiento y 10 de combate;
- 8 de habilidades, 7 de enemigos y 11 de jefes;
- 12 de ambientes, 8 de cinemáticas y 8 de interfaz.

La lista exacta está en `sfx_bank.json`.

## 2. VFX importados

13 hojas en `Assets/_InnerAbyss2D/Resources/Fx/`, creadas a partir de 9 recursos de la biblioteca. Todas se convirtieron a luminancia blanca para teñirlas en el juego, salvo el humo, que ya era blanco.

| Hoja | Origen | Uso |
|---|---|---|
| `fx_puff` (8 variantes) | Kenney White Puff | polvo de salto, aterrizaje, dash y derrumbes |
| `fx_flash` (5) | Kenney Flash | golpe, parry, daño |
| `fx_blast` (5) | Kenney Explosion | impacto de contención, placas rotas |
| `fx_wave` (16 fotogramas) | Soluna Effect95 | doble salto, parry, barrera, checkpoint, latido del Acto IV |
| `fx_ringspark` (16) | para particlefx 13 | triple salto, pulso viral, Sincronía, intento de curación |
| `fx_burst` (16) | Soluna Explosion03 | Ruptura, nódulos de la Madre, muerte del jugador |
| `fx_sparks` (12) | rubberduck sparks | chispas de impacto en el punto de contacto |
| `fx_glow` (10) | rubberduck light glow | guardia, carga, esporas y energía ambiental |
| `fx_splash` (16) | Soluna Effect47 | membranas rotas, velos, cápsula, fragmentos |
| `fx_column` (14) | para teleporter 01 | Infiltración, reaparecer, descarga de la inyección |
| `fx_slash` (12) | Mikodrak Sword Fire | estela de espada (verde Cero, carmesí Kael, cian purificador) |
| `fx_disintegrate` (11) | superjoe | disolución de personajes en los finales |
| `fx_bubbles` (1) | para air bubbles 01 | burbujas del Acto I, cápsula |

## 3. No utilizados y por qué

- **Sonidos:**
  - `slime_001.ogg` (4,7 s) y `thrusterFire_000.ogg` (5 s): demasiado largos para un efecto, y no se pueden recortar sin una herramienta de conversión.
- **Imágenes:**
  - `particlefx_01/03/08/09/10/11/12/14`: anillos y fuegos en perspectiva cenital de 45°, que no encajan en la vista lateral 2D.
  - `particlefx_07`, `Explosion21` y `teleporter_hit`: duplican efectos ya seleccionados.
  - `Aura38`: llamas pequeñas sin uso claro.
  - `green_effect`: 32 px, demasiado pequeño.
  - `fog01` y `air_bubbles_02`: sin un hueco que los necesitara.
  - De las secuencias de Kenney y Mikodrak se usaron 8 de 25, 5 de 9, 5 de 9 y 12 de 35 fotogramas.

## 4. Scripts

- **Nuevos:** `Sfx2D.cs`, `Fx2D.cs`, `CharacterFeedback2D.cs`, `EnemyFeedback2D.cs`, `ActAmbience2D.cs`, `Editor/Tools/FxImportRules.cs` y `Editor/Tests/InnerAbyssFxTests.cs`.
- **Modificados:**
  - **Personajes:** `CharacterMotor2D` (eventos), `CharacterPower2D` (`PowerEvent`) y `Synchrony2D`.
  - **Audio:** `BossAudio2D` (muestras por señal) y `Act1ProceduralAudio2D` (sin duplicados).
  - **Jefes:** `BossEncounter2D`, `SporeMotherBoss2D` (raíces, nódulos), `ThresholdGuardianBoss2D` (Ejecución) y `FinalDuel2D` (guardia rota).
  - **Enemigos:** `WaveEnemy2D` (disparo).
  - **Nivel:** `Checkpoint2D`, `FlowMechanisms2D` (puertas), `WorldMechanisms2D` (velos, costras, placas, anclajes) y `CollapseChase2D` (derrumbes).
  - **Cinemáticas:** `PrologueCinematic2D`, `SisterSwordCeremony2D`, `KaelInjection2D`, `HealingAttempt2D` y `FinalEnding2D`.
  - **Interfaz:** `AbyssUiRoot` (pausa y mapa), `AbyssOptionsPanel`, `AudioSettingsStore`, `AudioBusSource`, `AbyssCredits` (créditos CC0 voluntarios), `AbyssButtonFeedback`, `AbyssCycleSelector` y `MenuButtonAudioFeedback2D`.
  - **Arranque:** `GameplayDirector2D`, que añade los componentes.

## 5–6. Prefabs y escenas

Ninguno modificado.

## 7. Personajes

- **Cero y Kael:**
  - pasos por superficie (blanda en I–II, firme en III, amortiguada en IV), nunca en el aire;
  - salto, doble salto, triple salto de Cero, dash, aterrizaje según la velocidad de caída;
  - corte y estela, daño, muerte, reaparición.
- **El compañero** suena más bajo que el personaje activo.

## 8. Habilidades

- **Cero:**
  - triple salto, dash y esquiva precisa;
  - pulso viral;
  - Ruptura orgánica, en dos fases: carga y liberación;
  - Infiltración, al atravesar el velo.
- **Kael:**
  - guardia;
  - parry en su ventana (metal más campana, onda, destello breve y vibración moderada);
  - barrera: activación, golpes absorbidos y fin;
  - Corte purificador;
  - Impacto de contención, en dos fases: caída e impacto;
  - inyección: convulsión, pulso del pecho y descarga.
- **Sincronía.**

## 9. Enemigos y jefes

- **Los cinco tipos de enemigo:** aviso por familia (crujido orgánico, filo, zumbido volador, esporas), impacto de carne o armadura, golpe bloqueado, disparo y derrota.
- **Centinela:** pisadas, golpes al suelo, choques contra pared, orbes, daño, fase y muerte, con muestras reales; los rugidos siguen siendo sintetizados.
- **Madre:** raíces (aviso y erupción), esporas y nube, rotura de nódulos.
- **Guardián:** cortes, desplazamientos, parry, aviso y golpe de la Ejecución.
- **Duelo:** choques de espadas, energía, guardia rota, fases.

## 10. Cinemáticas

- **Apertura de la cápsula.**
- **Entrega de la espada:** desenvainar, la hoja en la mano de Cero, primer corte.
- **Acto III:** intento de curación y propagación de la infección (derrumbe y alarma).
- **Inyección de Kael.**
- **Finales:** la disolución de los personajes se ve como desintegración eléctrica en el color de cada ruta. Lo propio de cada final (devastación en Cero, sacrificio y restauración en Kael) sigue en sus láminas y en las señales que ya tenían, ahora con muestras reales.

## 11. Problemas encontrados

1. Los sonidos de salto, dash y ataque del Acto I sonaban al pulsar la tecla aunque no hubiera salto ni ataque.
2. `ProtagonistDefense2D` se añade al personaje más tarde. Ahora `CharacterFeedback2D` se engancha a cada parte cuando aparece.
3. El aterrizaje se mide por altura de caída: la velocidad que lee el motor en cada paso de física no servía para esto.
4. En el juego, «precise» es la esquiva precisa de Cero; el parry en ventana de Kael es «parry».
5. El destello del parry y la mancha de la Ruptura tapaban demasiado; se redujeron tras ver las capturas y se volvieron a capturar en la suite completa (Kael queda visible en el parry).

## 12. Recursos que siguen faltando

- **Sonidos:**
  - respiración y tentáculos propios de la Madre;
  - rugido vocal del Centinela;
  - viento y hojas del Acto II;
  - fluidos continuos del Acto I;
  - desintegración, sacrificio y un motivo sonoro de cada protagonista.
- **Visuales:**
  - membranas, raíces y esporas auténticas;
  - escombros dibujados;
  - una barrera persistente propia de Kael (hoy es el sprite de la guarda existente);
  - estelas definitivas;
  - disolución de cuerpo completo.

  Los sustitutos actuales están documentados arriba y no se presentan como arte final.

## 13–16. Pruebas, compilación, música y rendimiento

**Compilación.** La suite y las dos builds compilaron el proyecto en Unity 6000.5.5f1 sin errores. El Editor estaba cerrado; no hubo comprobación separada con `check_compile_errors`.

**Suite completa (batchmode).** 63 de 63 pruebas superadas, en 77 min, con capturas activadas. Incluye las dos pruebas nuevas:

- **`Fx_BanksLoadWithTheirImportSettings`:** los 74 cues apuntan a archivos reales, las 13 hojas existen y ambos se importan con sus reglas.
- **`Fx_GameplayFeedbackFollowsRealEvents`**, en IV00 del Santuario:
  - pasos sobre el suelo, ninguno en el aire;
  - aterrizaje a 10,5 u/s;
  - salto, doble y triple salto de Cero, y dash;
  - golpe de espada: el sonido del corte al instante y un solo sonido de impacto después;
  - derrota de un enemigo;
  - guardia y parry de Kael;
  - corte purificador, Impacto de contención y barrera;
  - pulso viral y las dos fases de la Ruptura;
  - el volumen EFECTOS;
  - ningún efecto vivo al terminar.

**Música.** No se tocó ningún archivo de música. Pasan las dos pruebas de música, `Music_EachTrackImportedOnceStreamedAndMapped` y `Music_FollowsActsRoomsPauseDeathVolumeAndMenu`, junto con `AudioListener_ExactlyOneInMenuAndGameplay` y `Performance_OffscreenWorldSleeps`.

- `Music_FollowsActsRoomsPauseDeathVolumeAndMenu` comprueba pistas por acto, atenuaciones, opción MÚSICA y menú sin música.
- En la prueba de efectos la música siguió sonando: pasó de `km_long_road_ahead` a `km_halls_of_the_undead` porque `MusicDirector2D` cambió de contexto durante la prueba; los efectos no la detuvieron.
- El fondo de ambiente `amb.act4` sonaba en su propio bus.

**Rendimiento.** Medido en una build con una sonda temporal, ya borrada.

- **Equipo:** RTX 3050 Laptop + i5-12450H, 1920×1080, calidad Ultra, 8 puntos del juego.
- **Resultado:** 60 fps estables en todos los puntos (p99 de 17,25 a 17,57 ms) y ningún tirón de más de 100 ms.
- **CPU por frame:** de 7,55 a 8,08 ms de media, frente a 6,8–7,3 ms antes de los efectos. El ambiente y el sonido cuestan entre 0,6 y 0,8 ms.
- **Prueba de estrés** (presupuesto de 80 efectos siempre lleno más un sonido cada 3 frames): +0,16 a +0,23 ms de CPU y sigue a 60 fps.
- **Memoria:** sin recolecciones extra; mono 44–48 MB.

**Build de Windows.** Sin la sonda: `Build Finished, Result: Success` en `A:/Unity_Projects/InnerAbyss2D_Builds/Windows`; manifest y lock restaurados idénticos.

## 17. Capturas reales

En `09_docs/review_captures/sfx_vfx_2026-11-28/`: 10 capturas de Game View del motor (`fx_land`, `fx_jump`, `fx_triple_jump`, `fx_dash`, `fx_hit`, `fx_parry`, `fx_purify`, `fx_impact`, `fx_pulse`, `fx_rupture`), tomadas por `Fx_GameplayFeedbackFollowsRealEvents` en IV00 del Santuario.

## 18. Pendiente de revisión manual

- **Escucha humana** de todos los sonidos y de la mezcla. No he podido oír el audio: el test comprueba qué suena, cuándo y con qué volumen, no cómo suena.
- **Lectura de efectos a velocidad normal**, con mando, en los cuatro actos y los jefes.
- **Opciones:** la nueva distribución del panel (cinco volúmenes).
- **Cinemáticas a velocidad real.**
