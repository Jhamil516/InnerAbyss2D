# Informe de cierre de Fase 1 - Movimiento 2D de Cero y Kael

**Rama:** `Feature_CharacterMovement2D`, desde `Dev` y el commit de infraestructura `a1e3ddc`.
**Unity:** 6000.5.5f1, Universal 2D.
**Alcance:** locomocion compartida, prefabs temporales y escena aislada. No incluye alternancia por Tab, IA de companero, habilidades, combate ni contenido narrativo.

## Archivos de la fase

- `Assets/_InnerAbyss2D/Scripts/Characters/CharacterMotor2D.cs` y su `.meta`: locomocion Rigidbody2D compartida, entrada, suelo, dash, orientacion y parametros de Animator.
- `Assets/_InnerAbyss2D/Scripts/Characters/CharacterIdentity2D.cs` y su `.meta`: identidad Cero/Kael y punto de extension para habilidades futuras.
- `Assets/_InnerAbyss2D/Editor/CharacterMovementSceneBuilder.cs` y su `.meta`: generador idempotente de prefabs, proxies, Animator y escena de prueba.
- `Assets/_InnerAbyss2D/Prefabs/Characters/PF_Cero.prefab` y `PF_Kael.prefab`, con metas.
- `Assets/_InnerAbyss2D/Scenes/Gameplay/SC_CharacterMovement.unity`, con meta.
- `Assets/_InnerAbyss2D/Animations/CharacterMovement/AC_CharacterMovement.controller` y meta: parametros y estados sin clips definitivos.
- `Assets/_InnerAbyss2D/Art/Characters/TempMovement/`: proxies geometricos distintos y bloque para plataformas.
- `Assets/_InnerAbyss2D/Input/InnerAbyss2D.inputactions`: composite 2DVector WASD para Gameplay/Move, conservando stick de gamepad y acciones existentes.
- `ProjectSettings/EditorBuildSettings.asset`: incorpora SC_CharacterMovement despues de las escenas principales.
- `09_docs/TASKS_INNER_ABYSS_2D.md`: F1-01, F1-02 y F1-03 completadas.

## Componentes y controles

Cada prefab usa Rigidbody2D Dynamic, CapsuleCollider2D, CharacterIdentity2D, CharacterMotor2D y un hijo CharacterVisualRoot con SpriteRenderer/Animator. La logica no depende del proxy. El motor consume Gameplay/Move, Jump y Dash desde `InnerAbyss2D.inputactions`; Cero recibe entrada por defecto y Kael no. El selector temporal `Receives Input` permite elegir al personaje de prueba. Ambos tienen AbilityAnchor, sin habilidades implementadas.

Controles: A/D mover, Space saltar y Left Shift dash horizontal. Parametros editables incluyen velocidad, aceleracion, desaceleracion, gravedad, altura de salto, velocidad maxima de caida, capas/sensibilidad del suelo, velocidad/duracion/recuperacion de dash. Inicialmente Cero usa velocidad 6.5, aceleracion 52, desaceleracion 74, gravedad 3.15, salto 2.6 y dash 12.5/0.16/0.62 s; Kael usa 5.6, 38, 57, 3.55, 2.35 y 11.5/0.18/0.78 s. Son valores de prueba, no balance final.

Animator dispone de Idle, Run, Jump, Fall y Dash, con parametros Speed, VerticalSpeed, IsGrounded e IsDashing. No tiene clips definitivos; CharacterVisualRoot permite reemplazar los proxies por rigs 2D posteriormente.

## Verificaciones y resultados

- Compilacion ejecutada al cierre: `dotnet build InnerAbyss2D.slnx --no-restore -v:minimal`, correcta con 0 errores y 0 advertencias. Esto comprueba compilacion C# en el proyecto generado, no equivale a build Windows.
- El usuario confirmo prueba manual en Play Mode: movimiento, salto, prevencion de salto en el aire, dash, aterrizaje y colisiones funcionan; Console limpia. El resultado se registro a partir del reporte del usuario, no de captura automatizada de esta sesion.
- El JSON de InputActionAsset parsea; existen Gameplay Move/Jump/Dash y UI Point/Click/Navigate/Submit/Cancel. Build Settings conserva Boot, MainMenu y GameplayBase, con SC_CharacterMovement al final.
- Inspeccion estatica de YAML: los prefabs referencian el InputActionAsset persistente, scripts con GUID, Animator, sprites y componentes; la escena tiene camara ortografica MainCamera, plataformas con Collider2D y las instancias de Cero/Kael.
- `git diff --check`: reporta espacios finales en campos YAML vacios generados por Unity (por ejemplo `m_Name: ` y campos meta serializados), no errores de sintaxis. Se conservaron los archivos serializados. Git tambien aviso de conversion LF/CRLF en escenas previas y EditorBuildSettings.

## Estado y pendientes fuera de Fase 1

F1-01, F1-02 y F1-03 cumplen sus criterios y estan Completadas en TASKS. No se implementaron cambio dinamico por Tab, IA seguidora, combate, habilidades ni animaciones definitivas. La build Windows y el recorrido de campana no se probaron. PREP-01 a PREP-03 siguen en progreso independiente para completar validacion de menus/Boot; los cambios previos serializados de SC_Boot, SC_MainMenu y SC_GameplayBase no pertenecen al commit de esta fase.

Para repetir la prueba: abrir `Assets/_InnerAbyss2D/Scenes/Gameplay/SC_CharacterMovement.unity`, entrar en Play Mode, probar A/D, Space y Left Shift con Cero como unico `Receives Input`; cambiar el selector del Inspector para que Kael sea el unico receptor y repetir. La verificacion manual de cierre ya fue reportada como satisfactoria.
