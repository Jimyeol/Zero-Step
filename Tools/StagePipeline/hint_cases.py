"""Reference cases for the in-game hint solver (GameplayRegressionTests.HintSolverMatchesReferenceSolver).

usage: python3 -I Tools/StagePipeline/hint_cases.py [out.json] [--seed N]
       (default output: hint_cases.json next to this script, which is where the Unity test looks for it)

Each case is a board (a stage number, or an inline board) plus the drags already played, and whether that
position can still be cleared according to the reference solver zs.py (finger lifts allowed).
The Unity test replays the drags in the real engine, asks the hint solver, and compares:
  - solvable positions must get a hint, and following the hints to the end must clear the board;
  - unsolvable positions must get "no hint" (not a timeout);
  - `releaseRequired` positions can only be cleared by lifting the finger on a TwinLink tile at some point;
  - `mustFinish` positions were easy for the reference solver, so the in-game search must not run out of budget.
"""
import json, os, random, sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import zs

STAGES = os.path.abspath(os.path.join(HERE, '..', '..', 'Assets', 'Resources', 'Stages'))


class Limit(Exception):
    pass


def solvable(S, root, limit, prune=True):
    """True/False, or None when more than `limit` states were needed. Iterative DFS with a memo on S.canon."""
    memo = {}
    count = [0]

    def rec(st):
        key = S.canon(st)
        v = memo.get(key)
        if v is not None:
            return v
        count[0] += 1
        if count[0] > limit:
            raise Limit()
        if prune and S.quick_dead(st):
            memo[key] = False
            return False
        memo[key] = False  # cycles (Charge) count as not solved on this path
        for _, _, o in S.actions(st):
            if o == 'win' or (o != 'dead' and rec(o)):
                memo[key] = True
                return True
        return False

    old = sys.getrecursionlimit()
    sys.setrecursionlimit(100000)
    try:
        return rec(root), count[0]
    except Limit:
        return None, count[0]
    finally:
        sys.setrecursionlimit(old)


def random_position(S, rng, min_moves, max_moves, lift_chance):
    """Plays random legal moves. Returns (strokes, state) with the finger lifted at the end, or None."""
    st = S.initial()
    strokes = [[]]
    target = rng.randint(min_moves, max_moves)
    moves = 0
    while moves < target:
        legal = S.legal_targets(st)
        if not legal:
            return None
        n = rng.choice(legal)
        lifted = bool(strokes[-1]) and rng.random() < lift_chance
        nxt = S.apply(st, n, released=lifted)
        if isinstance(nxt, str):
            return None
        if lifted:
            strokes.append([])
        strokes[-1].append(S.pos[n])
        st = nxt
        moves += 1
    cur, prev, cnt, trig, fks, step = st
    return strokes, (cur, -1, cnt, trig, fks, step)


def strokes_text(strokes):
    return '|'.join(';'.join(f'{x},{y}' for x, y in s) for s in strokes)


def walk_board(rng, w, h, total, cap):
    """A Normal-only board made by walking around and counting visits (the walk is a solution)."""
    x, y = rng.randrange(w), rng.randrange(h)
    visits = {(x, y): 1}
    path = [(x, y)]
    while sum(visits.values()) < total:
        opts = [(x + dx, y + dy) for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))
                if 0 <= x + dx < w and 0 <= y + dy < h and visits.get((x + dx, y + dy), 0) < cap]
        if not opts:
            break
        x, y = rng.choice(opts)
        visits[(x, y)] = visits.get((x, y), 0) + 1
        path.append((x, y))
    board = {'stageID': 0, 'width': w, 'height': h, 'startPoint': {'x': path[0][0], 'y': path[0][1]},
             'cells': [{'x': cx, 'y': cy, 'count': c, 'type': 'Normal'} for (cx, cy), c in sorted(visits.items())]}
    return board, path


def main():
    args = [a for a in sys.argv[1:]]
    seed = 20261129
    if '--seed' in args:
        i = args.index('--seed')
        seed = int(args[i + 1])
        del args[i:i + 2]
    out = args[0] if args else os.path.join(HERE, 'hint_cases.json')
    rng = random.Random(seed)
    cases = []

    def load(n):
        return json.load(open(os.path.join(STAGES, f'stage_{n}.json'), encoding='utf-8'))

    def add(name, stage, board, strokes, ok, release_required, states):
        cases.append({'name': name, 'stage': stage, 'board': json.dumps(board, separators=(',', ':')) if board else '',
                      'strokes': strokes_text(strokes), 'solvable': bool(ok), 'releaseRequired': bool(release_required),
                      'mustFinish': states <= 20000})

    # 1) real stages: random positions off the stored solution, each mechanic represented
    stage_list = [5, 12, 18, 30, 44, 60, 75, 92, 110, 141, 160, 171, 190, 205, 216, 231, 260, 310, 410, 430, 451,
                  500, 640, 702, 850, 990]
    for n in stage_list:
        s = load(n)
        S = zs.Stage(s)
        total = sum(S.count0)
        want = {True: 1, False: 1}
        tries = 0
        while (want[True] or want[False]) and tries < 400:
            tries += 1
            pos = random_position(S, rng, 2, max(3, int(total * 0.6)), 0.15)
            if pos is None:
                continue
            strokes, st = pos
            ok, states = solvable(S, st, 300000)
            if ok is None or not want[ok]:
                continue
            # the pruning in zs.quick_dead is what the game now uses too: check it against plain search when cheap
            plain, _ = solvable(S, st, 60000, prune=False)
            if plain is not None and plain != ok:
                raise SystemExit(f'quick_dead disagrees with plain search on stage {n}: {strokes}')
            want[ok] -= 1
            add(f'stage{n}-{"ok" if ok else "dead"}', n, None, strokes, ok, False, states)

    # 2) positions that can only be cleared by lifting the finger on a TwinLink tile
    found = 0
    for n in range(151, 1001):
        if found >= 6:
            break
        s = load(n)
        if not any((c.get('type') or '') == 'TwinLink' for c in s['cells']) or s.get('phase2', {}).get('cells'):
            continue
        S = zs.Stage(s)
        N = zs.Stage(s, norelease=True)
        total = sum(S.count0)
        for _ in range(60):
            pos = random_position(S, rng, 2, max(3, int(total * 0.7)), 0.2)
            if pos is None:
                continue
            strokes, st = pos
            with_lift, states = solvable(S, st, 100000)
            if not with_lift:
                continue
            without, _ = solvable(N, st, 100000)
            if without is False:
                add(f'stage{n}-lift-required', n, None, strokes, True, True, states)
                found += 1
                break

    # a tiny hand-made board where the lift is required from the very first position
    tiny = {'stageID': 0, 'width': 3, 'height': 2, 'startPoint': {'x': 2, 'y': 0}, 'cells': [
        {'x': 0, 'y': 0, 'count': 3, 'type': 'Normal'}, {'x': 1, 'y': 0, 'count': 1, 'type': 'Normal'},
        {'x': 2, 'y': 0, 'count': 1, 'type': 'Normal'}, {'x': 0, 'y': 1, 'count': 3, 'type': 'Normal'},
        {'x': 1, 'y': 1, 'count': 1, 'type': 'TwinLink', 'linkID': 101},
        {'x': 2, 'y': 1, 'count': 2, 'type': 'TwinLink', 'linkID': 101}]}
    S = zs.Stage(tiny)
    N = zs.Stage(tiny, norelease=True)
    st0 = S.initial()
    assert solvable(S, st0, 100000)[0] is True and solvable(N, st0, 100000)[0] is False
    add('tiny-lift-required', 0, tiny, [], True, True, 100)

    # 3) large Normal-only boards (fever / lab size), a few moves off their solution
    made = 0
    while made < 12:
        board, path = walk_board(rng, 6, 7, 40, 2)
        if sum(c['count'] for c in board['cells']) < 36:
            continue
        S = zs.Stage(board)
        idx = {p: i for i, p in enumerate(S.pos)}
        st = S.initial()
        k = rng.randint(2, 10)
        strokes = [[]]
        good = True
        for p in path[1:k + 1]:
            nxt = S.apply(st, idx[p])
            if isinstance(nxt, str):
                good = False
                break
            strokes[-1].append(p)
            st = nxt
        for _ in range(rng.randint(1, 3)):
            if not good:
                break
            legal = S.legal_targets(st)
            if not legal:
                good = False
                break
            n = rng.choice(legal)
            nxt = S.apply(st, n)
            if isinstance(nxt, str):
                good = False
                break
            strokes[-1].append(S.pos[n])
            st = nxt
        if not good:
            continue
        cur, prev, cnt, trig, fks, step = st
        ok, states = solvable(S, (cur, -1, cnt, trig, fks, step), 400000)
        if ok is None:
            continue
        add(f'walk6x7-{made}-{"ok" if ok else "dead"}', 0, board, strokes, ok, False, states)
        made += 1

    json.dump({'cases': cases}, open(out, 'w', encoding='utf-8'), ensure_ascii=False, indent=0)
    print(f'{len(cases)} cases -> {out}')
    print('  solvable', sum(c['solvable'] for c in cases), 'unsolvable', sum(not c['solvable'] for c in cases),
          'lift required', sum(c['releaseRequired'] for c in cases), 'must finish', sum(c['mustFinish'] for c in cases))


if __name__ == '__main__':
    main()
