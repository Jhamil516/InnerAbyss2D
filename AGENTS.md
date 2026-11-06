# Inner Abyss 2D: instrucciones para Codex

## Inicio obligatorio de cada sesi?n
- Antes de planificar o editar, lee `09_docs/GDD_INNER_ABYSS_2D.md` y `09_docs/TASKS_INNER_ABYSS_2D.md`; consulta `09_docs/PROJECT_SETUP_REPORT.md` para el estado de infraestructura.
- El GDD es la fuente de verdad del dise?o y TASKS es el checklist oficial de producci?n. No contradigas sus decisiones ni cambies estados sin evidencia verificable.
- Proyecto exclusivamente 2D en Unity 6000.5.5f1. Cero y Kael son controlables por alternancia en campa?a individual; el inactivo es compa?ero IA. No reutilices mec?nicas ni arquitectura 3D anteriores.
- La entrega del 3 de diciembre de 2026 es la restricci?n principal. Prioriza el contenido m?nimo aceptado y registra riesgos o recortes en TASKS.

## Alcance y convenciones
- No introduzcas multijugador, red ni servicios relacionados sin autorizaci?n expresa.
- Implementa ?nicamente las tareas autorizadas de la fase activa. La siguiente fase prevista es Fase 1: controladores 2D de Cero y Kael con Input System y Rigidbody2D. No implementes esa fase si la solicitud activa solo cubre preparaci?n.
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
