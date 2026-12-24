using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;

namespace GameProject {
    /// <summary>
    /// The ink on the canvas and its undo history. The camera, the tools and the screen stay
    /// out of here, so this runs without a window.
    /// </summary>
    public class Drawing {
        public int LineCount => _lines.Count;
        public bool CanUndo => _undoOps.Count > 0;
        public bool CanRedo => _redoOps.Count > 0;
        /// <summary>True from a stroke's first segment until <see cref="Commit"/>.</summary>
        public bool HasPendingStroke => _hasPendingStroke;
        /// <summary>Goes up on every change, so two equal values mean nothing changed.</summary>
        public long Revision { get; private set; }

        /// <summary>Live lines of a stroke.</summary>
        public bool TryGetStroke(int strokeId, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out List<Line>? lines) {
            return _strokes.TryGetValue(strokeId, out lines);
        }

        /// <summary>Adds a segment to the pending stroke. Coordinates are in anchor units.</summary>
        public void AddSegment(Frame anchor, Vector2D a, Vector2D b, double radius, Color color) {
            var (f, na, nb, nr) = NormalizeAnchor(anchor, a, b, radius);
            Line l = new(_nextId++, na, nb, nr, color) { Node = f, StrokeId = _group.First };

            AttachLine(l);
            _group.Last = l.Id;
            _hasPendingStroke = true;
            Revision++;
        }
        /// <summary>Turns the pending stroke into one undo step.</summary>
        public void Commit() {
            if (!_hasPendingStroke) return;
            _undoOps.Push(new DrawOp { First = _group.First, Last = _group.Last });
            _group = (_nextId, _nextId);
            _redoOps.Clear();
            _hasPendingStroke = false;
            Revision++;
        }

        // The history hands out ids again as it moves, and a pending stroke already holds the
        // next ones, so undo and redo wait for it to be committed.
        public bool Undo() {
            if (_hasPendingStroke || _undoOps.Count == 0) return false;
            EditOp op = _undoOps.Pop();
            RevertOp(op);
            _redoOps.Push(op);
            Revision++;
            return true;
        }
        public bool Redo() {
            if (_hasPendingStroke || _redoOps.Count == 0) return false;
            EditOp op = _redoOps.Pop();
            ApplyOp(op);
            _undoOps.Push(op);
            Revision++;
            return true;
        }

        public void Move(Frame anchor, Vector2D delta, IEnumerable<int> strokeIds) {
            MoveOp op = new() { Ref = anchor, Delta = delta, Originals = Snapshot(strokeIds) };
            if (op.Originals.Count == 0) return;
            ApplyMove(op);
            PushEdit(op);
        }
        public void Scale(Frame anchor, Vector2D center, double factor, IEnumerable<int> strokeIds) {
            ScaleOp op = new() { Ref = anchor, Center = center, Factor = factor, Originals = Snapshot(strokeIds) };
            if (op.Originals.Count == 0) return;
            ApplyScale(op);
            PushEdit(op);
        }
        public void Delete(IEnumerable<int> strokeIds) {
            DeleteOp op = new();
            foreach (int sid in strokeIds) {
                if (_strokes.TryGetValue(sid, out List<Line>? lines)) {
                    op.Lines.AddRange(lines);
                }
            }
            if (op.Lines.Count == 0) return;
            foreach (Line l in op.Lines) {
                DetachLine(l);
            }
            PushEdit(op);
        }

        /// <summary>
        /// Writes the ink and the history into <paramref name="dd"/>. The result shares nothing
        /// with the drawing, so it can be serialized while drawing goes on.
        /// </summary>
        public void Save(DrawingData dd, Frame anchor) {
            // Serialize the frame tree as a flat list, parents before children (nested
            // JSON would hit System.Text.Json's depth limit long before deep zooms do).
            List<Frame> frames = [];
            Dictionary<Frame, int> frameIds = [];
            Stack<Frame> stack = [];
            stack.Push(anchor.TopRoot());
            while (stack.Count > 0) {
                Frame f = stack.Pop();
                frameIds[f] = frames.Count;
                frames.Add(f);
                // Reversed so they pop in order, which keeps a loaded file saving the same.
                foreach (Frame child in f.Children.Values.Reverse()) {
                    stack.Push(child);
                }
            }

            dd.Version = 3;
            dd.NextId = _nextId;
            dd.Nodes = frames.Select(f => new DrawingData.JsonNode {
                Id = frameIds[f],
                ParentId = f.Parent == null ? -1 : frameIds[f.Parent],
                I = f.Index.X,
                J = f.Index.Y,
                // By id so the output is canonical: the tree's enumeration order
                // depends on its insertion history, which undo/redo can shuffle.
                Lines = f.Tree.Select(ToJsonLine).OrderBy(l => l.Id).ToList()
            }).ToList();
            dd.UndoOps = _undoOps.Select(op => ToJsonOp(op, frameIds)).ToList();
            dd.RedoOps = _redoOps.Select(op => ToJsonOp(op, frameIds)).ToList();
            if (_hasPendingStroke) {
                // The pending lines are in the nodes above, so the file has to read as though
                // the stroke ended here.
                dd.UndoOps.Insert(0, ToJsonOp(new DrawOp { First = _group.First, Last = _group.Last }, frameIds));
                dd.RedoOps.Clear();
            }
        }
        /// <summary>Fills an empty drawing from any version of the file.</summary>
        /// <returns>The top frame, which the file's cameras are relative to.</returns>
        public Frame Load(DrawingData dd) {
            _nextId = dd.NextId;
            _group = (_nextId, _nextId);
            if (dd.Version >= 3) return LoadV3(dd);
            if (dd.Version == 2) return LoadV2(dd);
            return LoadV1(dd);
        }

        private void PushEdit(EditOp op) {
            _undoOps.Push(op);
            _redoOps.Clear();
            Revision++;
        }
        private List<LineSnapshot> Snapshot(IEnumerable<int> strokeIds) {
            List<LineSnapshot> result = [];
            foreach (int sid in strokeIds) {
                if (!_strokes.TryGetValue(sid, out List<Line>? lines)) continue;
                foreach (Line l in lines) {
                    result.Add(new LineSnapshot { Line = l, Node = l.Node, A = l.A, B = l.B, Radius = l.Radius });
                }
            }
            return result;
        }

        /// <summary>
        /// Finds the right frame for a stroke given camera-frame coordinates: promotes
        /// it up while it is too big for one cell, then re-homes it so its center lies
        /// inside its frame's cell. Keeps per-frame overhang bounded to one cell width,
        /// which is what CollectFrame's one-cell margin relies on.
        /// </summary>
        private (Frame Node, Vector2D A, Vector2D B, double Radius) NormalizeAnchor(Frame f, Vector2D a, Vector2D b, double radius) {
            while (Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y)) + radius * 2.0 > Frame.K) {
                Frame parent = f.EnsureParent();
                Vector2D idx = f.IndexOffset;
                a = a / Frame.K + idx;
                b = b / Frame.K + idx;
                radius /= Frame.K;
                f = parent;
            }

            Vector2D center = (a + b) / 2.0;
            long cx = (long)Math.Floor(center.X);
            long cy = (long)Math.Floor(center.Y);
            if (cx >= 0 && cx < Frame.CellCount && cy >= 0 && cy < Frame.CellCount) {
                return (f, a, b, radius);
            }

            // Re-home to the frame at this level whose span contains the center.
            // Same-level frames tile space with period K, so that frame's origin sits
            // exactly K * (qx, qy) away and the coordinates shift in one exact step.
            // (Walking a and b up the tree and back in doubles instead absorbed their
            // sub-cell bits into the ancestors' cell indices — at high zoom that
            // snapped strokes drawn across nested cell corners onto a coarse grid or
            // collapsed them onto the corner itself.)
            (long qx, _) = MathD.FloorDivMod(cx, Frame.CellCount);
            (long qy, _) = MathD.FloorDivMod(cy, Frame.CellCount);
            Vector2D shift = new(qx * Frame.K, qy * Frame.K);
            a -= shift;
            b -= shift;

            // Find that frame with exact integer cell arithmetic: carry the center's
            // cell up until an ancestor's span contains it, then descend along the
            // remainders.
            _rehomePath.Clear();
            Frame above = f.EnsureParent();
            long cellX = f.Index.X + qx;
            long cellY = f.Index.Y + qy;
            f = above;
            while (cellX < 0 || cellX >= Frame.CellCount || cellY < 0 || cellY >= Frame.CellCount) {
                (long ux, long rx) = MathD.FloorDivMod(cellX, Frame.CellCount);
                (long uy, long ry) = MathD.FloorDivMod(cellY, Frame.CellCount);
                _rehomePath.Add((rx, ry));
                above = f.EnsureParent();
                cellX = f.Index.X + ux;
                cellY = f.Index.Y + uy;
                f = above;
            }
            f = f.GetOrCreateChild((cellX, cellY));
            for (int i = _rehomePath.Count - 1; i >= 0; i--) {
                f = f.GetOrCreateChild(_rehomePath[i]);
            }

            return (f, a, b, radius);
        }
        private void AttachLine(Line l) {
            l.Leaf = l.Node.Tree.Add(l.AABB, l);
            l.Node.BubbleAdd(l.AABB, l.Id, l.Color == TWColor.Transparent ? null : l.Color);
            _lines.Add(l.Id, l);
            RelinkRadiusA(l.Id);
            RelinkRadiusA(l.Id + 1);
            if (!_strokes.TryGetValue(l.StrokeId, out List<Line>? stroke)) {
                stroke = [];
                _strokes.Add(l.StrokeId, stroke);
            }
            stroke.Add(l);
        }
        /// <summary>
        /// Refreshes the width a line starts at. A segment carries the width of its own end
        /// only, so it starts at whatever the segment before it left there, and a line
        /// arriving or leaving changes its own start and the next one's, nothing further.
        /// Both sides get refreshed since a file loads its lines in no particular order.
        /// </summary>
        private void RelinkRadiusA(int id) {
            if (!_lines.TryGetValue(id, out Line? l)) return;
            l.RadiusA = _lines.TryGetValue(id - 1, out Line? prev)
                && prev.StrokeId == l.StrokeId && prev.Node == l.Node
                && prev.Color == l.Color && prev.B == l.A
                ? prev.Radius
                : l.Radius;
        }
        private void DetachLine(Line l) {
            l.Node.Tree.Remove(l.Leaf);
            l.Node.BubbleRemove();
            _lines.Remove(l.Id);
            RelinkRadiusA(l.Id + 1);
            List<Line> stroke = _strokes[l.StrokeId];
            stroke.Remove(l);
            if (stroke.Count == 0) {
                _strokes.Remove(l.StrokeId);
            }
        }
        private void RevertOp(EditOp op) {
            switch (op) {
                case DrawOp d:
                    // Every id in the range is alive: any later op touching it was
                    // already reverted (LIFO), and only draws mint ids.
                    d.Lines = new List<Line>(d.Last - d.First + 1);
                    for (int i = d.First; i <= d.Last; i++) {
                        Line l = _lines[i];
                        DetachLine(l);
                        d.Lines.Add(l);
                    }
                    _nextId = d.First;
                    _group = (_nextId, _nextId);
                    break;
                case DeleteOp del:
                    foreach (Line l in del.Lines) {
                        AttachLine(l);
                    }
                    break;
                case MoveOp m:
                    RestoreSnapshots(m.Originals);
                    break;
                case ScaleOp s:
                    RestoreSnapshots(s.Originals);
                    break;
            }
        }
        private void ApplyOp(EditOp op) {
            switch (op) {
                case DrawOp d:
                    foreach (Line l in d.Lines!) {
                        AttachLine(l);
                    }
                    d.Lines = null;
                    _nextId = d.Last + 1;
                    _group = (_nextId, _nextId);
                    break;
                case DeleteOp del:
                    foreach (Line l in del.Lines) {
                        DetachLine(l);
                    }
                    break;
                case MoveOp m:
                    ApplyMove(m);
                    break;
                case ScaleOp s:
                    ApplyScale(s);
                    break;
            }
        }
        private void RestoreSnapshots(List<LineSnapshot> snapshots) {
            foreach (LineSnapshot s in snapshots) {
                Line l = s.Line;
                DetachLine(l);
                l.Node = s.Node;
                l.A = s.A;
                l.B = s.B;
                l.Radius = s.Radius;
                l.RecomputeAABB();
                AttachLine(l);
            }
        }
        private void ApplyMove(MoveOp m) {
            foreach (LineSnapshot s in m.Originals) {
                Line l = s.Line;
                DetachLine(l);
                // Unit ratios between levels are exact powers of two, so the delta
                // converts exactly into each line's own frame. Recomputing from the
                // snapshot (not the live state) makes redo bit-identical.
                Vector2D delta = m.Delta * Math.ScaleB(1.0, 16 * (int)(s.Node.Level - m.Ref.Level));
                var (f, a, b, r) = NormalizeAnchor(s.Node, s.A + delta, s.B + delta, s.Radius);
                l.Node = f;
                l.A = a;
                l.B = b;
                l.Radius = r;
                l.RecomputeAABB();
                AttachLine(l);
            }
        }
        private void ApplyScale(ScaleOp op) {
            foreach (LineSnapshot s in op.Originals) {
                Line l = s.Line;
                DetachLine(l);
                Vector2D c = TransformPoint(op.Ref, s.Node, op.Center);
                Vector2D a = c + (s.A - c) * op.Factor;
                Vector2D b = c + (s.B - c) * op.Factor;
                var (f, na, nb, nr) = NormalizeAnchor(s.Node, a, b, s.Radius * op.Factor);
                l.Node = f;
                l.A = na;
                l.B = nb;
                l.Radius = nr;
                l.RecomputeAABB();
                AttachLine(l);
            }
        }
        /// <summary>
        /// Expresses a point given in one frame's units in another frame's units:
        /// raises it to the common ancestor, then descends the target's chain. Both
        /// frames sit within a few levels of each other when editing (the content was
        /// on screen), so the descent precision cap that limits TransformCam does not
        /// bite here.
        /// </summary>
        public static Vector2D TransformPoint(Frame from, Frame to, Vector2D p) {
            Frame b = from;
            Frame a = to;
            while (b.Level > a.Level) {
                p = p / Frame.K + b.IndexOffset;
                b = b.Parent!;
            }
            List<Frame> chain = [];
            while (a.Level > b.Level) {
                chain.Add(a);
                a = a.Parent!;
            }
            while (a != b) {
                chain.Add(a);
                a = a.Parent!;
                p = p / Frame.K + b.IndexOffset;
                b = b.Parent!;
            }
            for (int i = chain.Count - 1; i >= 0; i--) {
                p = (p - chain[i].IndexOffset) * Frame.K;
            }
            return p;
        }
        private static DrawingData.JsonLine ToJsonLine(Line e) {
            return new DrawingData.JsonLine {
                Id = e.Id,
                A = new DrawingData.XY { X = e.A.X, Y = e.A.Y },
                B = new DrawingData.XY { X = e.B.X, Y = e.B.Y },
                Radius = e.Radius,
                Color = e.Color == TWColor.Transparent ? null : new DrawingData.Color { R = e.Color.R, G = e.Color.G, B = e.Color.B },
                StrokeId = e.StrokeId
            };
        }
        private static DrawingData.JsonLine ToJsonLine(Line e, Dictionary<Frame, int> frameIds) {
            var line = ToJsonLine(e);
            line.NodeId = frameIds[e.Node];
            return line;
        }
        private static DrawingData.JsonOp ToJsonOp(EditOp op, Dictionary<Frame, int> frameIds) {
            switch (op) {
                case DrawOp d:
                    return new DrawingData.JsonOp {
                        Type = "draw",
                        First = d.First,
                        Last = d.Last,
                        Lines = d.Lines?.Select(l => ToJsonLine(l, frameIds)).ToList()
                    };
                case DeleteOp del:
                    return new DrawingData.JsonOp {
                        Type = "delete",
                        Lines = del.Lines.Select(l => ToJsonLine(l, frameIds)).ToList()
                    };
                case MoveOp m:
                    return new DrawingData.JsonOp {
                        Type = "move",
                        RefId = frameIds[m.Ref],
                        Delta = new DrawingData.XY { X = m.Delta.X, Y = m.Delta.Y },
                        Originals = m.Originals.Select(s => ToJsonSnapshot(s, frameIds)).ToList()
                    };
                case ScaleOp s:
                    return new DrawingData.JsonOp {
                        Type = "scale",
                        RefId = frameIds[s.Ref],
                        Center = new DrawingData.XY { X = s.Center.X, Y = s.Center.Y },
                        Factor = s.Factor,
                        Originals = s.Originals.Select(o => ToJsonSnapshot(o, frameIds)).ToList()
                    };
                default:
                    throw new InvalidOperationException($"Unknown op type: {op.GetType().Name}");
            }
        }
        private static DrawingData.JsonLine ToJsonSnapshot(LineSnapshot s, Dictionary<Frame, int> frameIds) {
            return new DrawingData.JsonLine {
                Id = s.Line.Id,
                A = new DrawingData.XY { X = s.A.X, Y = s.A.Y },
                B = new DrawingData.XY { X = s.B.X, Y = s.B.Y },
                Radius = s.Radius,
                Color = null,
                NodeId = frameIds[s.Node]
            };
        }
        private Frame LoadV3(DrawingData dd) {
            List<Frame> frames = [];
            foreach (var n in dd.Nodes) {
                Frame f;
                if (n.ParentId < 0 || n.ParentId >= frames.Count) {
                    f = new Frame();
                } else {
                    f = frames[n.ParentId].GetOrCreateChild((n.I, n.J));
                }
                frames.Add(f);
                foreach (var e in n.Lines) {
                    AttachLine(NewLine(e, f));
                }
            }
            Frame root = frames.Count > 0 ? frames[0] : new Frame();

            // Every line an op references lives in exactly one place: the live set, an
            // undo-stack DeleteOp, or a redo-stack DrawOp (LIFO guarantees this).
            // Materialize the dead ones into the map first, then wire the by-id
            // references (move/scale snapshots, redo deletes) to those instances.
            Dictionary<int, Line> byId = new(_lines);
            List<(DrawingData.JsonOp Json, EditOp Op)> undoOps =
                dd.UndoOps.Select(j => (j, MaterializeOp(j, frames, root, byId, redo: false))).ToList();
            List<(DrawingData.JsonOp Json, EditOp Op)> redoOps =
                dd.RedoOps.Select(j => (j, MaterializeOp(j, frames, root, byId, redo: true))).ToList();
            foreach (var (json, op) in undoOps) {
                ResolveOp(json, op, frames, root, byId, redo: false);
            }
            foreach (var (json, op) in redoOps) {
                ResolveOp(json, op, frames, root, byId, redo: true);
            }
            for (int i = undoOps.Count - 1; i >= 0; i--) {
                _undoOps.Push(undoOps[i].Op);
            }
            for (int i = redoOps.Count - 1; i >= 0; i--) {
                _redoOps.Push(redoOps[i].Op);
            }

            return root;
        }
        private static Line NewLine(DrawingData.JsonLine e, Frame f) {
            return new Line(e.Id, new Vector2D(e.A.X, e.A.Y), new Vector2D(e.B.X, e.B.Y), e.Radius, JsonColor(e.Color)) {
                Node = f,
                StrokeId = e.StrokeId >= 0 ? e.StrokeId : e.Id
            };
        }
        private static Frame FrameAt(List<Frame> frames, Frame root, int id) {
            return id >= 0 && id < frames.Count ? frames[id] : root;
        }
        private static EditOp MaterializeOp(DrawingData.JsonOp json, List<Frame> frames, Frame root, Dictionary<int, Line> byId, bool redo) {
            switch (json.Type) {
                case "delete": {
                    DeleteOp op = new();
                    if (!redo && json.Lines != null) {
                        // Undo-stack deletes own their dead lines.
                        foreach (var e in json.Lines) {
                            Line l = NewLine(e, FrameAt(frames, root, e.NodeId));
                            byId[l.Id] = l;
                            op.Lines.Add(l);
                        }
                    }
                    return op;
                }
                case "move":
                    return new MoveOp {
                        Ref = FrameAt(frames, root, json.RefId),
                        Delta = new Vector2D(json.Delta?.X ?? 0.0, json.Delta?.Y ?? 0.0)
                    };
                case "scale":
                    return new ScaleOp {
                        Ref = FrameAt(frames, root, json.RefId),
                        Center = new Vector2D(json.Center?.X ?? 0.0, json.Center?.Y ?? 0.0),
                        Factor = json.Factor
                    };
                default: {
                    DrawOp op = new() { First = json.First, Last = json.Last };
                    if (redo && json.Lines != null) {
                        op.Lines = json.Lines.Select(e => {
                            Line l = NewLine(e, FrameAt(frames, root, e.NodeId));
                            byId[l.Id] = l;
                            return l;
                        }).ToList();
                    }
                    return op;
                }
            }
        }
        private static void ResolveOp(DrawingData.JsonOp json, EditOp op, List<Frame> frames, Frame root, Dictionary<int, Line> byId, bool redo) {
            switch (op) {
                case DeleteOp del when redo && json.Lines != null:
                    // Redo-stack deletes reference lines that are alive or held by a
                    // redo DrawOp above them.
                    foreach (var e in json.Lines) {
                        if (byId.TryGetValue(e.Id, out Line? l)) {
                            del.Lines.Add(l);
                        }
                    }
                    break;
                case MoveOp m when json.Originals != null:
                    m.Originals = ResolveSnapshots(json.Originals, frames, root, byId);
                    break;
                case ScaleOp s when json.Originals != null:
                    s.Originals = ResolveSnapshots(json.Originals, frames, root, byId);
                    break;
            }
        }
        private static List<LineSnapshot> ResolveSnapshots(List<DrawingData.JsonLine> originals, List<Frame> frames, Frame root, Dictionary<int, Line> byId) {
            List<LineSnapshot> result = new(originals.Count);
            foreach (var e in originals) {
                if (!byId.TryGetValue(e.Id, out Line? l)) continue;
                result.Add(new LineSnapshot {
                    Line = l,
                    Node = FrameAt(frames, root, e.NodeId),
                    A = new Vector2D(e.A.X, e.A.Y),
                    B = new Vector2D(e.B.X, e.B.Y),
                    Radius = e.Radius
                });
            }
            return result;
        }
        private Frame LoadV2(DrawingData dd) {
            List<(int First, int Last)> ranges = GroupRanges(dd);
            List<Frame> frames = [];
            foreach (var n in dd.Nodes) {
                Frame f;
                if (n.ParentId < 0 || n.ParentId >= frames.Count) {
                    f = new Frame();
                } else {
                    f = frames[n.ParentId].GetOrCreateChild((n.I, n.J));
                }
                frames.Add(f);
                foreach (var e in n.Lines) {
                    Line l = new(e.Id, new Vector2D(e.A.X, e.A.Y), new Vector2D(e.B.X, e.B.Y), e.Radius, JsonColor(e.Color)) {
                        Node = f,
                        StrokeId = DeriveStrokeId(ranges, e.Id)
                    };
                    AttachLine(l);
                }
            }
            Frame root = frames.Count > 0 ? frames[0] : new Frame();

            List<Line> redoLines = dd.RedoLines.Select(e => new Line(e.Id, new Vector2D(e.A.X, e.A.Y), new Vector2D(e.B.X, e.B.Y), e.Radius, JsonColor(e.Color)) {
                Node = FrameAt(frames, root, e.NodeId),
                StrokeId = DeriveStrokeId(ranges, e.Id)
            }).ToList();

            MigrateGroups(dd, redoLines);
            return root;
        }
        /// <summary>
        /// Converts the pre-v3 id-range group stacks into DrawOps. redoLines is in
        /// file order: the top group's lines first (ids descending within a group),
        /// matching how the old Undo pushed them.
        /// </summary>
        private void MigrateGroups(DrawingData dd, List<Line> redoLines) {
            for (int i = dd.UndoGroups.Count - 1; i >= 0; i--) {
                var g = dd.UndoGroups[i];
                _undoOps.Push(new DrawOp { First = g.First, Last = g.Last });
            }
            List<DrawOp> redoOps = [];
            int cursor = 0;
            foreach (var g in dd.RedoGroups) {
                int count = g.Last - g.First + 1;
                if (cursor + count > redoLines.Count) break;
                redoOps.Add(new DrawOp { First = g.First, Last = g.Last, Lines = redoLines.GetRange(cursor, count) });
                cursor += count;
            }
            for (int i = redoOps.Count - 1; i >= 0; i--) {
                _redoOps.Push(redoOps[i]);
            }
        }
        private static List<(int First, int Last)> GroupRanges(DrawingData dd) {
            List<(int First, int Last)> ranges = dd.UndoGroups.Concat(dd.RedoGroups)
                .Select(g => (g.First, g.Last)).ToList();
            ranges.Sort();
            return ranges;
        }
        private static int DeriveStrokeId(List<(int First, int Last)> ranges, int id) {
            int lo = 0, hi = ranges.Count - 1, best = -1;
            while (lo <= hi) {
                int mid = lo + (hi - lo) / 2;
                if (ranges[mid].First <= id) {
                    best = mid;
                    lo = mid + 1;
                } else {
                    hi = mid - 1;
                }
            }
            if (best >= 0 && id <= ranges[best].Last) return ranges[best].First;
            return id;
        }
        private Frame LoadV1(DrawingData dd) {
            // v1: float coordinates in one flat world frame. Everything lands in a
            // fresh root and gets re-homed to the proper cells by NormalizeAnchor.
            List<(int First, int Last)> ranges = GroupRanges(dd);
            Frame root = new();
            foreach (var e in dd.Lines) {
                var (f, a, b, r) = NormalizeAnchor(root, new Vector2D(e.A.X, e.A.Y), new Vector2D(e.B.X, e.B.Y), e.Radius);
                Line l = new(e.Id, a, b, r, JsonColor(e.Color)) {
                    Node = f,
                    StrokeId = DeriveStrokeId(ranges, e.Id)
                };
                AttachLine(l);
            }
            List<Line> redoLines = dd.RedoLines.Select(e => {
                var (f, a, b, r) = NormalizeAnchor(root, new Vector2D(e.A.X, e.A.Y), new Vector2D(e.B.X, e.B.Y), e.Radius);
                return new Line(e.Id, a, b, r, JsonColor(e.Color)) {
                    Node = f,
                    StrokeId = DeriveStrokeId(ranges, e.Id)
                };
            }).ToList();

            MigrateGroups(dd, redoLines);
            return root;
        }
        private static Color JsonColor(DrawingData.Color? c) {
            return c == null ? TWColor.Transparent : new Color(c.R, c.G, c.B);
        }

        readonly Dictionary<int, Line> _lines = [];
        // Live lines of each stroke, keyed by StrokeId. Kept in sync with _lines.
        readonly Dictionary<int, List<Line>> _strokes = [];
        readonly Stack<EditOp> _undoOps = [];
        readonly Stack<EditOp> _redoOps = [];
        int _nextId;
        (int First, int Last) _group = (0, 0);
        bool _hasPendingStroke = false;
        // Scratch: NormalizeAnchor's descent path.
        readonly List<(long X, long Y)> _rehomePath = [];
    }
}
