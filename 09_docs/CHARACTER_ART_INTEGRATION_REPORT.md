# Informe — Integración de arte y animación de personajes

**Rama:** `Feature_CharacterArt2D`, creada desde `9540720` (`Feature_CharacterSwitch2D`).  
**Unity:** 6000.5.5f1.  
**Estado:** preparación verificada manualmente con los proxies temporales en Play Mode. No hay sprites definitivos ni rigs esqueléticos; F3-01 sigue En progreso hasta comprobar proporciones de los rigs reales y su relación con los colisionadores.

## Cambios preparados

- En `PF_Cero` y `PF_Kael` se renombró el objeto hijo `CharacterVisualRoot` a `VisualRoot`, reutilizando el mismo objeto, `Transform`, SpriteRenderer, Animator y `fileID`. Se preservó el proxy temporal y el controller `AC_CharacterMovement`.
- No se modificaron los componentes ni los valores físicos de la raíz: `CharacterMotor2D`, `CharacterIdentity2D`, `CompanionFollower2D`, `CharacterActiveIndicator`, `Rigidbody2D` y `CapsuleCollider2D` permanecen asignados. No se alteraron Input System, cámara, switcher, capas, velocidades, collider o masa.
- `CharacterMotor2D.CacheVisuals` ahora busca primero `VisualRoot` y mantiene compatibilidad con prefabs antiguos que aún tengan `CharacterVisualRoot`. El constructor de escena de movimiento crea objetos nuevos con el nombre `VisualRoot`.
- Se preparó `Art/Characters/Cero` y `Art/Characters/Kael` con `Sprites/Source`, `Sprites/Exports`, `Rigs` y `Materials`; y `Animations/Characters/Cero` y `Kael` con `Clips` y `Controllers`. Los README explican el contenido esperado. Se añadieron `.meta` de carpetas y documentación para Unity.
- No se agregaron imágenes, rigging falso, clips vacíos ni controladores de animación nuevos.

## Animator y movimiento

Los dos prefabs siguen usando `AC_CharacterMovement.controller`. Ya contiene los estados `Idle`, `Run`, `Jump`, `Fall` y `Dash`, con transiciones configuradas y sin `Motion` asociado. Eso es intencional: ningún sprite/clip final está disponible.

`CharacterMotor2D.Update()` llama `UpdateAnimator()` y actualiza en cada frame `Speed` y `VerticalSpeed` como floats, y `IsGrounded` e `IsDashing` como bools. Los nombres y tipos coinciden con los cuatro parámetros del controller. La lógica del motor también expone enum `Idle`, `Run`, `Jump`, `Fall`, `Dash`. El Animator puede cambiar de estado según la física real, pero aún no muestra animación porque los estados tienen motion nulo. El giro horizontal se hace volteando el `VisualRoot`; habrá que probar armas y rasgos asimétricos con esa inversión.

## Paquetes instalados

- `com.unity.2d.animation` **15.1.0** está en `manifest.json` y `packages-lock.json`; el registro de Unity lista esa línea compatible con Unity 6000.5.
- `com.unity.2d.psdimporter` **14.0.3** está en ambos archivos y corresponde a la línea 6000.5.
- No se cambiaron dependencias. PSD Importer puede importar fuentes Photoshop PSD/PSB preparadas para personajes de varios sprites; Sprite Skin de 2D Animation deforma el sprite según huesos y pesos.

Referencias oficiales: [manual 2D PSD Importer](https://docs.unity3d.com/Packages/com.unity.2d.psdimporter@latest/manual/index.html), [manual 2D Animation](https://docs.unity3d.com/Packages/com.unity.2d.animation@latest/manual/index.html), [componente Sprite Skin](https://docs.unity3d.com/Packages/com.unity.2d.animation@latest/manual/SpriteSkin.html).

## Especificación provisional para los archivos de arte

Acordar con arte antes de cerrar los assets definitivos; cualquier ajuste de tamaño en esta fase debe afectar al `VisualRoot`, nunca a la raíz física:

- Usar **100 píxeles por unidad** como referencia inicial compartida para importación.
- El collider actual mide **0.72 × 1.4 unidades**. Mantener el volumen y el punto de apoyo; el contorno visible debe encajar con él sin deformarse durante locomoción. No se redimensionó la física.
- Usar un lienzo consistente entre todas las capas/poses del personaje, transparencia y registro fijo; no recortar cada miembro a su propio lienzo. El pivote/origen de personaje será centrado en los pies; definir articulaciones como pivotes de huesos dentro del mismo espacio.
- PSD/PSB por capas para el rig. Separar como mínimo cabeza/rostro, torso/cadera, brazo superior e inferior por lado, manos, muslos, piernas/pies, espada y adornos que deban deformarse/moverse aparte. Extender pintura bajo las juntas para que no aparezcan huecos al rotar. PNG transparente se admite para exportaciones o elementos separados, pero no puede sustituir las partes necesarias para un rig esquelético.
- Convención de capas/partes: `Cero_Head`, `Cero_Torso`, `Cero_ArmUpper_L`, `Cero_ArmLower_L`, `Cero_ArmUpper_R`, `Cero_ArmLower_R`, `Cero_Thigh_L`, `Cero_Leg_L`, `Cero_Sword`; sustituir prefijo por `Kael_` para Kael. Convención de assets: `Cero_Idle.anim`, `Cero_Run.anim`, `Cero_Jump.anim`, `Cero_Fall.anim`, `Cero_Dash.anim`, `AC_Cero.controller`; análogo para Kael.
- Preparar variantes o confirmar que pueden reflejarse horizontalmente los detalles asimétricos (espada, marcas, rostro). Mantener la identidad legible incluso en monocromo y sin depender solo del color.

Los 100 PPU y el collider descritos son una base provisional derivada de la escala actual del prototipo. Deben revisarse con una instancia del arte en `SC_CharacterMovement` antes de bloquear tamaños finales. Los `VisualRoot` conservan por ahora sus escalas actuales.

## Flujo seguro de integración: primero Cero, luego Kael

1. Obtener el PSD/PSB final de **Cero** con capas nombradas, canvas común, fondo transparente, vista lateral y proporción acordada. Guardar fuente en `Art/Characters/Cero/Sprites/Source`.
2. Importar con PSD Importer; comprobar modo de varias capas como sprites, PPU 100, alpha/transparencia, pivote y que las capas coincidan. Usar `Sprites/Exports` solo para PNG exportados.
3. En Sprite Editor/Skinning Editor, dibujar geometría, crear jerarquía de huesos en articulaciones y asignar pesos. Probar deformaciones en rangos extremos y cerrar huecos. Añadir Sprite Skin a un hijo visual bajo `VisualRoot`; mantener Rigidbody2D/Collider2D en la raíz física.
4. Crear `Cero_Idle` y `Cero_Run` primero para comprobar silueta y loop; luego Jump, Fall y Dash. Conectar los clips a los estados existentes del Animator sin renombrar parámetros. Verificar entradas/salidas de cada estado, volteo de dirección, sorting, shader y límites de cámara.
5. Abrir `SC_CharacterMovement`, probar Cero al moverse, saltar, caer y hacer dash. Confirmar que animar huesos no cambia transform, posición, tamaño ni colisión física; alternar a Kael y revisar que el proxy de Kael siga funcionando.
6. Solo cuando Cero pase esa prueba, repetir el flujo para Kael en `Art/Characters/Kael` y `Animations/Characters/Kael`. Probar ambos personajes y varias alternancias; luego planear el reemplazo visual del proxy en una tarea aparte. No eliminar proxies durante esta preparación.

## Verificaciones realizadas y resultados manuales

El usuario confirmó que realizó estas comprobaciones en Unity y reportó:

- `PF_Cero` y `PF_Kael` muestran el objeto `VisualRoot`.
- No aparecen Missing Scripts.
- Ambos personajes aparecen correctamente con sus proxies temporales.
- Caminar, saltar y dash funcionan.
- Tab cambia el personaje controlado.
- El compañero sigue al personaje activo.
- La cámara sigue correctamente.
- Unity Console no muestra errores nuevos.

La compilación Tundra del Editor tras los cambios quedó registrada como exitosa (8.51 s, 9 items updated). Los paquetes `com.unity.2d.animation` 15.1.0 y `com.unity.2d.psdimporter` 14.0.3 constan en manifest/lock.

Estas pruebas validan la estructura `VisualRoot`, la preservación de referencias y el gameplay con los proxies actuales. No verifican todavía huesos, pesos, Sprite Skin, proporciones del arte final ni deformación del rig porque aún no se han recibido imágenes por partes. Por ese criterio, F3-01 permanece **En progreso**. F3-02 y F3-03 continúan **Pendientes**; no hay clips ni animaciones implementadas.

Prueba pendiente para completar F3-01: importar el arte de Cero como PSD/PSB por capas, crear huesos/pesos/Sprite Skin, ajustar solo la escala visual para encajar el collider sin cambiar la raíz física, verificar deformación y tamaño en `SC_CharacterMovement`; luego repetir para Kael. Revisar la escena y Console después de cada integración.

## Prueba visual inicial de Kael

### Recursos revisados y extracci?n

Se revisaron `Art/Characters/Kael/Source/Kael_Turnaround.png` y `Kael_Parts_Reference.png`. La vista lateral derecha del turnaround conserva la identidad blanca y carmes?, las crestas rojas y las largas extensiones org?nicas posteriores. Sin embargo, el fondo marfil y la sombra se mezclan con las zonas blancas del personaje; el recorte determinista de prueba retuvo partes del panel. No se presenta ese recorte como sprite limpio.

Para facilitar una comprobaci?n visual reversible se gener?, usando la vista derecha como referencia, `Art/Characters/Kael/Sprites/Exports/Kael_SideProfile_Test.png`. Es un mockup derivado, no una extracci?n de p?xeles fiel ni arte final: mantiene los rasgos identificadores y tiene canal alfa real (PNG RGBA, 887 ? 1774, alfa de 0 a 255), pero puede reinterpretar detalles del dibujo. No usarlo para rig, animaci?n, promoci?n ni como sustituto del arte aprobado. La transparencia y silueta se revisaron visualmente; el original y la hoja de piezas permanecen intactos.

Correcci?n manual necesaria para obtener el sprite definitivo: aislar desde el archivo fuente en capas o redibujar/limpiar la vista lateral a resoluci?n de producci?n; recuperar el contorno de las ?reas blancas, borrar sombra y fondo sin halos, conservar crestas y extensiones completas y revisar a tama?o de juego. Guardar el m?ster por capas (PSD/PSB) y sus exportaciones PNG transparentes separadas.

### Prefab y colocaci?n

`PF_Kael` ahora tiene el hijo `Kael_SideProfile_Test` bajo `VisualRoot`, con SpriteRenderer propio. El pivote est? centrado entre los pies (custom pivot X 0.5, Y 0), PPU de prueba 1450 y offset local Y -0.626087 para compensar la escala vertical 1.15 de `VisualRoot` y alinear los pies con el origen f?sico. Con la escala actual de `VisualRoot` (0.9, 1.15, 1), la altura importada resulta aproximadamente 1.41 unidades. El SpriteRenderer del proxy geom?trico anterior queda desactivado, no eliminado, para poder volver a activarlo en el Inspector. El nuevo renderer es hijo de `VisualRoot`, por lo que el volteo horizontal visual del motor se hereda sin cambiar la ra?z f?sica.

No se modificaron Rigidbody2D, CapsuleCollider2D (0.72 ? 1.4), CharacterMotor2D, velocidades, capas ni seguimiento. La proporci?n visual se estim? por dimensiones importadas y serializaci?n; queda pendiente verla en Unity frente al collider y corregir ?nicamente el Transform del hijo si hace falta. El `Editor.log` registra `Tundra build success` (2.46 s, 1 item actualizado) y compilaci?n de scripts (3.52 s). No pude confirmar mediante la interfaz de Unity que el PNG reci?n copiado haya terminado su importaci?n, ni ejecutar Play Mode despu?s de esta edici?n; esas dos verificaciones siguen pendientes. `dotnet build InnerAbyss2D.slnx --no-restore` falla antes de compilar el juego porque falta `Microsoft.Unity.Analyzers.dll` en la ruta de Visual Studio Tools for Unity indicada por CSC; es una dependencia del entorno local, no un error C# reportado por Unity.

### Piezas requeridas para el rig lateral

La hoja `Kael_Parts_Reference.png` sirve como gu?a de formas y variantes, pero es un ?nico montaje rasterizado con fondo oscuro, r?tulos, contornos compartidos y solapes; sus recortes autom?ticos no son piezas transparentes seguras. La referencia incluye cabezas de frente y perfil, cuello, torso, pelvis, placas de hombro, brazos superiores, antebrazos, manos, muslos, espinillas, pies, capas/cowl delanteros y posteriores, tiras posteriores, cintur?n/detalles y acentos faciales. No contiene una espada utilizable. Las extensiones largas se aprecian completas en la vista lateral, pero no vienen separadas en capas de rig.

Para producci?n se necesitan PNG transparentes independientes (o capas equivalentes dentro del PSD/PSB fuente), con lienzo y registro com?n, pintura que sobrepase las juntas y nombres estables:

1. `Kael_BackExtensions_Rear.png` y `Kael_BackExtensions_Front.png` (separar adem?s tiras que deban balancearse por separado).
2. `Kael_Leg_Back_Thigh.png`, `Kael_Leg_Back_Shin.png`, `Kael_Leg_Back_Foot.png`.
3. `Kael_Pelvis.png`, `Kael_Torso.png`, `Kael_Neck.png`, `Kael_Head_Profile.png`, `Kael_HeadCrests.png`.
4. `Kael_Shoulder_Back.png`, `Kael_ArmUpper_Back.png`, `Kael_Forearm_Back.png`, `Kael_Hand_Back.png`.
5. `Kael_Leg_Front_Thigh.png`, `Kael_Leg_Front_Shin.png`, `Kael_Leg_Front_Foot.png`.
6. `Kael_Shoulder_Front.png`, `Kael_ArmUpper_Front.png`, `Kael_Forearm_Front.png`, `Kael_Hand_Front.png`.
7. `Kael_Cowl_Front.png`, `Kael_Belt_Straps.png`, `Kael_FaceAccents.png` y `Kael_Sword.png`.

Estos nombres describen el paquete m?nimo inicial y pueden subdividirse durante el rig si una pieza cruza articulaciones. El arte debe aclarar qu? extensiones son anatom?a y cu?les son cowl/capa, entregar vistas lateral izquierda/derecha coherentes, y resolver qu? detalles asim?tricos se reflejan. Cada parte debe limpiarse o volver a dibujarse; no recortar directamente la hoja a oscuras y dar esos cortes por terminados.

### Orden de animaci?n previsto

Reutilizar `AC_CharacterMovement` y sus par?metros existentes. Cuando existan piezas aptas: **Idle ? Run ? Jump ? Fall ? Dash ? Attack 1**. No se crearon clips ni Sprite Skin; los estados actuales no tienen movimiento visible. `Attack 1` requiere que la acci?n de ataque est? implementada en su fase correspondiente.

### Comprobaciones para el usuario

1. Deja que Unity importe `Kael_SideProfile_Test.png` y abre `PF_Kael`.
2. En `VisualRoot`, comprueba que el proxy geom?trico permanece asignado y desactivado. Desactiva `Kael_SideProfile_Test` para restaurar el proxy; vuelve a activarlo para ver la prueba.
3. Abre `SC_CharacterMovement` y revisa el encaje con el suelo y el CapsuleCollider2D. En Play Mode alterna con Tab a Kael, camina en ambas direcciones y prueba salto/dash mientras observas la silueta y la c?mara.
4. Confirma que el sprite se refleja correctamente, que los pies permanecen sobre las plataformas, que no aparece fondo/sombra y que el collider, el movimiento y Console no cambian. Si requiere ajuste, modifica solo posici?n/escala del hijo visual y comunica el resultado.

Hasta recibir y comprobar piezas de rig aptas para **ambos** personajes, F3-01 permanece **En progreso**; F3-02 y F3-03 permanecen **Pendientes**. Este incremento es una prueba visual inicial ?nicamente para Kael.


## Ajuste de encuadre y escala para prueba en Unity

Este ajuste deja una propuesta lista para la siguiente revisi?n manual; todav?a no hay resultado de Play Mode con estos valores.

### C?mara

En `SC_CharacterMovement` la `CinemachineCamera` `CM Character Follow Camera` ten?a `Lens.OrthographicSize = 7.5`; la c?mara base tambi?n ten?a tama?o ortogr?fico 7.5. Ambos se ajustaron a **4.5** para mantener consistente el encuadre editado y el objetivo que aplica Cinemachine en Play Mode. A 16:9, el encuadre pasa de unos 15 a 9 unidades verticales y de 26.7 a 16 horizontales. Esto hace a los personajes aproximadamente 1.67 veces m?s grandes en pantalla, pero recorta cu?nto escenario horizontal cabe a la vez; confirmar que a?n se ven los siguientes saltos y plataformas en `SC_CharacterMovement`.

El valor 4.5 es una primera prueba, no un ajuste final. Para modificarlo manualmente, abre la escena, selecciona `CM Character Follow Camera` y cambia **Lens > Orthographic Size**. Para que el valor base de `Main Camera - Static Movement Test` tambi?n coincida en la vista sin Cinemachine, modifica su propiedad **Camera > Projection > Size** al mismo n?mero. `CharacterCameraTarget2D.smoothTime` sigue en 0.28 s, `CinemachinePositionComposer.Damping` en X 0.65 / Y 0.55, y el blend del Brain en 2 s; esos valores de seguimiento no se alteraron. El `CharacterSwitcher2D` mantiene su referencia al mismo `cameraTarget`.

### Tama?o y alineaci?n de los personajes

- **Cero:** el proxy ocupa una regi?n alfa de 58 px de alto dentro de un sprite de 64 PPU; a la escala vertical anterior de `VisualRoot` 1.15 med?a visualmente unos 1.04 u. Su `VisualRoot` solo cambi? en Y de **1.15 a 1.38** (X 0.9, Z 1). La altura visible estimada queda en 1.25 u. Como es un diamante geom?trico, se conserva el centro vertical del proxy; la c?psula y el origen f?sico no cambian.
- **Kael:** PNG 887 ? 1774 px, PPU **1450**, pivote custom centrado en pies (0.5, 0). El alfa visible ocupa el rect?ngulo `(27, 25)?(866, 1762)`: m?rgenes aproximados izquierda 27 px, derecha 20 px, abajo 11 px y arriba 11 px, sin grandes bandas vac?as. La silueta visible mide aproximadamente 1.38 u despu?s de la escala Y 1.15 existente de `VisualRoot`, unas 1.41 u si se mide el rect?ngulo completo del sprite. Se mantiene el PPU 1450 porque da esa escala de mundo al arte temporal de alta resoluci?n; no se reescal? la textura ni se alter? el pivote.
- El hijo `Kael_SideProfile_Test` conserva offset local Y -0.626087, que compensa la escala 1.15 de `VisualRoot` para mantener los pies alineados con el origen f?sico. Su escala permanece (1, 1, 1). Su `VisualRoot` no cambi?. Con estas medidas Kael queda cerca de **10% m?s alto que Cero**, seg?n los p?xeles con alfa de los proxies/importaci?n actual.

No se modificaron `Rigidbody2D`, `CapsuleCollider2D`, `CharacterMotor2D`, velocidades, salto, dash, switcher ni follower. El volteo sigue usando la escala horizontal de `VisualRoot`; la c?mara contin?a recibiendo el target a trav?s del switcher y conserva sus valores de suavizado.

### Verificaci?n pendiente

La inspecci?n de escena y prefabs confirm? los valores serializados y que el cambio de Cero afecta solo `VisualRoot`. `git diff --check` no encontr? errores de whitespace. No se cambi? c?digo C#; el `Editor.log` disponible registra una compilaci?n Tundra previa exitosa, pero no se dispar? una compilaci?n nueva despu?s de estos cambios serializados. No se ejecut? Play Mode en esta sesi?n, por lo que no afirmo a?n que el nuevo zoom conserve la visibilidad pr?ctica de las plataformas ni la suavidad al alternar.

Prueba manual: abre `SC_CharacterMovement`; observa ambos protagonistas con el tama?o 4.5; alterna varias veces con Tab y verifica que la c?mara interpole sin saltos; mueve/salta/dashea entre plataformas y revisa cu?nto escenario queda visible. Comprueba que Kael se perciba algo m?s alto que Cero, que sus pies sigan apoy?ndose, y que Console no muestre errores nuevos. Si falta espacio de plataformas, aumenta el Orthographic Size en pasos peque?os (por ejemplo 5.0); si los personajes siguen peque?os, reduce gradualmente desde 4.5. Al comunicar el resultado se decidir? si se confirma o se afina el valor. No se crearon clips ni animaciones.


## Diagn?stico de nitidez y escala de Kael

### Causa del pixelado

El PNG fuente conserva **887 ? 1774 px** en RGBA. Su alfa tiene 256 niveles y una silueta suavizada visible entre `(27, 25)` y `(866, 1762)`, con m?rgenes peque?os: 27 px a la izquierda, 20 a la derecha, 25 arriba y 11 abajo. Al verlo al tama?o nativo, el dibujo tiene bordes antialias y detalle suficiente para el tama?o que ocupa en Game View; el canal alfa es real y no quedan franjas grandes de fondo. No hace falta regenerar la imagen ni a?adir un filtro de nitidez. Sigue siendo un mockup temporal derivado, no arte definitivo.

La causa principal estaba en el importador de Unity: aunque la resoluci?n del archivo es 887 ? 1774, `DefaultTexturePlatform` limitaba **Max Size a 64 px**, de modo que Unity reduc?a la textura a unos **32 ? 64 px** antes de mostrarla ampliada. Adem?s, la compresi?n estaba activada. La plataforma Standalone declaraba 2048, pero `overridden` estaba apagado, por lo que no era una garant?a de resoluci?n efectiva. El rect del sprite tambi?n estaba mal serializado en `(5, 2)` con tama?o `887 ? 1774`, excediendo el lienzo. No se detect? Pixel Perfect Camera en la escena ni en los prefabs inspeccionados.

### Importaci?n anterior y nueva

| Ajuste | Anterior | Nuevo |
|---|---:|---:|
| Resoluci?n fuente | 887 ? 1774 px | 887 ? 1774 px |
| Resoluci?n efectiva Max Size (Default) | 64 px m?x. (~32 ? 64) | 2048 px m?x. (conserva 887 ? 1774) |
| Standalone override | 2048 declarado, override desactivado | 2048, override activado |
| Compresi?n | Normal (`textureCompression: 1`) | None (`textureCompression: 0`) |
| Filter Mode | Bilinear | Bilinear, sin cambio |
| Generate Mip Maps | Desactivado | Desactivado, sin cambio |
| Texture Type | Sprite (2D and UI) | Sprite (2D and UI), sin cambio |
| Pixels Per Unit | 1450 | 1450, sin cambio |
| Pivot | Custom, X 0.5 / Y 0 (pies) | Custom, X 0.5 / Y 0, sin cambio |
| Rect del sprite | x 5, y 2; se sal?a del lienzo | x 0, y 0; 887 ? 1774 |
| Mesh del sprite | Tight | Full Rect, para conservar el contorno completo |

Unity registr? la importaci?n del asset tras el cambio de `.meta`. No hay un cambio de PPU: la altura visible de Kael resulta de 1738 px / 1450 PPU, multiplicada por la escala Y del `VisualRoot`.

### Tama?o visual y pies

Manteniendo la c?mara en **Orthographic Size 4.5**, ambos `VisualRoot` aumentaron 6% en X e Y, conservando la proporci?n que ya ten?an:

| Personaje | Escala anterior de `VisualRoot` | Escala nueva | Cambio adicional |
|---|---|---|---|
| Cero | (0.9, 1.38, 1) | (0.954, 1.4628, 1) | +6% uniforme |
| Kael | (0.9, 1.15, 1) | (0.954, 1.219, 1) | +6% uniforme |

La altura visible estimada pasa de ~1.25 a ~1.33 u para Cero y de ~1.38 a ~1.46 u para Kael; la diferencia sigue cerca de **10%**. El SpriteRenderer de Kael conserva PPU 1450, pivote a los pies y escala local (1, 1, 1). Se recalcul? el offset Y del hijo visual de -0.626087 a **-0.590648** para compensar la nueva escala vertical del padre y mantener los pies en el suelo. No se cambiaron Rigidbody2D, CapsuleCollider2D ni sus dimensiones.

### Verificaci?n y prueba pendiente

La escena serializada mantiene Orthographic Size 4.5 en la CinemachineCamera y en la c?mara base. No hay Pixel Perfect Camera configurada en estos objetos. La reimportaci?n del PNG aparece en `Logs/Editor.log`; los cambios de este turno son ajustes de assets/serializaci?n, no C#.

No pude inspeccionar una captura actual de Game View despu?s de la reimportaci?n. Por tanto, a?n falta comprobar visualmente la nitidez final, los bordes, el encuadre, el volteo, las extensiones sin recorte, la alineaci?n de pies y el seguimiento al alternar. La resoluci?n y escala actuales del panel Game deben revisarse all?: usar una proporci?n fija 16:9 (por ejemplo 1920 ? 1080) para comparar y evitar una escala de preview muy reducida; el PNG debe verse suavizado, no pixelado. Mantener Game Scale ajustado de modo que la vista sea legible durante la inspecci?n.

Pasos: abre `SC_CharacterMovement`; deja que Unity termine de importar; en el Inspector de `Kael_SideProfile_Test.png` confirma Sprite (2D and UI), Bilinear, Compression None, Max Size 2048, mipmaps apagados y PPU 1450. En Game View selecciona 1920 ? 1080 o 16:9 y observa el detalle; alterna con Tab, gira a ambos lados y recorre las plataformas. Confirma que nada se recorta, que los pies coinciden con el suelo, que Kael sea ligeramente m?s alto que Cero y que la c?mara siga suavemente. Si el encuadre oculta plataformas, conserva 4.5 inicialmente y comunica qu? tramo queda fuera antes de cambiarlo.


## Diagnostico de nitidez y escala de Kael

### Causa del pixelado

El PNG fuente conserva 887 x 1774 px en RGBA. Su alfa tiene 256 niveles y la silueta visible ocupa (27, 25)-(866, 1762), con margenes pequenos: 27 px izquierda, 20 derecha, 25 arriba y 11 abajo. Revisado al tamano nativo, el dibujo tiene antialias y detalle suficiente para su tamano en Game View; el alfa es real y no hay franjas grandes de fondo. No hace falta regenerar la imagen ni anadir un filtro de nitidez. Sigue siendo un mockup temporal derivado, no arte definitivo.

La causa principal estaba en la importacion: aunque el archivo mide 887 x 1774, DefaultTexturePlatform limitaba Max Size a 64 px, por lo que Unity lo reducia a unos 32 x 64 px antes de ampliarlo para mostrarlo. La compresion tambien estaba activada. Standalone declaraba 2048, pero el override estaba apagado. El rect del sprite empezaba en (5, 2) y declaraba 887 x 1774, excediendo el lienzo. No se encontro Pixel Perfect Camera en la escena ni en los prefabs inspeccionados.

### Importacion anterior y nueva

| Ajuste | Anterior | Nuevo |
|---|---:|---:|
| Resolucion del PNG | 887 x 1774 px | 887 x 1774 px |
| Max Size Default | 64 px (~32 x 64 efectivos) | 2048 px (conserva 887 x 1774) |
| Override Standalone | 2048 declarado, override apagado | 2048, override encendido |
| Compresion | Normal (textureCompression: 1) | None (textureCompression: 0) |
| Filter Mode | Bilinear | Bilinear, sin cambio |
| Generate Mip Maps | Desactivado | Desactivado, sin cambio |
| Texture Type | Sprite (2D and UI) | Sprite (2D and UI), sin cambio |
| Pixels Per Unit | 1450 | 1450, sin cambio |
| Pivot | Custom, X 0.5 / Y 0, pies | Custom, X 0.5 / Y 0, sin cambio |
| Rect del sprite | x 5, y 2; excedia el lienzo | x 0, y 0; 887 x 1774 |
| Mesh del sprite | Tight | Full Rect, conserva el contorno completo |

No se cambio PPU. Unity registro la importacion del PNG despues de actualizar el meta. La fuente de mayor resolucion disponible es el turnaround completo, pero no ofrece un recorte lateral limpio sin fondo; el PNG temporal actual tiene resolucion suficiente para el tamano previsto en pantalla.

### Escala visual

La camara conserva Orthographic Size 4.5. Ambos VisualRoot aumentaron 6% uniformemente en X e Y, manteniendo la proporcion previa de cada representacion:

| Personaje | Escala anterior | Escala nueva | Cambio |
|---|---|---|---|
| Cero | (0.9, 1.38, 1) | (0.954, 1.4628, 1) | +6% uniforme |
| Kael | (0.9, 1.15, 1) | (0.954, 1.219, 1) | +6% uniforme |

La altura visible estimada es ahora ~1.33 u para Cero y ~1.46 u para Kael; Kael queda aproximadamente 10% mas alto. El PPU y pivote del sprite no cambiaron. El hijo visual de Kael mantiene escala local (1, 1, 1); el offset Y paso de -0.626087 a -0.590648 para compensar la nueva escala vertical del padre y mantener los pies alineados. Rigidbody2D, CapsuleCollider2D y sus dimensiones no se modificaron.

### Verificaciones y prueba pendiente

Se confirmaron los ajustes serializados: Sprite (2D and UI), Bilinear, compresion None, mipmaps apagados, Max Size 2048 en Default y Standalone, PPU 1450, pivote a los pies y rect completo. El Editor.log registra la importacion del PNG. No se cambio codigo C#; no se ejecuto una compilacion nueva despues de estos cambios de assets. La escala y los bloques de fisica se revisaron estaticamente. No se ha visto Game View despues de la reimportacion.

Falta comprobar en Unity nitidez renderizada, bordes, encuadre, volteo, extensiones sin recorte, apoyo de los pies y suavidad de camara al alternar. La resolucion/escala actual del panel Game no se pudo leer en esta sesion; seleccionar 1920 x 1080 o 16:9 para comparar y ampliar Game Scale para inspeccionar. A 16:9 con Orthographic Size 4.5, la vista cubre cerca de 9 unidades verticales y 16 horizontales.

Pasos: abre SC_CharacterMovement y espera a que termine el import; selecciona Kael_SideProfile_Test.png y comprueba Texture Type, Filter Mode, Compression, Max Size, mipmaps y PPU con los valores anteriores. Fija Game View a 1920 x 1080 o 16:9. Entra en Play Mode, alterna con Tab, mira ambos lados de Kael y recorre las plataformas. Comprueba que las extensiones no se corten, que los pies sigan apoyados y que la camara siga con suavidad. Si el render continua borroso despues de confirmar la importacion, la limitacion restante estara en los detalles del PNG temporal y hara falta producir/exportar arte limpio de mayor calidad desde una fuente adecuada; no aplicar sharpening ni upscaling como restauracion.


## Correccion del error de importacion del prefab de Kael

Unity informo `Transform child has another parent` al importar `PF_Kael.prefab`. El hijo `Kael_SideProfile_Test` estaba listado bajo `AbilityAnchor.m_Children`, mientras que su propio Transform apuntaba a `VisualRoot`. Se retiro esa referencia de `AbilityAnchor` y se dejo al hijo listado una sola vez bajo `VisualRoot`, consistente con su `m_Father`. Un registro posterior de `Editor.log` muestra la importacion de `PF_Kael` sin ese error. Rigidbody2D, CapsuleCollider2D y mecanicas no cambiaron. La sustitucion por `Kael_Side_HighRes` requiere una nueva importacion/manual check.


## Integracion del nuevo sprite lateral de Kael en alta resolucion

### Origen y validacion del PNG

El archivo solicitado se encontro originalmente en `Art/Characters/Cero/Sprites/Source/Kael_Side_HighRes.png`. Como es un recurso de Kael, se copio sin modificar a la ruta correcta `Art/Characters/Kael/Sprites/Source/Kael_Side_HighRes.png`; la copia original bajo Cero se conserva intacta.

La imagen mide **1086 x 1448 px** (1.57 MP), modo RGBA, con 256 niveles de alfa y transparencia real. A umbral alfa 128, la silueta ocupa x=205..733 e y=17..1419 (aprox. 529 x 1403 px), con margen suficiente para no cortar cabeza, extensiones ni pies. Hay unos pocos pixeles con alfa 1 en el borde izquierdo/inferior; son casi transparentes. Se compuso temporalmente sobre fondo oscuro y claro: no se aprecia halo blanco ni resto de fondo opaco alrededor de la silueta. La imagen fuente se inspecciono a resolucion nativa; no se aplico reescalado artificial ni sharpening. Su conteo total de pixeles es parecido al mockup previo, pero el import anterior del mockup lo reducia a 32 x 64 px; este nuevo asset conserva sus 1086 x 1448 px al importarse.

La composicion es una ilustracion lateral de cuerpo completo con detalles carmesi; se puede integrar como sprite de prueba. No equivale a arte por capas ni a un rig final. La aprobacion de estilo y el chequeo visual en Game View siguen siendo del usuario.

### Importacion

Se preparo `Kael_Side_HighRes.png.meta` con:

- Texture Type: Sprite (2D and UI); Sprite Mode: Single.
- Filter Mode: Bilinear; Compression: None.
- Max Size: 2048 en Default y Standalone; override Standalone activado.
- Generate Mip Maps apagado; Alpha Is Transparency activado.
- Rect completo de 1086 x 1448, Mesh Type Full Rect.
- PPU **1173**, pivote custom X=0.5, Y=0.019337.

El PPU se derivo de la silueta alfa visible: 1403 px / 1173 PPU x escala Y de `VisualRoot` 1.219 = **1.458 unidades**, cerca del objetivo de 1.46 u y 10% por encima de la altura visible estimada de Cero (1.325 u). El pivote Y corresponde a los 28 px transparentes debajo del limite alfa opaco; junto al offset local del hijo mantiene el apoyo de los pies.

### Prefab y respaldo

El `SpriteRenderer` del hijo `VisualRoot/Kael_Side_HighRes` referencia el sprite nuevo. Conserva escala local uniforme (1,1,1), el `VisualRoot` permanece en (0.954,1.219,1) y el offset del hijo permanece en Y=-0.590648. Cero conserva su escala visual previa (0.954,1.4628,1), por lo que Kael queda aproximadamente 10% mas alto. El SpriteRenderer anterior se conserva como archivo `Art/Characters/Kael/Sprites/Exports/Kael_SideProfile_Test.png` y su `.meta`; para restaurarlo, asignalo al SpriteRenderer del hijo visual o reactiva el proxy geometrico de `VisualRoot`.

No se modificaron Rigidbody2D, CapsuleCollider2D, CharacterMotor2D, CharacterSwitcher2D, CompanionFollower2D, Input System, escenas de menu ni camara. Orthographic Size permanece en 4.5. No se crearon animaciones.

### Verificacion y pasos de prueba

La inspeccion estatica confirma GUID del nuevo sprite conectado al SpriteRenderer, configuracion de importacion, pivote, escala uniforme local y jerarquia del hijo bajo `VisualRoot`. El error de jerarquia previo quedo corregido y Unity registro una importacion exitosa del prefab antes de esta sustitucion. Aun no hay registro de que Unity haya reimportado la copia nueva ni una prueba de Play Mode con este sprite. No se cambio C#; no se ejecuto compilacion nueva.

1. En Project, selecciona `Kael_Side_HighRes.png`; espera importacion o usa **Reimport**. Comprueba RGBA y los valores de Texture Type, Single, Bilinear, Compression None, Max Size 2048, mipmaps apagados, PPU 1173 y pivote.
2. Reimporta `PF_Kael` si Unity no lo actualiza automaticamente. En Console limpia entradas historicas y confirma que no aparece un error nuevo de prefab.
3. Abre `SC_CharacterMovement` y entra en Play Mode. Alterna con Tab para controlar Kael; prueba caminar a izquierda/derecha, salto y dash. Luego cambia a Cero y confirma que Kael lo siga como companero.
4. Comprueba nitidez en Game View, bordes sobre el fondo oscuro, ausencia de halos/fondo, extensiones y cabeza completas, pies en suelo y camara suave. Confirma que Kael se vea aproximadamente 10% mas alto que Cero y que ambos mantengan colision y gameplay.

El render final de Unity y los controles requieren confirmacion manual. Hasta entonces, el asset esta integrado para prueba, no declarado listo para produccion. No se hizo commit ni push.


## Reversion del sprite activo de Kael

El usuario probo `Kael_Side_HighRes` y pidio volver al aspecto anterior porque esta version se ve peor. `PF_Kael` vuelve a usar `Kael_SideProfile_Test.png` en `VisualRoot`; se conserva el archivo de alta resolucion bajo `Art/Characters/Kael/Sprites/Source` y tambien la copia que estaba en `Art/Characters/Cero/Sprites/Source`. No se eliminaron recursos. Se mantienen Orthographic Size 4.5, las escalas visuales previas, el ajuste de jerarquia ya corregido y todos los componentes fisicos/mecanicos. No se hizo commit ni push.


## Integraci?n visual de Cero y preparaci?n de animaciones provisionales

### Recursos existentes y decisi?n de extracci?n

`Cero_Turnaround.png` mide 1448 ? 1086 px y es RGBA, pero todo su canal alfa es opaco (255); incluye fondo marfil, r?tulos y sombras. `Cero_Parts_Reference.png` s? contiene alfa, pero no es una hoja de sprites limpia: hay halos/contaminaci?n verde alrededor de varias piezas y r?tulos en la misma composici?n. Ninguno de estos dos recursos puede usarse directamente como sprite o rig.

Se aisl? la vista lateral derecha del turnaround mediante segmentaci?n del fondo de papel conectado al borde de la imagen y se retir? el suelo/sombra. El resultado `Art/Characters/Cero/Sprites/Exports/Cero_SideProfile_Test.png` mide 233 ? 697 px, tiene alfa real con borde suavizado, y conserva el dise?o verde jade/blanco y la silueta lateral completa. La inspecci?n sobre damero confirma que no incluye letras, vistas vecinas ni una franja de fondo visible; sigue siendo un recorte de prueba de resoluci?n modesta y no arte definitivo ni piezas animables por separado. Si al verlo en Game View el contorno muestra halo o aliasing, se debe volver al proxy y pedir una ilustraci?n lateral con fondo/transparencia limpia. El proxy geom?trico original se conserva.

La importaci?n prevista para Cero se configura por el constructor como Sprite (2D and UI), Single, Bilinear, Compression None, Max Size 1024, mipmaps apagados, Alpha Is Transparency, Full Rect, pivote inferior centrado y PPU 780. Con 697 px de altura y escala Y de `VisualRoot` 1.4628, el alto visible esperado es ~1.31 unidades, cerca de 10% menor que Kael (~1.45 unidades con el sprite temporal actual). No se alteran los Rigidbody2D, CapsuleCollider2D ni el motor. El sprite anterior de Kael `Kael_SideProfile_Test.png` se mantiene como el activo; `Kael_Side_HighRes.png` no se usa.

### Animaci?n temporal preparada

Se a?adi? `Editor/CharacterAnimationAssetBuilder.cs`, un constructor idempotente que genera dos controladores y doce clips reales con curvas de Transform: Idle, Run, Jump, Fall, Dash y Attack1 para Cero y Kael. La animaci?n se aplica a `VisualRoot/AnimatedArt`, hijo que conserva un offset base para apoyar los pies. No anima la ra?z f?sica ni la escala que usa el motor para voltear al personaje. Los controladores mantienen `Speed`, `VerticalSpeed`, `IsGrounded`, `IsDashing` y agregan el trigger `Attack1`. Jump/Fall/Dash pasan por los par?metros del motor; ataque vuelve al estado locomotor compatible con velocidad/estado del personaje. Son deformaciones simples de imagen plana; no son animaci?n esquel?tica.

Attack1 dispone de espada temporal geom?trica en `WeaponAnchor`, con preparaci?n, arco visible y recuperaci?n. No contiene da?o, enemigos ni hitboxes. Dash usa una copia visual tintada como estela breve. `CharacterAnimationDebug2D` dispara el trigger con **F8** solo si ese personaje tiene la entrada. F8 no est? ligado a movimiento, salto, dash ni Tab.

### Estado real y generaci?n pendiente

La imagen PNG provisional de Cero y el c?digo de generaci?n est?n en el proyecto. Unity termin? la compilaci?n Tundra despu?s del arreglo de API (`2.83 s`, 5 elementos actualizados, sin errores en ese build), reimport? el PNG y ejecut? el constructor solicitado. Los 12 `.anim`, los dos controllers y los objetos visuales nuevos ya existen en los prefabs; el marcador `Library/InnerAbyss_AnimationBuild.request` desapareci?. En una compilaci?n diagn?stica separada con los archivos nuevos incluidos en los proyectos Unity generados se obtuvieron 0 errores y 18 advertencias ajenas de campos serializados. La compilaci?n est?ndar de dotnet a?n requiere el analyzer externo faltante `Microsoft.Unity.Analyzers.dll`; los `.csproj` generados se restauraron despu?s de la comprobaci?n diagn?stica. El log conserva mensajes de un intento previo con `TextureImporter.spriteMeshType`, pero el c?digo fue corregido y despu?s aparece el build Tundra exitoso. No se hizo commit ni push. La captura enviada precede a la correcci?n del pivote; queda pendiente confirmar visualmente el resultado reabriendo Play Mode.

El constructor configura ambos prefabs de forma repetible: crea `AnimatedArt`, mantiene desactivado el proxy de Cero como respaldo, reubica el hijo sprite de Kael bajo el nuevo objeto visual sin cambiar su offset mundial previsto, crea `DashTrail` y `WeaponAnchor`, asigna controladores distintos y a?ade el depurador. Los archivos de Rigidbody2D, CapsuleCollider2D y CharacterMotor2D no se escriben deliberadamente. No se modific? SC_Boot, SC_MainMenu ni SC_GameplayBase.

### Comprobaci?n en Unity

1. Si Unity est? en Play Mode, detenlo y espera a que compile los dos scripts y reimporte `Cero_SideProfile_Test.png`. Primero confirma que Console no muestre errores C# ni errores del importador. El marcador de `Library` debe desaparecer tras una generaci?n correcta; si sigue, ejecuta **Inner Abyss > Build Provisional Character Animations** una vez.
2. Revisa en Project que existan `Cero_Idle/Run/Jump/Fall/Dash/Attack1.anim`, `Kael_Idle/Run/Jump/Fall/Dash/Attack1.anim` y `AC_Cero_Provisional.controller` / `AC_Kael_Provisional.controller`. Confirma que cada estado tenga Motion asignado.
3. Abre `PF_Cero` y `PF_Kael`: verifica `VisualRoot/AnimatedArt`, el sprite correcto, el proxy de Cero desactivado como respaldo, referencias al Animator y el Follower/Identity/Motor intactos. El Animator debe tener `Apply Root Motion` desactivado.
4. Abre `SC_CharacterMovement`, confirma apoyos de pies y collider, entra en Play Mode y observa Idle. Camina con A/D, salta con Space, cae desde plataforma y usa Left Shift para Dash; prueba ambos sentidos. Pulsa F8 para ver el Attack1 temporal. Usa Tab y repite con el otro protagonista; comprueba al compa?ero, Cinemachine y Console.
5. Si el recorte de Cero muestra halo, borde dentado, proporci?n extra?a o pie flotante, desactiva `CharacterSprite` en su `AnimatedArt` para mostrar el proxy y reporta el defecto antes de aceptar el recurso. No cambiar PPU, c?mara o f?sica a ciegas.

Hasta completar compilaci?n, generaci?n, inspecci?n de prefabs y prueba de movimiento/estados en Play Mode, F3-01 y F3-02 siguen En progreso; F3-03 sigue Pendiente.


## Correcci?n del apoyo de Cero seg?n captura de Play Mode

La captura aportada muestra a Cero con parte del sprite por debajo de la superficie del suelo, mientras Kael apoya los pies correctamente. La causa est? en el importador del PNG de Cero: el pivote `{0.5, 0}` estaba guardado, pero `alignment` segu?a en `Center` (`0`), por lo que Unity no lo aplicaba como pivote de pies. La posici?n de `AnimatedArt` ya estaba calculada para un pivote inferior, y el centro efectivo desplazaba el dibujo aproximadamente media altura hacia abajo.

Se corrigi? `Cero_SideProfile_Test.png.meta` a alineaci?n **Custom** (`9`) y pivote inferior centrado (`0.5, 0`), tanto en los ajustes del importador como en el registro del sprite. Se corrigi? tambi?n `CharacterAnimationAssetBuilder` para mantener ese ajuste en futuras regeneraciones. Unity registr? la reimportaci?n del PNG. Una compilaci?n C# diagn?stica que incluy? los dos scripts nuevos termin? con 0 errores y 18 advertencias de campos serializados ajenos. `git diff --check` no mostr? errores nuevos en los archivos de este arreglo; quedan avisos previos de whitespace en prefabs generados.

No se cambi? el offset de `AnimatedArt`, la escala, el Rigidbody2D, el CapsuleCollider2D, el motor ni la c?mara. El offset existente (`-0.492` en Y) junto al pivote inferior sit?a ahora los pies en el origen de `VisualRoot`, que coincide con el nivel del collider. El rombo rojo sobre Kael es el indicador existente del personaje activo. El sprite de Cero es estrecho porque proviene de la vista lateral del turnaround; la extracci?n mide 233 ? 697 px y no se reescal? artificialmente.

**Prueba pendiente:** detener y volver a entrar en Play Mode para comprobar que Cero apoya los pies sobre la parte superior del suelo, conserva ~10% menos altura que Kael y que ambos mantienen Tab, seguimiento, salto y dash. La captura actual es previa a la correcci?n, as? que no se declara validada la imagen final. Si el Game View siguiera mostrando a Cero hundido, seleccionar `Cero_SideProfile_Test.png` y confirmar que el Inspector muestre Sprite Alignment = Custom, Pivot X=0.5/Y=0; luego reimportar el PNG y abrir de nuevo `SC_CharacterMovement`.

## Diagnostico de animaciones provisionales que solo mostraban Idle

El usuario confirmó en Play Mode que el movimiento físico responde, pero visualmente parece reproducirse solo Idle. La inspección de `CharacterMotor2D` confirma que, en cada Update, escribe `Speed`, `VerticalSpeed`, `IsGrounded` e `IsDashing` en la referencia Animator del prefab. Los prefabs tienen un Animator en `VisualRoot`, usan su controller correspondiente y `Apply Root Motion` está apagado; no se encontró un segundo Animator en esa jerarquía. Los doce clips contienen curvas y sus rutas apuntan a `AnimatedArt`, `DashTrail` o `WeaponAnchor`, objetos presentes bajo `VisualRoot`. Por tanto, el problema no era que faltaran los archivos o bindings.

La causa concreta hallada en la configuración era doble: Jump y Fall se generaban como transiciones de Any State, aunque las transiciones de aterrizaje ya existían dentro de cada estado; esa mezcla podía interrumpir el recorrido de locomoción y hacía ambigua la prioridad de estados aéreos. Además, las curvas de Run apenas oscilaban 3.5% y 4 grados, demasiado sutiles para una imagen plana pequeña; la variación podía pasar desapercibida incluso si el estado cambiaba. La exclusividad de esta causa queda pendiente de comprobar al ver el nuevo resultado en Play Mode.

Se corrigió `CharacterAnimationAssetBuilder`: Jump ahora se alcanza desde Idle/Run al despegar; Jump pasa a Fall al cruzar velocidad vertical negativa; el aterrizaje vuelve a Idle/Run; Any State queda reservado a Dash y Attack1, y las transiciones de locomoción no usan Has Exit Time. Las curvas provisionales se hicieron más legibles sin tocar el Transform que contiene Rigidbody2D/Collider2D: Run oscila 8% en X, 8% de compresión en Y y hasta 9 grados; Jump estira hasta 16%; Fall y Dash tienen siluetas diferenciadas. DashTrail sube hasta alfa .5. Todas las curvas restauran su escala/posición base al finalizar o al repetirse. Continúan siendo deformaciones de una imagen plana, no rig esquelético.

Se añadió una opción de diagnóstico al componente existente `CharacterAnimationDebug2D`: `Log Animator State Changes` imprime una línea solo cuando cambia el estado, con hash de estado y los cuatro parámetros. Está apagada por defecto. F8 conserva su disparo temporal de Attack1.

### Validación de este arreglo

La compilación diagnóstica de los dos scripts nuevos/modificados terminó correctamente: 0 errores y 19 advertencias CS0649 de campos serializados del proyecto, incluida la nueva opción de logging apagada por defecto. Para hacerla, los `.csproj` generados de Unity se editaron solo temporalmente: se excluyó el analyzer externo faltante `Microsoft.Unity.Analyzers.dll` y se agregaron los archivos nuevos; ambos proyectos se restauraron al terminar. La compilación estándar sin esa omisión continúa fallando porque falta ese DLL de Visual Studio, no por un error de C# del juego.

Los cambios de código compilaron en la comprobación externa, pero el Unity Editor abierto no registró una compilación/generación posterior y `Library/InnerAbyss_AnimationBuild.request` sigue presente. La inspección de los controllers serializados confirma que todavía conservan las cuatro transiciones Any State anteriores; las curvas guardadas también mantienen las amplitudes pequeñas. La corrección está en el constructor, pero todavía no se ha aplicado a los assets generados. No se pudo entrar ni observar Play Mode desde esta sesión. No se afirma que las nuevas animaciones ya funcionen en runtime.

### Pasos exactos en Unity

1. Detén Play Mode y espera a que Unity termine la compilación. El marcador `Library/InnerAbyss_AnimationBuild.request` solicita ejecutar automáticamente `Inner Abyss > Build Provisional Character Animations`; si el marcador permanece después de compilar, ejecuta ese menú una vez. Espera a que desaparezca el marcador y revisa Console por excepciones del constructor.
2. En `PF_Cero` y `PF_Kael`, confirma que el Animator de `VisualRoot` tiene `AC_Cero_Provisional` / `AC_Kael_Provisional`, y que el Animator referido por `CharacterMotor2D` es el mismo. Mantén `Log Animator State Changes` apagado inicialmente.
3. Abre `SC_CharacterMovement`, entra en Play Mode y prueba A/D: el estado debe alternar Idle/Run. Prueba Space y observa Jump en el ascenso y Fall al descender; aterrizar debe volver a Idle/Run. Left Shift debe mostrar estiramiento y estela Dash. F8 debe mostrar Attack1 en el personaje activo. Repite alternando con Tab y comprueba compañero y cámara.
4. Si continúa en Idle, habilita temporalmente `Log Animator State Changes` en el `CharacterAnimationDebug2D` del prefab/instancia activa. Al repetir A/D, Space y Shift, comprueba en Console las cuatro variables y los hash de estado. Si los parámetros cambian pero el estado no, informa los valores y estado observado; si no cambian, revisaremos la referencia concreta de Animator/CharacterMotor en la instancia. Vuelve a desactivar el logging al terminar.

Las pruebas interactivas de estados, curvas visibles, DashTrail, Attack1, ambos personajes y ausencia de errores nuevos quedan pendientes de confirmación del usuario. TASKS conserva F3-02 en En progreso y F3-03 Pendiente; no se crearon clips definitivos ni se cambió física/movimiento.

## Confirmación manual de animaciones provisionales

El usuario confirmó el 8 de noviembre de 2026 que las animaciones provisionales de Idle, Run, Jump, Fall, Dash y Attack1 se ven en Play Mode para los protagonistas. Esta confirmación posterior sustituye la nota previa de que el resultado visual seguía sin comprobar. Se mantiene F3-02 En progreso hasta completar cualquier requisito restante de daño/rigging y registrar el recorrido de la escena de juego; no se confunde esta confirmación con validación de combate.

## Revisión vigente: rig por partes y espada de Cero/Kael (2026-11-09)

El usuario confirmó que la versión actual del juego funciona y pidió mantenerla como la versión vigente de desarrollo, no referirse al juego completo como provisional. Las secciones anteriores conservan el historial y las limitaciones que existían cuando se escribieron; no describen por sí solas el estado actual de la versión.

### Cambio preparado en el generador

`Assets/_InnerAbyss2D/Editor/CharacterAnimationAssetBuilder.cs` ahora define `WeaponAnchorPath` bajo `ArtRig/FrontArmPivot/FrontElbow/FrontHand`. Al regenerar el rig, el arma se monta en el hueso de la mano con pivote en la empuñadura; las curvas de `Attack1` mueven el punto de empuñadura y hacen un arco de preparación, golpe y recuperación, coordinado con el brazo delantero. Se corrigió además una rama duplicada que aplicaba por error una curva de Jump en vez de la curva vertical de Dash. El resto de estados preparados siguen siendo Idle, Run, Jump, Fall y Dash.

### Revisión de las piezas ilustradas

Se inspeccionaron las referencias de partes existentes y hojas generadas para rig. Los candidatos generados no alcanzan el estándar de integración: una salida tiene un damero de fondo realmente opaco; otras presentan halos/píxeles sueltos, piezas incompletas o una anatomía de torso que no coincide con el diseño aprobado. También se comprobó que la hoja de Kael de referencia tiene fondo oscuro opaco. Por esas razones no se importaron los candidatos recientes ni se sustituyeron las imágenes activas. Los prefabs no se regeneraron en esta sesión; se conservan los assets y el aspecto que ya había confirmado el usuario.

Para un rig de producción hace falta una exportación por capas limpia en PSD/PSB o PNG individuales transparentes, con recortes fieles del diseño: cabeza y cuello, torso, pelvis/capa frontal, capa/extensiones posteriores, brazo superior y antebrazo/mano de cada lado, muslo y pierna/pie de cada lado. Las uniones deben tener solape suficiente para rotar sin huecos y los PNG no deben contener damero, texto, fondo ni sombras del papel.

### Estado de verificación

El cambio de código se revisó estáticamente, pero Unity no se ejecutó en esta sesión, no se generaron de nuevo controllers/clips/prefabs, y no se observó Play Mode. Por ello no afirmo que la espada ya esté colocada correctamente en la instancia, ni que el nuevo arco se vea en pantalla. No se creó un marcador de generación automática para evitar que Unity integre las hojas que fallaron la revisión visual. No se modificaron el motor, el switcher, el follower, la física, la entrada ni las escenas de menú. No hubo commit ni push.

### Pasos para comprobar al recibir capas limpias

1. Coloca las piezas transparentes de Cero y Kael en las carpetas `Art/Characters/{Cero,Kael}/Sprites/Source/RigParts` y nómbralas según el esquema que consume el constructor.
2. Abre Unity y espera la compilación/importación. Ejecuta **Inner Abyss > Build Character Rigs and Animations** solo después de revisar las piezas en un visor con damero y confirmar que el fondo es alfa, no píxeles dibujados.
3. En `PF_Cero` y `PF_Kael`, revisa `VisualRoot/AnimatedArt/ArtRig/FrontArmPivot/FrontElbow/FrontHand/WeaponAnchor/WeaponBlade`; comprueba que la empuñadura coincide con la mano y que no se cambió Rigidbody2D ni CapsuleCollider2D.
4. Abre `SC_CharacterMovement`, entra en Play Mode y comprueba Idle, A/D, Space (Jump y Fall), Shift (Dash), ambos sentidos y Tab. Activa `Attack1` con J/clic o F8 de depuración si esa entrada existe en la escena. La espada debe salir desde la mano, barrer hacia el frente y regresar a la empuñadura; revisa ambos lados y ambos protagonistas.
5. Repite la prueba en `SC_Act1_Prototype`, confirma que un ataque de gameplay activa la misma animación y revisa Console.

Hasta completar esa validación, F3-01 y F3-02 se mantienen En progreso, y F3-03 no se considera completada. La confirmación de animaciones del 8 de noviembre se refiere al conjunto anterior de clips, no a este cambio de rig y ataque.

## Auditoría de calidad para animación articulada (2026-11-09)

Esta sección actualiza el estado anterior. La versión actual del juego sigue siendo la base de producción. La evaluación se hizo sobre archivos y prefabs guardados; no se ejecutó el generador ni Play Mode en esta revisión.

### Hallazgos verificables

- `PF_Cero` y `PF_Kael` tienen `VisualRoot`, `AnimatedArt`, sprite de cuerpo completo, `WeaponAnchor` y `DashTrail`. Sus YAML no contienen `ArtRig`, huesos ni `SpriteSkin`. Los Animator Controllers contienen Idle, Run, Jump, Fall, Dash y Attack1, pero no Land ni estados de poder.
- El clip Run inspeccionado rota y cambia la escala de `AnimatedArt`; no tiene pistas de rodilla, cadera, brazo o pie. El movimiento visible comunicado anteriormente no demuestra locomoción articulada. Los clips existentes no cumplen el requisito nuevo de movimiento natural de extremidades.
- Los exportados laterales son siluetas completas; no separan las articulaciones. `Cero_Parts_Reference.png` presenta detalles/etiquetas alrededor de las partes y bordes contaminados; `Kael_Parts_Reference.png` tiene fondo oscuro opaco y etiquetas. Los atlas `*_RigParts_Atlas.png` muestran residuos y detalles reinterpretados. Los recortes `*_RigParts_Atlas_Cutouts.png` conservan texto, piezas incompletas o contaminantes. La inspección visual impide declararlos listos para rig. No se aplicaron a los prefabs.
- `MeleeAttack2D.TryAttack()` dispara `Attack1` y calcula el daño mediante `OverlapBoxAll` en la misma llamada. No existe una ventana de impacto ligada al fotograma de corte. Cero y Kael tampoco tienen una animación de poder: `CharacterPower2D` aplica el pulso o activa la protección al pulsar Q, con VFX ya existentes, sin preparación/recuperación del personaje. La revisión no cambia su lógica funcional.
- El proyecto incluye `com.unity.2d.animation` 15.1.0 y `com.unity.2d.psdimporter` 14.0.3. No hace falta instalar paquetes para iniciar el rig una vez estén listos los dibujos.

### Entrega artística necesaria, primero Cero

Exportar desde una ilustración lateral maestra en capas, conservando la paleta jade/marfil y la cabeza orgánica existente. Mantener un mismo lienzo y escala de referencia para todas las partes. Entregar por separado, con alfa verdadero y extensión oculta bajo cada unión: `Head`, `Neck`, `Torso`, `Pelvis`, `RearCowl`, `BackExtensions`, `FrontCowl`, `FrontSkirt`, `RearUpperArm`, `RearForearm`, `RearHand`, `FrontUpperArm`, `FrontForearm`, `FrontHand`, `RearThigh`, `RearShin`, `RearFoot`, `FrontThigh`, `FrontShin`, `FrontFoot`. Dibujar completas las zonas que hoy quedan tapadas por otra capa, especialmente hombros, cadera, codos y rodillas. La espada hermana es un asset aparte; marcar el punto de empuñadura en la mano delantera.

Para Kael se necesita la misma lista de 20 partes, respetando blanco/carmesí, crestas rojas y extensiones largas posteriores. La hoja actual sirve como guía de diseño y proporciones, no como archivo de corte directo. Entregar preferiblemente un `.psb` por personaje con las capas nombradas así y una vista lateral aprobada; alternativamente, 20 PNG transparentes por personaje y la composición de referencia. Evitar letras, damero pintado, sombra de suelo y partes tocando el borde del lienzo. Registrar PPU, pivotes y altura resultante en unidades al importar, comparando con los colliders actuales antes de modificar la escala visual.

### Integración reproducible por incrementos

1. **Arte:** abrir la ilustración por capas en Krita u otro editor de capas; completar debajo de cada unión lo que falta y exportar PNG/PSB. Verificar alfa y cada pieza aislada sobre fondos claro y oscuro, sin cambiar la silueta reconocible.
2. **Cero:** importar una copia en `Art/Characters/Cero`, crear jerarquía visual bajo `VisualRoot`, colocar pivotes en cuello/hombros/codos/cadera/rodillas/tobillos y montar la espada en la mano. Usar Sprite Skin solo cuando las piezas y pesos soporten deformación útil; una pieza rígida puede rotar con su Transform. Mantener Rigidbody2D/Collider2D en la raíz. Probar Idle, Run (piernas y brazos alternan con contacto de pies), Jump, Fall, Land y Dash con ambos sentidos; comprobar que no cambia la escala global ni el apoyo al suelo.
3. **Kael:** repetir sobre la misma convención después de aceptar Cero; ajustar duración y amplitud para un peso mayor, manteniendo su altura relativa. No copiar un movimiento que rompa su silueta o las extensiones.
4. **Espadas:** animar preparación, brazo y mano, corte, trayectoria visual y recuperación. Definir un instante de impacto en el clip y desplazar la consulta de daño de `MeleeAttack2D` a ese instante, conservando cooldown, hitbox y un solo golpe por objetivo. Verificar en cámara lenta que la espada permanece en la mano; Cero corta más rápido y Kael con más anticipación/recuperación.
5. **Poderes:** crear estados de preparación, ejecución y recuperación para Pulso mutagénico y Velo de contención. Alinear el efecto funcional y el VFX con la ejecución visual sin alterar radio, duración, daño ni protección definidos actualmente. Probar con Tab y seguidor activo.
6. **Integración:** comprobar `SC_CharacterMovement` y luego `SC_Act1_Prototype` en Play Mode: extremidades, pies, giro, estados, daño/espada, Q/VFX, cámara, compañero y Console. Guardar evidencia antes de pasar F3-01/F3-02 a Completada.

**Estado real:** no hay rig articulado aceptado ni Land, espadazo sincronizado o animación de poder terminados. F3-01 y F3-02 están Bloqueadas por las capas limpias; F3-03 permanece Pendiente. Los prefabs, física y escenas existentes no se modificaron en esta auditoría. No se ejecutó `Build Character Rigs and Animations`, ni se hizo commit o push.
