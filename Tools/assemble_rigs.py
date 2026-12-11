#!/usr/bin/env python3
"""Majapahit Tycoon cut-out rig assembler (Priority Pack 1).

Reads the sliced rig parts in Assets/_Project/Art/Characters/Rigs/<Character>/ and writes <Character>_Rig.json next
to them: a joint hierarchy in rest pose (A-pose for humanoids, a horizontal chain for worms) that the Unity menu
"Majapahit Tycoon/6. Build Cut-out Rig Prefabs" turns into prefabs animated by CutoutRig25D.

Usage:  python3 assemble_rigs.py --art ../Assets/_Project/Art [--preview out_dir]
Needs:  pip install pillow numpy

Units in the JSON are "sprite units" (pixels / 100, matching the importer's 100 PPU for Characters/Rigs);
the Unity builder scales the root so the character stands TARGET_HEIGHT units tall. +y is up, the origin is
between the feet. Positions are each joint's local position in its parent joint's space.
"""
import argparse, json, math, os
import numpy as np
from PIL import Image

PPU = 100.0

# Per-character settings. weapon_hand: which hand holds the weapon (L = screen left).
# flip: limb parts whose joint end was detected at the wrong end (overrides after visual review).
CHARACTERS = {
    'Bhayangkara':    {'kind': 'humanoid', 'height': 1.75, 'weapon_hand': 'R', 'weapon_scale': 2.3, 'flip': []},
    'Pemanah':        {'kind': 'humanoid', 'height': 1.70, 'weapon_hand': 'L', 'weapon_scale': 1.7, 'flip': []},
    'Brahmana':       {'kind': 'humanoid', 'height': 1.72, 'weapon_hand': 'R', 'weapon_scale': 0.8, 'flip': []},
    'Tabib':          {'kind': 'humanoid', 'height': 1.62, 'weapon_hand': 'R', 'weapon_scale': 0.8, 'flip': []},
    'ForestTuyul':    {'kind': 'humanoid', 'height': 1.30, 'weapon_hand': 'R', 'weapon_scale': 1.4, 'flip': []},
    'LimestoneGolem': {'kind': 'humanoid', 'height': 1.80, 'weapon_hand': None, 'flip': []},
    'MarshLeech':     {'kind': 'worm', 'height': 0.90},
}

# Draw order (higher = in front). The off-hand arm (L) sits in front; the R arm behind the torso.
ORDER = {'UpperArmR': 1, 'LowerArmR': 2, 'HandR': 3, 'ThighL': 4, 'ThighR': 4, 'ShinFootL': 5, 'ShinFootR': 5,
         'Pelvis': 6, 'Torso': 7, 'Head': 9, 'UpperArmL': 10, 'LowerArmL': 11, 'HandL': 12, 'Weapon': 13}


def load(path):
    a = np.asarray(Image.open(path).convert('RGBA'))
    return a


def alpha_pts(a):
    ys, xs = np.where(a[..., 3] > 64)
    return np.stack([xs, ys], 1).astype(np.float64)


def limb_axis(a, force_vertical=False):
    """Long axis of a limb: (proximal_px, distal_px, length) in the image's pixel frame (y down)."""
    pts = alpha_pts(a)
    c = pts.mean(0)
    if force_vertical:
        d = np.array([0.0, 1.0])
    else:
        cov = np.cov((pts - c).T)
        w, v = np.linalg.eigh(cov)
        d = v[:, 1]
    proj = (pts - c) @ d
    lo, hi = proj.min(), proj.max()
    e0, e1 = c + d * lo, c + d * hi
    # proximal = upper end for near-vertical parts; for near-horizontal parts the thicker end
    if abs(d[1]) >= 0.6 or force_vertical:
        prox, dist = (e0, e1) if e0[1] < e1[1] else (e1, e0)
    else:
        band = 0.2 * (hi - lo)
        t0 = (proj < lo + band).sum(); t1 = (proj > hi - band).sum()
        prox, dist = (e0, e1) if t0 >= t1 else (e1, e0)
    return prox, dist, float(np.linalg.norm(dist - prox))


def sprite_center(a):
    return np.array([a.shape[1] / 2.0, a.shape[0] / 2.0])


def to_units(v_img):
    """image-frame vector (px, y down) -> Unity units (y up)."""
    return [round(float(v_img[0]) / PPU, 4), round(float(-v_img[1]) / PPU, 4)]


def rot(v, deg):
    r = math.radians(deg)
    return np.array([v[0] * math.cos(r) - v[1] * math.sin(r), v[0] * math.sin(r) + v[1] * math.cos(r)])


class Joint:
    def __init__(self, name, parent, world_px, angle_deg, sprite, sprite_offset_px, order, scale=1.0):
        self.name, self.parent, self.world, self.angle = name, parent, np.array(world_px, float), angle_deg
        self.sprite, self.offset, self.order, self.scale = sprite, np.array(sprite_offset_px, float), order, scale


def limb_joint(name, parent, joint_world, a, sprite, outward_deg, flip, force_vertical=False):
    """Hang a limb from joint_world so it points straight down (plus a small outward tilt). Returns (joint, distal_world)."""
    prox, dist, length = limb_axis(a, force_vertical)
    if flip: prox, dist = dist, prox
    v = dist - prox                                      # image frame, y down
    cur = math.degrees(math.atan2(v[1], v[0]))           # angle in image frame
    want = 90.0 + outward_deg                            # straight down (+y in image) tilted outward
    angle_img = want - cur                               # rotate sprite by this (image frame, clockwise positive)
    # sprite offset: from joint (prox end, pulled 8% inside the part for overlap) to the sprite centre, in sprite space
    joint_in_sprite = prox + (dist - prox) * 0.08
    offset = sprite_center(a) - joint_in_sprite
    distal_world = joint_world + rot(dist - joint_in_sprite, angle_img)
    # Unity angle is counter-clockwise with y up -> same numeric value as clockwise in a y-down frame, negated twice
    return Joint(name, parent, joint_world, -angle_img, sprite, offset, ORDER.get(name, 5)), distal_world, length


def assemble_humanoid(char, folder, cfg):
    P = lambda n: os.path.join(folder, f'Rig_{char}_{n}.png')
    parts = {n: load(P(n)) for n in ORDER if os.path.exists(P(n))}
    has_blink = os.path.exists(P('HeadBlink'))
    pel, tor, head = parts['Pelvis'], parts['Torso'], parts['Head']
    ph, pw = pel.shape[:2]; th, tw = tor.shape[:2]; hh, hw = head.shape[:2]
    J = []
    # Pelvis: root joint at the hip line centre
    pelvis_c = np.array([0.0, 0.0])
    J.append(Joint('Pelvis', None, pelvis_c, 0.0, 'Pelvis', [0, 0], ORDER['Pelvis']))
    waist = pelvis_c + [0, -0.30 * ph]
    torso_center = waist + [0, -(th * 0.5 - 0.14 * th)]
    J.append(Joint('Torso', 'Pelvis', waist, 0.0, 'Torso', torso_center - waist, ORDER['Torso']))
    neck = torso_center + [0, -th * 0.5 + 0.12 * th]
    head_center = neck + [0, -(hh * 0.5 - 0.16 * hh)]
    J.append(Joint('Head', 'Torso', neck, 0.0, 'Head', head_center - neck, ORDER['Head']))
    shoulder_y = torso_center[1] - th * 0.5 + 0.20 * th
    flips = set(cfg.get('flip', []))
    ends = {}
    for side, sx in (('L', -1), ('R', 1)):
        sh = np.array([sx * tw * 0.36, shoulder_y])
        out = 10.0 * (-sx)  # tilt so the hand moves away from the body (image frame: + = clockwise)
        ua, elbow, _ = limb_joint('UpperArm' + side, 'Torso', sh, parts['UpperArm' + side], 'UpperArm' + side, out, 'UpperArm' + side in flips)
        la, wrist, _ = limb_joint('LowerArm' + side, 'UpperArm' + side, elbow, parts['LowerArm' + side], 'LowerArm' + side, out * 0.6, 'LowerArm' + side in flips)
        hand = parts['Hand' + side]
        hc = np.array([hand.shape[1] / 2.0, hand.shape[0] / 2.0])
        hand_pos = wrist + [sx * 0.0, hand.shape[0] * 0.18]
        hj = Joint('Hand' + side, 'LowerArm' + side, wrist, 0.0, 'Hand' + side, hand_pos - wrist, ORDER['Hand' + side])
        J += [ua, la, hj]
        ends['Hand' + side] = hand_pos
        hip = pelvis_c + [sx * pw * 0.24, 0.30 * ph]
        tg, knee, _ = limb_joint('Thigh' + side, 'Pelvis', hip, parts['Thigh' + side], 'Thigh' + side, 3.0 * (-sx), 'Thigh' + side in flips, force_vertical=True)
        sf, ankle, _ = limb_joint('ShinFoot' + side, 'Thigh' + side, knee, parts['ShinFoot' + side], 'ShinFoot' + side, 0.0, False, force_vertical=True)
        J += [tg, sf]
        ends['Foot' + side] = ankle
    wh = cfg.get('weapon_hand')
    if wh and 'Weapon' in parts:
        w = parts['Weapon']; wh_, ww = w.shape[:2]
        grip = np.array([ww / 2.0, wh_ * 0.62]) if wh_ > 1.8 * ww else np.array([ww / 2.0, wh_ / 2.0])
        ws = cfg.get('weapon_scale', 1.0)
        J.append(Joint('Weapon', 'Hand' + wh, ends['Hand' + wh], 0.0, 'Weapon', (sprite_center(w) - grip) * ws, ORDER['Weapon'], ws))
    return finalize(char, cfg, J, parts, extra={'blinkSprite': 'HeadBlink' if has_blink else None, 'attackSprite': None,
                                                'weaponHand': wh or ''})


def assemble_worm(char, folder, cfg):
    P = lambda n: os.path.join(folder, f'Rig_{char}_{n}.png')
    names = ['Head'] + [f'Segment{i}' for i in range(1, 7)] + ['Tail']
    parts = {n: load(P(n)) for n in names if os.path.exists(P(n))}
    J = []
    cx, prev_w, order, parent = 0.0, None, 20, None
    # Head faces screen-left; the chain runs to the right, each piece overlapping its neighbour by about half.
    for n in names:
        a = parts[n]; h, w = a.shape[:2]
        if prev_w is not None: cx += (prev_w * 0.5 + w * 0.5) * 0.48
        J.append(Joint(n, parent, [cx, -h * 0.5], 0.0, n, [0, 0], order))
        parent, prev_w, order = n, w, order - 1
    return finalize(char, cfg, J, parts, extra={'blinkSprite': 'HeadBlink' if os.path.exists(P('HeadBlink')) else None,
                                                'attackSprite': 'MouthOpen' if os.path.exists(P('MouthOpen')) else None,
                                                'weaponHand': ''})


def bounds(J, parts):
    """World-space (image frame) bbox of every sprite at rest, using each joint's world rotation."""
    pts = []
    for j in J:
        a = parts[j.sprite]; h, w = a.shape[0] * j.scale, a.shape[1] * j.scale
        ang = -j.angle  # absolute Unity angle -> image-frame rotation
        c = j.world + rot(j.offset, ang)
        for cx, cy in ((-w / 2, -h / 2), (w / 2, -h / 2), (-w / 2, h / 2), (w / 2, h / 2)):
            pts.append(c + rot(np.array([cx, cy]), ang))
    pts = np.array(pts)
    return pts.min(0), pts.max(0)


def finalize(char, cfg, J, parts, extra):
    lo, hi = bounds(J, parts)
    feet = np.array([(lo[0] + hi[0]) / 2.0, hi[1]])      # origin: bottom centre
    height_px = hi[1] - lo[1]
    out = []
    for j in J:
        # j.angle is absolute (Unity, CCW); the JSON stores angles and positions relative to the parent joint.
        if j.parent:
            par = next(p for p in J if p.name == j.parent)
            d = j.world - par.world
            local_u = rot(np.array([d[0], -d[1]]), -par.angle) / PPU
            rel = j.angle - par.angle
        else:
            d = j.world - feet
            local_u = np.array([d[0], -d[1]]) / PPU
            rel = j.angle
        out.append({'name': j.name, 'parent': j.parent or '', 'sprite': f'Rig_{char}_{j.sprite}',
                    'localPosition': [round(float(local_u[0]), 4), round(float(local_u[1]), 4)], 'restAngle': round(rel, 2),
                    'spriteOffset': to_units(j.offset), 'spriteScale': round(j.scale, 3), 'order': j.order})
    data = {'character': char, 'kind': cfg['kind'], 'targetHeight': cfg['height'],
            'restHeight': round(height_px / PPU, 4), 'joints': out}
    for k, v in extra.items():
        data[k] = f'Rig_{char}_{v}' if (v and k.endswith('Sprite')) else v
    return data


# ------------------------------------------------------------------ preview (mirrors CutoutRig25D's maths)

def attack_swing(u):
    """Weapon-arm angle over one attack (u = 0..1). Facing +x: wind up backwards (clockwise), strike forwards."""
    if u < 0.3: return -60.0 * (u / 0.3)
    if u < 0.5: return -60.0 + 160.0 * ((u - 0.3) / 0.2)
    return 100.0 * (1.0 - (u - 0.5) / 0.5)


def pose_angles(data, mode, t):
    """Extra rotation per joint (degrees, Unity CCW) + root offset, same formulas as CutoutRig25D."""
    rotd, off = {}, [0.0, 0.0]
    if data['kind'] == 'worm':
        n = 0
        for j in data['joints']:
            rotd[j['name']] = (0.0 if n == 0 else 4.0 * math.sin(t * 6.0 - n * 0.9)); n += 1
        return rotd, off
    s = math.sin(t * 2.0)
    if mode == 'idle':
        off[1] = 0.012 * s
        for side, k in (('L', 1), ('R', -1)): rotd['UpperArm' + side] = 3.0 * s * k
        rotd['Head'] = 1.5 * s
    elif mode == 'walk':
        p = math.sin(t * 9.0)
        rotd.update({'ThighL': 24 * p, 'ThighR': -24 * p, 'ShinFootL': -18 * max(0, -p), 'ShinFootR': -18 * max(0, p),
                     'UpperArmL': -20 * p, 'UpperArmR': 20 * p, 'LowerArmL': 8, 'LowerArmR': 8})
        off[1] = 0.03 * abs(math.cos(t * 9.0))
    elif mode == 'attack':
        arm = 'UpperArm' + (data.get('weaponHand') or 'R')
        u = t % 1.0
        swing = attack_swing(u)
        rotd[arm] = swing; rotd['Torso'] = 6 * math.sin(min(1, u / 0.5) * math.pi)
    return rotd, off


def render(data, parts_dir, mode='rest', t=0.0, scale=0.5):
    imgs = {}
    for j in data['joints']:
        imgs[j['sprite']] = Image.open(os.path.join(parts_dir, j['sprite'] + '.png')).convert('RGBA')
    rotd, off = pose_angles(data, mode, t) if mode != 'rest' else ({}, [0, 0])
    W = 700; H = 700; can = Image.new('RGBA', (W, H), (0, 0, 0, 0))
    world = {}
    for j in data['joints']:
        ang = j['restAngle'] + rotd.get(j['name'], 0.0)
        lp = np.array(j['localPosition'])
        if j['parent']:
            pp, pa = world[j['parent']]
            pos = pp + rot(lp, pa); wa = pa + ang
        else:
            pos = lp + np.array(off); wa = ang
        world[j['name']] = (pos, wa)
    for j in sorted(data['joints'], key=lambda q: q['order']):
        pos, wa = world[j['name']]
        c = pos + rot(np.array(j['spriteOffset']), wa)   # offset already includes the sprite scale
        im = imgs[j['sprite']]
        sc = scale * j.get('spriteScale', 1.0)
        im = im.resize((max(1, int(im.width * sc)), max(1, int(im.height * sc))))
        im = im.rotate(wa, expand=True, resample=Image.BICUBIC)
        px = W / 2 + c[0] * PPU * scale - im.width / 2
        py = H - 60 - c[1] * PPU * scale - im.height / 2
        can.alpha_composite(im, (int(px), int(py)))
    return can


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('--art', default='../Assets/_Project/Art')
    ap.add_argument('--preview', default=None)
    args = ap.parse_args()
    root = os.path.join(args.art, 'Characters', 'Rigs')
    for char, cfg in CHARACTERS.items():
        folder = os.path.join(root, char)
        if not os.path.isdir(folder): print('skip', char); continue
        data = assemble_worm(char, folder, cfg) if cfg['kind'] == 'worm' else assemble_humanoid(char, folder, cfg)
        with open(os.path.join(folder, f'{char}_Rig.json'), 'w') as f: json.dump(data, f, indent=1)
        print(char, 'joints', len(data['joints']), 'rest height', data['restHeight'])
        if args.preview:
            os.makedirs(args.preview, exist_ok=True)
            frames = [render(data, folder, 'rest')] + [render(data, folder, 'walk', t) for t in (0.0, 0.17)] + [render(data, folder, 'attack', t) for t in (0.3, 0.5)]
            strip = Image.new('RGBA', (700 * len(frames), 700), (46, 52, 70, 255))
            for i, fr in enumerate(frames): strip.alpha_composite(fr, (700 * i, 0))
            strip.convert('RGB').resize((350 * len(frames), 350)).save(os.path.join(args.preview, f'{char}_poses.png'))


if __name__ == '__main__':
    main()
