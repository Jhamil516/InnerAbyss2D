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