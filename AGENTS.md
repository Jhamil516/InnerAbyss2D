# Inner Abyss 2D: instrucciones para Codex

## Inicio obligatorio de cada sesi?n
- Antes de planificar o editar, lee `09_docs/GDD_INNER_ABYSS_2D.md` y `09_docs/TASKS_INNER_ABYSS_2D.md`; consulta `09_docs/PROJECT_SETUP_REPORT.md` y el informe de la fase activa (`CHARACTER_MOVEMENT_REPORT.md` o `CHARACTER_SWITCH_REPORT.md`).
- El GDD es la fuente de verdad del dise?o y TASKS es el checklist oficial de producci?n. No contradigas sus decisiones ni cambies estados sin evidencia verificable.
- Proyecto exclusivamente 2D en Unity 6000.5.5f1. Cero y Kael son controlables por alternancia en campa?a individual; el inactivo es compa?ero IA. No reutilices mec?nicas ni arquitectura 3D anteriores.
- La entrega del 3 de diciembre de 2026 es la restricci?n principal. Prioriza el contenido m?nimo aceptado y registra riesgos o recortes en TASKS.

## Alcance y convenciones
- No introduzcas multijugador, red ni servicios relacionados sin autorizaci?n expresa.
- Implementa unicamente las tareas autorizadas de la fase activa. Fase 1 (controlador compartido con Rigidbody2D/Input System) esta completada; Fase 2 (cambio de protagonistas y companero IA) esta en curso. No adelantes combate, habilidades ni contenido narrativo.
- Mant?n contenido propio bajo `Assets/_InnerAbyss2D/`, organizado por dominio. Nombra escenas `SC_...`, tipos C# en PascalCase y miembros privados en camelCase.
- Prefiere componentes peque?os y reutilizables. No inventes sistemas de salud, guardado, progresi?n o combate fuera de las tareas aceptadas.
- Usa uGUI y TMP para la interfaz de ejecuci?n. DOTween est? instalado; evita reinstalar dependencias que funcionen.

## Dependencias y verificaci?n
- Conserva las versiones resueltas en `Packages/packages-lock.json`. No actualices Unity ni paquetes sin una necesidad demostrada.
- Revisa cambios de serializaci?n en Unity. No declares compilaci?n, Play Mode o build verificados si no se ejecutaron; distingue comprobaci?n est?tica de validaci?n en Editor.
- El generador es `Inner Abyss > Build Setup Scenes and Assets`; conserva su idempotencia y los recursos v?lidos existentes.
- Una tarea solo pasa a Completada cuando satisface su criterio de aceptaci?n y la evidencia queda anotada. Si depende de intervenci?n manual, m?rcala Bloqueada o En progreso y describe el paso pendiente.

## Protecci?n y Git
- Conserva `.meta`, `Packages`, `ProjectSettings`, escenas y recursos necesarios. No borres `Library`, cach?s ni archivos del usuario.
- Mant?n `Library`, `Temp`, `Logs`, `Obj`, `UserSettings`, builds y cach?s fuera de Git.
- Revisa el diff antes de modificar recursos existentes. No sobrescribas ramas existentes.
- No publiques ni hagas push sin autorizaci?n expresa y una URL remota confirmada.

## Estado vigente del desarrollo (2026-11-09)

El usuario confirmó que la versión actual de `SC_Act1_Prototype` funciona y pidió tratarla como la versión vigente del videojuego en desarrollo, no describir el juego entero como provisional. La ampliación autorizada incluye ruta vertical, derrota por caída, oleadas de enemigos, poderes de Cero/Kael, efectos visuales y HUD con identidad INNER ABYSS. Respeta el canon de habilidades por actos del GDD. Distingue con precisión qué assets concretos son temporales, incompletos o aún no comprobados; eso no convierte toda la versión en un prototipo. Consulta `09_docs/ACT1_EXPANSION_REPORT.md`, `09_docs/FIRST_PLAYABLE_REPORT.md` y el informe de arte activo para el estado y las pruebas pendientes.

El usuario pidió mejorar las animaciones de Cero y Kael, preparar sprites separados por partes y hacer que el ataque anime visiblemente la espada. No sustituyas arte integrado ni marques rigs como completos sin comprobar que los recortes mantienen la identidad, transparencia y silueta aprobadas. En particular, no integres hojas que tengan un damero dibujado como fondo, piezas cortadas o anatomía reinterpretada.


## Autorización del plan maestro (2026-11-10)

El usuario autorizó continuar de forma autónoma con la especificación maestra completa (GDD v3.0 y `09_docs/MASTER_PLAN_INNER_ABYSS_2D.md`) en la rama `Feature_MasterPlan2D`: scripts, escenas, prefabs, Input Actions, configuración, UI, recursos y commits de incrementos estables. Consultar antes de acciones destructivas o irreversibles, de eliminar contenido importante, de cambiar decisiones narrativas o de instalar herramientas de pago. Los sistemas nuevos se inyectan en tiempo de ejecución (`GameplayDirector2D`, `Resources/Levels/*.json`, `AbyssUiRoot`); la UI y el arte de mundo actuales son provisionales generados por código.
