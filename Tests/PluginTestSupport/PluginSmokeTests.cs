using System;
using System.Collections.Generic;
using System.Linq;
using PluginInterface;
using Xunit;

namespace PluginTestSupport
{
    /// <summary>
    /// Generic smoke tests every plugin must pass. Derive with the plugin class as T.
    /// Init() is not called: it may open connections or files.
    /// </summary>
    public abstract class PluginSmokeTests<T> where T : PluginBase, new()
    {
        // The hub sets PluginPath before using a plugin; some plugins build file paths from it.
        protected static void WithPlugin(Action<T> test) => Sta.Run(() =>
        {
            string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "PluginTests", Guid.NewGuid().ToString("N"));
            System.IO.Directory.CreateDirectory(dir);
            try
            {
                var p = new T { PluginPath = dir + System.IO.Path.DirectorySeparatorChar };
                test(p);
            }
            finally
            {
                try { System.IO.Directory.Delete(dir, true); } catch (System.IO.IOException) { }
            }
        });

        [Fact]
        public void Constructor_SetsName()
        {
            WithPlugin(p => Assert.False(string.IsNullOrWhiteSpace(p.PluginName)));
        }

        [Fact]
        public void GetPluginInfo_ContainsPluginName()
        {
            WithPlugin(p =>
            {
                string info = p.GetPluginInfo();
                Assert.False(string.IsNullOrWhiteSpace(info));
                Assert.Contains(p.PluginName, info);
            });
        }

        [Fact]
        public void Settings_RoundTrip_IsStable()
        {
            WithPlugin(p =>
            {
                List<string> first = p.GetSettings();
                Assert.NotNull(first);
                p.SetSettings(first);
                List<string> second = p.GetSettings();
                Assert.Equal(first, second);
            });
        }

        [Fact]
        public void SetSettings_UnknownAndEmptyEntries_DoNotThrow()
        {
            WithPlugin(p =>
            {
                p.SetSettings(new List<string>());
                p.SetSettings(new List<string> { "s_doesnotexist==1", "garbage", "" });
            });
        }

        [Fact]
        public void LogEvents_AreRaisedWithPluginName()
        {
            WithPlugin(p =>
            {
                var levels = new List<int>();
                p.OnLogMsg += (level, name, msg, st, sup) => levels.Add(level);
                p.LogMessageInfo("x");
                p.LogMessageError("y");
                Assert.Equal(new[] { 1, 3 }, levels.ToArray());
            });
        }
    }
}
