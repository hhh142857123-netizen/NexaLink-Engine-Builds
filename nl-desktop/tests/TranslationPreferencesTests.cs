using System;
using System.IO;
using System.Xml.Linq;
using NexaLink.Translation;

internal static class TranslationPreferencesTests
{
    private static int count;
    private static void Check(bool result, string name)
    {
        if (!result) throw new Exception("FAIL: " + name);
        Console.WriteLine("PASS: " + name);
        count++;
    }
    private static void Throws<T>(Action action, string name) where T : Exception
    {
        bool caught = false;
        try { action(); } catch (T) { caught = true; }
        Check(caught, name);
    }
    private static TranslationProfile Profile(bool incoming, bool outgoing)
    {
        return new TranslationProfile(new DirectionPreferences(incoming,"AUTO","zh-Hans"),
            new DirectionPreferences(outgoing,"zh-Hans","EN"));
    }
    private static int Main()
    {
        string dir = Path.Combine(Path.GetTempPath(), "NL-pref-test-" + Guid.NewGuid().ToString("N"));
        string path = Path.Combine(dir, "settings.xml");
        try
        {
            var store = new PreferencesStore(path);
            var settings = store.Load();
            Guid a = Guid.NewGuid(), b = Guid.NewGuid();
            Check(!settings.Global.Incoming.Enabled && !settings.Global.Outgoing.Enabled, "missing settings safe defaults");
            Check(settings.Resolve(a) == settings.Global, "global fallback");
            settings.SetGlobal(Profile(true,false));
            settings.SetOverride(a,Profile(false,true));
            Check(settings.Resolve(a).Outgoing.Enabled && !settings.Resolve(a).Incoming.Enabled, "account override");
            Check(settings.Resolve(b).Incoming.Enabled && !settings.Resolve(b).Outgoing.Enabled, "account isolation");
            Throws<ArgumentException>(delegate { settings.SetOverride(Guid.Empty,Profile(true,true)); }, "empty id rejected");
            Throws<ArgumentException>(delegate { new DirectionPreferences(true,"auto","auto"); }, "automatic target rejected");
            Throws<ArgumentException>(delegate { new DirectionPreferences(true,"en","bad tag"); }, "malformed tag rejected");
            Check(settings.Global.Incoming.Source == "auto" && settings.Global.Incoming.Target == "zh-hans", "language normalization");
            store.Save(settings);
            settings = store.Load();
            Check(settings.Resolve(a).Outgoing.Enabled && settings.Resolve(b).Incoming.Enabled, "round trip");
            Check(settings.RemoveOverride(a) && settings.Resolve(a) == settings.Global, "clear override");
            settings.SetGlobal(Profile(false,false));
            store.Save(settings);
            Check(!store.Load().Resolve(a).Incoming.Enabled && store.Load().GetOverrides().Length == 0, "atomic replacement");
            Check(Directory.GetFiles(dir).Length == 1, "temporary files removed");
            string valid = File.ReadAllText(path);
            File.WriteAllText(path,valid.Replace("version=\"1\"","version=\"2\""));
            Throws<InvalidDataException>(delegate { store.Load(); }, "unknown schema rejected");
            File.WriteAllText(path,"<!DOCTYPE x [<!ENTITY e SYSTEM 'file:///not-a-real-file'>]><x>&e;</x>");
            Throws<InvalidDataException>(delegate { store.Load(); }, "DTD rejected");
            Console.WriteLine("PASS: " + count + " preference checks; no provider or network tested.");
            return 0;
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir,true); }
    }
}
