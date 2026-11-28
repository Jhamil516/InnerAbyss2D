# INNER ABYSS 2D — Créditos de música

**Revisión:** 27 de noviembre de 2026.

- **Carpeta en el proyecto:** `Assets/_InnerAbyss2D/Resources/Audio/Music/`.
- **Reproductor:** `Scripts/Gameplay/MusicDirector2D.cs`.
- **Importación:** `Editor/Tools/MusicImportRules.cs`.
- **Pantalla de créditos del juego:** `Scripts/UI/Abyss/AbyssCredits.cs`, la misma desde el menú principal y desde la pantalla final.

Si falta un archivo, suena la música procedural original del proyecto.

## 1. Música en uso: Kevin MacLeod · CC BY 4.0 (atribución obligatoria)

Las 15 pistas son de **Kevin MacLeod (incompetech.com)** y tienen licencia **[Creative Commons: By Attribution 4.0](https://creativecommons.org/licenses/by/4.0/)**. Esa licencia permite el uso comercial y exige atribución.

- **Verificación:** el 27/11/2026 se comprobó en la página de origen de cada pista, renderizada en navegador, que coinciden el título, el autor y la licencia. Cada página muestra el código de atribución «"Título" Kevin MacLeod (incompetech.com) · Licensed under Creative Commons: By Attribution 4.0 License · http://creativecommons.org/licenses/by/4.0/».
- **Archivos:** los MP3 se importan **sin modificar**: sin cortes, mezcla ni conversión del archivo. Unity los transcodifica a Vorbis al compilar, como a cualquier audio. Los originales descargados siguen en `09_docs/Soundtrack_References/Downloadable_Alternatives/`.
- **Una copia por pista:** las pistas reutilizadas se importan una sola vez.
- **Atribución en el juego:** cada pista aparece en la pantalla de CRÉDITOS con título, autor, licencia, enlace a la licencia y enlace de origen. Es el formato que pide la FAQ de Incompetech.

| Momento del juego | Archivo (`Resources/Audio/Music/`) | Pista | Página de origen | Duración |
|---|---|---|---|---|
| Acto I · Mar Carmesí (Cavidades, Conductos, Barrera) | `km_long_road_ahead.mp3` | Long Road Ahead | https://incompetech.com/music/royalty-free/index.html?isrc=USUAN1100588 | 2:26 |
| Acto I · Aldea del Flujo (descubrimiento) · Acto II · Bosque Respirante | `km_ascending_the_vale.mp3` | Ascending the Vale | https://incompetech.com/music/royalty-free/index.html?isrc=USUAN1600064 | 4:08 |
| Acto II · Membranas Marchitas y Corazón de Esporas | `km_fairytale_waltz.mp3` | Fairytale Waltz | https://incompetech.com/music/royalty-free/index.html?isrc=USUAN1100232 | 1:39 |
| Acto III · Ciudad de Carne (Puertas, Distritos, Umbral, Silencio antes del desastre) | `km_colorless_aura.mp3` | Colorless Aura | https://incompetech.com/music/royalty-free/index.html?isrc=USUAN1400008 | 2:38 |
| Acto III · Laboratorios Sepultados (revelación) | `km_cryptic_sorrow.mp3` | Cryptic Sorrow | https://incompetech.com/music/royalty-free/index.html?isrc=USUAN1100276 | 8:00 |
| Acto IV · Santuario del Pulso (IV00–IV06) · Duelo final, fase I | `km_halls_of_the_undead.mp3` | Halls of the Undead | https://incompetech.com/music/royalty-free/index.html?isrc=USUAN1100355 | 4:53 |
| Acto IV · tensión (Atrio antes de la inyección, rutas, antesalas) · Duelo final, fase II | `km_rising_game.mp3` | Rising Game | https://incompetech.com/music/royalty-free/index.html?isrc=USUAN1100593 | 1:52 |
| Acto IV · tragedia (tras la inyección, Dos Umbrales) · Final de Cero «La creación» | `km_despair_and_triumph.mp3` | Despair and Triumph | https://incompetech.com/music/royalty-free/index.html?isrc=USUAN1400012 | 4:46 |
| Jefe · Centinela Carmesí | `km_five_armies.mp3` | Five Armies | https://incompetech.com/music/royalty-free/index.html?isrc=USUAN1100875 | 2:36 |
| Jefa · Madre de las Esporas | `km_the_descent.mp3` | The Descent | https://incompetech.com/music/royalty-free/index.html?isrc=USUAN1200094 | 3:12 |
| Jefe · Guardián del Umbral | `km_division.mp3` | Division | https://incompetech.com/music/royalty-free/index.html?isrc=USUAN1700027 | 1:06 |
| Huida de Cero · Derrumbe Verde | `km_feral_chase.mp3` | Feral Chase | https://incompetech.com/music/royalty-free/index.html?isrc=USUAN1100229 | 1:07 |
| Huida de Kael · Derrumbe Cian | `km_chase.mp3` | Chase | https://incompetech.com/music/royalty-free/index.html?isrc=USUAN1100399 | 2:13 |
| Final de Kael «El ciclo continúa» (K1–K5) | `km_at_rest.mp3` | At Rest | https://incompetech.com/music/royalty-free/index.html?isrc=USUAN1100748 | 3:27 |
| Final de Kael · epílogo (K6–K8) | `km_rains_will_fall.mp3` | Rains Will Fall | https://incompetech.com/music/royalty-free/index.html?isrc=USUAN1100723 | 3:42 |

**Aviso de Incompetech para emisiones:** la FAQ pide escribir al autor si el juego puede retransmitirse (por ejemplo, en vídeos o directos) para incluir el título en su lista blanca. Ese contacto **no** se ha hecho; queda a decisión del equipo.

## 2. Pistas CC0 listadas anteriormente (no están en el proyecto)

La versión anterior de este documento (2026-11-20) listaba seis pistas **CC0** de OpenGameArt.org. **Sus archivos no están en `Resources/Audio/Music/`:** la carpeta estaba vacía antes de esta integración y nunca sonaron en el juego. `MusicDirector2D` todavía acepta sus nombres como alternativa, por si se añaden más adelante. Solo «Echoes of the Past» quedaría sonando, en el menú principal; las demás quedan detrás de las pistas de Kevin MacLeod.

| Momento previsto | Archivo esperado | Pista | Autor | Página | Licencia |
|---|---|---|---|---|---|
| Menú principal | `echoes_of_the_past.wav` | Echoes of the Past | isaiah658 | https://opengameart.org/content/echoes-of-the-past | CC0 |
| Acto I | `dark_cavern_ambient_002.ogg` | Dark Cavern Ambient (bucle 2) | Paul Wortmann | https://opengameart.org/content/dark-cavern-ambient | CC0 |
| Acto II · Bosque | `forest_2_0.ogg` | Cathedral in the forest (ambient loop) | congusbongus | https://opengameart.org/content/cathedral-in-the-forest-ambient-loop | CC0 |
| Acto II · Membranas | `Insistent.ogg` | Insistent: background loop | yd | https://opengameart.org/content/insistent-background-loop | CC0 |
| Centinela Carmesí | `heavy_boss_battle_1_bpm200_0.ogg` | Heavy Boss Battle 1 | MintoDog | https://opengameart.org/content/heavy-boss-battle-1 | CC0 |
| Madre de las Esporas | `determined_pursuit_loop.wav` | Determined Pursuit (epic orchestra loop) | Emma_MA | https://opengameart.org/content/determined-pursuit-epic-orchestra-loop | CC0 |

## 3. Bandas sonoras comerciales: solo referencia

Ori and the Will of the Wisps, GRIS, ENDER LILIES, Hollow Knight, Nine Sols y Neva aparecen en `09_docs/Soundtrack_References/SOUNDTRACK_INDEX.md` **solo como referencia de ambiente**. Ninguna de sus pistas se ha importado ni suena en INNER ABYSS, y no hay autorización para usarlas en el juego.

Los efectos de sonido y la música procedural de respaldo son originales del proyecto (síntesis por código).
