using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 피버 보드·무한 연구소·데일리 챌린지용 즉석 보드 생성기.
/// 무작위 경로를 먼저 걷고, 각 칸을 지난 횟수를 그 칸의 숫자로 적는다.
/// 특수 타일(한방향·십자폭발·순서·짝꿍·가림·충전)을 섞을 때는 매 변환마다 TILE_RULES.md 기준
/// 정밀 시뮬레이터(Verify)로 한 획 풀이 가능 여부를 검증해 100% 풀리는 보드만 반환한다.
/// 같은 시드면 항상 같은 보드가 나온다(데일리·공유용).
/// </summary>
public static class BoardGenerator
{
    public struct SpecialOptions
    {
        public int maxSpecials;
        public bool allowShortCircuit;
        public bool allowCrossBlast;
        public bool allowFixedKnot;
        public bool allowTwinLink;
        public bool allowBlindCurtain;
        public bool allowCharge;

        public bool HasAny => maxSpecials > 0 && (allowShortCircuit || allowCrossBlast || allowFixedKnot || allowTwinLink || allowBlindCurtain || allowCharge);

        public static SpecialOptions None => default;

        public static SpecialOptions DailyEasy => new SpecialOptions
        {
            maxSpecials = 1,
            allowShortCircuit = true,
            allowBlindCurtain = true,
            allowFixedKnot = true
        };

        public static SpecialOptions DailyMedium => new SpecialOptions
        {
            maxSpecials = 2,
            allowShortCircuit = true,
            allowCrossBlast = true,
            allowFixedKnot = true,
            allowTwinLink = true,
            allowBlindCurtain = true
        };

        public static SpecialOptions DailyHard => new SpecialOptions
        {
            maxSpecials = 3,
            allowShortCircuit = true,
            allowCrossBlast = true,
            allowFixedKnot = true,
            allowTwinLink = true,
            allowBlindCurtain = true,
            allowCharge = true
        };

        /// <summary>무한 연구소 층수와 유저 진행도에 맞춰 특수 타일 구성을 정한다.</summary>
        public static SpecialOptions ForLabStage(int labStage, int stageFrontier)
        {
            if (labStage <= 1)
                return None;
            int max = labStage >= 12 ? 3 : (labStage >= 5 ? 2 : 1);
            return new SpecialOptions
            {
                maxSpecials = max,
                allowShortCircuit = true,
                allowCrossBlast = stageFrontier >= 51 || labStage >= 3,
                allowFixedKnot = stageFrontier >= 101 || labStage >= 4,
                allowTwinLink = stageFrontier >= 151 || labStage >= 6,
                allowBlindCurtain = stageFrontier >= 251 || labStage >= 7,
                allowCharge = stageFrontier >= 401 || labStage >= 10
            };
        }
    }

    public struct Settings
    {
        /// <summary>보드 최대 가로·세로(경로가 실제로 쓴 영역만 남긴다).</summary>
        public int maxWidth;
        public int maxHeight;
        /// <summary>숫자 합(= 정답 이동 수 + 1) 목표.</summary>
        public int totalCount;
        /// <summary>한 칸 숫자 상한.</summary>
        public int maxCount;
        /// <summary>최소 칸 수. 못 채우면 다른 시드로 다시 걷는다.</summary>
        public int minCells;

        public static Settings Small => new Settings { maxWidth = 4, maxHeight = 4, totalCount = 12, maxCount = 2, minCells = 7 };
        public static Settings Medium => new Settings { maxWidth = 5, maxHeight = 6, totalCount = 22, maxCount = 3, minCells = 12 };
        public static Settings Large => new Settings { maxWidth = 6, maxHeight = 7, totalCount = 34, maxCount = 3, minCells = 18 };
        /// <summary>연구소 "무거운 판": 좁은 보드에 큰 숫자. 같은 칸을 여러 번 오가야 한다.</summary>
        public static Settings Heavy => new Settings { maxWidth = 3, maxHeight = 4, totalCount = 26, maxCount = 5, minCells = 8 };
        /// <summary>피버 보드: 넓고 숫자가 낮아 한 획으로 시원하게 쓸어 담기 좋다.</summary>
        public static Settings Fever => new Settings { maxWidth = 6, maxHeight = 7, totalCount = 40, maxCount = 2, minCells = 26 };
    }

    public sealed class Result
    {
        public StageData stage;
        /// <summary>시작 칸 다음부터 끝까지의 정답 이동(StageManager.LoadSolutionMoves와 같은 형식).</summary>
        public List<Vector2Int> solution;
        public int seed;
    }

    private const int MaxAttempts = 40;
    private static readonly Vector2Int[] Directions = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };

    public static Result Generate(Settings settings, int seed)
    {
        return Generate(settings, seed, SpecialOptions.None);
    }

    public static Result Generate(Settings settings, int seed, SpecialOptions specials)
    {
        Result best = null;
        for (int attempt = 0; attempt < MaxAttempts; attempt++)
        {
            int attemptSeed = unchecked(seed * 7919 + attempt * 104729);
            Result result = TryWalk(settings, attemptSeed);
            if (result == null)
                continue;
            result.seed = seed;
            if (CountCells(result.stage) >= settings.minCells)
            {
                best = result;
                break;
            }
            if (best == null || CountCells(result.stage) > CountCells(best.stage))
                best = result;
        }
        if (best != null && specials.HasAny)
            ApplySpecialTiles(best, specials, unchecked(seed * 31337 + 17));
        return best;
    }

    private static Result TryWalk(Settings s, int seed)
    {
        int w = Mathf.Max(2, s.maxWidth);
        int h = Mathf.Max(2, s.maxHeight);
        int maxCount = Mathf.Max(1, s.maxCount);
        var random = new System.Random(seed);
        var counts = new int[w, h];
        var path = new List<Vector2Int>(s.totalCount);

        Vector2Int pos = new Vector2Int(random.Next(w), random.Next(h));
        counts[pos.x, pos.y] = 1;
        path.Add(pos);

        var candidates = new List<Vector2Int>(4);
        var weights = new List<float>(4);
        while (path.Count < s.totalCount)
        {
            candidates.Clear();
            weights.Clear();
            Vector2Int previous = path.Count >= 2 ? path[path.Count - 2] : new Vector2Int(-1, -1);
            for (int d = 0; d < Directions.Length; d++)
            {
                Vector2Int next = pos + Directions[d];
                if (next.x < 0 || next.y < 0 || next.x >= w || next.y >= h)
                    continue;
                int c = counts[next.x, next.y];
                if (c >= maxCount)
                    continue;
                // 새 칸을 좋아하고, 막 떠난 칸으로 바로 돌아가는 건 드물게.
                float weight = c == 0 ? 3f : 1f;
                if (next == previous)
                    weight *= 0.25f;
                candidates.Add(next);
                weights.Add(weight);
            }
            if (candidates.Count == 0)
                break;

            pos = candidates[Pick(weights, random)];
            counts[pos.x, pos.y]++;
            path.Add(pos);
        }

        if (path.Count < 2)
            return null;
        return Build(counts, w, h, path);
    }

    private static int Pick(List<float> weights, System.Random random)
    {
        float total = 0f;
        for (int i = 0; i < weights.Count; i++)
            total += weights[i];
        float roll = (float)random.NextDouble() * total;
        for (int i = 0; i < weights.Count; i++)
        {
            roll -= weights[i];
            if (roll <= 0f)
                return i;
        }
        return weights.Count - 1;
    }

    /// <summary>경로가 쓴 영역만 잘라 (0,0) 기준 보드로 만든다.</summary>
    private static Result Build(int[,] counts, int w, int h, List<Vector2Int> path)
    {
        int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;
        foreach (Vector2Int p in path)
        {
            minX = Mathf.Min(minX, p.x);
            minY = Mathf.Min(minY, p.y);
            maxX = Mathf.Max(maxX, p.x);
            maxY = Mathf.Max(maxY, p.y);
        }

        var cells = new List<CellData>();
        for (int x = minX; x <= maxX; x++)
        {
            for (int y = minY; y <= maxY; y++)
            {
                if (counts[x, y] > 0)
                    cells.Add(new CellData { x = x - minX, y = y - minY, count = counts[x, y], type = "Normal" });
            }
        }

        var solution = new List<Vector2Int>(path.Count - 1);
        for (int i = 1; i < path.Count; i++)
            solution.Add(new Vector2Int(path[i].x - minX, path[i].y - minY));

        var stage = new StageData
        {
            stageID = 0,
            width = maxX - minX + 1,
            height = maxY - minY + 1,
            startPoint = new StartPointData { x = path[0].x - minX, y = path[0].y - minY },
            cells = cells.ToArray()
        };
        return new Result { stage = stage, solution = solution };
    }

    private static int CountCells(StageData stage) => stage?.cells?.Length ?? 0;

    // ------------------------------------------------------------------------------------------- 특수 타일 주입 + 정밀 검증
    private enum SpecialKind { ShortCircuit, CrossBlast, FixedKnot, TwinLink, BlindCurtain, Charge }

    private static void ApplySpecialTiles(Result result, SpecialOptions options, int seed)
    {
        if (result?.stage?.cells == null || result.solution == null || result.solution.Count < 4)
            return;

        var rng = new System.Random(seed);
        var pool = new List<SpecialKind>(6);
        if (options.allowShortCircuit) pool.Add(SpecialKind.ShortCircuit);
        if (options.allowCrossBlast) pool.Add(SpecialKind.CrossBlast);
        if (options.allowFixedKnot) pool.Add(SpecialKind.FixedKnot);
        if (options.allowTwinLink) pool.Add(SpecialKind.TwinLink);
        if (options.allowBlindCurtain) pool.Add(SpecialKind.BlindCurtain);
        if (options.allowCharge) pool.Add(SpecialKind.Charge);
        if (pool.Count == 0)
            return;

        // 셔플해서 중복 없이 다양한 특수 타일이 배치되도록 한다.
        for (int i = pool.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (pool[i], pool[j]) = (pool[j], pool[i]);
        }

        Vector2Int startPos = new Vector2Int(result.stage.startPoint.x, result.stage.startPoint.y);
        Vector2Int endPos = result.solution[result.solution.Count - 1];

        // 각 좌표가 경로에서 몇 번째 인덱스(0 = start, 1..L = solution[0..L-1])에 방문되는지 집계한다.
        var fullPath = new List<Vector2Int>(result.solution.Count + 1) { startPos };
        fullPath.AddRange(result.solution);
        var visits = new Dictionary<Vector2Int, List<int>>();
        for (int i = 0; i < fullPath.Count; i++)
        {
            if (!visits.TryGetValue(fullPath[i], out List<int> list))
            {
                list = new List<int>();
                visits[fullPath[i]] = list;
            }
            list.Add(i);
        }

        int placed = 0;
        int nextLinkId = 1;
        for (int p = 0; p < pool.Count && placed < options.maxSpecials; p++)
        {
            SpecialKind kind = pool[p];
            StageData candidate = CloneStage(result.stage);
            bool mutated = false;
            switch (kind)
            {
                case SpecialKind.ShortCircuit:
                    mutated = TryInjectShortCircuit(candidate, fullPath, visits, startPos, endPos, rng);
                    break;
                case SpecialKind.CrossBlast:
                    mutated = TryInjectCrossBlast(candidate, fullPath, visits, startPos, endPos, rng);
                    break;
                case SpecialKind.FixedKnot:
                    mutated = TryInjectFixedKnot(candidate, fullPath, visits, startPos, endPos, rng);
                    break;
                case SpecialKind.TwinLink:
                    mutated = TryInjectTwinLink(candidate, fullPath, visits, startPos, endPos, nextLinkId, rng);
                    if (mutated) nextLinkId++;
                    break;
                case SpecialKind.BlindCurtain:
                    mutated = TryInjectBlindCurtain(candidate, startPos, endPos, rng);
                    break;
                case SpecialKind.Charge:
                    mutated = TryInjectCharge(candidate, fullPath, visits, startPos, endPos, rng);
                    break;
            }

            if (mutated && Verify(candidate, result.solution, out _))
            {
                result.stage = candidate;
                placed++;
            }
        }
    }

    private static bool IsNormal(CellData c) => c != null && (string.IsNullOrEmpty(c.type) || c.type == "Normal");

    private static CellData FindCell(StageData stage, Vector2Int pos)
    {
        for (int i = 0; i < stage.cells.Length; i++)
        {
            if (stage.cells[i].x == pos.x && stage.cells[i].y == pos.y)
                return stage.cells[i];
        }
        return null;
    }

    private static string DirectionName(Vector2Int delta)
    {
        if (delta == Vector2Int.up) return "Up";
        if (delta == Vector2Int.down) return "Down";
        if (delta == Vector2Int.left) return "Left";
        return "Right";
    }

    private static bool TryInjectShortCircuit(StageData stage, List<Vector2Int> path, Dictionary<Vector2Int, List<int>> visits, Vector2Int start, Vector2Int end, System.Random rng)
    {
        var cands = new List<(CellData cell, string dir)>();
        for (int i = 0; i < stage.cells.Length; i++)
        {
            CellData c = stage.cells[i];
            if (!IsNormal(c)) continue;
            var pos = new Vector2Int(c.x, c.y);
            if (pos == start || pos == end) continue;
            if (!visits.TryGetValue(pos, out List<int> v) || v.Count != 1) continue;
            int idx = v[0];
            if (idx <= 0 || idx >= path.Count - 1) continue;
            Vector2Int prev = path[idx - 1];
            Vector2Int next = path[idx + 1];
            if (prev == next) continue; // 화살표 앞쪽 진입 금지 규칙 준수
            cands.Add((c, DirectionName(next - pos)));
        }
        if (cands.Count == 0) return false;
        var pick = cands[rng.Next(cands.Count)];
        pick.cell.type = "ShortCircuit";
        pick.cell.direction = pick.dir;
        return true;
    }

    private static bool TryInjectFixedKnot(StageData stage, List<Vector2Int> path, Dictionary<Vector2Int, List<int>> visits, Vector2Int start, Vector2Int end, System.Random rng)
    {
        var cands = new List<(CellData cell, int order)>();
        int maxOrder = Mathf.Min(path.Count - 2, 9);
        for (int i = 0; i < stage.cells.Length; i++)
        {
            CellData c = stage.cells[i];
            if (!IsNormal(c)) continue;
            var pos = new Vector2Int(c.x, c.y);
            if (pos == start || pos == end) continue;
            if (!visits.TryGetValue(pos, out List<int> v) || v.Count == 0) continue;
            int firstStep = v[0]; // 1-based move index (solution[firstStep - 1])
            if (firstStep >= 2 && firstStep <= maxOrder)
                cands.Add((c, firstStep));
        }
        if (cands.Count == 0) return false;
        var pick = cands[rng.Next(cands.Count)];
        pick.cell.type = "FixedKnot";
        pick.cell.targetOrder = pick.order;
        return true;
    }

    private static bool TryInjectCrossBlast(StageData stage, List<Vector2Int> path, Dictionary<Vector2Int, List<int>> visits, Vector2Int start, Vector2Int end, System.Random rng)
    {
        var cands = new List<(CellData cell, int idx)>();
        for (int i = 0; i < stage.cells.Length; i++)
        {
            CellData c = stage.cells[i];
            if (!IsNormal(c)) continue;
            var pos = new Vector2Int(c.x, c.y);
            if (pos == start || pos == end) continue;
            if (!visits.TryGetValue(pos, out List<int> v) || v.Count != 1) continue;
            int idx = v[0];
            if (idx <= 0 || idx >= path.Count - 2) continue;
            // 상하좌우에 들어가는 칸 말고 이웃 칸이 1개 이상 있어야 의미가 있다.
            Vector2Int next = path[idx + 1];
            int neighborCount = 0;
            for (int d = 0; d < Directions.Length; d++)
            {
                Vector2Int nbPos = pos + Directions[d];
                if (nbPos == next) continue;
                CellData nb = FindCell(stage, nbPos);
                if (nb != null && nb.count < 5) neighborCount++;
            }
            if (neighborCount > 0)
                cands.Add((c, idx));
        }
        if (cands.Count == 0) return false;
        var pick = cands[rng.Next(cands.Count)];
        Vector2Int p = new Vector2Int(pick.cell.x, pick.cell.y);
        Vector2Int nextPos = path[pick.idx + 1];
        pick.cell.type = "CrossBlast";
        // 나갈 때 들어가는 칸을 제외한 이웃 칸이 -1 되므로, 이웃 칸의 초기 숫자를 +1 보정한다.
        for (int d = 0; d < Directions.Length; d++)
        {
            Vector2Int nbPos = p + Directions[d];
            if (nbPos == nextPos) continue;
            CellData nb = FindCell(stage, nbPos);
            if (nb != null)
                nb.count++;
        }
        return true;
    }

    private static bool TryInjectCharge(StageData stage, List<Vector2Int> path, Dictionary<Vector2Int, List<int>> visits, Vector2Int start, Vector2Int end, System.Random rng)
    {
        var cands = new List<(CellData cell, int idx, List<CellData> affected)>();
        for (int i = 0; i < stage.cells.Length; i++)
        {
            CellData c = stage.cells[i];
            if (!IsNormal(c)) continue;
            var pos = new Vector2Int(c.x, c.y);
            if (pos == start || pos == end) continue;
            if (!visits.TryGetValue(pos, out List<int> v) || v.Count != 1) continue;
            int idx = v[0];
            if (idx <= 0 || idx >= path.Count - 2) continue;

            // Charge끼리 인접 금지
            bool nearCharge = false;
            Vector2Int next = path[idx + 1];
            var affected = new List<CellData>();
            bool valid = true;
            for (int d = 0; d < Directions.Length; d++)
            {
                Vector2Int nbPos = pos + Directions[d];
                CellData nb = FindCell(stage, nbPos);
                if (nb == null) continue;
                if (nb.type == "Charge") { nearCharge = true; break; }
                if (nbPos == next) continue;
                if (nb.type == "FixedKnot" || nb.type == "Igniter" || nb.type == "Hidden" || nb.type == "Portal") continue;

                // idx 이후에 nb를 다시 방문하는 횟수가 있어야 충전(+1)을 빼도 중간에 0이 되지 않는다.
                int visitsAfter = 0;
                if (visits.TryGetValue(nbPos, out List<int> nbV))
                {
                    for (int k = 0; k < nbV.Count; k++)
                        if (nbV[k] > idx) visitsAfter++;
                }
                if (visitsAfter > 0)
                {
                    // idx 시점에 남아 있어야 충전되므로, 보정 후에도 idx 직전에 남은 수 >= 1 (즉 visitsAfter >= 2)
                    if (visitsAfter >= 2 && nb.count >= 2)
                        affected.Add(nb);
                    else
                    {
                        valid = false;
                        break;
                    }
                }
            }
            if (!nearCharge && valid && affected.Count > 0)
                cands.Add((c, idx, affected));
        }
        if (cands.Count == 0) return false;
        var pick = cands[rng.Next(cands.Count)];
        pick.cell.type = "Charge";
        for (int i = 0; i < pick.affected.Count; i++)
            pick.affected[i].count--;
        return true;
    }

    private static bool TryInjectTwinLink(StageData stage, List<Vector2Int> path, Dictionary<Vector2Int, List<int>> visits, Vector2Int start, Vector2Int end, int linkId, System.Random rng)
    {
        var singleNormal = new List<(CellData cell, int idx)>();
        for (int i = 0; i < stage.cells.Length; i++)
        {
            CellData c = stage.cells[i];
            if (!IsNormal(c)) continue;
            var pos = new Vector2Int(c.x, c.y);
            if (pos == start || pos == end) continue;
            if (!visits.TryGetValue(pos, out List<int> v) || v.Count != 1) continue;
            int idx = v[0];
            if (idx <= 0 || idx >= path.Count - 2) continue;
            singleNormal.Add((c, idx));
        }
        if (singleNormal.Count < 2) return false;

        var pairs = new List<(CellData a, CellData b)>();
        for (int i = 0; i < singleNormal.Count; i++)
        {
            var (ca, ia) = singleNormal[i];
            var pa = new Vector2Int(ca.x, ca.y);
            for (int j = 0; j < singleNormal.Count; j++)
            {
                if (i == j) continue;
                var (cb, ib) = singleNormal[j];
                if (ib <= ia + 1) continue;
                var pb = new Vector2Int(cb.x, cb.y);
                if (path[ia - 1] == pb || path[ia + 1] == pb) continue;
                pairs.Add((ca, cb));
            }
        }
        if (pairs.Count == 0) return false;
        var pick = pairs[rng.Next(pairs.Count)];
        pick.a.type = "TwinLink";
        pick.a.linkID = linkId;
        pick.b.type = "TwinLink";
        pick.b.linkID = linkId;
        // a에서 떠날 때 b가 함께 -1 되므로 b의 초기 숫자를 +1 보정한다(b를 떠날 때는 이미 a=0).
        pick.b.count++;
        return true;
    }

    private static bool TryInjectBlindCurtain(StageData stage, Vector2Int start, Vector2Int end, System.Random rng)
    {
        var cands = new List<CellData>();
        for (int i = 0; i < stage.cells.Length; i++)
        {
            CellData c = stage.cells[i];
            if (!IsNormal(c)) continue;
            var pos = new Vector2Int(c.x, c.y);
            if (pos == start || pos == end) continue;
            cands.Add(c);
        }
        if (cands.Count == 0) return false;
        cands[rng.Next(cands.Count)].type = "BlindCurtain";
        return true;
    }

    private static StageData CloneStage(StageData src)
    {
        var cells = new CellData[src.cells.Length];
        for (int i = 0; i < src.cells.Length; i++)
        {
            CellData c = src.cells[i];
            cells[i] = new CellData
            {
                x = c.x,
                y = c.y,
                count = c.count,
                type = c.type,
                direction = c.direction,
                targetOrder = c.targetOrder,
                linkID = c.linkID,
                color = c.color,
                targetID = c.targetID,
                groupID = c.groupID
            };
        }
        return new StageData
        {
            stageID = src.stageID,
            width = src.width,
            height = src.height,
            startPoint = new StartPointData { x = src.startPoint.x, y = src.startPoint.y },
            cells = cells
        };
    }

    private static Vector2Int ParseDir(string dir)
    {
        switch (dir)
        {
            case "Up": return Vector2Int.up;
            case "Down": return Vector2Int.down;
            case "Left": return Vector2Int.left;
            case "Right": return Vector2Int.right;
            default: return Vector2Int.zero;
        }
    }

    /// <summary>
    /// TILE_RULES.md 규칙(기본 + ShortCircuit/CrossBlast/FixedKnot/TwinLink/BlindCurtain/Charge)으로
    /// 한 획 정답을 끝까지 재생해 100% 풀이 가능 여부를 검증한다.
    /// </summary>
    public static bool Verify(StageData stage, IReadOnlyList<Vector2Int> solution, out string error)
    {
        error = null;
        if (stage == null || stage.cells == null || solution == null || solution.Count == 0)
        {
            error = "invalid stage or solution";
            return false;
        }

        var counts = new Dictionary<Vector2Int, int>(stage.cells.Length);
        var cellMap = new Dictionary<Vector2Int, CellData>(stage.cells.Length);
        var fixedUnlocked = new HashSet<Vector2Int>();
        int total = 0;

        foreach (CellData cell in stage.cells)
        {
            var p = new Vector2Int(cell.x, cell.y);
            if (cell.count <= 0)
            {
                error = $"non-positive cell at {p}";
                return false;
            }
            counts[p] = cell.count;
            cellMap[p] = cell;
            total += cell.count;
        }

        Vector2Int pos = new Vector2Int(stage.startPoint.x, stage.startPoint.y);
        if (!counts.TryGetValue(pos, out int startCount) || startCount <= 0)
        {
            error = "start cell missing";
            return false;
        }

        Vector2Int previous = new Vector2Int(int.MinValue, int.MinValue);
        for (int i = 0; i < solution.Count; i++)
        {
            int stepNumber = i + 1; // 1-based
            Vector2Int next = solution[i];
            if (Mathf.Abs(next.x - pos.x) + Mathf.Abs(next.y - pos.y) != 1)
            {
                error = $"step {i} not adjacent";
                return false;
            }
            if (!counts.TryGetValue(next, out int nextCount) || nextCount <= 0)
            {
                error = $"step {i} enters empty cell";
                return false;
            }

            CellData fromCell = cellMap[pos];
            CellData toCell = cellMap[next];

            // 1. 이동 가능 판정: ShortCircuit 출구/진입, FixedKnot 순서
            if (fromCell.type == "ShortCircuit")
            {
                Vector2Int allowed = ParseDir(fromCell.direction);
                if (next - pos != allowed)
                {
                    error = $"step {i} violates ShortCircuit exit";
                    return false;
                }
            }
            if (toCell.type == "ShortCircuit")
            {
                Vector2Int forbiddenFrom = next + ParseDir(toCell.direction);
                if (pos == forbiddenFrom)
                {
                    error = $"step {i} violates ShortCircuit blocked entry";
                    return false;
                }
            }
            if (toCell.type == "FixedKnot" && !fixedUnlocked.Contains(next))
            {
                if (toCell.targetOrder != stepNumber)
                {
                    error = $"step {i} enters FixedKnot at wrong order {stepNumber} != {toCell.targetOrder}";
                    return false;
                }
            }

            // 2. 떠나는 칸 -1
            counts[pos]--;
            total--;

            // 3. 떠나는 칸 효과: TwinLink -> CrossBlast -> Charge
            if (fromCell.type == "TwinLink")
            {
                foreach (var kv in cellMap)
                {
                    Vector2Int p = kv.Key;
                    if (p == pos || p == next || p == previous) continue;
                    if (kv.Value.type == "TwinLink" && kv.Value.linkID == fromCell.linkID && counts[p] > 0)
                    {
                        counts[p]--;
                        total--;
                    }
                }
            }
            else if (fromCell.type == "CrossBlast")
            {
                for (int d = 0; d < Directions.Length; d++)
                {
                    Vector2Int nb = pos + Directions[d];
                    if (nb == next) continue;
                    if (counts.TryGetValue(nb, out int nbc) && nbc > 0)
                    {
                        counts[nb] = nbc - 1;
                        total--;
                    }
                }
            }
            else if (fromCell.type == "Charge")
            {
                for (int d = 0; d < Directions.Length; d++)
                {
                    Vector2Int nb = pos + Directions[d];
                    if (nb == next) continue;
                    if (!counts.TryGetValue(nb, out int nbc) || nbc <= 0) continue;
                    string nbt = cellMap[nb].type;
                    if (nbt == "FixedKnot" || nbt == "Igniter" || nbt == "Hidden" || nbt == "Portal") continue;
                    counts[nb] = nbc + 1;
                    total++;
                }
            }

            // 4. 들어간 칸 효과: FixedKnot 해제
            if (toCell.type == "FixedKnot" && !fixedUnlocked.Contains(next))
                fixedUnlocked.Add(next);

            previous = pos;
            pos = next;

            // 5. FixedKnot 놓침 검사
            foreach (var kv in cellMap)
            {
                if (kv.Value.type == "FixedKnot" && !fixedUnlocked.Contains(kv.Key) && counts[kv.Key] > 0)
                {
                    if (stepNumber >= kv.Value.targetOrder)
                    {
                        error = $"step {i} missed FixedKnot at {kv.Key}";
                        return false;
                    }
                }
            }

            // 6. 조기 승리 검사 (마지막 이동 전에 끝나 버리면 안 된다)
            bool wonNow = IsVictoryState(pos, counts, cellMap, total);
            if (i < solution.Count - 1 && wonNow)
            {
                error = $"cleared early at step {i}";
                return false;
            }
            if (i == solution.Count - 1 && !wonNow)
            {
                error = $"ends with count {counts[pos]} total {total}";
                return false;
            }
        }
        return true;
    }

    private static bool IsVictoryState(Vector2Int pos, Dictionary<Vector2Int, int> counts, Dictionary<Vector2Int, CellData> cellMap, int total)
    {
        if (!counts.TryGetValue(pos, out int cur) || cur != 1)
            return false;
        if (total == 1)
            return true;
        CellData curCell = cellMap[pos];
        if (curCell.type != "TwinLink")
            return false;
        int groupRemaining = 1;
        foreach (var kv in cellMap)
        {
            if (kv.Key == pos) continue;
            if (kv.Value.type == "TwinLink" && kv.Value.linkID == curCell.linkID)
            {
                int c = counts[kv.Key];
                if (c != 1) return false;
                groupRemaining += 1;
            }
        }
        return total == groupRemaining;
    }
}
