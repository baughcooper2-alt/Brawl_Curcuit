# Shared idle / walk / run / jump keys for the fighter specs. Each function returns a list of animate.py keys, sampled every
# few frames with linear easing so the curves (sines, the feet's stance and swing) come through smoothly.
# Limbs use "off": offsets from where the bind pose has the wrist / ankle, so one gait fits both rigs.
import math

TAU = 2 * math.pi


def smooth(u):
    return u * u * (3 - 2 * u)


def foot(q, stride, duty, lift, toe):
    """A foot at its own phase q (0: it lands in front): on the ground sliding back for `duty` of the cycle, then
    lifting and swinging forward. Returns ("off", foot pitch)."""
    heel = max(0.0, q / duty - 0.55) / 0.45 if q < duty else 1.0  # the heel peels up as the foot goes behind: a push-off
    if q < duty:
        s = q / duty
        strike = max(0.0, 1 - s / 0.3)  # landing on the heel: the ankle settles to the floor over the first part
        return (stride / 2 - stride * s, lift * 0.35 * max(heel, smooth(strike)), 0.0), toe * 0.8 * heel - toe * 0.4 * smooth(strike)
    s = (q - duty) / (1 - duty)
    up = lift * 0.35 * (1 - smooth(min(1, s * 2.5)))
    pitch = toe * 0.8 * (1 - smooth(min(1, s * 2))) + toe * 0.3 * math.sin(math.pi * s)
    land = lift * 0.35 * smooth(max(0.0, s - 0.7) / 0.3)  # (meets the heel strike's height as it lands)
    return (-stride / 2 + stride * smooth(s), max(up, land, lift * math.sin(math.pi * s)), 0.0),         pitch - toe * 0.4 * smooth(max(0.0, s - 0.7) / 0.3)


def gait(frames, stride, duty, lift, drop, bob, lean, yaw, arm_swing, arm_lift=0.0, toe=25, low_at="contact",
         arm_pole=None, extra=None, step=2, foot_len=0.09, heel_len=0.03):
    """A walk or run cycle of `frames` frames (the clip has frames + 1, its last frame its first).
    stride: how far a foot slides back on the ground (m); duty: the share of the cycle a foot is down (under 0.5: a run,
    both feet up between steps); drop / bob: the hips' crouch and their bounce, lowest at each step's contact (a walk) or
    mid-stance (a run, low_at="stance"); lean: forward pitch; yaw: the hips' twist with the legs (the chest turns back);
    arm_swing: wrists forward / back, against the legs. extra(p) adds more pose entries at cycle phase p.
    foot_len / heel_len: ankle to toe tip / heel (m), so a tipped foot's ankle rises enough to keep it out of the floor."""
    keys = []
    for f in range(0, frames, step):
        p = f / frames
        q0 = duty / 2 if low_at == "stance" else 0.0
        k = {"hips": {"at": (0, -drop - bob * (0.5 + 0.5 * math.cos(2 * TAU * (p - q0))), 0),
                      "rot": (lean, yaw * math.cos(TAU * p), 0)},
             "chest": {"rot": (0, -1.4 * yaw * math.cos(TAU * p), 0)}}
        for side, q in (("r", p), ("l", (p + 0.5) % 1)):
            off, pitch = foot(q, stride, duty, lift, toe)
            r = math.radians(pitch)
            clear = foot_len * math.sin(r) if r > 0 else heel_len * math.sin(-r)
            off = (off[0], max(off[1], clear), off[2])
            k["leg." + side] = {"off": off, "foot": (pitch, 0, 0)}
            a = -math.cos(TAU * q) * arm_swing  # the arm goes forward as the other leg does
            arm = {"off": (-a, arm_lift + abs(a) * 0.3, 0)}
            if arm_pole: arm["pole"] = arm_pole[side]
            k["arm." + side] = arm
        if extra: k.update(extra(p))
        keys.append((f, k, "linear"))
    return keys


def idle(frames, breathe, sway, arm=0.01, extra=None, step=3):
    """A breathing loop: the chest rises and the hips settle, the arms drift with it."""
    keys = []
    for f in range(0, frames, step):
        p = f / frames
        b = 0.5 - 0.5 * math.cos(TAU * p)
        k = {"hips": {"at": (0, -breathe * (1 - b), 0), "rot": (0, sway * math.sin(TAU * p), 0)},
             "chest": {"rot": (-2.5 * b, -sway * math.sin(TAU * p), 0)},
             "leg.l": "plant", "leg.r": "plant",
             "arm.r": {"off": (0, arm * b, 0)}, "arm.l": {"off": (0, arm * (1 - b), 0)}}
        if extra: k.update(extra(p))
        keys.append((f, k, "linear"))
    return keys
