# Informe — Herramientas de IA y navegación

**Proyecto:** Inner Abyss 2D
**Rama al instalar:** `Feature_CharacterSwitch2D`
**Unity:** 6000.5.5f1, Universal 2D
**Estado:** paquete Behavior instalado y resuelto; comprobación de edición de grafos y uso en juego queda para trabajo posterior. Sin commit ni push.

## Decisión

Se incorporó el paquete oficial gratuito `com.unity.behavior` versión 1.0.17. Unity resolvió e importó el paquete. La versión declara compatibilidad mínima con Unity 6000.0 y sus notas incluyen una corrección de compilación para CoreCLR; 1.0.16 ya anunciaba soporte para 6000.5. El paquete permite crear nodos personalizados C# de tipo Action, Modifier y Sequencing. No se crearon grafos ni nodos de gameplay en esta preparación.

Behavior se reserva para decisiones de alto nivel. No debe escribir sobre el `Rigidbody2D` ni competir con `CompanionFollower2D`/`CharacterMotor2D`. Una integración futura debe separar tres responsabilidades: Behavior decide intención, un navegador de plataformas calcula el siguiente destino/acción (caminar, saltar, caer o esperar) y `CharacterMotor2D` ejecuta físicamente el movimiento. Solo el motor debe controlar el cuerpo. La implementación debe acordarse con la tarea F2-02 antes de sustituir o conectar el seguidor actual.

## Resolución y dependencias

`Packages/manifest.json` declara Behavior 1.0.17 y `Packages/packages-lock.json` registra la resolución del Editor:

- Behavior 1.0.17, registry, dependencia directa.
- `com.unity.dt.app-ui` 2.2.3, `com.unity.burst` 1.8.29 y `com.unity.nuget.newtonsoft-json` 3.2.2, entre sus dependencias resueltas.
- Collections y módulos de Unity se resolvieron como paquetes integrados. Input System 1.19.0 y Cinemachine 3.1.7 permanecen en sus versiones existentes.
- `com.unity.ai.navigation` no se instaló. Behavior incluye la dependencia de módulo `com.unity.modules.ai`, que no es el paquete AI Navigation.

No se activaron herramientas generativas ni funciones que requieran créditos o suscripción. La documentación de creación de nodos menciona una descripción en lenguaje natural en el asistente; no se usó para crear contenido. Los nodos C# también pueden definirse manualmente conforme a la API del paquete.

## Evaluación de NavMeshPlus

NavMeshPlus 0.2.23 se inspeccionó, pero no se instaló. Su paquete declara Unity mínimo 2022.3, no declara dependencias UPM y su licencia es MIT. Su documentación enfatiza recolectar fuentes 2D y describe escenarios top-down. La compatibilidad mínima no demuestra por sí sola validación en Unity 6000.5.5.

El juego es un plataformas lateral con gravedad, saltos y desniveles. Una malla navegable no determina por sí sola si una plataforma puede alcanzarse mediante un salto, dónde aterrizar o cuándo una caída es segura; tampoco debe reemplazar el motor Rigidbody2D existente. Por eso no aporta una solución completa al problema de la Fase 2 y se difiere. La alternativa gratuita prevista es un grafo de plataformas y conexiones de salto/caída con búsqueda A*, que se validará para el diseño real del nivel antes de implementarse. NavMeshPlus puede reevaluarse si aparece un caso concreto que justifique navegación de superficie.

## Verificaciones realizadas

- Unity Editor resolvió el paquete y actualizó `packages-lock.json`; la caché local contiene Behavior 1.0.17 y App UI 2.2.3.
- `Editor.log` registra compilación Tundra exitosa, incluida `Assembly-CSharp` y `Assembly-CSharp-Editor`, y la importación de los ensamblados de Behavior. Esto verifica compilación de scripts en el Editor.
- `dotnet build InnerAbyss2D.slnx --no-restore` no pudo completar: falta el archivo generado `Temp/obj/Assembly-CSharp-Editor/project.assets.json` (NETSDK1004). No equivale a un error de código; esta comprobación externa requiere los assets temporales generados por Unity.
- No se verificó manualmente el editor de Behavior Graph ni se creó un grafo de prueba. No hubo Play Mode: la instalación del paquete no implementa ni valida el comportamiento del compañero.
- DOTween está presente bajo `Assets/DOTween`; Cinemachine 3.1.7 sigue resuelto. No se reinstalaron ni actualizaron.
- No se agregó NavMeshPlus ni AI Navigation. No se ejecutó push ni commit. Se conservaron los cambios preexistentes de Fase 2 y menús en la rama activa.

## Comprobación manual sugerida en Unity

1. Esperar a que termine la importación/compilación y confirmar Console sin errores.
2. En **Window > Package Management > Package Manager**, comprobar que **Behavior** muestre versión 1.0.17.
3. Abrir el editor de Behavior Graph desde el menú **Assets > Create > Behavior** (la ubicación puede variar según versión del paquete), crear un grafo vacío de prueba si se necesita verificar la interfaz y cerrarlo sin conectarlo al compañero.
4. No considerar F2-02 completada por estas comprobaciones. Cuando la integración sea una tarea activa, probar en Play Mode seguimiento, saltos entre plataformas, obstáculos, alternancia y que no haya dos controladores de Rigidbody2D.

## Referencias

- [Unity Behavior en el registro oficial](https://packages.unity.com/com.unity.behavior)
- [Manual oficial de Unity Behavior 1.0](https://docs.unity3d.com/Packages/com.unity.behavior@1.0/manual/index.html)
- [Anuncio de Unity Behavior 1.0.16 y soporte Unity 6000.5](https://discussions.unity.com/t/behavior-package-1-0-16-released/1721488)
- [Repositorio y documentación NavMeshPlus](https://github.com/h8man/NavMeshPlus)
- [Manifest de NavMeshPlus](https://raw.githubusercontent.com/h8man/NavMeshPlus/master/package.json)
- [Licencia MIT de NavMeshPlus](https://github.com/h8man/NavMeshPlus/blob/master/LICENSE)
