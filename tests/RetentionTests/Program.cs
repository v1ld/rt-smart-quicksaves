using System;
using System.Collections.Generic;
using System.Linq;
using RTSmartQuicksaves;
using Entry = RTSmartQuicksaves.Retention.Entry;

internal static class Program
{
    private static readonly DateTime s_Start = new DateTime(2026, 1, 1);
    private static int s_Failed;

    /// <summary>A playthrough's quicksaves under given settings; times in minutes.</summary>
    private sealed class Sim
    {
        public List<Entry> Saves = new List<Entry>();
        private readonly int m_Newest, m_Older, m_Spacing;
        private int m_Count;

        public Sim(int newest, int older, int spacing)
        {
            m_Newest = newest;
            m_Older = older;
            m_Spacing = spacing;
        }

        public string Add(double real, double play)
        {
            string id = "s" + ++m_Count;
            Saves.Add(new Entry(id, s_Start.AddMinutes(real), TimeSpan.FromMinutes(play)));
            return id;
        }

        public List<string> Prune(string newId)
        {
            List<string> gone = Retention.SelectForDeletion(Saves, newId, m_Newest, m_Older, TimeSpan.FromMinutes(m_Spacing));
            Saves.RemoveAll(s => gone.Contains(s.Id));
            return gone;
        }

        public string Quicksave(double real, double play)
        {
            string id = Add(real, play);
            Prune(id);
            Check("new save " + id + " kept", Saves.Any(s => s.Id == id), quiet: true);
            return id;
        }

        /// <summary>Real-time ages against the newest save, newest first.</summary>
        public string Ages()
        {
            DateTime last = Saves.Max(s => s.Saved);
            return string.Join(",", Saves.OrderByDescending(s => s.Saved).Select(s => (last - s.Saved).TotalMinutes));
        }

        public string PlayTimes() => string.Join(",", Saves.OrderBy(s => s.Saved).Select(s => s.Played.TotalMinutes));
    }

    private static int Main()
    {
        var sim = new Sim(5, 5, 30);
        for (int t = 0; t < 4; t++) sim.Quicksave(t, t);
        Equal("fewer than N: all kept", "0,1,2,3", sim.Ages());

        Equal("5/5/30, every 5 min for 20 h", "0,5,10,15,20,25,55,85,115,145", Steady(5, 5, 30).Ages());
        Equal("3/8/15 (the defaults), every 5 min for 20 h", "0,5,10,25,40,55,70,85,100,115,130", Steady(3, 8, 15).Ages());
        // The older ones keep their place in play time, so their ages grow until the next is kept.
        Equal("5/5/30, one save later", "0,5,10,15,20,30,60,90,120,150", Steady(5, 5, 30, until: 1205).Ages());
        Equal("10/0: plain last 10", "0,5,10,15,20,25,30,35,40,45", Steady(10, 0, 30).Ages());
        Equal("1/0: only the last", "0", Steady(1, 0, 30).Ages());
        Equal("T=0: only the cap applies", "0,5,10,15,20,25,30,35", Steady(5, 3, 0).Ages());

        int least = int.MaxValue, most = 0;
        sim = new Sim(5, 5, 30);
        for (int t = 0; t <= 1200; t += 5)
        {
            sim.Quicksave(t, t);
            if (t >= 300)
            {
                least = Math.Min(least, sim.Saves.Count);
                most = Math.Max(most, sim.Saves.Count);
            }
        }
        Equal("5/5/30: count stays at the limit once reached", "10..10", least + ".." + most);

        // Exact boundary: 30 apart passes, 29 does not.
        sim = new Sim(1, 5, 30);
        foreach (int t in new[] { 0, 29, 30, 59, 60, 61 }) sim.Add(t, t);
        sim.Prune("s6");
        Equal("spacing is inclusive", "0,30,60,61", sim.PlayTimes());

        // Reload: played to 295, then loaded the save at 100 and went on from there.
        sim = Steady(5, 5, 30, until: 300);
        Equal("reload: before", "150,180,210,240,270,275,280,285,290,295", sim.PlayTimes());
        sim.Quicksave(300, 105);
        Equal("reload: first save after it", "150,180,210,240,270,280,285,290,295,105", sim.PlayTimes());
        for (int i = 1; i <= 60; i++) sim.Quicksave(300 + 5 * i, 105 + 5 * i);
        Equal("reload: abandoned branch aged out", "0", sim.Saves.Count(s => s.Saved <= s_Start.AddMinutes(295)).ToString());
        Equal("reload: normal pattern again", "10", sim.Saves.Count.ToString());

        // System clock set back: the new save sorts as the oldest and must survive all the same.
        sim = new Sim(2, 0, 30);
        for (int t = 100; t < 105; t++) sim.Quicksave(t, t);
        sim.Quicksave(10, 105);
        Equal("clock set back: new save kept", "105,103,104", sim.PlayTimes());

        // First run with 12 quicksaves from before, 2 minutes apart; the new one is the 13th.
        sim = new Sim(5, 5, 30);
        for (int i = 0; i < 12; i++) sim.Add(2 * i, 2 * i);
        string id = sim.Add(24, 24);
        List<string> gone = sim.Prune(id);
        Equal("first run: 12 close saves", "0,16,18,20,22,24", sim.PlayTimes());
        Equal("first run: removed", "s2,s3,s4,s5,s6,s7,s8", string.Join(",", gone));

        // Deleted saves came back from another computer: 27 under 5/10/15. Pruned before the save.
        sim = new Sim(5, 10, 15);
        for (int i = 0; i < 27; i++) sim.Add(10 * i, 10 * i);
        Check("came back: 27 are too many", Retention.TooMany(sim.Saves.Count, 5, 10));
        sim.Prune(null);
        Equal("came back: after pruning before the save", "15", sim.Saves.Count.ToString());
        Check("came back: room for a new one", !Retention.TooMany(sim.Saves.Count, 5, 10));
        Equal("too many: only above newest + older + 5", "False,True",
            Retention.TooMany(20, 5, 10) + "," + Retention.TooMany(21, 5, 10));

        // Same input again, nothing new.
        foreach (int[] c in new[] { new[] { 5, 5, 30 }, new[] { 10, 0, 30 }, new[] { 1, 0, 30 }, new[] { 5, 3, 0 } })
        {
            sim = Steady(c[0], c[1], c[2]);
            Equal("stable when repeated " + string.Join("/", c), "0", sim.Prune(sim.Saves.Last().Id).Count.ToString());
        }

        // Random play with reloads: limits, order and stability hold for every save.
        var random = new Random(1);
        for (int run = 0; run < 500; run++)
        {
            int n = random.Next(1, 8), m = random.Next(0, 8), spacing = random.Next(0, 13) * 5;
            sim = new Sim(n, m, spacing);
            double real = 0, play = 0;
            for (int i = 0; i < 100; i++)
            {
                double step = random.Next(1, 20);
                real += step;
                play = random.Next(10) == 0 ? sim.Saves.Select(s => s.Played.TotalMinutes).DefaultIfEmpty(0).Min() : play + step;
                List<string> before = sim.Saves.Select(s => s.Id).ToList();
                string added = sim.Quicksave(real, play);
                before.Add(added);
                List<string> after = sim.Saves.Select(s => s.Id).ToList();
                Check("random: limit", after.Count <= n + m, quiet: true);
                Check("random: newest kept", before.Skip(before.Count - n).All(after.Contains), quiet: true);
                Check("random: stable", sim.Prune(added).Count == 0, quiet: true);
            }
        }
        Console.WriteLine("ok    random play: limit, newest kept, stable (500 runs of 100 saves)");

        // Pruning before a save as well as after it leaves the same saves as only after it.
        for (int run = 0; run < 2000; run++)
        {
            int n = random.Next(1, 8), m = random.Next(0, 8), spacing = random.Next(0, 13) * 5;
            var once = new Sim(n, m, spacing);
            var twice = new Sim(n, m, spacing);
            double real = 0;
            for (int i = random.Next(1, 40); i >= 0; i--)
            {
                real += random.Next(0, 20);
                double play = random.Next(0, 300);
                if (i == 0) twice.Prune(null);
                string added = once.Add(real, play);
                twice.Add(real, play);
                if (i == 0)
                {
                    once.Prune(added);
                    twice.Prune(added);
                }
            }
            Check("before and after: same saves left",
                once.Saves.Select(s => s.Id).SequenceEqual(twice.Saves.Select(s => s.Id)), quiet: true);
        }
        Console.WriteLine("ok    pruning before and after a save leaves the same as only after (2000 runs)");

        const string p = "Quick ";
        Equal("number: none yet", "1", Numbering.Next(new string[0], p).ToString());
        Equal("number: gaps after pruning", "13", Numbering.Next(new[] { "Quick 3", "Quick 12", "Quick 7" }, p).ToString());
        Equal("number: the game's unique suffix", "5", Numbering.Next(new[] { "Quick 4 19" }, p).ToString());
        Equal("number: other language, odd names", "9", Numbering.Next(new[] { "Schnell 8", "", null, "x", "Quick 99999999999" }, p).ToString());

        Console.WriteLine(s_Failed == 0 ? "All passed." : s_Failed + " FAILED.");
        return s_Failed == 0 ? 0 : 1;
    }

    private static Sim Steady(int newest, int older, int spacing, int until = 1200)
    {
        var sim = new Sim(newest, older, spacing);
        for (int t = 0; t < until; t += 5) sim.Quicksave(t, t);
        return sim;
    }

    private static void Equal(string name, string expected, string actual) =>
        Check(name + ": " + actual + (expected == actual ? "" : "   expected " + expected), expected == actual);

    private static void Check(string name, bool ok, bool quiet = false)
    {
        if (!ok) s_Failed++;
        if (!ok || !quiet) Console.WriteLine((ok ? "ok    " : "FAIL  ") + name);
    }
}
