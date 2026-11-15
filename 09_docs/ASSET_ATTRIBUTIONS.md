# Atribuciones y procedencia de recursos

## Acto I — Mar Carmesí (8 de noviembre de 2026)

Los recursos de entorno temporales de `Assets/_InnerAbyss2D/Art/Environments/Act1/` fueron generados originalmente para este proyecto con la herramienta integrada de generación de imágenes. No se incorporaron assets externos ni se usaron referencias de videojuegos protegidos.

- `Act1_CrimsonSea_Background.png` — fondo ilustrado de cavernas biológicas; 2172 × 724.
- `Act1_CrimsonSea_DistantLayer.png` — capa distante de células y vasos; 1774 × 887.
- `Act1_TissuePlatform.png` — superficie de plataforma orgánica con transparencia; 2172 × 724.

Los clips de ambiente y efectos se sintetizan localmente por `Act1ProceduralAudio2D.cs` en tiempo de ejecución; no contienen muestras descargadas ni composiciones de terceros.

Estos recursos son provisionales y deberán revisarse antes de incluirse en la distribución final.

## Armas provisionales de Cero y Kael (8 de noviembre de 2026)

`Art/Weapons/Act1/Cero_SisterSword.png` (marfil y jade) y `Kael_SisterSword.png` (marfil y carmesí) son ilustraciones originales generadas para este proyecto. No proceden de assets externos ni representan armas definitivas. Ambos PNG son RGBA, 2172 × 724, con transparencia alfa.

## Centinela Carmesí (9 de noviembre de 2026)

`Art/Enemies/Sentinel/CrimsonSentinel_Test.png` es una ilustración original temporal generada para el enemigo del Acto I. PNG RGBA con transparencia auténtica; no contiene assets de terceros. No sustituye el arte final ni modifica la lógica del centinela.

## Hordas y poderes provisionales del Acto I (9 de noviembre de 2026)

Cinco ilustraciones originales provisionales generadas con ImageGen para la expansión de `SC_Act1_Prototype`:
- `Art/Enemies/Waves/CorruptedFragment_Test.png` — fragmento infectado carmesí/violeta con núcleo jade.
- `Art/Enemies/Waves/MacrophageTracker_Test.png` — depredador inmunitario flotante marfil/coral con zarcillos.
- `Art/Enemies/Waves/SporeWisp_Test.png` — espectro/saco de espora violeta y jade.
- `Art/VFX/Powers/Cero_MutagenicPulse_Test.png` — anillo VFX orgánico verde jade.
- `Art/VFX/Powers/Kael_ProtectiveWard_Test.png` — escudo orgánico marfil y carmesí.

Solicitudes de generación: transparencia alfa, personaje/efecto aislado, estilo ilustrado orgánico 2D, bordes limpios, no pixel art. Son pruebas, no sprites finales ni recursos externos. Ver `ACT1_EXPANSION_REPORT.md`.

## Interfaz temática y objetos de mundo provisionales (10 de noviembre de 2026)

- `Resources/UI/Abyss/*.png` y `Resources/World/*.png` — **generados por código** (Python/PIL, formas procedurales originales: esferas, marcos de espinas y hojas, iconos de poderes, paneles, barra de jefe, recolectables, santuario, núcleo, NPC celular, membrana, placa y válvula). No contienen recursos de terceros ni de otros videojuegos. **Provisionales**: sustituibles por arte final con el mismo nombre de archivo.
- `portrait_cero.png` / `portrait_kael.png` — recortes circulares de las cabezas de perfil de `Art/Characters/{Cero,Kael}/Source/*_Parts_Reference.png` (arte de referencia del propio proyecto), con fondo enmascarado.
- Tipografías bajo **SIL Open Font License 1.1** (licencia copiada junto a cada archivo):
  - `Resources/Fonts/Cinzel.ttf` — Cinzel, © 2020 The Cinzel Project Authors. Fuente: github.com/google/fonts (ofl/cinzel). Licencia: `Cinzel_OFL.txt`.
  - `Resources/Fonts/AlegreyaSans-Regular.ttf` — Alegreya Sans, © 2013 The Alegreya Sans Project Authors. Fuente: github.com/google/fonts (ofl/alegreyasans). Licencia: `AlegreyaSans_OFL.txt`.


## Piezas de rig de Cero y Kael (10 de noviembre de 2026)

`Resources/Characters/{Cero,Kael}/*.png` se extrajeron por código (Python/SciPy) de `Art/Characters/{Cero,Kael}/Source/*_Parts_Reference.png`, el arte de referencia del propio proyecto, y de las espadas `Art/Weapons/Act1/*_SisterSword.png`. No se añadió arte externo. El proceso consistió en recortar, eliminar etiquetas y fondo, des-premultiplicar el mate y reescalar. La autoría y la licencia son las de esas fuentes.


## Incremento 4 (11 de noviembre de 2026)

- **Enemigos:**
  - Ilustraciones existentes, animadas por deformación de malla.
  - `Resources/Enemies/immune_sentinel.png`: recoloreado por código del Centinela Carmesí del proyecto.
  - `immune_shield.png`, `floating_parasite.png`, `boss_projectile.png`, `acid_puddle.png`, `shockwave.png` y `alert.png`: dibujados por código (PIL), originales y provisionales.
- **Mundo:** `Resources/World/tile_*.png`, `deco_*.png` y `fx_*.png`, generados por código (ruido periódico y formas), originales y provisionales.
- **Menú:**
  - `menu_bg.png` y `menu_far.png`: copias reescaladas del arte del Acto I del proyecto.
  - `menu_heroes.png`: renderizado desde los rigs de Cero y Kael.
  - `menu_logo.png`: Cinzel (OFL) con ornamentos dibujados por código.


## Incremento 5 (11 de noviembre de 2026)

- `Resources/World/gate_veil.png`, `gate_dense.png`, `gate_cyst.png` y `mover_bladder.png`: dibujados por código (PIL), originales y provisionales.
- Poses nuevas de Cero y Kael: datos de animación sobre sus rigs existentes; no hay arte nuevo de personajes.


## Incremento 6 (11 de noviembre de 2026)

- `Resources/Characters/CrimsonSentinel/*.png`: piezas recortadas por código de la ilustración del proyecto `CrimsonSentinel_Test.png`, más las tapas de articulación dibujadas por código.
- `torso_cracks.png` y `core.png`: dibujados por código (PIL), originales.
- `Resources/World/membrane_gate.png`: redibujado por código (original); sustituye la versión rectangular anterior.
- `Resources/World/shard.png`: dibujado por código (original).
- Audio del jefe: sintetizado en tiempo de ejecución por `BossAudio2D` (original, sin muestras).


## Increment 7 (14 Nov 2026)
- `Resources/World/Terrain/*`, `Resources/World/Layers/*`, `deco_sac.png`, `deco_tendrils.png`: generated in code (NumPy/SciPy/PIL), original. Provisional until reviewed.
- Heartbeat/swell/chime audio: synthesised at runtime, original.


## Incremento 8 (15 nov 2026)
- `Resources/World/Terrain/mass.png`, `flesh_rim.png`, `surface_glow.png`, `nodule.png`, `cavity.png`: generados por código, originales.
- `Resources/Characters/{Cero,Kael}/crest.png` y `head.png`: recortados del arte existente del proyecto (cresta separada de la cabeza).
