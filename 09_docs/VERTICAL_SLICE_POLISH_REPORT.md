# Informe de pulido de la vertical slice — Acto I

**Proyecto:** INNER ABYSS 2D, Unity 6000.5.5f1, Universal 2D  
**Rama:** `Feature_FirstPlayable2D`  
**Fecha:** 8 de noviembre de 2026  
**Estado:** código y assets preparados; el Editor Unity sigue en Play Mode y todavía no ha aplicado/guardado el rediseño de la escena. Play Mode funcional pendiente.

## Alcance ejecutado

- Se generaron y copiaron al proyecto tres ilustraciones originales para el Mar Carmesí: dos fondos panorámicos (cámara lejana y membranas/vasos de plano medio) y una superficie de tejido para plataformas. Son arte temporal de entorno; no reemplazan los sprites provisionales de Cero/Kael ni son arte final.
- Se escribió `Editor/Act1VerticalSlicePolisher.cs`. El menú **Inner Abyss > Apply Act I Vertical Slice Polish** prepara la importación Sprite (bilinear, PPU 100, compresión desactivada, sin mipmaps, Max Size 4096), organiza una ruta elevada y una bajada, usa `PlatformEffector2D` en plataformas semisólidas, mantiene sólidos los suelos/obstáculos, añade parallax, rótulos diegéticos, luces 2D moderadas y guías por zona. El aplicador modifica únicamente el contenido nombrado de `SC_Act1_Prototype`; para repetirlo reconstruye solo su propio grupo de pulido y conserva el resto de objetos y referencias.
- Se añadieron `ParallaxLayer2D`, `Act1ZoneIntro2D` y `Act1ProceduralAudio2D`. El audio crea localmente una cama ambiental y efectos cortos originales en runtime, sin descargas ni dependencias externas; `AudioBusSource` conecta sus buses con los sliders de opciones existentes. Las señales previstas incluyen salto, aterrizaje, dash, ataque, interacción, muestra, impacto, daño, victoria/derrota y botones UI.
- El compañero solicita descenso por una plataforma semisólida con el mismo motor mediante `CharacterMotor2D.TryDropThrough()`. La entrada del activo baja con **S + Espacio**; Espacio solo conserva el salto.
- `MainMenuController.NewGame()` apunta a `SC_Act1_Prototype`. El aplicador añade retroalimentación sonora a los botones del menú existente y una cama ambiental, sin regenerar el canvas o sus paneles.
- El aplicador está esperando salir de Play Mode. Se creó `Library/InnerAbyss_Act1Polish.request`; el Editor debe ejecutarlo automáticamente al volver a modo edición. También existe el comando de menú anterior para repetirlo manualmente.

## Diseño espacial preparado

La escena mantiene su encuadre ortográfico inicial de 4.5 y el Cinemachine Follow al personaje activo. El suelo inicial ocupa la Zona 1. Cuatro plataformas originales reposicionadas y el nuevo sumidero elevado forman una escalera en Zona 2, con alturas incrementales de aproximadamente 1.45 unidades y separaciones horizontales alrededor de 4.2 unidades; hay dos repisas de descenso y un tramo inferior que conduce al Centinela y a la salida. Esta disposición es una propuesta basada en el salto configurado actualmente; todavía hay que confirmarla con Cero y Kael en Play Mode.

## Recursos y procedencia

| Recurso | Resolución | Uso | Procedencia/licencia |
|---|---:|---|---|
| `Art/Environments/Act1/Act1_CrimsonSea_Background.png` | 2172 × 724 | Fondo medio, vasos y membranas | Ilustración original generada para este proyecto; sin asset externo |
| `Art/Environments/Act1/Act1_CrimsonSea_DistantLayer.png` | 1774 × 887 | Siluetas lejanas, parallax | Ilustración original generada para este proyecto; sin asset externo |
| `Art/Environments/Act1/Act1_TissuePlatform.png` | 2172 × 724 | Superficie modular de tejido con transparencia | Ilustración original generada para este proyecto; sin asset externo |

No se descargaron paquetes, música, efectos ni assets de terceros. Las camas/FX de audio son síntesis local en C#; no tienen atribución de terceros. El material generado debe tratarse como prototipo artístico y revisarse visualmente en Unity antes de considerarlo listo para distribución.

## Cambios en código

- `Scripts/Characters/CharacterMotor2D.cs`: descenso controlado manteniendo abajo y pulsando salto; ignora únicamente la colisión del effector que soporta al personaje hasta que su collider ya pasó por debajo.
- `Scripts/Characters/CompanionFollower2D.cs`: usa el descenso semisólido si el personaje activo está en una altura inferior alcanzable.
- `Scripts/Gameplay/ParallaxLayer2D.cs`: deriva las capas a velocidades configurables con la cámara.
- `Scripts/Gameplay/Act1ZoneIntro2D.cs`: muestra tutorial/narrativa contextual al entrar en zonas.
- `Scripts/Gameplay/Act1ProceduralAudio2D.cs`: genera y mezcla música/FX ambientales y conecta los buses de opciones.
- `Scripts/Gameplay/Act1GameFlow2D.cs`: reproduce señales de victoria/derrota.
- `Scripts/UI/AudioBusSource.cs`: configura buses y volumen base de forma reutilizable.
- `Scripts/UI/MenuButtonAudioFeedback2D.cs` y `MainMenuController.cs`: señal de botón y ruta New Game al prototipo.
- `Editor/Act1VerticalSlicePolisher.cs`: importación de imágenes e integración idempotente en las escenas existentes.

## Verificaciones y bloqueos actuales

- `dotnet build InnerAbyss2D.slnx --no-restore` normal sigue bloqueado por la instalación local ausente `Microsoft.Unity.Analyzers.dll`. En una compilación diagnóstica se incluyeron temporalmente los nuevos scripts y se omitió solo ese analyzer; el resultado fue **0 errores y 29 advertencias `CS0649`** de campos serializados. Los `.csproj` generados se restauraron al finalizar. El ajuste final del poller del Editor y los cambios en escena requieren una nueva compilación/importación de Unity.
- Los PNG copiados se midieron como 2172 × 724, 1774 × 887 y 2172 × 724; la hoja de superficie tiene canal alfa con contenido dentro del encuadre. Unity configurará su importación cuando se ejecute el aplicador.
- La instancia de Unity se observó en Play Mode. El helper de control del Editor falló con `failed to write kernel assets: El sistema no puede encontrar la ruta especificada`; no se detuvo Unity de forma forzada para preservar la sesión/estado del usuario. El marcador continúa pendiente y el scene YAML todavía conserva el tamaño de archivo previo, por lo que el rediseño **no se cuenta como aplicado**.
- La integración visual, navegación semisólida, seguimiento IA vertical, luces, audio, opciones, botones, recorrido menú→nivel→victoria/derrota, Console y referencias serializadas requieren validación en Editor/Play Mode. No se marca ninguna tarea de pulido como completada.

## Cómo aplicar y probar en Unity

1. En Unity, pulsa Stop para salir de Play Mode y espera a que termine la compilación/importación. El marcador `Library/InnerAbyss_Act1Polish.request` hará que el Editor aplique el pulido y guarde `SC_Act1_Prototype` y la escena existente `SC_MainMenu` sin reconstruir su interfaz. Si no se inicia automáticamente, ejecuta **Inner Abyss > Apply Act I Vertical Slice Polish**.
2. Comprueba que se generen `.meta` para los PNG, que no haya Missing Scripts/errores y que el inspector de importación muestre Sprite, bilinear, PPU 100, Uncompressed, mipmaps off y Max Size 4096.
3. Abre `SC_Boot` y entra en Play. Verifica Boot→MainMenu; en New Game espera `SC_Act1_Prototype`. Options y Credits deben seguir abriendo y ajustando buses/resolución.
4. Recorre con A/D, Space, Shift, Tab; sube la escalera y baja desde repisas con **S + Espacio**. Comprueba que Space solo salta y que suelos sólidos siguen sólidos. Observa que el compañero asciende y desciende; prueba al menos el recorrido completo con ambos protagonistas activos.
5. Comprueba fondos y parallax al moverte horizontal y verticalmente, pies/colliders sobre el tejido, cámara, muestra, interacción y combate. Ajusta alturas si la prueba muestra un salto fuera del alcance.
6. Comprueba audio ambiental y FX y que los sliders Music/SFX los controlen. Completa victoria, derrota, reintento y retorno al menú; revisa Console tras cada flujo.

## Pendiente para el siguiente incremento

Primero validar el recorrido de salto/caída y compañero en el Editor. Si el descenso o la ruta no funcionan, corregir la física/layout antes de seguir aumentando decoración. Después iterar sobre contraste, fondos, HUD, música de combate y mezcla, sin reemplazar escenas completas ni añadir assets de procedencia no comprobada.

## Corrección solicitada por captura (2026-11-08)

La captura nueva confirma que `SC_Act1_Prototype` seguía ejecutándose con su apariencia de bloques geométricos: Unity estaba en Play Mode y el aplicador había quedado esperando en `Library/InnerAbyss_Act1Polish.request`; por eso el arte preparado aún no estaba guardado en la escena. También se observó que el título del acto se superpone al panel de personaje/objetivo. Se ajustó el aplicador para separar el panel izquierdo (x .025–.62) del título derecho (x .66–.975), preservando sus textos y componentes.

Se generaron dos armas ilustradas temporales en PNG RGBA de 2172×724 con transparencia real (canal alfa con valores 0–255), una marfil/jade para Cero y otra marfil/carmesí para Kael. El aplicador ahora las importa como Sprite con Bilinear, PPU 100, compresión desactivada, Max Size 4096 y mipmaps apagados; usa un pivote cercano a la empuñadura y escala uniforme para una longitud de 1.1 unidades. Las asigna al `WeaponBlade` ya existente de `PF_Cero` y `PF_Kael`, deja el arma visible en reposo y mantiene su volteo al ser hija de `VisualRoot`. La curva de alfa de Attack1 se cambia a constante 1 para que el arma no desaparezca al terminar el golpe. No se alteran Rigidbody2D, CapsuleCollider2D, motor, entrada, seguimiento ni Animator states. Las ilustraciones son provisionales y aún requieren inspección en Game View.

**Estado real:** los PNG y los cambios de código/aplicador están preparados, pero no se verificó su importación por Unity ni que el aplicador haya modificado las escenas/prefabs. El marcador continúa pendiente mientras Unity está en Play Mode. La tarea `VSP-B02` permanece En progreso. Para aplicar la corrección, pulsa Stop en Unity, espera a que finalice la recompilación/importación y a que aparezca el mensaje del aplicador; después, si no se dispara solo, ejecuta **Inner Abyss > Apply Act I Vertical Slice Polish**. Comprueba en `SC_Act1_Prototype` que el fondo/suelo ya no sean bloques planos, que objetivo y título no se solapen, que las armas se vean en idle y tras J/clic, y que se volteen con Tab/dirección. Este cambio todavía no cuenta como prueba Play Mode.

La compilación `dotnet build InnerAbyss2D.slnx --no-restore -v:q`, ejecutada después de estos ajustes, sigue detenida antes de compilar por falta del archivo local `Microsoft.Unity.Analyzers.dll` de Visual Studio. No es una prueba de compilación exitosa de los cambios recientes. La compilación/importación de Unity y la comprobación visual quedan pendientes hasta salir de Play Mode.

## Corrección de compilación del importador (2026-11-08)

La Console del Editor reportó CS1061 en `Act1VerticalSlicePolisher.cs`: `TextureImporter` en esta versión no expone `spriteAlignment`. Se corrigió la configuración del pivote para leer y escribir un `TextureImporterSettings` (`ReadTextureSettings`/`SetTextureSettings`), donde Unity expone `spriteAlignment` y `spritePivot`. Referencias oficiales: [TextureImporter.SetTextureSettings](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/TextureImporter.SetTextureSettings.html) y [TextureImporterSettings.spriteAlignment](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/TextureImporterSettings-spriteAlignment.html). El Editor debe terminar de recompilar para confirmar que CS1061 desapareció; la escena y prefabs se aplicarán después mediante el marcador pendiente.

## Reintento del aplicador y altura de armas (2026-11-09)

La captura posterior confirma que el cambio de API compiló: el aplicador importó las dos espadas y modificó los prefabs, pero se detuvo al configurar `Zone 1 - First membrane rise` con `MissingComponentException` de `PlatformEffector2D`. La causa era establecer `Collider2D.usedByEffector` antes de adjuntar el effector. Se cambió el orden para adjuntarlo/configurarlo primero y activar después el collider; para suelos sólidos, solo se toca `usedByEffector` cuando ya hay effector que retirar. El grupo visual de la escena no llegó a construirse/guardarse, así que la vista anterior persistió.

La captura muestra las armas a la altura de la cabeza. El aplicador primero las bajó a y=.63; como aún quedan elevadas respecto a la mano, el valor preparado se redujo a y=.45 unidades (x=.28). El arco de Attack1 se adaptó a una espada horizontal. Esto afecta solo a la presentación visual de los prefabs. El marcador de reintento sigue siendo la vía de aplicación; falta confirmar que la Console quede limpia, que el aplicador termine y que se vean el entorno y las armas en la posición nueva. Si el reintento automático no ocurre después de recompilar, ejecutar **Inner Abyss > Apply Act I Vertical Slice Polish** una vez en modo edición.

La traza completa enviada el 2026-11-09 precisa la causa: la excepción ocurre en `PlatformEffector2D.set_useOneWay` dentro de `ConfigureEffector`, no en `Collider2D.usedByEffector`. El método reutilizaba el componente con `??`; UnityEngine.Object puede representar componentes destruidos como “fake null”, que `??` no detecta. Se corrigió a una comparación explícita `effector == null`, que usa la sobrecarga de igualdad de Unity y agrega el componente si hace falta. El mismo patrón de componentes Unity se reemplazó por una función `GetOrAddComponent` con comprobación Unity-aware. `Collider2D.usedByEffector` vuelve a utilizarse mediante la API pública, después de configurar un effector válido. La corrección está en el código, pero no se confirmó aún una compilación ni una ejecución correctas en el Editor.

El aplicador falla antes de `BuildPresentation`, `FixHudLayout` y `SaveScene`; por eso las imágenes de entorno y la corrección de posiciones del encabezado todavía no se reflejan en la escena. Las armas sí se asignaron parcialmente al prefab antes del fallo. El mensaje de `Microsoft.Unity.Analyzers.dll` pertenece a la compilación externa con `dotnet` y no provoca esta excepción de Unity ni controla la importación de arte. El HUD solo tiene un ajuste de distribución preparado, no un rediseño visual completo.

## Cámara, luz, TMP y enemigo (2026-11-09)

La captura de Game View confirmó que la ruta visual ya se había guardado, aunque el mundo aparecía muy oscuro y los protagonistas quedaban fuera de encuadre. La escena no tenía una `Light2D` global (solo cuatro luces locales de intensidad .32–.42). Además, Cinemachine tenía prioridad deshabilitada y `Active Character Camera Target` iniciaba en (-8, -3.1), lejos de Cero. El aplicador ahora centra ese target en Cero al reparar la escena, centra la cámara física en el mismo punto, activa Cinemachine con prioridad 100 y fuerza `CenterOnActivate`; agrega una luz global cian suave (intensidad 1.15) y sube las cuatro luces locales. Esto requiere validación en Play Mode y ajuste si la exposición queda excesiva.

Las cuatro advertencias TMP procedían de `CreateLabel` asignando `outlineWidth`/`outlineColor` en Edit Mode, lo que hacía que TextMeshPro accediera a `Renderer.material` y clonara materiales. Se retiraron esas asignaciones para no generar instancias materiales; los rótulos conservan fuente, tamaño y color. La advertencia de dos EventSystems se explica por abrir `SC_MainMenu` aditivamente durante el aplicador y dejarla cargada junto a `SC_Act1_Prototype`; ahora la escena del menú se cierra tras guardar y se restaura la escena Act I como activa.

Se añadió `Art/Enemies/Sentinel/CrimsonSentinel_Test.png` (1199×1312, RGBA con alfa 0–255), arte original temporal. El aplicador configura PPU 512, pivote inferior central e integra el sprite en `PF_CrimsonSentinel/Visual`, a 1.42 unidades de altura visual; mantiene Rigidbody2D, CapsuleCollider2D y `SentinelEnemy2D` intactos. `VSP-B03` sigue En progreso: la escena debe volver a aplicarse y probarse para confirmar cámara, luz, ausencia de avisos TMP/EventSystem y visibilidad del centinela al llegar a su zona.

El nuevo pase deja `Library/InnerAbyss_Act1Polish.request` creado para que Unity lo aplique tras compilar y volver a modo edición. Este entorno no pudo controlar la ventana de Unity, así que no se observó todavía el resultado del reintento, una Console limpia ni el seguimiento en Play Mode. Los avisos de TMP del log proporcionado ya se evitan al no tocar propiedades de contorno de materiales durante Edit Mode. La verificación final sigue pendiente y ninguna de estas tareas se marca Completada.

### Seguimiento de correcciones (2026-11-09)

Se comprobó el flujo del polisher contra las capturas y trazas enviadas. `CreateLabel` ya no modifica `outlineWidth`/`outlineColor` en Edit Mode, que era lo que provocaba que TMP llamara a `Renderer.material` y clonara materiales. El Cinemachine Camera tenía `Priority.Enabled: 0`; el aplicador ahora habilita la prioridad (100), centra el target sobre Cero al inicio y asigna el mismo target como Follow para que `CharacterSwitcher2D` pueda reasignarlo a Kael con Tab. `CinemachinePositionComposer.CenterOnActivate` queda habilitado. Para la iluminación se agrega una `Light2D` Global de intensidad 1.15 junto con luces de área, y la cámara física se centra en el mismo target.

Para evitar el aviso de dos EventSystems, al guardar `SC_MainMenu` el aplicador la cierra antes de dejar `SC_Act1_Prototype` activa. Se incorpora `CrimsonSentinel_Test.png` (1199 × 1312, RGBA con alfa) al hijo `Visual` del prefab del enemigo, con escala uniforme de 1.42 unidades de alto; no se cambian IA, cuerpo ni collider. Estas operaciones requieren volver a correr el aplicador para que queden serializadas en escena/prefab.

El marcador `Library/InnerAbyss_Act1Polish.request` se recreó el 2026-11-09 para solicitar ese reintento. El intento de `dotnet build InnerAbyss2D.slnx --no-restore -v:q` de esta revisión terminó antes de compilar porque la instalación local de Visual Studio no contiene `Microsoft.Unity.Analyzers.dll`; no valida ni invalida la compilación del Editor Unity. No se pudo controlar el Editor en esta sesión, por lo que quedan pendientes la aplicación del marcador, confirmar que Console ya no muestra los avisos y probar seguimiento, luz y centinela en Play Mode. Mantener VSP-B03 en En progreso.

### Resultado de aplicación en Editor (2026-11-09)

Unity salió de Play Mode, compiló/importó los cambios y procesó el marcador. `Logs/Editor.log` registra `Inner Abyss Act I vertical layout, environmental art, menu route and audio were integrated.`; el marcador se eliminó y las marcas de modificación de `SC_Act1_Prototype.unity` y `PF_CrimsonSentinel.prefab` avanzaron a las 01:43. La serialización de la escena confirma Cinemachine Priority Enabled=1/Value=100, OrthographicSize=4.5, CenterOnActivate=1 y el objeto de iluminación global; el prefab del centinela apunta al nuevo PNG y el `.meta` confirma Sprite Single, bilinear, alfa, PPU 512, sin mipmaps ni compresión.

En el tramo del log posterior al éxito no aparecen nuevos mensajes de excepción, `Instantiating material`, ni advertencias de dos EventSystems. Los avisos de dos EventSystems encontrados en el archivo pertenecen a intentos anteriores, anteriores a la línea del éxito. La escena fue aplicada y guardada, pero no se ejecutó Play Mode en esta revisión; siguen pendientes confirmar visualmente brillo/encuadre, seguimiento al alternar con Tab y apariencia del enemigo al llegar a Zona 3. VSP-B03 permanece En progreso hasta esa revisión manual.
