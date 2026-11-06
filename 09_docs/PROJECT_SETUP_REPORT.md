# Informe de preparaci?n del proyecto

**Actualizado:** 5 de noviembre de 2026.  
**Proyecto:** Unity 6000.5.5f1, 2D. La validaci?n en Play Mode todav?a requiere intervenci?n manual en Unity.

## Causas encontradas y correcciones incorporadas

- **Referencias a scripts UI perdidas:** `MenuButtonEffects` y otros MonoBehaviours secundarios estaban declarados en archivos cuyo nombre no coincid?a con la clase. Se separaron en archivos propios (`AudioBusSource.cs`, `CharacterHUDView.cs`, `MenuButtonEffects.cs`, `UIHealthBar.cs`, `UIOverlayPanel.cs`) para que Unity los serialice mediante sus GUID de MonoScript. Se eliminaron los componentes faltantes de los Canvas generados y se recrean de forma idempotente.
- **?No cameras rendering?:** Boot y MainMenu no ten?an c?mara persistente. `ProjectSetupBuilder` ahora asegura una c?mara ortogr?fica con tag `MainCamera` en Boot, MainMenu y GameplayBase, reutilizando el objeto si existe. GameplayBase recibe adem?s Cinemachine Brain.
- **M?s de una Global Light 2D al reparar:** la escena de trabajo `SampleScene` pod?a permanecer cargada durante apertura aditiva. El reparador desactiva temporalmente Global Lights de las otras escenas durante la reparaci?n y restaura sus estados al finalizar.
- **Advertencias de acciones de puntero:** Point, Click, RightClick, MiddleClick, ScrollWheel y las acciones tracked ahora son Pass-Through; Navigate es Pass-Through Vector2; Submit y Cancel son Button.
- **Propiedad de acciones UI:** el m?dulo usa `Assets/_InnerAbyss2D/Input/InnerAbyss2D.inputactions`. Las referencias se obtienen solo de acciones pertenecientes al asset y se guardan como `InputActionReference` persistentes en `Input/UIReferences`; no se crean acciones independientes temporales.
- **TextMeshPro:** antes de crear textos el generador comprueba `TMP_Settings.instance` y la fuente predeterminada. Si falta el recurso esencial intenta importar el paquete oficial de TMP; si a?n falta, lanza una excepci?n con la instrucci?n manual `Window > TextMeshPro > Import TMP Essential Resources`.
- **Escenas parcialmente guardadas:** el generador repara las escenas existentes en modo aditivo, conserva objetos v?lidos y evita duplicados. Los YAML actuales ya contienen c?maras en las tres escenas y no incluyen el antiguo fileID local `718811666`.

## Estado actual comprobado

- Est?n presentes `SC_Boot`, `SC_MainMenu` y `SC_GameplayBase`.
- `ProjectSettings/EditorBuildSettings.asset` registra las tres escenas habilitadas en orden Boot ? MainMenu ? GameplayBase. `SampleScene` permanece despu?s de ellas.
- MainMenu y GameplayBase contienen EventSystem e `InputSystemUIInputModule`; Boot no contiene UI que requiera EventSystem.
- El asset de acciones incluye Gameplay Move/Jump/Dash/Attack/Defend/Ability/SwitchCharacter/Interact/Synchrony/Pause y UI Point/Click/Navigate/Submit/Cancel m?s las acciones adicionales del m?dulo. Los tipos cumplen los requisitos de puntero/navegaci?n.
- `.gitignore` excluye Library, Temp, Logs, Obj y UserSettings.
- `dotnet build InnerAbyss2D.slnx --no-restore -v:minimal`: compilaci?n correcta, 0 advertencias y 0 errores. Es una comprobaci?n del proyecto C# generado, no sustituye la compilaci?n/importaci?n del Editor Unity.

## Pendiente de validar manualmente en Unity

La captura previa del 5 de noviembre mostr? un error `More than one global light on layer Default for light blend style index 0`, advertencia de script UI faltante y advertencias repetidas por acciones de puntero. El c?digo y assets se corrigieron despu?s de esa captura; todav?a no se ha ejecutado de nuevo el generador en el Editor con esos cambios.

1. Esperar a que Unity termine de importar scripts y `.inputactions`.
2. Ejecutar **Inner Abyss > Build Setup Scenes and Assets** una vez. Si falla por TMP, importar `Window > TextMeshPro > Import TMP Essential Resources` y repetir.
3. Confirmar Console sin Missing Script, error de Global Light ni avisos de tipo de acci?n UI; confirmar referencias de Canvas/EventSystem en Inspector.
4. Ejecutar Play desde SC_Boot: esperar men?, usar New Game, verificar GameplayBase y volver al men? con su bot?n.
5. Confirmar que no aparece `No cameras rendering` y que el men? es visible/navegable con teclado y rat?n.

No se afirma que Play Mode, el recorrido entre escenas o una build Windows hayan sido probados. La checklist oficial y los estados est?n en `TASKS_INNER_ABYSS_2D.md`; PREP-01 a PREP-03 siguen En progreso hasta completar la validaci?n manual.
