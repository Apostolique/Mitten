using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace GameProject.Tests {
    public class AABBTreeTests {
        [Fact]
        public void QueriesMatchABruteForceSearch() {
            Random r = new(1);
            AABBTreeD<int> tree = new();
            Dictionary<int, (int Leaf, RectangleD Box)> live = [];

            for (int i = 0; i < 3000; i++) {
                if (live.Count > 0 && r.Next(3) == 0) {
                    int gone = live.Keys.ElementAt(r.Next(live.Count));
                    tree.Remove(live[gone].Leaf);
                    live.Remove(gone);
                } else {
                    double size = r.Next(4) == 0 ? 400 : 10;
                    RectangleD box = new(r.NextDouble() * 1000, r.NextDouble() * 1000, r.NextDouble() * size, r.NextDouble() * size);
                    live.Add(i, (tree.Add(box, i), box));
                }
                if (i % 50 != 0) continue;

                RectangleD view = new(r.NextDouble() * 900, r.NextDouble() * 900, 200, 200);
                Assert.Equal(
                    live.Where(kv => kv.Value.Box.Intersects(view)).Select(kv => kv.Key).Order(),
                    tree.Query(view).Order());
                Assert.Equal(live.Keys.Order(), tree.All().Order());
            }
        }
    }
}
