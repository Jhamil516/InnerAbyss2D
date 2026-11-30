"""Imports the selected SFX (byte copies) and builds the VFX sheets (white luminance, tinted in game) for INNER ABYSS.
Idempotent: rewrites the same outputs. Sources stay untouched in 09_docs."""
import json, os, shutil, sys
from PIL import Image

ROOT = 'A:/Unity_Projects/InnerAbyss2D'
SFX_SRC = ROOT + '/09_docs/Sound_Effects_Library'
VFX_SRC = ROOT + '/09_docs/VFX_Library'
ENH_SRC = ROOT + '/09_docs/Visual_Audio_Enhancements'   # second collection (2026-11-29); only a selection is used
SFX_DST = ROOT + '/Assets/_InnerAbyss2D/Resources/Audio/Sfx'
FX_DST = ROOT + '/Assets/_InnerAbyss2D/Resources/Fx'

# ------------------------------------------------------------------------------------------------ SFX
# id: (files, volume, pitch jitter, min interval s, max voices, bus)
B_SFX, B_UI, B_AMB = 'sfx', 'ui', 'ambient'
SFX = {
    # movement
    'step.soft':        (['Movement/footstep_grass_000.ogg', 'Movement/footstep_grass_001.ogg', 'Movement/footstep_grass_002.ogg'], .22, .07, .09, 2, B_SFX),
    'step.firm':        (['Movement/footstep00.ogg', 'Movement/footstep01.ogg'], .3, .07, .09, 2, B_SFX),
    'step.muffled':     (['Movement/footstep_carpet_000.ogg', 'Movement/footstep_carpet_001.ogg'], .38, .07, .09, 2, B_SFX),
    'jump.cero':        (['Characters/Cero/cloth1.ogg', 'Characters/Cero/cloth2.ogg'], .42, .06, .08, 2, B_SFX),
    'jump.kael':        (['Characters/Kael/cloth3.ogg', 'Characters/Cero/cloth1.ogg'], .42, .05, .08, 2, B_SFX),
    'jump.air':         (['Movement/phaseJump1.ogg', 'Movement/phaseJump3.ogg'], .3, .04, .08, 2, B_SFX),
    'jump.triple':      (['Movement/phaseJump2.ogg'], .38, .03, .08, 1, B_SFX),
    'land':             (['Movement/impactGeneric_light_000.ogg', 'Movement/impactGeneric_light_001.ogg'], .36, .08, .1, 2, B_SFX),
    'land.heavy':       (['Movement/impactPunch_medium_002.ogg'], .4, .06, .15, 1, B_SFX),
    'dash':             (['Abilities/phaseJump4.ogg'], .32, .06, .1, 2, B_SFX),
    'membrane':         (['Movement/slime_000.ogg'], .38, .08, .12, 2, B_SFX),
    'hurt.cero':        (['Characters/Cero/impactSoft_medium_000.ogg'], .62, .05, .1, 1, B_SFX),
    'hurt.kael':        (['Characters/Kael/impactSoft_medium_001.ogg'], .62, .05, .1, 1, B_SFX),
    'death.player':     (['Abilities/phaserDown1.ogg'], .5, .0, .5, 1, B_SFX),
    'respawn':          (['Abilities/powerUp1.ogg'], .34, .0, .5, 1, B_SFX),
    # combat
    'sword.draw':       (['Combat/drawKnife1.ogg', 'Combat/drawKnife2.ogg', 'Characters/Kael/metalClick.ogg'], .45, .05, .15, 1, B_SFX),
    'sword.swing':      (['Combat/knifeSlice.ogg', 'Combat/knifeSlice2.ogg'], .4, .08, .06, 3, B_SFX),
    'hit.flesh':        (['Enemies/squishsplat_impact.mp3', 'Combat/impactPunch_medium_000.ogg', 'Combat/impactPunch_medium_001.ogg'], .5, .08, .05, 3, B_SFX),
    'hit.armor':        (['Combat/impactMetal_light_000.ogg'], .5, .07, .06, 2, B_SFX),
    'block':            (['Combat/impactMetal_medium_000.ogg'], .52, .06, .08, 2, B_SFX),
    'parry':            (['Bosses/Final_Duel/impactMetal_heavy_000.ogg'], .62, .04, .08, 2, B_SFX),
    'parry.perfect':    (['Combat/impactBell_heavy_000.ogg'], .48, .02, .25, 1, B_SFX),
    'guard.break':      (['Bosses/Final_Duel/impactGlass_heavy_000.ogg'], .52, .04, .15, 1, B_SFX),
    'clash':            (['Bosses/Final_Duel/impactMetal_heavy_000.ogg', 'Combat/impactGlass_light_000.ogg'], .58, .05, .08, 2, B_SFX),
    'enemy.death':      (['Enemies/squish_01.mp3', 'Enemies/squish_02.mp3', 'Enemies/squish_03.mp3'], .5, .08, .06, 3, B_SFX),
    'enemy.windup':     (['Enemies/creak1.ogg'], .32, .1, .2, 2, B_SFX),
    'enemy.windup.blade': (['Bosses/Threshold_Guardian/drawKnife3.ogg'], .34, .08, .2, 2, B_SFX),
    'enemy.shot':       (['Enemies/laserSmall_000.ogg'], .3, .1, .08, 3, B_SFX),
    'enemy.flyer':      (['Enemies/spaceTrash1.ogg'], .22, .1, .6, 1, B_SFX),
    # abilities
    'cero.pulse':       (['Abilities/zap1.ogg'], .4, .04, .2, 1, B_SFX),
    'cero.rupture.charge': (['Abilities/powerUp2.ogg'], .38, .03, .2, 1, B_SFX),
    'cero.rupture':     (['Abilities/lowFrequency_explosion_000.ogg'], .55, .03, .2, 1, B_SFX),
    'cero.infiltrate':  (['Movement/slime_000.ogg'], .45, .06, .15, 1, B_SFX),
    'kael.barrier':     (['Abilities/forceField_000.ogg'], .48, .03, .2, 1, B_SFX),
    'kael.barrier.hit': (['Combat/impactGlass_light_000.ogg'], .42, .08, .06, 2, B_SFX),
    'kael.purify':      (['Abilities/phaserUp1.ogg'], .42, .04, .2, 1, B_SFX),
    'kael.impact':      (['Bosses/Crimson_Sentinel/lowFrequency_explosion_001.ogg'], .6, .03, .2, 1, B_SFX),
    'kael.injection':   (['Bosses/Spore_Mother/heartbeat_fast_0.wav'], .5, .0, .4, 1, B_SFX),
    'energy.surge':     (['Cinematics/forceField_002.ogg'], .45, .03, .3, 1, B_SFX),
    'synchrony':        (['Abilities/powerUp1.ogg'], .45, .0, .5, 1, B_SFX),
    # bosses (layered on the procedural cues of BossAudio2D)
    'boss.step':        (['Bosses/Crimson_Sentinel/impactSoft_heavy_000.ogg'], .62, .06, .12, 2, B_SFX),
    'boss.slam':        (['Bosses/Crimson_Sentinel/lowFrequency_explosion_001.ogg'], .62, .04, .15, 2, B_SFX),
    'boss.crash':       (['Environments/Act_04/explosionCrunch_000.ogg'], .55, .05, .15, 2, B_SFX),
    'boss.roots':       (['Bosses/Spore_Mother/creak2.ogg', 'Environments/Act_02/creak3.ogg'], .45, .08, .2, 2, B_SFX),
    'boss.spores':      (['Bosses/Spore_Mother/forceField_001.ogg'], .42, .05, .2, 2, B_SFX),
    'boss.dash':        (['Bosses/Threshold_Guardian/phaserUp3.ogg'], .4, .05, .12, 2, B_SFX),
    'boss.guard':       (['Bosses/Threshold_Guardian/impactBell_heavy_001.ogg'], .45, .02, .25, 1, B_SFX),
    'boss.energy':      (['Bosses/Final_Duel/zap2.ogg'], .42, .04, .25, 1, B_SFX),
    'boss.death':       (['Cinematics/explosionCrunch_002.ogg'], .55, .0, .5, 1, B_SFX),
    'boss.phase':       (['Cinematics/phaserUp4.ogg'], .5, .0, .5, 1, B_SFX),
    # second collection: a creature roar layered over the synthesised roar of the Crimson Sentinel, and a slow
    # breath for the Spore Mother in her calm moments (both pending human listening)
    'boss.roar.sentinel': (['Enhancements/Crimson_Sentinel/roar_02.ogg'], .5, .04, .3, 1, B_SFX),
    'boss.breath':      (['Enhancements/Spore_Mother/ghostbreath.flac'], .45, .04, 1.5, 1, B_SFX),
    'heartbeat.slow':   (['Environments/Act_01/heartbeat_slow_0.wav'], .45, .0, .5, 1, B_SFX),
    # world and cinematics
    'door.open':        (['Cinematics/doorOpen_000.ogg', 'Cinematics/doorOpen_001.ogg'], .42, .04, .3, 1, B_SFX),
    'door.close':       (['Environments/Act_01/doorClose_000.ogg'], .42, .04, .3, 1, B_SFX),
    'collapse':         (['Cinematics/explosionCrunch_001.ogg', 'Environments/Act_04/explosionCrunch_000.ogg'], .5, .05, .25, 2, B_SFX),
    'lab.alarm':        (['Environments/Act_03/error_001.ogg'], .22, .0, .3, 1, B_AMB),
    'lab.machine':      (['Cinematics/computerNoise_001.ogg'], .2, .0, 1.0, 1, B_AMB),
    'energy.release':   (['Cinematics/spaceTrash2.ogg'], .38, .03, .5, 1, B_SFX),
    # ambience (beds loop; accents are one-shots)
    'amb.act1':         (['Environments/Act_01/engineCircular_000.ogg'], .1, .0, 0, 1, B_AMB),
    'amb.act2':         (['Environments/Act_02/spaceEngineLow_000.ogg'], .1, .0, 0, 1, B_AMB),
    'amb.act3':         (['Environments/Act_03/engineCircular_001.ogg'], .07, .0, 0, 1, B_AMB),
    'amb.labs':         (['Environments/Act_03/computerNoise_000.ogg'], .1, .0, 0, 1, B_AMB),
    'amb.act4':         (['Environments/Act_04/spaceEngineLarge_000.ogg'], .09, .0, 0, 1, B_AMB),
    'accent.act1':      (['Environments/Act_01/heartbeat_slow_0.wav', 'Enhancements/Act_01/loop_bubbles_02.ogg',
                          'Enhancements/Act_01/loop_water_02.ogg'], .16, .03, 1, 1, B_AMB),
    'accent.act2':      (['Environments/Act_02/heartbeat_slow_reverb.wav', 'Environments/Act_02/creak3.ogg',
                          'Enhancements/Act_02/moving_leaves_stereo.ogg', 'Enhancements/Act_02/short_wind_sound.wav'], .15, .06, 1, 1, B_AMB),
    'accent.act3':      (['Environments/Act_03/error_001.ogg'], .1, .0, 1, 1, B_AMB),
    'accent.act4':      (['Environments/Act_04/heartbeat_fast_reverb.wav'], .18, .02, 1, 1, B_AMB),
    # interface
    'ui.move':          (['UI/tick_001.ogg'], .35, .04, .04, 2, B_UI),
    'ui.select':        (['UI/select_001.ogg'], .45, .03, .05, 2, B_UI),
    'ui.confirm':       (['UI/confirmation_001.ogg'], .45, .0, .08, 1, B_UI),
    'ui.back':          (['UI/back_001.ogg'], .45, .0, .08, 1, B_UI),
    'ui.open':          (['UI/open_001.ogg'], .42, .0, .1, 1, B_UI),
    'ui.close':         (['UI/close_001.ogg'], .42, .0, .1, 1, B_UI),
    'ui.pickup':        (['UI/pluck_001.ogg'], .5, .05, .05, 2, B_UI),
    'ui.checkpoint':    (['UI/glass_001.ogg'], .45, .0, .5, 1, B_UI),
}

def build_sfx():
    used = sorted({f for v in SFX.values() for f in v[0]})
    os.makedirs(SFX_DST, exist_ok=True)
    for f in used:
        src = os.path.join(ENH_SRC, 'Missing_SFX', f[len('Enhancements/'):]) if f.startswith('Enhancements/') else os.path.join(SFX_SRC, f)
        assert os.path.exists(src), 'missing ' + src
        dst = os.path.join(SFX_DST, f)
        os.makedirs(os.path.dirname(dst), exist_ok=True)
        if not os.path.exists(dst) or open(src, 'rb').read() != open(dst, 'rb').read():
            shutil.copyfile(src, dst)
    bank = {}
    for k, (files, vol, jit, gap, voices, bus) in SFX.items():
        bank[k] = {'files': [os.path.splitext(f)[0] for f in files], 'volume': vol, 'pitch': jit, 'gap': gap, 'voices': voices, 'bus': bus}
    open(os.path.join(SFX_DST, 'sfx_bank.json'), 'w', encoding='utf-8', newline='\n').write(json.dumps({'cues': bank}, indent=1) + '\n')
    all_src = []
    for r, _, fs in os.walk(SFX_SRC):
        for f in fs:
            if f.endswith(('.ogg', '.wav', '.mp3')):
                all_src.append(os.path.relpath(os.path.join(r, f), SFX_SRC).replace('\\', '/'))
    unused = sorted(set(all_src) - {f for f in used if not f.startswith('Enhancements/')})
    print(f'SFX: {len(used)} files imported, {len(unused)} unused: {unused}')

# ------------------------------------------------------------------------------------------------ VFX
def whiten(im, alpha_gain=1.0, gamma=.85):
    """luminance in RGB (white), original alpha (tinted in game by the SpriteRenderer colour)."""
    im = im.convert('RGBA')
    px = im.load()
    w, h = im.size
    out = Image.new('RGBA', (w, h))
    po = out.load()
    for y in range(h):
        for x in range(w):
            r, g, b, a = px[x, y]
            if a == 0: po[x, y] = (0, 0, 0, 0); continue
            l = max(r, g, b) / 255.0
            l = min(1.0, (l ** gamma) * 1.1)
            v = int(l * 255)
            po[x, y] = (v, v, v, min(255, int(a * alpha_gain)))
    return out

def sheet(frames, cols, cell):
    rows = (len(frames) + cols - 1) // cols
    out = Image.new('RGBA', (cols * cell[0], rows * cell[1]), (0, 0, 0, 0))
    for i, f in enumerate(frames):
        f = f.copy()
        f.thumbnail(cell, Image.LANCZOS)
        ox = (i % cols) * cell[0] + (cell[0] - f.size[0]) // 2
        oy = (i // cols) * cell[1] + (cell[1] - f.size[1]) // 2
        out.alpha_composite(f, (ox, oy))
    return out, rows

def grid_frames(path, cols, rows, take=None):
    im = Image.open(path).convert('RGBA')
    cw, ch = im.size[0] // cols, im.size[1] // rows
    fr = [im.crop((c * cw, r * ch, (c + 1) * cw, (r + 1) * ch)) for r in range(rows) for c in range(cols)]
    return [fr[i] for i in take] if take else fr

FX = {}

def emit(name, frames, cols, cell, fps, mode, white=True, alpha_gain=1.0, note=''):
    if white: frames = [whiten(f, alpha_gain) for f in frames]
    img, rows = sheet(frames, cols, cell)
    os.makedirs(FX_DST, exist_ok=True)
    img.save(os.path.join(FX_DST, name + '.png'), optimize=True)
    FX[name] = {'cols': cols, 'rows': rows, 'frames': len(frames), 'fps': fps, 'mode': mode, 'cellW': cell[0], 'cellH': cell[1], 'note': note}

def build_vfx():
    V = VFX_SRC
    puffs = [Image.open(f'{V}/Movement/White_Puff/whitePuff{i:02d}.png').convert('RGBA') for i in (0, 3, 6, 9, 12, 15, 18, 21)]
    emit('fx_puff', puffs, 4, (128, 128), 0, 'variant', white=False, note='Kenney Smoke Particles, White Puff (8 of 25 variants)')
    flashes = [Image.open(f'{V}/Kael/Parry/Flash/flash{i:02d}.png').convert('RGBA') for i in range(0, 9, 2)]
    emit('fx_flash', flashes, 5, (128, 128), 0, 'variant', note='Kenney Smoke Particles, Flash (5 of 9 variants), whitened')
    blasts = [Image.open(f'{V}/Environment/Destruction/Explosion/explosion{i:02d}.png').convert('RGBA') for i in range(0, 9, 2)]
    emit('fx_blast', blasts, 5, (128, 128), 0, 'variant', note='Kenney Smoke Particles, Explosion (5 of 9 variants), whitened')
    emit('fx_wave', grid_frames(f'{V}/Kael/Shield/Effect95.png', 4, 4), 4, (128, 128), 24, 'flipbook', note='Soluna Effect95 ring, whitened')
    emit('fx_ringspark', grid_frames(f'{V}/Cero/Viral_Energy/particlefx_13.png', 8, 8, list(range(0, 64, 4))), 4, (128, 128), 24, 'flipbook', note='para particlefx 13, 16 of 64 frames, whitened')
    emit('fx_burst', grid_frames(f'{V}/Cero/Organic_Rupture/Explosion03.png', 4, 4), 4, (128, 128), 24, 'flipbook', note='Soluna Explosion03, whitened')
    emit('fx_sparks', grid_frames(f'{V}/Combat_Impacts/sparks_effect.png', 1, 12), 4, (64, 64), 30, 'flipbook', note='rubberduck sparks, whitened')
    emit('fx_glow', grid_frames(f'{V}/Kael/Cyan_Energy/light_glow_effect.png', 1, 10), 5, (64, 64), 30, 'flipbook', note='rubberduck light glow, whitened')
    emit('fx_splash', grid_frames(f'{V}/Environment/Organic_Particles/Effect47.png', 4, 4), 4, (128, 128), 24, 'flipbook', alpha_gain=2.2, note='Soluna Effect47 spray, alpha x2.2, whitened')
    emit('fx_column', grid_frames(f'{V}/Cero/Dash/teleporter_01.png', 8, 8, list(range(8, 64, 4))), 7, (128, 128), 24, 'flipbook', note='para teleporter 01, 14 frames, whitened')
    slash = [Image.open(f'{V}/Cero/Sword_Attacks/Sword_Fire/spell_decap_1_zoomblur_{i}.png').convert('RGBA') for i in (4, 7, 10, 12, 14, 16, 18, 20, 23, 26, 29, 32)]
    emit('fx_slash', slash, 4, (186, 83), 30, 'flipbook', alpha_gain=3.0, note='Mikodrak 2D Spell Effects, Sword Fire, 12 of 35 frames, alpha x3, whitened')
    dis = [Image.open(f'{V}/Cinematics/Disintegrate/disintegrate{i:02d}.png').convert('RGBA') for i in range(11)]
    emit('fx_disintegrate', dis, 4, (63, 83), 14, 'flipbook', note='superjoe electrical disintegration, whitened')
    bub = grid_frames(f'{V}/Environment/Organic_Particles/air_bubbles_01.png', 8, 8, [40])
    emit('fx_bubbles', bub, 1, (128, 128), 0, 'variant', alpha_gain=2.2, note='para air bubbles 01, one frame, alpha x2.2, whitened')
    build_enhancements()
    open(os.path.join(FX_DST, 'fx_bank.json'), 'w', encoding='utf-8', newline='\n').write(json.dumps({'fx': FX}, indent=1) + '\n')
    print('VFX:', ', '.join(f"{k}({v['frames']})" for k, v in FX.items()))

# ------------------------------------------------------------------------------------------------ second collection
def smoothstep(e0, e1, x):
    import numpy as np
    t = np.clip((x - e0) / (e1 - e0), 0.0, 1.0)
    return t * t * (3 - 2 * t)

def ward_shell(path, cell=128):
    """A forcefield frame (tileable grey weave, no alpha) shaped into a bubble: strong rim, faint interior, so the
    character inside stays readable. White; tinted cyan in game."""
    import numpy as np
    im = Image.open(path).convert('L').resize((cell, cell), Image.LANCZOS)
    lum = np.asarray(im, dtype=np.float32) / 255.0
    y, x = np.mgrid[0:cell, 0:cell].astype(np.float32)
    r = np.hypot((x + .5) / cell * 2 - 1, (y + .5) / cell * 2 - 1)
    rim = smoothstep(.62, .9, r) * (1 - smoothstep(.93, 1.0, r))
    disc = 1 - smoothstep(.9, 1.0, r)
    weave = np.clip((lum - .25) / .6, 0, 1) ** 1.3
    a = disc * (.16 + .84 * rim) * (.35 + .65 * weave)
    a = np.clip(a * 1.25, 0, 1)
    v = (200 + 55 * weave).astype(np.uint8)
    out = np.dstack([v, v, v, (a * 255).astype(np.uint8)])
    return Image.fromarray(out, 'RGBA')

def components(path, min_px=2000):
    """Splits a sheet of separate shapes (the slash sheets) into one crop per shape, left to right, top to bottom.
    The shapes touch through faint feathering, so cores (opaque, eroded) seed the split and every pixel goes to the
    nearest core."""
    import numpy as np
    from scipy import ndimage
    im = Image.open(path).convert('RGBA')
    px = np.asarray(im)
    a = px[:, :, 3]
    seeds, n = ndimage.label(ndimage.binary_erosion(a > 60, iterations=2))
    big = [i + 1 for i in range(n) if (seeds == i + 1).sum() >= min_px]
    seeds = np.where(np.isin(seeds, big), seeds, 0)
    _, (iy, ix) = ndimage.distance_transform_edt(seeds == 0, return_indices=True)
    owner = np.where(a > 0, seeds[iy, ix], 0)
    shapes = []
    for k in big:
        ys, xs = np.nonzero(owner == k)
        shapes.append((ys.min(), xs.min(), ys.max() + 1, xs.max() + 1, k))
    shapes.sort(key=lambda b: (b[0] // 80, b[1]))
    out = []
    for (y0, x0, y1, x1, k) in shapes:
        m = px[y0:y1, x0:x1].copy()
        m[:, :, 3] = np.where(owner[y0:y1, x0:x1] == k, m[:, :, 3], 0)
        out.append(Image.fromarray(m, 'RGBA'))
    return out

def melt_mask(path, size=256):
    """A melt transition frame (black/white, no alpha) as a smooth alpha mask for a SpriteMask."""
    from PIL import ImageFilter
    im = Image.open(path).convert('L').resize((size, size), Image.BICUBIC).filter(ImageFilter.GaussianBlur(2.2))
    out = Image.new('RGBA', (size, size), (255, 255, 255, 0))
    out.putalpha(im)
    return out

def build_enhancements():
    E = ENH_SRC + '/Advanced_VFX'
    # Kael's ward: the 33-frame forcefield loop as a bubble (looped while the ward lasts)
    shells = [ward_shell(f'{E}/Kael_Forcefield_Loop/magic{i:02d}.png') for i in range(1, 34)]
    emit('fx_ward_loop', shells, 6, (128, 128), 20, 'flipbook', white=False,
         note='zookeeper seamless looping forcefield (CC0), 33 frames shaped into a bubble: strong rim, faint interior')
    # its gate: the barrier sheet closes (a capsule that collapses into a line); reversed, it opens
    gate = grid_frames(f'{E}/Kael_Barrier/barrier000.png', 5, 5)[::2]
    emit('fx_ward_close', gate, 5, (160, 160), 26, 'flipbook', note='gfroad barrier sprite sheet (CC0), 13 of 25 frames, whitened')
    emit('fx_ward_open', gate[::-1], 5, (160, 160), 26, 'flipbook', note='gfroad barrier sprite sheet (CC0) reversed, 13 of 25 frames, whitened')
    # sword cuts: six crescents of the high-resolution slash sheets, one random per swing (they fade, never linger)
    cuts = components(f'{E}/Slash_Sheets/Jab Sheet.png') + components(f'{E}/Slash_Sheets/Leap Sheet.png')
    assert len(cuts) == 6, len(cuts)
    emit('fx_cut', cuts, 3, (320, 136), 0, 'variant', note='MetaShinryu high resolution slash effects (CC0), 6 crescents, whitened')
    # the melt transition as an alpha mask (Cero's last fade in the ending of Kael), from whole (14) to nothing (0)
    melt = [melt_mask(f'{ENH_SRC}/Destruction/Melt_Mask/Melt01-{i:02d}-128x128.png') for i in range(15, 0, -1)]
    emit('fx_melt', melt, 4, (256, 256), 0, 'flipbook', white=False,   # 4 columns: 1024x1024, the import limit
         note='Screaming Brain Studios Animated Transitions, Melt (CC0), 15 frames as alpha masks: whole to nothing')

if __name__ == '__main__':
    build_sfx()
    build_vfx()
