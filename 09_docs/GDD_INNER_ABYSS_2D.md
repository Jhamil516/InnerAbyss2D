# INNER ABYSS — Game Design Document 2D
**Versión:** 2.0 — Reestructuración definitiva a 2D  
**Fecha:** 5 de noviembre de 2026  
**Estado:** base de diseño para iniciar producción; los valores de balance y detalles artísticos son propuestas ajustables.  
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

## 4. Cámara, navegación y estructura

- Cámara 2D lateral con seguimiento suave, anticipación horizontal y límites por habitación.
- Físicas 2D; desplazamiento principalmente horizontal con saltos y plataformas.
- **Cuatro actos**, cada uno con pequeños subniveles/escenas conectados. Retorno limitado a zonas elegidas: no mundo abierto ni metroidvania completo.
- Fondos por capas y parallax, occlusión ligera, iluminación 2D y partículas. Las colisiones se restringen a plataformas simples.
- Una zona segura o punto de descanso por acto; checkpoints frecuentes antes de jefes y después de decisiones.

### Bucle jugable
**Explorar → observar barrera/peligro → alternar Cero/Kael → resolver puzle o enfrentamiento → descubrir información → tomar decisión → ver consecuencia → abrir siguiente tramo.**

## 5. Controles y cambio de personaje

**Esquema inicial en PC (configurable):**

| Entrada | Acción |
|---|---|
| A / D | Mover horizontalmente |
| Espacio | Saltar |
| Shift | Esquiva / dash corto |
| Clic izquierdo o J | Ataque de espada |
| Clic derecho o K | Defensa/parry (Kael) o acción reactiva contextual (Cero) |
| Q | Habilidad propia |
| Tab | Cambiar personaje activo |
| E | Interactuar |
| F | Sincronía / acción conjunta contextual |
| Esc | Pausa |

- El cambio de personaje mantiene posiciones y estados. Se prohíbe durante muerte, cinemáticas no interactivas y duelo final.
- El compañero inactivo sigue al activo, intenta superar obstáculos simples y se reagrupa si queda atascado. No se exige IA avanzada ni navegación libre compleja.
- Para puzles: «mantener posición» en una placa/interruptor mediante interacción; mientras tanto el jugador controla al otro.
- Los dos tienen caminar/correr, salto, ataque, daño y esquiva; habilidades propias distintas.

## 6. Mecánicas por personaje

| Mecánica | Cero | Kael |
|---|---|---|
| Ataque básico | Rápido, menor impacto, combo corto | Más lento, mayor impacto, combo corto |
| Defensa principal | Esquiva precisa / contragolpe de energía | Bloqueo y parry temporizado |
| Habilidad de exploración | Infiltrar membranas marcadas | Romper sellos/crear barrera temporal |
| Habilidad especial de combate | Pulso mutagénico de corto alcance | Onda de protección / ruptura |
| Rol en puzles | Alterar, activar, llegar a conductos | Sostener, contener, resistir pulsos |

**Habilidades desbloqueadas por hitos, no por farmeo.** Base al inicio: movimiento, salto, espada y defensa. Acto II: infiltración/escudo. Acto III: pulso/ruptura. Acto IV: versiones narrativamente alteradas. No árbol extenso de estadísticas en la entrega.

### Sincronía
Acción coordinada cuando ambos están cerca. En exploración activa mecanismos dobles; en combate sirve para una intervención poderosa con recarga clara. Se introduce cuando se afianza la amistad; deja de estar disponible en el duelo final. Sus animaciones cambian de amistosas a tensas antes de la ruptura.

## 7. Sistema de combate

- Espadas hermanas; un ataque básico, una secuencia corta de combo y una especial por personaje.
- Indicadores visuales previos de enemigo (telegraph), ventanas de impacto y recuperación. No daño sin aviso.
- Kael: parry con ventana precisa y posibilidad de contraatacar; fallar castiga, sin exigir perfección en toda la campaña.
- Cero: esquiva y contraataque de energía. En el duelo final se combate con Cero y se leen las técnicas conocidas de Kael.
- Sincronía útil pero no necesaria contra todos los enemigos.
- Interfaz mínima: salud activa, indicador de personaje, indicador de habilidad, objetivo breve; barras de jefe.
- Daño de contacto, aturdimiento, invulnerabilidad posgolpe y reinicio en checkpoint como reglas básicas.
- No fabricar armas, loot aleatorio, objetos consumibles complejos ni enemigos de múltiples árboles de comportamiento.

### Enemigos reutilizables
1. **Fragmento Corrupto:** patrulla y golpe cuerpo a cuerpo.
2. **Macrófago Rastreador:** persecución y embestida telegráfica.
3. **Centinela inmunológico:** escudo frontal, necesita flanqueo o alternar habilidades.
4. **Entidad de esporas:** proyectil/arco, fuerza movimiento y cobertura.

Variaciones visuales y de ritmo reutilizan controladores para contener trabajo.

### Encuentros clave
- Acto I: **Centinela Carmesí** como guardián introductorio.
- Acto II: **Madre de las Esporas**, encuentro de amenaza ambiental y una mecánica cooperativa.
- Acto III: **Guardián del Umbral**, posible élite reutilizando sistema de Centinela, no jefe con arquitectura nueva.
- Acto IV: **Kael transformado**, jefe principal con dos fases: técnicas conocidas y variantes de contención.

## 8. Estructura de campaña — cuatro actos

**Nota de alcance:** Los cinco territorios previos se condensan en cuatro episodios; *Santuario del Pulso* y *Núcleo del Origen* se integran en el último. Las duraciones son objetivos aspiracionales, no contenido ya producido.

### ACTO I — MAR CARMESÍ: «El despertar» (~40–50 min aspiracionales)
**Paleta:** azul cian, coral claro y rojo vital.  
**Emoción:** asombro, curiosidad, protección.

- Cero despierta sin comprender qué es. Kael lo encuentra y enseña movimiento básico.
- Caminan juntos hacia una pequeña comunidad; se muestra el organismo como hogar.
- Kael entrega una de las espadas hermanas a Cero.
- Tutorial diegético: salto, espada, alternancia y ayuda mutua.
- Primera misión: reparar un conducto bloqueado y defender la comunidad del Centinela Carmesí.
- **Decisión D1 — Barrera:** restaurarla usando trabajo combinado (**contención**) o forzar su apertura mediante alteración de Cero (**alteración**). Ambos caminos permiten continuar; cambia el aspecto del lugar.
- Final del acto: una pequeña anomalía aparece junto a Cero y nadie puede explicarla.

**Puzles:** puerta de doble activación, membrana permeable para Cero, zona pulsante resistente con barrera de Kael.  
**Contenido mínimo:** una comunidad, dos salas mecánicas, un jefe sencillo, una escena de amistad.

### ACTO II — BOSQUE RESPIRANTE: «La infección» (~45–55 min)
**Paleta:** verdes vivos, turquesa y violetas que viran hacia tonos secos.  
**Emoción:** esperanza, inquietud, primera sospecha.

- Un bosque de estructuras pulmonares respira y modifica la altura de plataformas.
- La comunidad prepara una celebración o ritual de recuperación; algo comienza a enfermar.
- Cero descubre que su paso altera tejidos y despierta voces de alarma.
- Se desbloquean infiltración de Cero y protección de Kael.
- Encounter: Madre de las Esporas con ataques asociados al pulso respiratorio.
- **Decisión D2 — Esporas:** contener la propagación mediante un circuito más largo (**contención**) o liberar una mutación que despeja el trayecto y daña tejidos (**alteración**).
- Final del acto: Kael ve evidencia de que Cero podría ser el origen del daño y no se atreve a decirlo.

**Puzles:** plataformas que se elevan con la respiración, interruptores separados, área que exige barrera y posteriormente infiltración.  
**Contenido mínimo:** una subzona pulsante, un mini-jefe, un diálogo importante, una decisión persistente.

### ACTO III — CIUDAD DE CARNE: «La verdad» (~50–60 min)
**Paleta:** magentas, rojos más oscuros, gris y luces artificiales externas.  
**Emoción:** sospecha, culpa, quiebre de confianza.

- Una ciudad celular experimenta deterioro y vigilancia inmunitaria.
- Kael investiga al «intruso» y el jugador puede controlarlo para interpretar pistas desde su perspectiva.
- Recuerdos, señales de laboratorio y voces filtradas revelan que Cero es una creación viral artificial, no el antídoto que creía ser.
- La mutación de Cero se vuelve visible; sus acciones empiezan a desbordarse.
- **Decisión D3 — Verdad:** compartir la evidencia y colaborar en un plan de contención (**contención**) u ocultarla para proteger a Cero y buscar una salida autónoma (**alteración**).
- Un Guardián del Umbral cierra la ruta de escape; se resuelve un encuentro y se abre la vía al Santuario.
- La amistad sigue existiendo, pero ambos actúan con creciente tensión. La Sincronía empieza a fallar.

**Puzles:** caminos asimétricos, puertas de acceso inmunológico, recopilación de tres indicios (máximo).  
**Contenido mínimo:** una ciudad compacta, dos escenas de investigación, encuentro de guardián, decisión.

### ACTO IV — SANTUARIO DEL PULSO / NÚCLEO DEL ORIGEN: «La ruptura» (~45–60 min)
**Paleta:** rojo oscuro, ceniza, luces blancas frías y pulsos verde enfermizo.  
**Emoción:** desesperación, afecto, responsabilidad, tragedia.

- Cero y Kael intentan encontrar una solución que preserve a ambos y salve al organismo.
- El organismo ya está críticamente deteriorado. Científicos del exterior activan una intervención ficticia de contención.
- Kael resulta transformado por esta intervención; su deber como guardián se intensifica.
- El jugador usa por última vez las mecánicas cooperativas para alcanzar la cámara central.
- Separación de los protagonistas. **Se desactiva el cambio de personaje y Sincronía.**
- **Jefe final:** se controla a Cero contra Kael. Fase 1: técnicas familiares de espada, parry y defensa. Fase 2: transformaciones/ondas de contención, pero aún reconocibles.
- El resultado narrativo se determina mediante las decisiones previas y el mecanismo de contención configurado durante la campaña, no únicamente por perder/ganar el combate; perder la pelea jugable permite reintentar el checkpoint.
- Dos epílogos, créditos, opción de volver al checkpoint anterior al jefe.

**Contenido mínimo:** un tramo de retorno por un espacio visualmente degradado, una cámara final, jefe de dos fases, dos escenas de epílogo.

## 9. Decisiones, consecuencias y finales

Para evitar un sistema narrativo excesivamente grande, se registran **tres decisiones principales**: D1 (barrera), D2 (esporas), D3 (verdad). No se muestra una barra de moralidad.

Cada decisión elige entre dos enfoques:
- **Contención:** prioriza limitar la propagación y prepara un mecanismo de sacrificio/control; no equivale a «ser bueno» sin consecuencias.
- **Alteración:** prioriza supervivencia inmediata de Cero o rutas rápidas, aumentando la infección; no equivale a «ser malo» por intención.

**Regla propuesta de diseño:** con 2 o 3 decisiones de *contención*, se habilita el desenlace **«El ciclo continúa»**. Con 0 o 1, se activa **«La creación»**. La partida explica con consecuencias visuales y diálogos cómo las decisiones prepararon el resultado. Las condiciones exactas podrán afinarse al escribir el guion, conservando ambos finales accesibles.

- **Final 1: «La creación».** Cero derrota a Kael e impide la contención definitiva; sobrevive sin poder frenar su naturaleza. El organismo colapsa. Epílogo: propagación del virus y destrucción en el mundo humano.
- **Final 2: «El ciclo continúa».** Cero supera la fase jugable de confrontación, pero la contención previamente preparada permite a Kael, ya transformado, detener la propagación a costa de ambas vidas. Epílogo: un laboratorio prepara nuevas creaciones similares a Cero.

En ambas rutas existe una tragedia; no se añade tercer final ni salvación perfecta. El desenlace nunca se decide por una derrota jugable accidental. Las decisiones cambian además diálogos, apariencia de lugares y gestos de Kael, con pocas variantes administrables.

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

- Menú principal: Nueva partida, Continuar, Opciones, Salir.
- HUD en partida: salud, nombre/ícono del personaje, habilidad disponible, objetivo y señales de interacción; barra de jefe solo cuando corresponda.
- Menú de pausa: continuar, opciones, volver a menú.
- Diálogos con avance manual y subtítulos.
- Mando opcional después de estabilizar teclado; priorizar teclado/ratón para entrega.
- Ajustes mínimos: volumen, pantalla/resolución, sensibilidad si procede, texto legible.
- Checkpoints por acto y antes de jefe. Guardado local serializable de acto/escena/checkpoint, personaje activo, habilidades, tres decisiones y estado básico del mundo.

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
- Tres decisiones persistentes.
- Batalla final contra Kael y dos epílogos.
- HUD, diálogos, guardado/checkpoints, sonido básico y build Windows.

**Recortable o posterior:**
- Árboles grandes de habilidades.
- Más de cuatro enemigos-base y jefes con múltiples sistemas exclusivos.
- Misiones secundarias extensas, ciudades con NPC simulados, mapa abierto.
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
8. Construir Acto IV, duelo contra Kael, selección narrativa de final y epílogos.
9. Integrar audio/UI, corregir errores, comprobar guardado y preparar build Windows.

Este orden **no es una prueba para decidir si el 2D gusta**: es la secuencia de desarrollo de la versión definitiva. Las pruebas durante implementación son para detectar errores, como en cualquier software.

## 16. Pendientes de especificación fina

Estos detalles no impiden crear el proyecto, pero deben resolverse antes de programar sus sistemas:
- Escala y diseño exacto de sprites (altura, proporciones y desglose por capas).
- Velocidades, altura de salto, ventana de parry, daño y recargas; usar valores editables.
- Diseño sala por sala y escritura de diálogos de cada acto.
- Condiciones finales exactas, diálogos de cada desenlace y variaciones del mundo.
- Selección/producción de recursos de audio con licencias apropiadas.
- Cantidad definitiva de escenas por acto según tiempo real de desarrollo.

**Criterio de cierre del videojuego:** la build ejecuta los cuatro actos de principio a fin, permite controlar ambos personajes en la campaña, contiene los dos finales y no presenta errores bloqueantes de movimiento, combate, guardado o transición.
