# Informe de ampliación jugable — Acto I

Fecha: 9 de noviembre de 2026  
Rama observada: `Feature_FirstPlayable2D`  
Estado: implementación preparada; importación y validación dentro del Editor/Play Mode pendientes.

## Alcance añadido

- Ampliación aditiva de `SC_Act1_Prototype`: prolongación del suelo existente, siete plataformas orgánicas en ruta de ascenso y descenso, límites laterales y zona de caída. Caer por debajo de la ruta presenta la derrota existente; no se añade guardado ni checkpoint nuevo.
- Cuatro detonadores de hordas que instancian diez enemigos en total: Fragmento Corrupto, Rastreador Macrófago y Espectro de Esporas. Los tres usan prefabs separados, sprite ilustrado provisional, Rigidbody2D, Collider2D, `CombatHealth2D`, IA de persecución/ataque y barra de vida.
- Poder provisional de Cero (Q): pulso radial con sprite/VFX, daño y empuje a enemigos.
- Poder provisional de Kael (Q): velo visual que bloquea temporalmente daño hostil. Ambos tienen enfriamiento visible y solo responde el personaje activo.
- HUD de identidad INNER ABYSS con salud del protagonista y compañero, poder activo/icono/enfriamiento, mensajes de oleada y controles. Se reutiliza el HUD existente.
- Las habilidades son prototipos de la vertical slice; no alteran el orden canónico de desbloqueos de la campaña.

## Archivos principales

- `Assets/_InnerAbyss2D/Editor/Act1ExpansionBuilder.cs` — constructor idempotente; solo modifica `SC_Act1_Prototype`, los prefabs Cero/Kael y crea prefabs Wave. No toca las escenas Boot, menú o GameplayBase.
- Nuevos scripts en `Scripts/Gameplay/`: `CharacterPower2D`, `PowerVfx2D`, `IDamageModifier2D`, `WaveEnemy2D`, `EnemyProjectile2D`, `EnemyWaveSpawner2D`, `WorldHealthBar2D`, `FallDeathZone2D`, `HudPulseAnimation2D`.
- `CombatHealth2D`, `Act1Hud2D` y `Act1GameFlow2D` reciben integración para modificador de daño, salud/estado y derrota por caída.
- PNG provisionales: `Art/Enemies/Waves/{CorruptedFragment_Test,MacrophageTracker_Test,SporeWisp_Test}.png` y `Art/VFX/Powers/{Cero_MutagenicPulse_Test,Kael_ProtectiveWard_Test}.png`.

## Procedencia visual

Los cinco PNG son ilustraciones originales generadas para este proyecto con ImageGen; no se usaron recursos externos ni personajes de terceros. Los prompts resumidos fueron: (1) fragmento celular de membrana infectada, cristal carmesí/violeta con núcleo jade; (2) depredador fagocítico flotante marfil/coral con zarcillos y ojo ámbar; (3) saco de espora flotante púrpura/jade con bulbo carmesí; (4) anillo de pulso orgánico jade para Cero; (5) escudo circular biológico marfil/carmesí para Kael. Se solicitaron transparencias y estilo ilustrado 2D, no pixel art. Son activos de prueba, no aprobados como arte final.

## Controles en esta prueba

- A/D: mover; Espacio: saltar; Shift: dash; Tab: cambiar; J/clic: espada; E: interactuar; **Q: poder del personaje activo**. S+Espacio conserva el descenso si el controlador actual lo soporta.

## Verificación realizada y límites

- Inspección estática: acción persistente `Gameplay/Ability` existe como Button en `InnerAbyss2D.inputactions`; escenas, prefabs y scripts de base existen. `git diff --check` detecta whitespace serializado preexistente en prefabs/escena; no se ha normalizado para evitar cambios masivos.
- No se verificó compilación Unity ni Play Mode. El intento del Editor en modo batch se cerró durante el inicio del servicio local de reportes de Unity antes de importar/compilar los scripts. El proceso de Unity terminó y no hay Editor abierto en esta comprobación.
- `dotnet build` tampoco constituye validación alternativa fiable en esta copia: faltan los `project.assets.json` temporales que genera Unity y existe una referencia local ausente al analyzer `Microsoft.Unity.Analyzers.dll`.
- No se declara que oleadas, daño, salto vertical, derrota, cámara o HUD funcionen en runtime todavía. Faltan los `.meta` automáticos/importación y la prueba manual.

## Cómo aplicar y probar

1. Abre el proyecto en Unity 6000.5.5f1 y espera a que termine la importación/compilación. Hay una solicitud pendiente en `Library/InnerAbyss_Act1Expansion.request`; el constructor la procesa automáticamente en modo edición. Si la solicitud no se procesa, usa **Inner Abyss > Apply Act I Expansion (waves, powers, map and HUD)**.
2. Si Console informa que faltan recursos TMP, usa **Window > TextMeshPro > Import TMP Essential Resources**, espera a la importación y ejecuta el constructor de nuevo. El error no se oculta.
3. Abre `SC_Act1_Prototype`, guarda cualquier cambio solicitado por Unity y confirma que Console no tenga errores de compilación/importación ni componentes Missing.
4. En Play Mode prueba movimiento, salto entre las siete plataformas, bajada con S+Espacio y caída bajo el mapa. Verifica que la caída abra derrota y que Reiniciar/menú respondan.
5. Cruza las marcas de oleadas (x aproximada 11.5, 23.8, 39.5 y 63.5); revisa sprites, barras, persecución, ataques, proyectiles, daño y muerte de cada tipo.
6. Con Cero activo pulsa Q junto a enemigos: debe aparecer el pulso y reducir salud. Cambia con Tab a Kael y pulsa Q: debe verse el velo y bloquear daño por su duración. Revisa icono, nombre y enfriamiento HUD. Comprueba que el compañero no active poderes por su cuenta.
7. Repite cambio/seguimiento de cámara durante la ruta y comprueba Console tras derrota, reinicio y regreso.

Las tareas de esta ampliación permanecen **En progreso** hasta que Unity importe/compile y Play Mode satisfaga esos criterios. No se creó commit ni se hizo push.

### Actualización de comprobaciones (9 de noviembre de 2026)

Intenté compilar con `dotnet build InnerAbyss2D.slnx --no-restore`; terminó con NETSDK1004 porque falta `Temp/obj/Assembly-CSharp-Editor/project.assets.json`. El intento de `dotnet restore` también devolvió código 1 sin producir esos recursos temporales. Esto no es una compilación Unity ni permite concluir que los scripts estén correctos.

El proceso de Unity 6000.5.5f1 no llegó a presentar una ventana del proyecto: el arranque previo en batch cayó dentro del servicio local de Build Report y la apertura por Unity Hub tampoco lanzó el Editor. La solicitud automática permanece en `Library/InnerAbyss_Act1Expansion.request`. Por tanto, Unity todavía no ha importado los nuevos scripts/PNG ni ejecutado el constructor. Hay que abrir el proyecto normalmente desde Unity Hub para que procese el marcador; si no lo procesa, ejecutar el menú indicado arriba. No se realizó Play Mode.
