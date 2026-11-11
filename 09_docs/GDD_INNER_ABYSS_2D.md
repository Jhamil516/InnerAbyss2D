# INNER ABYSS — Game Design Document 2D
**Versión:** 3.0 — Integración de la especificación maestra (10 nov 2026); base 2.0 del 5 nov 2026  
**Fecha:** 10 de noviembre de 2026  
**Estado:** documento de diseño vigente. Las decisiones de la especificación maestra prevalecen; conflictos y resoluciones en `MASTER_PLAN_INNER_ABYSS_2D.md` §2. Balance, arte y detalles de guion son propuestas ajustables. El diseño no prueba implementación: ver TASKS.  
**Entrega académica:** 3 de diciembre de 2026

> Este documento sustituye **el enfoque técnico, la cámara, las mecánicas y el alcance** de la versión 3D anterior. Conserva el núcleo narrativo de Cero y Kael, las espadas hermanas, la degradación del organismo y los dos desenlaces. No implica que estas funciones estén implementadas.

## 1. Visión

**Logline:** Dos seres diminutos exploran un mundo biológico inmenso. Uno fue creado para destruirlo sin saberlo; el otro nació para protegerlo. Su amistad transforma su lucha por sobrevivir en una decisión imposible.

- **Nombre:** INNER ABYSS.
- **Formato:** videojuego 2D real, lateral, ilustrado, un jugador.
- **Género:** acción, aventura, plataformas, exploración y drama narrativo con misterio biológico.
- **Tono:** comienzo esperanzador, progresiva inquietud y deterioro, final trágico. No se plantea el terror como género principal.
- **Duración aspiracional:** campaña 3–4 horas; se prioriza entregar los cuatro actos completos frente al relleno.
- **Motor:** Unity 6, proyecto 2D nuevo y aislado del proyecto 3D anterior.
- **Plataforma inicial:** Windows PC; resolución base de interfaz 1920 × 1080 adaptable.
- **Modalidad:** solo un jugador. Cero y Kael son ambos controlables durante la campaña; el personaje inactivo es compañero automatizado.
- **Influencias funcionales:** Neva (vínculo y decadencia), Planet of Lana (cooperación y rompecabezas), Nine Sols (lectura, parry y duelo), Ender Lilies (atmósfera/lore), Trine 5 (niveles modulares), Ori (movimiento), GRIS (uso emocional del color).
- **Identidad propia:** arquitectura celular, vasos como caminos, tejidos que palpitan, latidos como peligro/ritmo y una biología ficticia coherente consigo misma.

## 2. Pilares de diseño

1. **Relación jugable:** personajes complementarios, acciones de ayuda, distanciamiento visible en animaciones y pérdida de Sincronía.
2. **Dos maneras de resolver problemas:** Cero altera e infiltra; Kael contiene y protege. Los niveles exigen alternar roles sin controles complejos.
3. **Combate legible:** ataques de espada, esquiva, patrones claros, tiempo de recuperación y contraataques; el final reutiliza técnicas aprendidas.
4. **Entorno vivo y cambiante:** contracciones, corrientes, barreras orgánicas y escenas revisitadas que reflejan consecuencias.
5. **Historia sin exposición excesiva:** diálogos breves, animación, escenarios e indicios; progreso por descubrimiento y habilidades obtenidas mediante hitos.

## 3. Canon y personajes

### Cero
Virus artificial consciente creado por humanos; cree al inicio ser un antídoto. No tiene intención de destruir el organismo, pero su funcionamiento altera y degrada las regiones. Arco: desorientación → confianza → descubrimiento → temor a sí mismo → confrontación.

- Color: verde pálido, jade y reflejos blanquecinos; a medida que muta aparecen patrones fracturados y acentos oscuros.
- Silueta: no humana, alta, esbelta, ligeramente tierna; rasgos expresivos sencillos.
- Espada: una de dos espadas hermanas que Kael comparte con él.

### Kael
Célula defensiva humanoide; encuentra a Cero, lo protege y se vuelve su mejor amigo. Su deber de preservar al organismo entra en conflicto con su vínculo. Una intervención ficticia de científicos lo transforma antes del enfrentamiento final.

- Color: blanco y rojo, con señales luminosas de protección; forma final con patrones más agresivos.
- Silueta: no humana, protectora, ágil y distinguible de Cero incluso sin color.
- Espada: hermana de la de Cero; movimientos más firmes y precisos.

### Mundo
Los seres del cuerpo son sociedades y criaturas fantásticas, no una lección médica. Se mantienen las comunidades celulares, macrófagos y amenazas inmunes. Las regiones funcionan como paisajes grandes a escala microscópica.

## 4. Cámara, mundo y estructura

> **v3.0 (10 nov 2026):** la especificación maestra sustituye el «retorno limitado» de la v2.0 por un **mundo conectado** al que se puede regresar hasta el punto sin retorno del Acto IV (conflicto C1 en `MASTER_PLAN_INNER_ABYSS_2D.md`).

- Cámara 2D lateral con seguimiento suave (Cinemachine), anticipación horizontal y límites por sala.
- Físicas 2D exclusivamente; desplazamiento lateral con saltos, plataformas semisólidas y caídas.
- **Cuatro actos/regiones conectadas**, cada una con sectores, salas, ruta principal, caminos secundarios, atajos y secretos. Se puede volver a regiones anteriores antes de la bifurcación del Acto IV.
- Fondos por capas con parallax, iluminación 2D, partículas optimizadas.
- **Santuarios** (descanso y guardado) por sector; **checkpoints automáticos** frecuentes, siempre uno inmediatamente antes de cada jefe.

### Mapa y exploración
- El mapa se **descubre automáticamente** al recorrer las zonas; no hay minimapa permanente.
- **Fragmentos de Memoria** se recogen explorando; gastados en un **Núcleo de Memoria** revelan el **contorno** de un sector mayor, nunca secretos ni soluciones de puzles.
- El mapa muestra posición del jugador, zonas visitadas, entradas bloqueadas conocidas y **marcadores personalizados**; admite zoom y desplazamiento; la exploración persiste en el guardado.

### Bucle jugable
**Explorar → descubrir mapa y recursos → observar barrera/peligro → alternar Cero/Kael → resolver puzle o combate → descansar en santuario y evolucionar → historia → abrir siguiente tramo / regresar con nuevas habilidades.**

## 5. Controles y cambio de personaje

| Entrada (teclado / ratón) | Acción |
|---|---|
| A / D | Desplazamiento |
| W / S + ataque | Ataque hacia arriba / golpe hacia abajo en el aire |
| S + Espacio | Bajar de plataforma semisólida |
| Espacio | Salto |
| Shift | Dash (suelo y aire; un dash aéreo por salto) |
| J o clic izquierdo | Ataque de espada |
| K o clic derecho | Defensa contextual (Kael: bloqueo/parry · Cero: evasión) |
| Q | Poder equipado |
| 1–3 | Seleccionar poder |
| E | Interactuar (mantener 1 s con Cero: Vínculo infeccioso) |
| F | Sincronía |
| Tab | Cambiar de personaje |
| M | Mapa |
| Esc | Pausa |

- Los dos protagonistas son controlables durante los Actos I–III. El cambio conserva posiciones y estados y **se bloquea** durante cinemáticas/diálogos, muerte, compañero incapacitado y duelo final.
- El compañero inactivo sigue al activo, esquiva bordes y saltos aleatorios, se reagrupa si queda atascado y puede **mantener posición** en placas de puzles.
- **El compañero nunca provoca un Game Over:** si queda incapacitado se recupera tras unos segundos; si cae al vacío se reagrupa junto al activo.

## 6. Mecánicas por personaje

Ambos corren, saltan, usan dash (suelo y aire), combaten con espadas hermanas y reciben daño. **Doble salto** se desbloquea en el Acto II; **triple salto de Cero** en el Acto III.

| | Cero | Kael |
|---|---|---|
| Estilo | Rápido y evasivo | Protector y resistente |
| Defensa (K) | **Evasión precisa**: esquivar justo antes del golpe anula el daño y da energía | **Bloqueo** frontal y **parry** temporizado que aturde al atacante |
| Poderes principales | Pulso infeccioso · Infiltración · Ruptura orgánica | Barrera de contención · Corte purificador · Impacto de contención |
| Poder opcional | Resonancia viral | Respuesta adaptativa |
| Rol en puzles | Alterar, infiltrar, activar | Sostener, contener, resistir |

**Desbloqueo previsto de poderes:** Acto I — Pulso infeccioso y Barrera de contención (primeros poderes); Acto II — Infiltración y Corte purificador; Acto III — Ruptura orgánica e Impacto de contención. Q consume 1 esfera de energía.

### Sincronía
Acción coordinada (F) con ambos cerca: mecanismos dobles y una intervención de combate con recarga. Su última gran utilización ocurre al inicio del Acto IV; después deja de estar disponible.

## 7. Combate, recursos y progresión

- **Ataques individuales** rápidos y legibles (no combos largos): anticipación breve, ventana activa sincronizada con el corte y recuperación. Direccionales: frontal, arriba y **golpe hacia abajo** con rebote.
- Los protagonistas no se dañan entre sí. Telegrafía obligatoria en enemigos; invulnerabilidad breve tras recibir daño.

### Vida, energía y Mutágeno
- Valores iniciales previstos: **3 esferas de vida y 3 de energía**; máximos **15 y 13**. Los máximos son compartidos; la **salud actual es independiente** por protagonista. Fragmentos de capacidad aumentan los máximos.
- La vida se recupera en **nódulos ambientales y santuarios** (no hay hechizo de curación). La energía, en nódulos, santuarios y con una pequeña ganancia al acertar golpes, parries y evasiones precisas.
- **Mutágeno**: recurso compartido obtenido explorando. Dos **árboles pequeños** (3 ramas × 2 mejoras pasivas por protagonista, costes 2 y 4). Ninguna mejora es obligatoria.
  - Cero: Evolución · Movilidad · Supervivencia. Kael: Defensa · Combate · Resistencia.

### Enemigos
1. **Fragmento Adaptativo** (antes «Fragmento Corrupto»): patrulla y golpe cuerpo a cuerpo.
2. **Macrófago Rastreador**: persecución y embestida telegrafiada.
3. **Centinela Inmunológico**: escudo frontal; exige flanqueo o alternar habilidades.
4. **Entidad de Esporas**: proyectiles; fuerza movimiento y cobertura.
5. **Parásito Flotante**: permanece dentro de su zona asignada.

Estados de IA comprensibles: patrulla, detección, anticipación, ataque, recuperación y regreso.

### Jefes
1. **Centinela Carmesí** (Acto I). 2. **Madre de las Esporas** (Acto II): parcialmente fija, tres puntos vulnerables, esporas, raíces y plataformas respiratorias. 3. **Guardián del Umbral** (Acto III): defensor ágil de los registros científicos. 4. **Cero o Kael** según la ruta del Acto IV (el otro como jefe IA). Todos con anticipaciones claras, ataques evitables, barra de vida y checkpoint inmediatamente anterior.

## 8. Estructura de campaña — cuatro actos

### ACTO I — MAR CARMESÍ: «El despertar»
**Sectores:** Cavidades del Despertar · Aldea del Flujo · Conductos Profundos · Barrera Carmesí.
- Cero despierta solo, aprende a moverse y conoce a Kael, que lo ayuda a levantarse **extendiéndole la mano**. Kael le entrega una de las **espadas hermanas**.
- La comunidad (Luma, Daren, Sira, Orven) muestra el organismo como hogar.
- Se introducen movimiento, cambio, espada, defensa, interacción, primeros poderes y cooperación. La Barrera Carmesí es un **puzle cooperativo lineal** (sin bifurcación).
- Jefe: **Centinela Carmesí**. Al final aparece una pequeña **anomalía verde** que anticipa la infección.

### ACTO II — BOSQUE RESPIRANTE: «La infección»
**Sectores:** Raíces del Aliento · Copas Alveolares · Membranas Marchitas · Corazón de Esporas (pulmones, alvéolos, corrientes de aire).
- Doble salto, Infiltración y nuevas habilidades de Kael. Jefe: **Madre de las Esporas**.
- **Decisión D1:** tratamiento con Cero o contención con Kael. Afecta diálogos y recuerdos posteriores; **no determina por sí sola el final**.

### ACTO III — CIUDAD DE CARNE: «La verdad»
**Sectores:** Puertas de la Ciudad · Distritos Orgánicos · Laboratorios Sepultados · Umbral de los Registros · Distrito del Silencio.
- La ciudad desconfía de Cero. Triple salto de Cero, Ruptura orgánica e Impacto de contención.
- Jefe: **Guardián del Umbral**. Después, ambos descubren que Cero es un **virus artificial**. Cero intenta salvar a una comunidad enferma; al principio parece funcionar, pero provoca una infección irreversible. Kael intenta detenerlo. La relación se deteriora, **pero siguen juntos**.

### ACTO IV — SANTUARIO DEL PULSO: «La ruptura»
- Última sección cooperativa y último gran uso de **Sincronía**. **Guardado especial** previo a la elección.
- **Elección irreversible (D2):** Ruta de Cero (supervivencia, infección, movilidad avanzada, colapso biológico) o Ruta de Kael (defensa, contención, intervención científica e **inyección** que aumenta su poder y deteriora su voluntad). La inyección ocurre en ambas versiones, vista desde perspectivas distintas.
- Cada ruta tiene su **persecución de plataformas**; ambas convergen en el **Núcleo del Origen**: duelo de dos fases contra el otro protagonista (IA), patrones legibles, barra de salud y checkpoint inmediato.

## 9. Decisiones y finales

- **D1 (Acto II):** tratamiento (Cero) / contención (Kael) — consecuencias en diálogos y recuerdos.
- **D2 (inicio del Acto IV):** elegir a Cero o Kael; fija el protagonista y la ruta final.
- **Final de Cero — «La creación»:** Cero derrota a Kael, pierde a su amigo, escapa del organismo y la infección se propaga al mundo humano.
- **Final de Kael — «El ciclo continúa»:** Kael derrota a Cero, se sacrifica para detener la infección y salvar al paciente; los científicos siguen creando nuevos experimentos.
- Se conservan el simbolismo de las espadas hermanas y de la mano extendida. Perder un combate nunca elige el final: se reintenta desde el checkpoint.
- **Guardado y rejugabilidad:** tres ranuras, santuarios, Vínculos infecciosos de Cero (coste inicial 1 esfera de energía), checkpoints automáticos, restauración al morir sin perder lo descubierto, guardado de bifurcación protegido, registro de ambos finales y **«Revive la decisión»** tras completar una ruta.

## 10. Arte y producción de sprites

**Dirección visual:** cuento biológico ilustrado, no imitación literal de Ori. Siluetas originales y expresivas; personajes no humanos con extremidades claras, ojos simples y formas orgánicas. Fondos suaves, sujetos nítidos y contrastes suficientes para legibilidad.

**Guía cromática:**
- Acto I: cian y coral.
- Acto II: verde/turquesa, virando a violeta/ocre.
- Acto III: rojo/magenta y grises.
- Acto IV: borgoña, ceniza y verde descompuesto.

**Sistema de sprites:**
- Personajes en capas transparentes para animación de huesos 2D: cabeza, torso, brazos, piernas, armas y elementos decorativos.
- Animaciones iniciales por personaje: idle, caminar/correr, salto, caída, dash, ataque 1/2, golpe, muerte, interacción, gesto de cooperación.
- Añadir parry/barrera de Kael y mutación/pulso de Cero.
- Variaciones de rostro y poses para cinemáticas simples; evitar producir animación cuadro por cuadro extensa.
- Fondo modular: 3 capas por región (lejana, media, decorativa frontal), plataformas, membranas, partículas y luces.
- Efectos: pulso del latido, impacto de espada, polvo/espora, infección y parpadeos de ambiente.

**Resolución/producción:** definir píxeles por unidad y altura de protagonista una sola vez; mantener proporciones constantes en todos los sprites. Diseñar en resolución alta y dejar que Unity gestione escala, sin mezclar pixel art con ilustración suave.

**Modelos 3D anteriores:** se guardan como material de referencia visual; no se requiere Meshy, Blender ni FBX para el runtime 2D.

## 11. Sonido y narrativa

- Un motivo musical simple de amistad con variantes por acto y versión distorsionada en duelo final.
- Ambientes de latidos, flujo, respiración, tejido, voces lejanas de laboratorio y silencio dramático.
- Sonidos diferenciados de hit/parry/dash/membrana/barrera. El parry debe tener un sonido característico.
- Diálogos breves en cajas de texto; la emoción se apoya en gestos, pausas y composición.
- Escenas narrativas dentro del propio juego con desplazamiento de cámara y animaciones sencillas; no cinematografía 3D.

## 12. Interfaz y accesibilidad

**La interfaz no puede ser genérica.** Sistema visual propio inspirado en la anatomía del mundo: marcos finos orgánicos (hueso/marfil), esferas de vida cálidas, esferas de energía azul claro, retratos de Cero y Kael, acentos verdes (Cero) y carmesíes (Kael), iconografía propia de poderes, animaciones breves (DOTween), fondos semitransparentes, tipografía consistente (títulos Cinzel, cuerpo Alegreya Sans, ambas SIL OFL) y diseño adaptable a 1920×1080.

**HUD en juego:** arriba-izquierda retrato activo + vida + energía; arriba-derecha retrato del compañero + estado del cambio (Tab); abajo-izquierda poder equipado, tecla Q y selector 1–3; abajo-derecha Mutágeno (temporal al cambiar); abajo-centro barra de jefe solo durante el enfrentamiento. Se atenúa en exploración tranquila. Sin minimapa permanente, barras de experiencia, contadores de combo ni inventario.

**Menús:** principal, selección de partida (3 ranuras), pausa, mapa, árboles de Mutágeno, opciones, diálogos, pantalla de muerte, resultados/finales y «Revive la decisión».

Los recursos visuales actuales de interfaz son **provisionales** (generados por código, originales) y deben sustituirse por arte final manteniendo nombres y proporciones. No se usan recursos de Ori, Hollow Knight ni otros juegos.

## 13. Arquitectura prevista en Unity

**Proyecto nuevo:** `InnerAbyss2D`; mantener el proyecto 3D intacto como respaldo.

```text
Assets/
└── _InnerAbyss2D/
    ├── Art/
    │   ├── Characters/Cero/
    │   ├── Characters/Kael/
    │   ├── Enemies/
    │   ├── Environments/
    │   ├── UI/
    │   └── VFX/
    ├── Audio/
    ├── Animations/
    ├── Prefabs/
    ├── Scenes/
    │   ├── Boot/
    │   ├── Menus/
    │   ├── Act01_MarCarmesi/
    │   ├── Act02_BosqueRespirante/
    │   ├── Act03_CiudadCarne/
    │   └── Act04_SantuarioNucleo/
    ├── Scripts/
    │   ├── Core/
    │   ├── Player/
    │   ├── Companion/
    │   ├── Combat/
    │   ├── Interactions/
    │   ├── World/
    │   ├── Narrative/
    │   ├── Save/
    │   └── UI/
    ├── Data/
    └── Settings/
Docs/
├── GDD_INNER_ABYSS_2D.md
└── TASKS_2D.md
```

**Componentes conceptuales:**
- `CharacterMotor2D`: movimiento compartido.
- `CharacterSwitcher`: cambia el personaje activo y delega inputs.
- `CompanionFollower2D`: seguimiento simple y reagrupación.
- `CharacterAbility` / datos configurables: habilidades específicas.
- `Health2D`, `Hurtbox2D`, `Hitbox2D`, `EnemyBrain2D`: combate reutilizable.
- `Interactable2D`, `DualMechanism`, `PulsePlatform`: puzles.
- `StoryFlags`, `DecisionManager`, `DialogueController`: narrativa.
- `SaveManager`, `Checkpoint`: persistencia.
- `ActFlowManager`: transición de actos.
- `BossKaelController`: lógica dedicada al duelo final.

**Herramientas a configurar al crear el proyecto, no ahora:** plantilla 2D con URP/2D Renderer, Input System, Tilemap/Tilemap Extras si conviene, 2D Animation + 2D IK si los sprites lo requieren, Cinemachine, TextMeshPro y controlador de versiones Git. DOTween opcional para interfaz. No instalar Photon Fusion, ProBuilder, NavMesh 3D ni grandes paquetes sin caso de uso.

## 14. Reglas de alcance para terminar el semestre

**Obligatorio:**
- Ambos personajes controlables.
- Cambio de personaje y compañero básico.
- Puzles cooperativos que utilicen sus diferencias.
- Movimiento, espada, esquiva, defensa/parry, 1 habilidad distintiva por personaje.
- Cuatro actos jugables, aunque compactos.
- Dos decisiones principales persistentes: D1 (tratamiento/contención, Acto II) y D2 (protagonista y ruta del Acto IV).
- Duelo final de dos fases contra el otro protagonista según la ruta, y dos epílogos.
- Mundo conectado con mapa automático, Fragmentos de Memoria, Mutágeno con árboles pequeños, vida/energía en esferas.
- HUD temático, diálogos, tres ranuras de guardado, santuarios, checkpoints, sonido y build Windows.

**Recortable o posterior:**
- Árboles grandes de habilidades (solo se aceptan los dos árboles pequeños de Mutágeno).
- Más de cuatro enemigos-base y jefes con múltiples sistemas exclusivos.
- Misiones secundarias extensas y ciudades con NPC simulados.
- Cinemáticas largas, doblaje, inventario, equipamiento y fabricación.
- Multijugador, Steam publicado, logros y soporte a muchas plataformas.

**Riesgo:** tres a cuatro horas de contenido pulido, más dos personajes animados y cuatro actos, es muy ambicioso antes del 3 de diciembre. Se mantiene como objetivo aspiracional, pero se protege una historia completa y jugable antes de intentar ampliar duración.

## 15. Orden de producción al pasar a Unity

1. Crear proyecto Unity 2D nuevo en A:, Git y estructura; documentar paquetes realmente necesarios.
2. Implementar locomoción compartida, cámara, colliders 2D y alternancia Cero/Kael.
3. Incorporar sprites y animaciones básicas de ambos.
4. Implementar compañero simple, interacción y puzles duales.
5. Implementar espadas, salud, daño, esquiva y parry.
6. Construir Acto I completo con su primer combate, decisión y checkpoint.
7. Reutilizar sistemas para Actos II y III, agregando mutación, nuevos fondos y trama.
8. Construir Acto IV, bifurcación con guardado protegido, persecuciones, duelo según ruta y epílogos.
9. Integrar audio/UI, corregir errores, comprobar guardado y preparar build Windows.

Este orden **no es una prueba para decidir si el 2D gusta**: es la secuencia de desarrollo de la versión definitiva. Las pruebas durante implementación son para detectar errores, como en cualquier software.

## 16. Pendientes de especificación fina

Estos detalles no impiden crear el proyecto, pero deben resolverse antes de programar sus sistemas:
- Escala y diseño exacto de sprites (altura, proporciones y desglose por capas).
- Velocidades, altura de salto, ventana de parry, daño y recargas; usar valores editables.
- Diseño sala por sala y escritura de diálogos de cada acto.
- Escenas y líneas concretas de D1 (tratamiento/contención) y de sus recuerdos posteriores; patrones de los jefes IA Cero y Kael del duelo final.
- Selección/producción de recursos de audio con licencias apropiadas.
- Cantidad definitiva de escenas por acto según tiempo real de desarrollo.

**Criterio de cierre del videojuego:** la build ejecuta los cuatro actos de principio a fin, permite controlar ambos personajes en la campaña, contiene los dos finales y no presenta errores bloqueantes de movimiento, combate, guardado o transición.
