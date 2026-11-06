# Preparación artística para Fase 3 — Cero y Kael

Este documento prepara el encargo de arte; no crea ni sustituye sprites. Mantener siluetas diferentes incluso en escala de grises: Cero es esbelto, jade/verde pálido y expresivo; Kael es protector, blanco/rojo y de forma más firme. No cambiar escala, PPU ni proporciones entre archivos.

## Paquete que debe entregar arte por personaje

- Una hoja fuente en PSD/PSB por capas o equivalente editable con transparencia; cada parte móvil separada: cabeza/rostro, torso/cadera, brazo superior e inferior por lado, mano, muslo y pierna/pie por lado, espada, accesorios y efectos separados. Conservar juntas parcialmente ocultas para que las extremidades no dejen huecos al rotar.
- Una versión de rig neutra con pose frontal/lateral de producción, pivote en el centro de apoyo de los pies y límites de silueta documentados. Entregar paleta y vista monocroma para revisar lectura.
- Guía de escala: altura objetivo en unidades Unity, píxeles por unidad, dimensiones de lienzo, pivotes de articulaciones y caja visual. La caja del arte debe ajustarse al Collider2D existente sin redimensionar el cuerpo por animación.
- Claves/poses y timing para Idle, Run, Jump, Fall y Dash. Jump debe indicar impulso/subida y, si aporta, ápice; Fall debe leerse separado de Jump; Dash debe mantener silueta legible. Para giro, entregar indicación de volteo horizontal y revisar que espada/caras/marcas asimétricas se comporten correctamente al reflejarse. Si no pueden reflejarse, indicar qué pieza requiere variante izquierda/derecha.
- Animación inicial sencilla y legible; no producir aún ataque, daño, muerte, interacción, cooperación, habilidades ni cinemáticas, que pertenecen a tareas posteriores.

## Flujo de integración en Unity 2D Animation

1. Acordar un tamaño/PPU común y pivotes antes de producir las dos hojas. Guardar la fuente por capas y exportar sprites transparentes con nombres estables por personaje/parte.
2. Importar en Unity, configurar textura como Sprite (2D and UI), Multiple cuando corresponda y mantener PPU/pivotes coherentes. Generar el Sprite Library/Category y comprobar sorting/layers.
3. Abrir Sprite Editor, definir huesos en articulaciones, jerarquía común entre Cero y Kael donde las proporciones lo permitan, pesos con Skinning Editor y geometría mínima suficiente. Probar Sprite Skin, Generate Geometry y deformación en amplitud extrema; corregir influencias y costuras.
4. Añadir Sprite Skin al root visual como hijo separado del root físico. Vincular huesos y raíz de deformación; mantener Rigidbody2D y Collider2D fuera del rig animado para que la deformación visual no mueva la física.
5. Crear clips Animator para Idle, Run, Jump, Fall y Dash y mapearlos a los parámetros ya publicados por `CharacterMotor2D` (`Speed`, `VerticalSpeed`, `IsGrounded`, `IsDashing`). Conservar el flip horizontal del root visual y verificar el sentido de la espada/cualquier detalle asimétrico.
6. Probar ambos prefabs juntos en `SC_CharacterMovement`: altura, colisión, aterrizajes, costuras del rig, transiciones y giro a izquierda/derecha. Reemplazar los proxies solo después de revisar una instancia de cada personaje y actualizar referencias sin cambiar el controlador compartido.

## Alcance de checklist

F3-01 está En progreso: ya se prepararon la guía provisional, las carpetas y los VisualRoot; falta integrar ambos rigs y comprobar colisionadores. F3-02 sigue Pendiente hasta que los clips mínimos funcionen por los parámetros del motor. F3-03 se mantiene para acciones de fases posteriores.
