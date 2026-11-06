# Informe de Fase 2 — Cambio de personajes y compañero IA

**Rama:** `Feature_CharacterSwitch2D`
**Unity:** 6000.5.5f1, Universal 2D, Cinemachine 3.1.7
**Estado:** implementación revisada y validación manual parcial confirmada por el usuario. Fase 2 sigue en progreso; no se afirma que todos sus criterios estén cerrados.

## Evidencia manual comunicada por el usuario

En Unity, el usuario comprobó que:

- Tab alterna entre Cero y Kael.
- Ambos conservan movimiento, salto y dash al ser controlados.
- La cámara sigue al personaje controlado.
- El compañero sigue al jugador y salta entre las plataformas que se probaron.
- Se corrigieron el salto aleatorio, la detección del suelo y el bloqueo del seguidor.

Esta evidencia cubre el recorrido básico de alternancia y seguimiento. No confirma que se hayan hecho diez alternancias consecutivas, que posición y velocidad se conserven exactamente durante cada cambio, que se haya probado vibración/empuje en varios arreglos, todos los obstáculos o la recuperación segura en todas sus condiciones.

## Implementación revisada

- `CharacterSwitcher2D` usa la acción persistente `Gameplay/SwitchCharacter`; alterna la propiedad de entrada, configura cuál `CompanionFollower2D` está activo, actualiza los indicadores y pasa el personaje objetivo a `CharacterCameraTarget2D`.
- `CharacterMotor2D` sigue siendo el ejecutor único de la física con `Rigidbody2D`. Expone una entrada automatizada limitada para que el seguidor solicite dirección y salto sin escribir directamente la velocidad del cuerpo. Al recibir entrada de jugador descarta las órdenes automatizadas pendientes.
- `CompanionFollower2D` usa estados locales, histéresis de seguimiento, comprobaciones filtradas por capas, detección de obstáculos/suelo/espacio superior, decisión de salto, temporizadores y recuperación segura. No se migró a Behavior Graph ni a NavMesh.
- `CharacterCameraTarget2D` suaviza el seguimiento y mantiene Z. Cinemachine 3.1.7 permanece instalado y la cámara de la escena de prueba se apunta al target intermediario.
- `PF_Cero` y `PF_Kael` llevan motor, seguidor, identidad/indicador y referencias al asset de acciones. La escena de prueba contiene el switcher, la cámara, plataformas y referencias serializadas.
- El reparador de escena conserva las capas existentes, añade Ground/Character si faltan y configura prefabs/escena de forma idempotente.

La revisión estática no encontró una referencia de script faltante en los componentes añadidos ni una segunda escritura del Rigidbody2D fuera de `CharacterMotor2D`. Los archivos de menú/Boot/GamePlayBase pendientes son cambios anteriores y se mantienen fuera del commit de Fase 2.

## Estado de tareas y criterios restantes

- **F2-01 — En progreso.** Alternancia, control de ambos y cámara confirmados. Prueba manual pendiente: realizar diez cambios Tab en una sesión mientras ambos están en movimiento/salto, confirmar ausencia de entrada duplicada y comprobar si posición/velocidad se preservan como define el criterio. Probar también `SetSwitchingAllowed(false)` y comprobar que Tab no cambie el activo.
- **F2-02 — En progreso.** Seguimiento y salto entre las plataformas indicadas por el usuario confirmados tras las últimas correcciones. Pruebas manuales pendientes: caminar en plano y observar que no haya vibración/empuje; comprobar un obstáculo bajo y otro no alcanzable; comprobar que el seguidor espera ante un borde sin destino viable; comprobar la recuperación únicamente en las condiciones seguras configuradas y revisar Console.
- **F2-03 — En progreso, integración pendiente.** El switcher expone `SetSwitchingAllowed`, pero todavía no hay propietario conectado a los estados de muerte, cinemática ni duelo final. Cuando esos sistemas existan, probar bloqueo y reactivación en los tres casos. La tarea depende de F8-01.

No se marca ninguna tarea F2 como Completada porque el criterio completo aún no tiene evidencia. Las funciones que sí se probaron quedan anotadas arriba.

## Compilación y configuración

- Unity Editor resolvió Unity Behavior 1.0.17 y sus dependencias, y el log del Editor registra compilación Tundra exitosa de `Assembly-CSharp`, `Assembly-CSharp-Editor` y los ensamblados del paquete.
- El usuario ejecutó la escena en Play Mode y comunicó los resultados enumerados arriba. No se dispone de una captura/log Console de esa sesión; por ello no se afirma que Console estuviera limpia.
- `dotnet build --no-restore` puede fallar si Unity no generó `Temp/obj/Assembly-CSharp-Editor/project.assets.json` (NETSDK1004). Ese archivo temporal es requisito del wrapper .NET y su ausencia no indica un error del juego; la compilación del Editor es la verificación C# disponible.
- `git diff --check` puede avisar sobre conversiones LF/CRLF y espacios finales del YAML serializado por Unity. No se reformatearon en masa escenas ni prefabs.

## Retest manual concreto

1. Abrir `Assets/_InnerAbyss2D/Scenes/Gameplay/SC_CharacterMovement.unity` y entrar en Play Mode.
2. Cambiar diez veces con Tab, incluyendo cambios durante movimiento y salto; comprobar que solo un personaje recibe entrada, que el marcador/cámara siguen al activo y que no hay reinicios o entradas dobles.
3. En una sección plana, mover al activo alejándolo lentamente y observar que el compañero no vibre ni lo empuje.
4. Probar las plataformas ya usadas y un obstáculo que no pueda saltarse; confirmar avance en rutas viables y espera en las inviables.
5. Si el compañero queda fuera del rango, comprobar que la recuperación ocurre solo fuera de cámara y en suelo con espacio libre.
6. Probar `SetSwitchingAllowed(false)` desde Inspector o una llamada temporal, confirmar que Tab queda bloqueado y después reactivarlo.
7. Revisar Console. Cuando existan muerte/cinemática/duelo, repetir el bloqueo con sus propietarios reales.

## Límites

El seguimiento es heurístico y local, no navegación global. Unity Behavior 1.0.17 está instalado, pero no se usa aún en el compañero. NavMeshPlus no está instalado. La evaluación y arquitectura futura se registran en `AI_TOOLS_SETUP_REPORT.md`.
