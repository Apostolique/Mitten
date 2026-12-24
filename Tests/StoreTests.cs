using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Xunit;

namespace GameProject.Tests {
    public class StoreTests {
        [Fact]
        public void ASaveThatFailsHalfwayKeepsTheOldFile() {
            const string name = "StoreTest.json";
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, name);
            JsonTypeInfo<Stubborn> info = (JsonTypeInfo<Stubborn>)new JsonSerializerOptions {
                TypeInfoResolver = new DefaultJsonTypeInfoResolver()
            }.GetTypeInfo(typeof(Stubborn));

            Store.Save(name, new Stubborn { Value = 1 }, info);
            string before = File.ReadAllText(path);
            Store.Save(name, new Stubborn { Value = 2 }, info);
            string after = File.ReadAllText(path);
            Assert.NotEqual(before, after);

            Assert.ThrowsAny<Exception>(() => Store.Save(name, new Stubborn { Value = 3, Fail = true }, info));
            Assert.Equal(after, File.ReadAllText(path));
            Assert.Equal(2, Store.Ensure(name, info).Value);
        }

        public class Stubborn {
            public int Value { get; set; }
            // Long enough that some of it reaches the file before the failure below.
            public string Filler { get; set; } = new('x', 200_000);
            [System.Text.Json.Serialization.JsonIgnore]
            public bool Fail { get; set; }
            public int Last { get => Fail ? throw new IOException("disk full") : 0; set { } }
        }
    }
}
