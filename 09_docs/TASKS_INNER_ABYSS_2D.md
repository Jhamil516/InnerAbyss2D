# INNER ABYSS 2D ? Checklist oficial de desarrollo

**Fuente de dise?o:** `GDD_INNER_ABYSS_2D.md`  
**Entrega principal:** 3 de diciembre de 2026.  
**Regla de estado:** no marcar como Completada una mecánica sin implementación y comprobación frente a su criterio. La vertical slice del Acto I está implementada en una rama de trabajo y requiere validación manual antes de cerrar sus tareas.

Prioridades: **P0** bloquea el recorrido m?nimo/entrega; **P1** forma parte de la experiencia requerida; **P2** pulido o mejora recortable. Los criterios describen resultados verificables. Toda tarea de juego permanece Pendiente hasta iniciar su fase.

## Preparaci?n ? cierre de infraestructura

| ID | Descripci?n | Prioridad | Dependencias | Criterio de aceptaci?n | Estado |
|---|---|---|---|---|---|
| PREP-01 | Confirmar SC_Boot, SC_MainMenu y SC_GameplayBase, c?maras, Canvas/EventSystem y referencias UI. | P0 | Ninguna | Las tres escenas abren sin referencias rotas; c?mara activa cuando corresponde; controles UI reciben navegaci?n y clic. | En progreso |
| PREP-02 | Confirmar Build Profile y recorrido Boot ? MainMenu ? GameplayBase ? MainMenu. | P0 | PREP-01 | Orden de build correcto y recorrido completo sin errores en Play Mode. | En progreso |
| PREP-03 | Completar validaci?n del Editor/Console y anotar pruebas manuales pendientes en el informe. | P0 | PREP-01, PREP-02 | Reimportaci?n Unity sin errores; pruebas manuales ejecutadas y resultados anotados. | En progreso |

## Fase 1 ? Controladores 2D de Cero y Kael

| ID | Descripci?n | Prioridad | Dependencias | Criterio de aceptaci?n | Estado |
|---|---|---|---|---|---|
| F1-01 | Implementar controlador base 2D compartido con Input System y Rigidbody2D. | P0 | PREP-03 | Movimiento horizontal estable, parametros configurables y sin control directo del Transform; compilacion y prueba en escena. | Completada |
| F1-02 | Configurar movimiento y salto de Cero y Kael, suelo y limites basicos. | P0 | F1-01 | Ambos personajes se mueven y saltan sobre plataformas; el selector temporal del Inspector transfiere el control sin duplicarlo. | Completada |
| F1-03 | Anadir dash/esquiva inicial configurable segun GDD. | P1 | F1-02 | Dash tiene direccion, duracion y recuperacion comprobables en ambos personajes. | Completada |

**Cierre Fase 1:** F1-01 a F1-03 completadas. El usuario informa que el movimiento, salto (incluida la prevencion de salto en el aire), dash, aterrizaje y colisiones funcionan con Cero y Kael, y que Console esta limpia. La compilacion C# y las referencias de assets se verificaron; la evidencia se detalla en `CHARACTER_MOVEMENT_REPORT.md`. PREP-01 a PREP-03 mantienen su estado independiente: el recorrido Boot/menu no forma parte de esta verificacion.

## Fase 2 ? Cambio de personajes y compa?ero IA

| ID | Descripci?n | Prioridad | Dependencias | Criterio de aceptaci?n | Estado |
|---|---|---|---|---|---|
| F2-01 | Alternar personaje activo conservando posiciones y estados. | P0 | F1-02 | Tab alterna una vez por pulsacion; no reinicia posicion/velocidad; tras diez cambios no duplica entrada; marcador y camara siguen al activo; selector de bloqueo impide cambios cuando se desactiva. | En progreso |
| F2-02 | Seguidor IA del companero con reagrupacion y obstaculos simples. | P0 | F2-01 | Companero mantiene distancia sin vibrar/empujar, usa movimiento y salto Rigidbody2D, supera obstaculos/plataformas cercanas cuando es viable y solo se reagrupa de forma segura al quedar demasiado lejos/atascado. | En progreso |
| F2-03 | Restringir cambios durante muerte, cinematica y duelo final. | P1 | F2-01, F8-01 | El propietario del estado bloquea el switcher durante los tres estados y lo habilita fuera de ellos. | En progreso |

**Cierre parcial Fase 2:** El usuario confirmó en Play Mode que Tab alterna, ambos conservan movimiento/salto/dash, la cámara sigue al activo y el compañero sigue y salta entre las plataformas probadas. El usuario también confirmó correcciones de saltos aleatorios, detección de suelo y bloqueo del seguidor. F2-01 y F2-02 siguen En progreso: faltan ciclos de diez cambios, prueba explícita de bloqueo, estabilidad sin vibración/empuje, obstáculos inviables y recuperación segura. F2-03 sigue En progreso hasta integrar y probar los estados de muerte, cinemática y duelo final. No se marcan criterios no probados. Evidencia y pasos concretos: `CHARACTER_SWITCH_REPORT.md`.

**Herramientas IA/navegación (preparación):** Se añadió y Unity resolvió `com.unity.behavior` 1.0.17; esto solo instala herramientas de grafos y no completa F2-02 ni cambia el comportamiento actual del compañero. NavMeshPlus se evaluó y se difiere porque el juego requiere rutas entre plataformas con saltos/caídas, no navegación top-down genérica. Arquitectura futura: decisiones Behavior separadas del navegador de plataformas, y `CharacterMotor2D` como único ejecutor de movimiento Rigidbody2D. Paquete, dependencias, límites y verificación en `AI_TOOLS_SETUP_REPORT.md`.

## Fase 3 ? Sprites, rigs y animaciones

| ID | Descripci?n | Prioridad | Dependencias | Criterio de aceptaci?n | Estado |
|---|---|---|---|---|---|
| F3-01 | Definir escala, pivotes, importaci?n y rigs 2D de Cero y Kael. | P0 | F1-02 | Ambos rigs mantienen proporciones y colisionadores coherentes en una escena de prueba. | Bloqueada |
| F3-02 | Crear animaciones m?nimas de locomoci?n, salto, ca?da, da?o e idle para ambos. | P0 | F3-01 | Estados se reproducen por par?metros del controlador y transiciones no se quedan bloqueadas. | Bloqueada |
| F3-03 | A?adir ataques, dash, interacci?n y poses de cooperaci?n. | P1 | F3-02, F4-01, F5-01 | Cada acci?n implementada dispara su animaci?n correspondiente y vuelve a locomoci?n. | Pendiente |

**Revisión de calidad del 9 de noviembre:** los clips guardados aún animan principalmente la transformación completa `AnimatedArt`; en los prefabs activos no hay `ArtRig` ni `SpriteSkin`. Las hojas de partes disponibles no permiten integrar un rig fiel: los recortes contienen etiquetas, piezas cortadas o fondos/halos, y la hoja original de Kael tiene fondo opaco. F3-01 y la locomoción articulada de F3-02 quedan Bloqueadas hasta recibir/exportar capas limpias y probar primero a Cero en Unity. Los estados visuales anteriores siguen funcionando según la prueba manual del usuario, pero eso no satisface el criterio de articulación actual. El ataque también aplica daño inmediatamente al pulsar, antes del corte visible; la sincronización y las animaciones de poderes siguen pendientes. Orden de trabajo y piezas exactas: `CHARACTER_ART_INTEGRATION_REPORT.md`.

**Estado de entrega (2026-11-30):** la tabla se actualizó según la evidencia real: «Implementada» significa código en la rama `Feature_MasterPlan2D` y tests automáticos de Unity en verde (suite completa del 28/11 y tests dirigidos del 30/11), **no** prueba humana. Ninguna tarea se marca Completada hasta el recorrido humano con teclado y mando. F3 sigue Bloqueada: los personajes usan rigs de recortes de las láminas conceptuales, no capas limpias de producción. Detalle: `09_docs/INFORME_ENTREGA_2026-11-30.md`.

## Fase 4 ? Combate y habilidades

| ID | Descripci?n | Prioridad | Dependencias | Criterio de aceptaci?n | Estado |
|---|---|---|---|---|---|
| F4-01 | Salud, da?o, aturdimiento, invulnerabilidad y checkpoints de combate. | P0 | F1-02 | Da?o respeta ventanas, UI/estado se actualiza y reaparici?n vuelve al checkpoint configurado. | Implementada · suite automática 63/63 el 28/11 · falta prueba humana |
| F4-02 | Ataques de espada, combo corto y lectura visual de impactos. | P0 | F3-03, F4-01 | Ataques aplican da?o una sola vez por impacto y muestran anticipaci?n/recuperaci?n legibles. | Implementada · suite automática 63/63 el 28/11 · falta prueba humana |
| F4-03 | Parry/barrera de Kael y esquiva/contraataque de Cero; habilidades por hitos. | P1 | F4-02 | Acciones propias difieren y cumplen ventanas, coste/recarga y feedback definidos. | Implementada · suite automática 63/63 el 28/11 · falta prueba humana |
| F4-04 | Implementar enemigos reutilizables y encuentros m?nimos de actos. | P0 | F4-02, F4-03 | Cada arquetipo tiene patr?n legible, da?o, recuperaci?n y derrota comprobados. | Implementada · suite automática 63/63 el 28/11 · falta prueba humana |

## Fase 5 ? Interacciones, puzles y Sincron?a

| ID | Descripci?n | Prioridad | Dependencias | Criterio de aceptaci?n | Estado |
|---|---|---|---|---|---|
| F5-01 | Interacci?n contextual y mantener posici?n del compa?ero. | P0 | F2-02 | E funciona en rango; compa?ero mantiene placa/interruptor hasta liberar la orden. | Implementada · suite automática 63/63 el 28/11 · falta prueba humana |
| F5-02 | Mecanismos asim?tricos de alteraci?n de Cero y contenci?n de Kael. | P0 | F4-03, F5-01 | Cada mecanismo requiere la capacidad prevista y permite completar la ruta. | Implementada · suite automática 63/63 el 28/11 · falta prueba humana |
| F5-03 | Sincron?a para mecanismos dobles y acci?n cooperativa. | P1 | F2-01, F5-01 | F se activa con ambos cerca, tiene feedback/recarga y puede bloquearse en duelo final. | Implementada · suite automática 63/63 el 28/11 · falta prueba humana |

**F7-04 / F8-01 (2026-11-24):** Acto IV implementado de principio a fin según `09_docs/Acto_4/INNER_ABYSS_Acto_IV_Guion_Completo.md` (que sitúa D2 en IV08, tras la zona común, no al comenzar el acto): 22 espacios, inyección de Kael, D2 con guardado protegido y confirmación, Tab bloqueado después, dos rutas con persecución, duelo de dos fases desde ambas perspectivas (el rival es el otro protagonista) y los dos finales con «Revive la decisión». Evidencia: `InnerAbyssAct4Tests` (8 casos) en verde en Unity batchmode. Sigue **En progreso** hasta la prueba humana en Play Mode (ritmo de persecuciones, duelo y cinemáticas). Detalle en `09_docs/PROGRESO_DESARROLLO.md` §5c.

**F7-04 / F8-01 (2026-11-25):** ruta de Cero ampliada según el encargo «Ruta de Cero y final La creación»: huida en seis tramos A–F (10 secciones, checkpoints en cada transición), escena previa al duelo con primeros planos de Kael y recuerdo del Acto I, final de Cero en siete escenas (C1–C7) y escenas omitibles que conservan historia, guardado y final. Evidencia: suite completa en Unity batchmode (57 casos) y capturas en `09_docs/review_captures/acto4_ruta_cero_2026-11-25/`. Sigue **En progreso**: falta la prueba humana (duración y dificultad de la huida con mando, ritmo de las escenas a velocidad normal).

**F7-04 / F8-01 (2026-11-26):** ruta de Kael reconstruida según el encargo «Ruta definitiva de Kael: El ciclo continúa» y `09_docs/final kael_`: huida en seis tramos A–F (12 secciones, ~900 u, guardia/parry, Corte purificador, Impacto y barrera integrados), animaciones de la inyección, escena previa al duelo, nuevo ataque aéreo de Cero en fase II y final de Kael en ocho escenas (K1–K8) omitible. Arreglado el foso sin salida del tramo E1 de la huida de Cero. Evidencia: tests del Acto IV en Unity batchmode y capturas en `09_docs/review_captures/acto4_ruta_kael_2026-11-26/`. Sigue **En progreso** hasta la prueba humana.

**F5-03 (2026-11-18):** `Synchrony2D` (F) implementada: se despierta tras `act1.coop.first_steps`, exige ambos a ≤3.2 u y compañero no incapacitado, preparación 0.45 s con animación conjunta `synchrony` de ambos, onda compartida (daño 3 y aturdimiento a enemigos; 2 al jefe sin aturdirlo), abre mecanismos dobles `ISyncTarget2D` (compuerta `kind: "sync"`, esfínter gemelo), recarga visible de 14 s en el HUD (F). Test `InnerAbyssSynchronyTests` en verde (suite 28/28). Mecanismo doble del Acto I: **vesícula gemela** (`sync_node` `act1.sync.vesicle`, `SyncNode2D`) en el segundo escalón de la Escalera de Conductos (x 14.6), justo después de la compuerta cooperativa donde se despierta la Sincronía; libera 3 de Mutágeno (balance propuesto) y su apertura persiste. Arte de transición (saco `deco_sac` con pulso a dos ritmos). Pendiente: bloqueo en el duelo final (Acto IV) y prueba humana en Play Mode.

## Fase 6 ? Sistemas narrativos y guardado

| ID | Descripci?n | Prioridad | Dependencias | Criterio de aceptaci?n | Estado |
|---|---|---|---|---|---|
| F6-01 | Di?logos breves, subt?tulos y registro de hitos narrativos. | P0 | F3-02 | Di?logo avanza, muestra subt?tulos legibles y se puede cerrar/reanudar seg?n escena. | Implementada · suite automática 63/63 el 28/11 · falta prueba humana |
| F6-02 | Guardado de progreso, checkpoint y dos decisiones principales. | P0 | F4-01, F6-01 | Reiniciar conserva acto/checkpoint, elección sutil del Acto II y personaje fijado para el Acto IV. | Implementada · suite automática 63/63 el 28/11 · falta prueba humana |
| F6-03 | Definir y validar consecuencias de las dos decisiones y condiciones de los finales. | P0 | F6-02 | D1 produce consecuencia sutil; D2 fija personaje; ambos finales se prueban con ambas selecciones y derrota no determina el final. | Implementada · suite automática 63/63 el 28/11 · falta prueba humana |

## Fase 7 ? Actos I, II, III y IV

| ID | Descripci?n | Prioridad | Dependencias | Criterio de aceptaci?n | Estado |
|---|---|---|---|---|---|
| F7-01 | Producir Acto I: Mar Carmes?, tutorial, comunidad y Centinela; barrera como puzle lineal. | P0 | F1-02, F2-01, F4-04, F5-02 | Ruta mínima completa; la barrera cooperativa no crea rama narrativa ni decisión persistente. | Implementada · suite automática 63/63 el 28/11 · falta prueba humana |
| F7-02 | Producir Acto II: Bosque Respirante, habilidades, Madre de las Esporas y decisión sutil D1. | P0 | F7-01, F4-03, F5-03 | Ruta/encuentro funcionan; D1 se registra y su efecto sutil aparece según la elección. | Implementada · suite automática 63/63 el 28/11 · falta prueba humana |
| F7-03 | Producir Acto III: Ciudad de Carne, indicios, revelación y guardián; verdad como trama lineal. | P0 | F7-02 | Evidencias/revelación y salida al Acto IV funcionan; no se registra elección de compartir u ocultar la verdad. | Implementada · suite automática 63/63 el 28/11 · falta prueba humana |
| F7-04 | Producir Acto IV: Santuario/Núcleo y elección irrevocable del protagonista controlable. | P0 | F7-03, F6-02 | Al comenzar el acto se elige Cero o Kael; el cambio se desactiva y la elección persiste hasta el cierre. | Implementada · suite automática 63/63 el 28/11 · falta prueba humana |

## Fase 8 ? Jefe final Kael y dos desenlaces

| ID | Descripci?n | Prioridad | Dependencias | Criterio de aceptaci?n | Estado |
|---|---|---|---|---|---|
| F8-01 | Duelo final de dos fases adaptado al protagonista elegido para Acto IV. | P0 | F4-04, F7-04 | Ambas selecciones tienen enfrentamiento legible y reintento desde checkpoint; matchup exacto se especifica antes de implementar. | Implementada · suite automática 63/63 el 28/11 · falta prueba humana |
| F8-02 | Implementar «La creación» y «El ciclo continúa», epílogos y créditos. | P0 | F6-03, F8-01 | Condiciones basadas en las dos decisiones se prueban con Cero y Kael elegidos; derrota no elige final; créditos/retorno funcionan. | Implementada · suite automática 63/63 el 28/11 · falta prueba humana |

## Fase 9 ? Interfaz definitiva, audio y efectos

| ID | Descripci?n | Prioridad | Dependencias | Criterio de aceptaci?n | Estado |
|---|---|---|---|---|---|
| F9-01 | Men?s, HUD m?nimo, objetivos, pausa y ajustes accesibles. | P0 | PREP-03, F4-01, F6-01 | Escala 1920?1080 adaptable; navegaci?n teclado/control y botones operan; estado refleja juego real. | Implementada · suite automática 63/63 el 28/11 · falta prueba humana (HUD y avisos aún muestran solo teclas) |
| F9-02 | Audio de m?sica/ambiente/FX, sliders y feedback visual. | P1 | F9-01 | Vol?menes ajustan buses correctos y efectos acompa?an acciones sin errores de referencia. | Implementada · música por contexto (menú incluido el 30/11), 90 efectos CC0 en eventos reales; tests de música y efectos en verde el 30/11 · falta escucha humana de la mezcla |
| F9-03 | Pulso, impactos, esporas, parallax e identidad visual por acto. | P1 | F3-01, F7-01 | Efectos son legibles, no ocultan amenazas y las paletas distinguen los actos. | Implementada · 18 hojas CC0 (barrera de Kael, cortes y fundido nuevos el 30/11, con capturas) · falta revisión humana a velocidad normal |

## Fase 10 ? Pruebas y distribuci?n Windows

| ID | Descripci?n | Prioridad | Dependencias | Criterio de aceptaci?n | Estado |
|---|---|---|---|---|---|
| F10-01 | Prueba de recorrido completo, regresi?n, guardado y ambos desenlaces. | P0 | F7-04, F8-02, F9-01 | Lista de pruebas pasa sin bloqueos; no hay errores cr?ticos en Console; defectos restantes est?n documentados. | En progreso · suite completa del 30/11: 65/67; test de enemigos del Acto I corregido; test de tentáculos intermitente con fps muy altos (previo a la entrega, causa parcial corregida); falta el recorrido humano completo |
| F10-02 | Build Windows, revisi?n de controles, rendimiento y licencias. | P0 | F10-01 | Build limpia inicia y completa recorrido en Windows; cr?ditos/licencias y configuraci?n de entrega revisados. | En progreso · build de entrega del 01/12 (`Entrega_2026-12-01`, desde e00a4d8) generada (Success) y arrancada sin errores; falta navegación verificada en persona, recorrido humano y mando físico |

## Vertical Slice — Primera versión jugable del Acto I

| ID | Descripción | Prioridad | Dependencias | Criterio de aceptación | Estado |
|---|---|---|---|---|---|
| A1-01 | Construir SC_Act1_Prototype con tres zonas conectadas, plataformas, dos protagonistas y cámara existente. | P0 | F1-02, F2-01, F2-02 | La escena se importa sin errores, empieza en Zona A, la ruta es recorrible y la cámara/compañero siguen funcionando hasta Zona C. | En progreso |
| A1-02 | Implementar salud de protagonistas y ataque cuerpo a cuerpo de Cero/Kael con Attack1. | P0 | A1-01, F3-02 | J/clic aplica un único daño por golpe, respeta cooldown/equipo, consume salud enemiga y activa Attack1 en ambos personajes. | En progreso |
| A1-03 | Crear PF_CrimsonSentinel con patrulla, persecución local, anticipación, ataque, Hurt y Dead. | P0 | A1-02 | El centinela patrulla, se aproxima por suelo despejado, anticipa el golpe, daña al personaje activo, recibe daño, muere y actualiza el objetivo sin excepciones. | En progreso |
| A1-04 | Añadir interacción, muestra, objetivo secuencial, salida bloqueada, HUD y paneles de victoria/derrota. | P0 | A1-01, A1-02, A1-03 | E muestra el texto contextual, el personaje activo recoge la muestra, la salida exige muestra y enemigo derrotado; HUD y botones de cierre/reinicio responden. | En progreso |
| A1-05 | Validar el recorrido completo del vertical slice y la integración de Build Profiles. | P0 | A1-01, A1-02, A1-03, A1-04 | Repetir desde inicio hasta victoria y derrota; comprobar controles, alternancia, compañero, salud, objetivos, reinicio, menú y Console limpia. | Pendiente |

Los scripts de combate, interacción, HUD, objetivo y enemigo están implementados; Unity generó/importó `SC_Act1_Prototype` y `PF_CrimsonSentinel`, sin referencias Missing Script en su YAML. La compilación diagnóstica C# terminó con 0 errores y 27 advertencias de campos serializados; la compilación estándar sigue bloqueada por la referencia local ausente `Microsoft.Unity.Analyzers.dll`. La importación no prueba el gameplay: A1-01 a A1-04 siguen En progreso y A1-05 Pendiente hasta Play Mode manual. `Attack` incluye J y clic izquierdo; E interactuar, Q habilidad y F Sincronía. No se modificaron las escenas de menú en este incremento. Resultado y pasos de validación: `FIRST_PLAYABLE_REPORT.md`.

**Actualización de diseño (10 de noviembre de 2026):** quedan dos decisiones principales: D1, sutil al final del Acto II (alternativas y consecuencia por definir); D2, elección de Cero o Kael al comienzo del Acto IV, fijando al protagonista controlable hasta el final. La barrera del Acto I pasa a puzle lineal y la verdad del Acto III se revela sin bifurcación. Hay que especificar cómo funciona el duelo final para ambas selecciones y cómo se relacionan las decisiones con los dos desenlaces antes de implementar esos sistemas.
## Control de alcance y fecha

La fecha del **3 de diciembre de 2026** prevalece sobre duraci?n aspiracional y pulido. Revisar semanalmente el avance; recortar primero variaciones de enemigos, contenido opcional, animaciones secundarias y pulido P2. No eliminar actos, las dos decisiones, el duelo final ni los dos desenlaces sin revisar el GDD y acordar expl?citamente el cambio.


**Preparaci?n Fase 3:** Adem?s de las pruebas manuales previas con proxies, se a?adi? a `PF_Kael` una representaci?n temporal `Kael_SideProfile_Test` con alfa real bajo `VisualRoot`; el proxy previo permanece disponible. Las im?genes de turnaround y piezas se revisaron: el montaje de piezas no ofrece recortes transparentes limpios y el PNG nuevo es un mockup derivado, no arte final ni rig. F3-01 sigue En progreso hasta integrar y probar rigs por capas de Cero y Kael frente a sus colisionadores; F3-02 y F3-03 siguen Pendientes. El Editor.log registra un Tundra build success y compilaci?n de scripts; falta confirmar la importaci?n del PNG en la interfaz y verificar en Play Mode el encaje, volteo y gameplay con la nueva prueba. dotnet build est? limitado por la ausencia local de Microsoft.Unity.Analyzers.dll. Evidencia y lista de PNG requeridos: `CHARACTER_ART_INTEGRATION_REPORT.md`.


**Avance provisional de personajes (sin validaci?n de Unity):** Se cre? `Cero_SideProfile_Test.png` extrayendo la vista lateral derecha del turnaround existente. El turnaround es opaco y la hoja de piezas tiene bordes/contaminaci?n, por lo que no se declar? como rig ni arte final. Se a?adieron un constructor de clips/controladores provisionales y una tecla de depuraci?n. La compilaci?n C# diagn?stica con referencias Unity tuvo 0 errores (18 advertencias de otros campos serializados); la referencia al analyzer Visual Studio faltante se excluy? solo en esa comprobaci?n y los `.csproj` se restauraron. Unity reimport? el sprite, compil? y ejecut? el constructor: los doce clips y ambos controladores ya est?n en el proyecto. A?n falta la prueba Play Mode posterior a la correcci?n del pivote. F3-02 sigue En progreso; F3-01 sigue En progreso hasta revisar ambos sprites en escena y F3-03 sigue Pendiente hasta probar Dash/Attack1. No hay evidencia de Play Mode para este incremento. Ver `CHARACTER_ART_INTEGRATION_REPORT.md`.

**Correcci?n posterior a captura de Play Mode:** Se detect? y corrigi? el pivote de importaci?n de Cero (Center ? Custom, inferior centrado), causa del hundimiento visual. PNG reimportado y compilaci?n diagn?stica C# con 0 errores; falta volver a probar en Play Mode que los pies queden sobre el suelo. No cambiar el estado de F3-01/F3-02 hasta completar esa prueba. Evidencia en `CHARACTER_ART_INTEGRATION_REPORT.md`.

**Diagnóstico de animaciones provisionales:** el usuario confirma que la física funciona y solo parece verse Idle. Se revisaron scripts, Animator refs, jerarquía y bindings: los parámetros se escriben en el Animator de `VisualRoot`, los clips sí tienen curvas y los destinos existen. Se simplificó el controlador a transiciones explícitas Idle/Run/Jump/Fall, dejando Any State solo para Dash/Attack1; se aumentó la amplitud visual temporal y se agregó logging opcional por cambio de estado, apagado por defecto. C# pasó compilación diagnóstica con 0 errores y 19 advertencias serializadas existentes/nuevas. Los assets generados todavía necesitan regeneración en Unity; marcador pendiente, sin evidencia de Play Mode. F3-02 sigue En progreso y F3-03 Pendiente hasta probar locomoción, Dash y Attack1 en ambos personajes. Ver `CHARACTER_ART_INTEGRATION_REPORT.md`.


**Confirmación manual de animaciones (2026-11-08):** el usuario probó y confirmó visualmente Idle, Run, Jump, Fall, Dash y Attack1 en Cero y Kael. Esta evidencia sustituye la nota anterior de que el resultado visual estaba pendiente. F3-02 continúa En progreso porque sus requisitos completos aún no se han cerrado; esta confirmación no prueba daño ni la nueva escena de Acto I. Ver CHARACTER_ART_INTEGRATION_REPORT.md.
**Corrección UI pendiente de Play Mode (2026-11-08):** se corrigió UI/Navigate en InnerAbyss2D.inputactions para emitir Vector2 mediante composites 2DVector para WASD/flechas y bindings vectoriales de gamepad. Se mantuvo el ID de acción y GUID del asset referenciados por InputSystemUIInputModule. La estructura JSON se verificó estáticamente; falta confirmar en Unity que desaparece InvalidOperationException al navegar con teclado y que el EventSystem sigue aceptando Submit/Cancel.

## Pulido de Vertical Slice — Acto I

| ID | Descripción | Prioridad | Dependencias | Criterio de aceptación | Estado |
|---|---|---|---|---|---|
| VSP-A01 | Diseñar ruta vertical obligatoria con plataformas alcanzables y descenso semisólido. | P0 | A1-01, F1-02 | Ambos protagonistas suben/bajan sin atravesar suelo sólido ni quedar atrapados; ruta probada en Play Mode. | En progreso |
| VSP-A02 | Verificar navegación vertical del compañero y recuperación segura. | P0 | VSP-A01, F2-02 | El compañero supera escalones y desciende cuando el activo está abajo, sin quedarse fuera de ruta; probado tras alternar. | En progreso |
| VSP-B01 | Integrar fondos biológicos ilustrados, parallax, superficies de tejido y luz 2D. | P1 | VSP-A01 | Dos capas cubren la vista horizontal/vertical sin huecos; superficies coinciden con colliders y son legibles en Game View. | En progreso |
| VSP-C01 | Conectar Boot/MainMenu/New Game al prototipo, conservando Options/Credits. | P0 | PREP-01, PREP-02, A1-04 | Boot→MainMenu→SC_Act1_Prototype y retorno; Options/Credits continúan funcionales en Play Mode. | En progreso |
| VSP-D01 | Añadir ambiente, FX sintetizados localmente y mezcla con sliders existentes. | P1 | VSP-C01 | Ambiente/FX suenan moderados y Music/SFX/Global los controlan sin errores al recargar escenas. | En progreso |
| VSP-D02 | Validar recorrido completo y pulido de demo en Unity. | P0 | VSP-A01, VSP-A02, VSP-B01, VSP-C01, VSP-D01 | Inicio por Boot, ascenso/descenso, compañero, combate, objetivo, victoria/derrota, reinicio y menú sin errores nuevos. | Pendiente |
| VSP-B02 | Integrar las espadas ilustradas de Cero y Kael y corregir solapamiento del encabezado del HUD. | P1 | A1-03, VSP-B01 | Ambas espadas se sostienen en la mano, acompañan el volteo, se animan con Attack1 y quedan visibles al terminar; el HUD no superpone objetivo/título; comprobar en Game View. | En progreso |
| VSP-B03 | Corregir cámara/iluminación, quitar avisos TMP de materiales y añadir sprite al Centinela Carmesí. | P0 | VSP-B01, A1-03 | Cinemachine centra y sigue a los dos personajes al cambiar con Tab; escena iluminada y legible; TMP no instancia materiales en Edit Mode; el prefab del centinela muestra arte manteniendo IA y colisionador. | En progreso |

Unity procesó el marcador y guardó `SC_Act1_Prototype` y `PF_CrimsonSentinel`; `Logs/Editor.log` registra la finalización del polisher. La escena serializa cámara activa, luz global y sprite del centinela. Falta la prueba Play Mode de encuadre/seguimiento, iluminación efectiva y apariencia del enemigo; VSP-B03 sigue En progreso hasta esa comprobación manual. Procedencia: `ASSET_ATTRIBUTIONS.md`; pruebas: `VERTICAL_SLICE_POLISH_REPORT.md`.

## Ampliación autorizada del prototipo Acto I (2026-11-09)

El usuario autorizó para la vertical slice una ruta más larga con ascenso/descenso, derrota por caída, hordas de enemigos ilustrados provisionales, poderes provisionales de Cero/Kael con VFX y HUD con identidad INNER ABYSS y barras de vida. Esta autorización es específica de `SC_Act1_Prototype`; conserva el canon de desbloqueo de habilidades de los actos posteriores y no autoriza implementar otras fases narrativas. La implementación está preparada por `Act1ExpansionBuilder`, pero la ejecución del Editor batch se interrumpió durante el arranque de un servicio local de Unity; compilación Unity e interacción Play Mode siguen pendientes. Consultar `ACT1_EXPANSION_REPORT.md`.

| ID | Descripción | Prioridad | Dependencias | Criterio de aceptación | Estado |
|---|---|---|---|---|---|
| VSP-E01 | Extender la ruta de Acto I con plataformas de ascenso/descenso y derrota por caída. | P0 | VSP-A01 | Ruta completa recorrible con ambos personajes; bajar de plataformas de una vía funciona; caer fuera activa derrota y reinicio sin errores. | En progreso |
| VSP-E02 | Añadir hordas de tres tipos de enemigo con sprites, ataques y barras de vida. | P0 | A1-02, A1-03 | Cuatro oleadas aparecen una vez en sus zonas; sprites legibles; reciben daño, atacan y mueren actualizando salud; sin errores. | En progreso |
| VSP-E03 | Dar a Cero y Kael poderes con VFX e indicador HUD. | P1 | A1-02, F3-02 | Q solo activa el poder del protagonista activo; Cero daña en área; Kael mitiga daño hostil por duración; cooldown/FX correctos. | En progreso |
| VSP-E04 | Aplicar identidad visual INNER ABYSS al HUD y añadir salud del compañero. | P1 | VSP-B02 | HUD refleja personaje/compañero, vida, icono y cooldown de poder a distintas resoluciones; sin solapamientos ni Missing References. | En progreso |

No marcar las tareas anteriores como Completadas hasta importar/compilar en Unity y completar las pruebas descritas en `ACT1_EXPANSION_REPORT.md`.

## Animación articulada y ataque de espada (2026-11-09)

Se actualizó `CharacterAnimationAssetBuilder` para colocar `WeaponAnchor` como hijo de la mano delantera del rig y animar su posición/rotación durante `Attack1`, junto con el brazo. También se corrigió la curva vertical que asignaba por error a Dash la condición de Jump. El cambio de código aún no se ha importado ni reproducido en Unity. Las hojas generadas automáticamente no se aceptaron: la revisión visual encontró damero opaco en una salida y recortes/etiquetas o anatomía alterada en otros candidatos. No se integran ni reemplazan el arte actual. F3-01, F3-02 y F3-03 siguen En progreso/Pendiente según sus estados anteriores; no contar este trabajo como rig o animación validada. Para continuar Fase 3 hace falta disponer de capas limpias exportadas con alfa real (idealmente PSD/PSB por capas o PNG individuales de cabeza, torso/pelvis, capas posteriores, brazos/manos, muslos, piernas y pies) y validarlas en Unity antes de sustituir la representación activa. Ver `CHARACTER_ART_INTEGRATION_REPORT.md`.

## Plan maestro — Base jugable (2026-11-10)

Prompt maestro del usuario (10 nov) prevalece sobre el GDD en los conflictos registrados en `MASTER_PLAN_INNER_ABYSS_2D.md` §2 (p. ej. ataques individuales en lugar de combo corto para F4-02). Ningún estado anterior se modifica.

| ID | Descripción | Prioridad | Dependencias | Criterio de aceptación | Estado |
|---|---|---|---|---|---|
| BASE-01 | El compañero IA nunca provoca Game Over: queda aturdido y se recupera; su caída lo reagrupa. | P0 | F2-02, A1-02 | Muerte/caída del compañero no muestra derrota; Tab bloqueado mientras está aturdido; revive a los 5 s; muerte/caída del activo sí produce derrota. | En progreso |
| BASE-02 | Ataques individuales con anticipación, ventana activa, dirección arriba/abajo y rebote. | P0 | A1-02 | Daño coincide con el corte; un impacto por objetivo y golpe; W+J alcanza arriba; S+J en el aire golpea abajo y rebota; no hay daño entre protagonistas. | En progreso |
| BASE-03 | Checkpoints en sitio sin recargar escena. | P0 | BASE-01 | Morir reaparece en el último checkpoint conservando estado del mundo; ambos protagonistas restaurados. | En progreso |
| BASE-04 | Defensa K/clic derecho: parry de Kael y evasión precisa de Cero. | P1 | BASE-02 | Ventanas comprobables y diferentes por personaje; input remapeado conservando GUID/ID. | En progreso |
| DOC-01 | Actualizar el GDD con las resoluciones C1–C13. | P1 | — | GDD sin contradicciones con el prompt maestro; propuestas marcadas como tales. | Completada |

BASE-01/02: código compilado con el Roslyn de Unity y los `.rsp` del proyecto (0 errores, 10 nov); falta importación en el Editor y Play Mode. Pasos en `MASTER_PLAN_INNER_ABYSS_2D.md` §4.6.

## Plan maestro — Incremento 2: sistemas globales y Acto I (2026-11-10)

Rama `Feature_MasterPlan2D`. Todo lo siguiente está **implementado y compilado** (Roslyn de Unity con los `.rsp` del proyecto, 0 errores). **Falta importación en el Editor y Play Mode**, por lo que nada pasa a Completada. Detalle y pasos de verificación: `MASTER_PLAN_INNER_ABYSS_2D.md` §5.

| ID | Descripción | Prioridad | Dependencias | Criterio de aceptación | Estado |
|---|---|---|---|---|---|
| SYS-01 | Energía en esferas (3→13), ganancia por golpes/parry/evasión, coste de Q, nódulos. Vida 3→15 compartida, actual por personaje. | P0 | BASE-02 | HUD refleja vida/energía; Q sin energía se rechaza; topes respetados. | En progreso |
| SYS-02 | Guardado: 3 ranuras, santuarios, Vínculo de Cero, IDs únicos, guardado de bifurcación protegido, «Revive la decisión». | P0 | SYS-01 | Guardar/cargar en cada ranura conserva recursos, recogidos, mapa, mejoras y posición; la bifurcación no se sobrescribe. | En progreso |
| SYS-03 | HUD temático, pausa con opciones, diálogos, muerte y resultados. | P0 | SYS-01 | Coincide con la referencia; sin solapamientos a 1920×1080 y 16:10; navegación con teclado. | En progreso |
| SYS-04 | Mapa automático, Fragmentos de Memoria, Núcleos, marcadores, zoom. | P1 | SYS-02 | Revela solo lo visitado; el núcleo muestra el contorno; marcadores persisten tras cargar. | En progreso |
| SYS-05 | Mutágeno y árboles 2×3×2 (costes 2/4) con efectos pasivos. | P1 | SYS-02 | Compra solo en santuario; orden por rama; efectos medibles. | En progreso |
| SYS-06 | Selector de poderes 1–3 y bloqueo por acto. | P1 | SYS-01 | Solo poderes desbloqueados equipables; selección persistente. | En progreso |
| ACT1-06 | Contenido del Acto I por datos: áreas, santuarios, checkpoints, recolectables, NPC, diálogos clave. | P0 | SYS-02 | Recorrido completo con todos los elementos alcanzables. | En progreso |
| ACT1-07 | Puzle cooperativo lineal de la Barrera Carmesí. | P0 | F2-02 | El compañero sostiene la placa; la membrana se abre; la válvula la estabiliza; respawn la reinicia si no está estabilizada. | En progreso |
| ACT1-08 | Centinela Carmesí como jefe: arena, barra, fase II, reinicio justo, recompensa. | P0 | A1-03, BASE-03 | Checkpoint previo; barra visible solo en combate; fase II al 50 %; derrota persiste. | En progreso |
| QA-01 | 13 pruebas EditMode de sistemas de núcleo y runner por marcador. | P1 | SYS-02 | `Logs/InnerAbyss_TestResults.txt` sin fallos. | En progreso |

**Bloqueos reales:** el rig articulado (F3-01) sigue bloqueado por falta de capas limpias. Las hojas de partes del 10 nov aún tienen halos/etiquetas (Cero) o fondo opaco (Kael). Los clips Hurt/Death y los de ataques direccionales dependen de ello.


## Personajes articulados (2026-11-10, incremento 3)

| ID | Descripción | Prioridad | Dependencias | Criterio de aceptación | Estado |
|---|---|---|---|---|---|
| ART-01 | Piezas PNG limpias de Cero y Kael extraídas de sus hojas de partes. | P0 | — | Alfa real, sin etiquetas ni fondo; revisado en hoja de contacto. | En progreso (verificado fuera de Unity) |
| ART-02 | Rig cutout (26 huesos) con espada en la mano, escala ajustada al collider. | P0 | ART-01 | Sin huecos al flexionar; volteo correcto; pies sobre el suelo en Game View. | En progreso |
| ART-03 | 22 clips de datos y animador por estados/eventos. | P0 | ART-02 | Todos los estados se reproducen desde su evento; ataque visible sincronizado con el daño. | En progreso |
| ART-04 | Variantes por acto (infección de Cero, pérdida de control de Kael). | P2 | ART-03 | Piezas alternativas + temblor activables por acto/bandera. | Pendiente (solo el temblor) |

La articulación ya no depende de capas externas, pero **F3-01/F3-02 no se marcan como completadas** hasta validar en Play Mode. Ver `MASTER_PLAN_INNER_ABYSS_2D.md` §6.


### Evidencia en Unity (10 nov 2026, 22:24) — suite automática 14/14

`Logs/InnerAbyss_TestResults.txt`: 13 pruebas EditMode y la prueba de humo `Act1_SmokeSuite`, que entra en **Play Mode real** con `SC_Act1_Prototype`. Todas aprobadas.

**Verificado en runtime:**
- director, UI temática y layout (2 santuarios, 4 checkpoints, NPC, puzle, jefe reubicado con 18 PV);
- rig articulado construido en ambos personajes, con los sprites antiguos ocultos;
- clips idle → run → attack_fwd según el estado;
- diálogo inicial con bloqueo de Tab;
- Mutágeno recogido con su ID;
- compañero incapacitado sin Game Over, con pose de muerte y recuperación a los 5 s;
- muerte del activo con reaparición sin recargar la escena y conservando lo recogido;
- pausa (timeScale 0/1) y revelado del mapa;
- santuario que guarda y abre el árbol de Mutágeno;
- placa cooperativa que abre la membrana;
- jefe que se activa en su arena y entra en fase II al 50 %.

**No cubierto:** entrada real por teclado, aspecto visual en Game View (volteo, deformaciones, espada en la mano vista en pantalla), audio y rendimiento. Las tareas con criterios visuales o manuales siguen En progreso.


## Incremento 4 (2026-11-11): enemigos, mundo y menús

| ID | Descripción | Prioridad | Criterio de aceptación | Estado |
|---|---|---|---|---|
| ENM-01 | Enemigos animados por deformación de malla (5 tipos) y estados de IA legibles. | P0 | Cada estado reproduce su clip; los ataques coinciden con la telegrafía; los voladores no salen de su zona. | En progreso |
| ENM-02 | Centinela Inmunológico (escudo frontal) y Parásito Flotante. | P1 | El escudo bloquea de frente y cede por la espalda, desde arriba, con poderes o tras un parry. | En progreso |
| BOSS-01 | Centinela Carmesí: 2 fases, golpe, embestida con aturdimiento, salto, orbes y charcos, explosión defensiva. | P0 | Patrones legibles; checkpoint previo; vencible con ambos personajes. | En progreso |
| WRL-01 | Mar Carmesí ampliado: 11 habitaciones, rutas alternativas, atajo, secretos, Aldea con plaza alta. | P0 | Recorrible de la Cápsula a la salida; atajo persistente; secretos alcanzables. | En progreso |
| WRL-02 | Mapa con habitaciones, conexiones, colores por región. | P1 | Solo lo visitado; conexiones al visitar ambos extremos. | En progreso |
| UI-10 | Menú principal, opciones, pausa, árboles y créditos temáticos. | P0 | Navegables con teclado y ratón; Continuar carga la última partida; los ajustes persisten. | En progreso |


## Incremento 5 (2026-11-11): Mar Carmesí no lineal, compañero, espada hermana

| ID | Descripción | Prioridad | Criterio de aceptación | Estado |
|---|---|---|---|---|
| STORY-05 | Cero empieza desarmado; Kael le entrega la espada hermana en el Pliegue del Encuentro (`CeroHasSisterSword`). | P0 | Sin ataques antes; espada sujeta a la mano en la entrega; persiste al cargar; no se repite. | En progreso (automático OK, revisión visual pendiente) |
| WRL-03 | Mar Carmesí con 16 habitaciones, circuitos, atajos persistentes, secretos con habilidades futuras, plataformas móviles. | P0 | Ruta obligatoria sin saltos imposibles (análisis automático); atajos persisten; secretos inalcanzables en el Acto I. | En progreso |
| AI-02 | Compañero: rastro del jugador, peligros, espera/orden, placa, asistencia, refugio ante el jefe, reagrupación discreta. | P0 | Sigue sin pegarse, salta, espera, coopera y nunca provoca Game Over. | En progreso |
| ENM-03 | Pulido de los 5 enemigos y legibilidad del Centinela Carmesí. | P1 | Anticipaciones claras; escudo comprensible; parásito dentro de su zona. | En progreso |


## Incremento 6 (2026-11-11): Centinela Carmesí

| ID | Descripción | Prioridad | Criterio de aceptación | Estado |
|---|---|---|---|---|
| BOSS-02 | Rig jerárquico de 12 piezas y 25 clips del Centinela, fase II con núcleo expuesto. | P0 | Animaciones diferenciadas con anticipación, impacto y recuperación; tamaño ≈3 u. | En progreso (revisión visual del usuario) |
| BOSS-03 | Máquina de estados con reglas de selección, ondas, embestida con aturdimiento, salto marcado, explosión, orbes y charcos limitados. | P0 | Sin daño antes del impacto; aturdimiento no encadenable; una sola transición; sin estados atascados. | Hecho (automático) |
| BOSS-04 | Arena sellada, cámara, presentación, victoria (barrera, diálogo, anomalía, guardado). | P0 | Inicio y final correctos; progreso guardado. | Hecho (automático) / revisión visual pendiente |
| AUD-02 | Audio procedural del jefe y música de combate en 2 fases. | P1 | Rugidos, impactos, parry, aturdimiento, fase y muerte. | En progreso (pasada de sonido final pendiente) |
| ENM-04 | Diseño propio del Centinela Inmunológico. | P1 | Silueta y arte propios. | Bloqueado: necesita ilustración dedicada |


## Increment 7 (2026-11-14): Act I rebuild — prologue

| ID | Description | Status |
|---|---|---|
| ART-10 | Organic terrain, depth planes, foreground, ambient life | In progress (visually not final) |
| STORY-06 | Heartbeat, capsule, awakening, reveal, Kael's wariness and the danger before the hand | In progress (user review pending) |
| LEVEL-07 | First cooperative puzzle after the sword | In progress |


## Incremento 8 (2026-11-15): lenguaje del organismo vivo

| ID | Descripción | Estado |
|---|---|---|
| ART-11 | Terreno anatómico del prólogo (masa viva, ramas, nódulos, membranas, cámaras) | En progreso (visualmente no final) |
| ANIM-05 | Paquete de movimiento + movimiento secundario (cresta, capa, bufanda, colas) | En progreso (revisión en Editor pendiente) |
| UI-11 | Mapa orgánico topológico | Hecho (revisión visual del usuario pendiente) |
| STORY-07 | Toma inicial del prólogo sobre el organismo | En progreso |
