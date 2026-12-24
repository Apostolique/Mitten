using System.Text.Json;
using Microsoft.Xna.Framework;
using Xunit;

namespace GameProject.Tests {
    public class DrawingTests {
        readonly Drawing _drawing = new();
        readonly Frame _anchor = new();

        void Segments(int count, double y, double radius = 3.0) {
            for (int i = 0; i < count; i++) {
                _drawing.AddSegment(_anchor, new Vector2D(100 + i, y), new Vector2D(101 + i, y), radius, Color.White);
            }
        }
        void Stroke(int count, double y, double radius = 3.0) {
            Segments(count, y, radius);
            _drawing.Commit();
        }
        static string Json(Drawing d, Frame anchor) {
            DrawingData dd = new();
            d.Save(dd, anchor);
            return JsonSerializer.Serialize(dd, DrawingDataContext.Default.DrawingData);
        }
        string Json() => Json(_drawing, _anchor);
        static (Drawing Drawing, Frame Root) Load(string json) {
            Drawing d = new();
            Frame root = d.Load(JsonSerializer.Deserialize(json, DrawingDataContext.Default.DrawingData)!);
            return (d, root);
        }
        /// <summary>One of every kind of edit, in overlapping order.</summary>
        void EditEverything() {
            Stroke(20, 100);                                                  // stroke 0
            Stroke(20, 200);                                                  // stroke 20
            Stroke(5, 300, radius: 40000);                                    // stroke 40, too big for one cell
            _drawing.Move(_anchor, new Vector2D(12.3, -45.6), [0, 20]);
            _drawing.Scale(_anchor, new Vector2D(110, 150), 1.7, [20]);
            _drawing.Move(_anchor, new Vector2D(3 * Frame.K, -2 * Frame.K), [0]);
            _drawing.Delete([20]);
            Stroke(8, 400);
        }

        [Fact]
        public void UndoAndRedoWaitForThePendingStroke() {
            Stroke(5, 100);
            Stroke(5, 150);
            Assert.True(_drawing.Undo());
            Segments(3, 200);

            Assert.False(_drawing.Undo());
            Assert.False(_drawing.Redo());

            Segments(20, 210);
            _drawing.Commit();
            Assert.Equal(28, _drawing.LineCount);
            Assert.False(_drawing.CanRedo);
            Assert.True(_drawing.Undo());
            Assert.Equal(5, _drawing.LineCount);
        }

        [Fact]
        public void UndoingEverythingAndBackSavesTheSameFile() {
            EditEverything();
            string before = Json();

            int steps = 0;
            while (_drawing.Undo()) steps++;
            Assert.Equal(8, steps);
            Assert.Equal(0, _drawing.LineCount);
            while (_drawing.Redo()) { }

            Assert.Equal(before, Json());
        }

        [Theory]
        [InlineData(0)]
        [InlineData(3)]
        [InlineData(8)]
        public void ALoadedFileSavesTheSameAndKeepsItsHistory(int undone) {
            EditEverything();
            string finished = Json();
            for (int i = 0; i < undone; i++) _drawing.Undo();
            string saved = Json();

            var (loaded, root) = Load(saved);
            Assert.Equal(saved, Json(loaded, root));

            while (loaded.Redo()) { }
            Assert.Equal(finished, Json(loaded, root));
            while (loaded.Undo()) { }
            Assert.Equal(0, loaded.LineCount);
        }

        [Fact]
        public void SavingMidStrokeWritesAFileThatReadsAsThoughItEnded() {
            Stroke(5, 100);
            Stroke(5, 150);
            _drawing.Undo();
            Segments(3, 200);

            var (loaded, _) = Load(Json());
            Assert.Equal(8, loaded.LineCount);
            Assert.False(loaded.CanRedo);
            Assert.True(loaded.Undo());
            Assert.Equal(5, loaded.LineCount);
        }

        [Fact]
        public void RevisionMovesWithEveryChangeAndOnlyThen() {
            long last = _drawing.Revision;
            void Changed(bool expected) {
                Assert.Equal(expected, _drawing.Revision != last);
                last = _drawing.Revision;
            }

            _drawing.Commit(); Changed(false);
            _drawing.Undo(); Changed(false);
            Segments(1, 100); Changed(true);
            _drawing.Undo(); Changed(false);
            _drawing.Commit(); Changed(true);
            _drawing.Move(_anchor, new Vector2D(1, 1), [0]); Changed(true);
            _drawing.Move(_anchor, new Vector2D(1, 1), [999]); Changed(false);
            _drawing.Scale(_anchor, Vector2D.Zero, 2.0, [0]); Changed(true);
            _drawing.Undo(); Changed(true);
            _drawing.Redo(); Changed(true);
            _drawing.Delete([0]); Changed(true);
            Json(); Changed(false);
        }

        [Fact]
        public void ReadsVersion1Files() {
            DrawingData old = new() { NextId = 4 };
            for (int i = 0; i < 4; i++) {
                DrawingData.JsonLine l = new() {
                    Id = i,
                    A = new DrawingData.XY { X = i, Y = 10 },
                    B = new DrawingData.XY { X = i + 1, Y = 10 },
                    Radius = 2
                };
                (i < 2 ? old.Lines : old.RedoLines).Add(l);
            }
            old.UndoGroups.Add(new DrawingData.Group { First = 0, Last = 1 });
            old.RedoGroups.Add(new DrawingData.Group { First = 2, Last = 3 });

            Drawing d = new();
            d.Load(old);
            Assert.Equal(2, d.LineCount);
            Assert.True(d.TryGetStroke(0, out var stroke));
            Assert.Equal(2, stroke.Count);
            Assert.True(d.Redo());
            Assert.Equal(4, d.LineCount);
            Assert.True(d.Undo());
            Assert.True(d.Undo());
            Assert.Equal(0, d.LineCount);
        }
    }
}
