# INNER ABYSS 2D ? Checklist oficial de desarrollo

**Fuente de dise?o:** `GDD_INNER_ABYSS_2D.md`  
**Entrega principal:** 3 de diciembre de 2026.  
**Regla de estado:** no marcar como Completada una mec?nica sin implementaci?n y comprobaci?n frente a su criterio. A fecha de esta actualizaci?n, no hay mec?nicas de campa?a implementadas.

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
| F3-01 | Definir escala, pivotes, importaci?n y rigs 2D de Cero y Kael. | P0 | F1-02 | Ambos rigs mantienen proporciones y colisionadores coherentes en una escena de prueba. | En progreso |
| F3-02 | Crear animaciones m?nimas de locomoci?n, salto, ca?da, da?o e idle para ambos. | P0 | F3-01 | Estados se reproducen por par?metros del controlador y transiciones no se quedan bloqueadas. | Pendiente |
| F3-03 | A?adir ataques, dash, interacci?n y poses de cooperaci?n. | P1 | F3-02, F4-01, F5-01 | Cada acci?n implementada dispara su animaci?n correspondiente y vuelve a locomoci?n. | Pendiente |

## Fase 4 ? Combate y habilidades

| ID | Descripci?n | Prioridad | Dependencias | Criterio de aceptaci?n | Estado |
|---|---|---|---|---|---|
| F4-01 | Salud, da?o, aturdimiento, invulnerabilidad y checkpoints de combate. | P0 | F1-02 | Da?o respeta ventanas, UI/estado se actualiza y reaparici?n vuelve al checkpoint configurado. | Pendiente |
| F4-02 | Ataques de espada, combo corto y lectura visual de impactos. | P0 | F3-03, F4-01 | Ataques aplican da?o una sola vez por impacto y muestran anticipaci?n/recuperaci?n legibles. | Pendiente |
| F4-03 | Parry/barrera de Kael y esquiva/contraataque de Cero; habilidades por hitos. | P1 | F4-02 | Acciones propias difieren y cumplen ventanas, coste/recarga y feedback definidos. | Pendiente |
| F4-04 | Implementar enemigos reutilizables y encuentros m?nimos de actos. | P0 | F4-02, F4-03 | Cada arquetipo tiene patr?n legible, da?o, recuperaci?n y derrota comprobados. | Pendiente |

## Fase 5 ? Interacciones, puzles y Sincron?a

| ID | Descripci?n | Prioridad | Dependencias | Criterio de aceptaci?n | Estado |
|---|---|---|---|---|---|
| F5-01 | Interacci?n contextual y mantener posici?n del compa?ero. | P0 | F2-02 | E funciona en rango; compa?ero mantiene placa/interruptor hasta liberar la orden. | Pendiente |
| F5-02 | Mecanismos asim?tricos de alteraci?n de Cero y contenci?n de Kael. | P0 | F4-03, F5-01 | Cada mecanismo requiere la capacidad prevista y permite completar la ruta. | Pendiente |
| F5-03 | Sincron?a para mecanismos dobles y acci?n cooperativa. | P1 | F2-01, F5-01 | F se activa con ambos cerca, tiene feedback/recarga y puede bloquearse en duelo final. | Pendiente |

## Fase 6 ? Sistemas narrativos y guardado

| ID | Descripci?n | Prioridad | Dependencias | Criterio de aceptaci?n | Estado |
|---|---|---|---|---|---|
| F6-01 | Di?logos breves, subt?tulos y registro de hitos narrativos. | P0 | F3-02 | Di?logo avanza, muestra subt?tulos legibles y se puede cerrar/reanudar seg?n escena. | Pendiente |
| F6-02 | Guardado de progreso, checkpoint y tres decisiones persistentes. | P0 | F4-01, F6-01 | Reiniciar juego conserva acto/checkpoint y decisiones; ambos estados de decisi?n se restauran. | Pendiente |
| F6-03 | Reglas de consecuencias visuales/narrativas y elegibilidad de desenlaces. | P0 | F6-02 | Casos de 0?1 y 2?3 decisiones de contenci?n llevan al desenlace previsto en pruebas. | Pendiente |

## Fase 7 ? Actos I, II, III y IV

| ID | Descripci?n | Prioridad | Dependencias | Criterio de aceptaci?n | Estado |
|---|---|---|---|---|---|
| F7-01 | Producir Acto I: Mar Carmes?, tutorial, comunidad, Centinela y D1. | P0 | F1-02, F2-01, F4-04, F5-02, F6-02 | Ruta m?nima del acto puede completarse y registra D1 con consecuencia visible. | Pendiente |
| F7-02 | Producir Acto II: Bosque Respirante, habilidades, Madre de las Esporas y D2. | P0 | F7-01, F4-03, F5-03 | Ruta completa, encuentro y D2 comprobados; mecanismos respiratorios funcionan. | Pendiente |
| F7-03 | Producir Acto III: Ciudad de Carne, indicios, revelaci?n, guardi?n y D3. | P0 | F7-02, F6-02 | Evidencias se encuentran, D3 persiste y salida al Acto IV funciona. | Pendiente |
| F7-04 | Producir Acto IV: Santuario/N?cleo, tramo final y preparaci?n del duelo. | P0 | F7-03, F8-01 | Ruta final se completa, cambio/Sincron?a se desactivan en el punto narrativo previsto. | Pendiente |

## Fase 8 ? Jefe final Kael y dos desenlaces

| ID | Descripci?n | Prioridad | Dependencias | Criterio de aceptaci?n | Estado |
|---|---|---|---|---|---|
| F8-01 | Duelo de Kael transformado en dos fases controlando a Cero. | P0 | F4-04, F7-04 | Dos fases legibles reutilizan t?cnicas aprendidas y permiten reintento desde checkpoint. | Pendiente |
| F8-02 | Implementar desenlaces ?La creaci?n? y ?El ciclo contin?a?, ep?logos y cr?ditos. | P0 | F6-03, F8-01 | Ambos finales accesibles seg?n decisiones; derrota accidental no elige final; cr?ditos y retorno funcionan. | Pendiente |

## Fase 9 ? Interfaz definitiva, audio y efectos

| ID | Descripci?n | Prioridad | Dependencias | Criterio de aceptaci?n | Estado |
|---|---|---|---|---|---|
| F9-01 | Men?s, HUD m?nimo, objetivos, pausa y ajustes accesibles. | P0 | PREP-03, F4-01, F6-01 | Escala 1920?1080 adaptable; navegaci?n teclado/control y botones operan; estado refleja juego real. | Pendiente |
| F9-02 | Audio de m?sica/ambiente/FX, sliders y feedback visual. | P1 | F9-01 | Vol?menes ajustan buses correctos y efectos acompa?an acciones sin errores de referencia. | Pendiente |
| F9-03 | Pulso, impactos, esporas, parallax e identidad visual por acto. | P1 | F3-01, F7-01 | Efectos son legibles, no ocultan amenazas y las paletas distinguen los actos. | Pendiente |

## Fase 10 ? Pruebas y distribuci?n Windows

| ID | Descripci?n | Prioridad | Dependencias | Criterio de aceptaci?n | Estado |
|---|---|---|---|---|---|
| F10-01 | Prueba de recorrido completo, regresi?n, guardado y ambos desenlaces. | P0 | F7-04, F8-02, F9-01 | Lista de pruebas pasa sin bloqueos; no hay errores cr?ticos en Console; defectos restantes est?n documentados. | Pendiente |
| F10-02 | Build Windows, revisi?n de controles, rendimiento y licencias. | P0 | F10-01 | Build limpia inicia y completa recorrido en Windows; cr?ditos/licencias y configuraci?n de entrega revisados. | Pendiente |

## Control de alcance y fecha

La fecha del **3 de diciembre de 2026** prevalece sobre duraci?n aspiracional y pulido. Revisar semanalmente el avance; recortar primero variaciones de enemigos, contenido opcional, animaciones secundarias y pulido P2. No eliminar actos, las tres decisiones, el duelo final ni los dos desenlaces sin revisar el GDD y acordar expl?citamente el cambio.


**Preparación Fase 3:** Se prepararon VisualRoot, carpetas y guía de importación/rigging. En Play Mode el usuario confirmó VisualRoot en ambos prefabs, ausencia de Missing Scripts, proxies visibles, caminar/salto/dash, Tab, seguimiento del compañero, cámara y Console sin errores nuevos. F3-01 sigue En progreso porque faltan rigs con arte por capas y validar sus proporciones/colisionadores; F3-02 y F3-03 siguen Pendientes. Evidencia: `CHARACTER_ART_INTEGRATION_REPORT.md`.
