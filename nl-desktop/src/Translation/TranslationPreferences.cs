using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace NexaLink.Translation
{
    // Provider-neutral preferences only. No credentials, messages or provider
    // settings are persisted here. An integration adapter maps these preferences.
    public sealed class DirectionPreferences
    {
        public bool Enabled { get; private set; }
        public string Source { get; private set; }
        public string Target { get; private set; }
        public DirectionPreferences(bool enabled, string source, string target)
        {
            Enabled = enabled;
            Source = CheckLanguage(source, true);
            Target = CheckLanguage(target, false);
        }
        private static string CheckLanguage(string value, bool allowAuto)
        {
            if (value == null || value.Length > 35)
                throw new ArgumentException("Invalid language tag.");
            if (String.Equals(value, "auto", StringComparison.OrdinalIgnoreCase))
            {
                if (allowAuto) return "auto";
                throw new ArgumentException("Automatic target is not supported.");
            }
            if (!Regex.IsMatch(value, @"\A[A-Za-z]{2,8}(?:-[A-Za-z0-9]{1,8})*\z"))
                throw new ArgumentException("Invalid language tag.");
            return value.ToLowerInvariant();
        }
    }

    public sealed class TranslationProfile
    {
        public DirectionPreferences Incoming { get; private set; }
        public DirectionPreferences Outgoing { get; private set; }
        public TranslationProfile(DirectionPreferences incoming, DirectionPreferences outgoing)
        {
            if (incoming == null || outgoing == null) throw new ArgumentNullException();
            Incoming = incoming;
            Outgoing = outgoing;
        }
        public static TranslationProfile Disabled()
        {
            // Provisional defaults; never enable translation or send data by default.
            return new TranslationProfile(new DirectionPreferences(false, "auto", "zh-Hans"),
                new DirectionPreferences(false, "auto", "en"));
        }
    }

    public sealed class TranslationPreferences
    {
        private readonly Dictionary<Guid, TranslationProfile> overrides;
        public TranslationProfile Global { get; private set; }
        public TranslationPreferences(TranslationProfile global)
        {
            if (global == null) throw new ArgumentNullException("global");
            Global = global;
            overrides = new Dictionary<Guid, TranslationProfile>();
        }
        public void SetGlobal(TranslationProfile profile)
        {
            if (profile == null) throw new ArgumentNullException("profile");
            Global = profile;
        }
        public void SetOverride(Guid accountId, TranslationProfile profile)
        {
            if (accountId == Guid.Empty || profile == null) throw new ArgumentException("Invalid override.");
            overrides[accountId] = profile;
        }
        public bool RemoveOverride(Guid accountId)
        {
            return overrides.Remove(accountId);
        }
        public TranslationProfile Resolve(Guid accountId)
        {
            TranslationProfile profile;
            return overrides.TryGetValue(accountId, out profile) ? profile : Global;
        }
        public KeyValuePair<Guid, TranslationProfile>[] GetOverrides()
        {
            var list = new List<KeyValuePair<Guid, TranslationProfile>>(overrides);
            list.Sort(delegate(KeyValuePair<Guid, TranslationProfile> a, KeyValuePair<Guid, TranslationProfile> b)
            { return a.Key.CompareTo(b.Key); });
            return list.ToArray();
        }
    }

    // A caller supplies an NL-owned local path, separate from the accepted
    // provider's configuration. Single writer; no concurrent process merging.
    public sealed class PreferencesStore
    {
        private readonly string path;
        public PreferencesStore(string path)
        {
            if (String.IsNullOrWhiteSpace(path)) throw new ArgumentException("Invalid settings path.");
            this.path = Path.GetFullPath(path);
        }
        private static XElement Direction(string name, DirectionPreferences direction)
        {
            return new XElement(name, new XAttribute("enabled", direction.Enabled),
                new XAttribute("source", direction.Source), new XAttribute("target", direction.Target));
        }
        private static XElement Profile(string name, TranslationProfile profile)
        {
            return new XElement(name, Direction("incoming", profile.Incoming), Direction("outgoing", profile.Outgoing));
        }
        private static XElement Single(XElement parent, XName name)
        {
            XElement result = null;
            foreach (XElement child in parent.Elements(name))
            {
                if (result != null) throw new InvalidDataException("Duplicate setting.");
                result = child;
            }
            if (result == null) throw new InvalidDataException("Required setting missing.");
            return result;
        }
        private static string Attr(XElement element, string name)
        {
            XAttribute attribute = element.Attribute(name);
            if (attribute == null) throw new InvalidDataException("Required attribute missing.");
            return attribute.Value;
        }
        private static DirectionPreferences ReadDirection(XElement element)
        {
            bool enabled;
            if (!Boolean.TryParse(Attr(element, "enabled"), out enabled))
                throw new InvalidDataException("Invalid enabled flag.");
            try { return new DirectionPreferences(enabled, Attr(element, "source"), Attr(element, "target")); }
            catch (ArgumentException ex) { throw new InvalidDataException("Invalid language setting.", ex); }
        }
        private static TranslationProfile ReadProfile(XElement element)
        {
            return new TranslationProfile(ReadDirection(Single(element, "incoming")), ReadDirection(Single(element, "outgoing")));
        }
        public TranslationPreferences Load()
        {
            XDocument doc;
            var options = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null,
                MaxCharactersInDocument = 1024 * 1024 };
            try
            {
                using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
                using (var reader = XmlReader.Create(stream, options))
                    doc = XDocument.Load(reader);
            }
            catch (FileNotFoundException) { return new TranslationPreferences(TranslationProfile.Disabled()); }
            catch (DirectoryNotFoundException) { return new TranslationPreferences(TranslationProfile.Disabled()); }
            catch (XmlException ex) { throw new InvalidDataException("Invalid translation settings XML.", ex); }
            if (doc.Root == null || doc.Root.Name != "translationPreferences" || Attr(doc.Root, "version") != "1")
                throw new InvalidDataException("Unsupported translation settings format.");
            var result = new TranslationPreferences(ReadProfile(Single(doc.Root, "global")));
            var seen = new HashSet<Guid>();
            foreach (var element in Single(doc.Root, "overrides").Elements("account"))
            {
                Guid account;
                if (!Guid.TryParseExact(Attr(element, "id"), "D", out account) || account == Guid.Empty || !seen.Add(account))
                    throw new InvalidDataException("Invalid or duplicate account override.");
                result.SetOverride(account, ReadProfile(element));
            }
            return result;
        }
        public void Save(TranslationPreferences preferences)
        {
            if (preferences == null) throw new ArgumentNullException("preferences");
            var accounts = new XElement("overrides");
            foreach (var pair in preferences.GetOverrides())
            {
                var account = Profile("account", pair.Value);
                account.SetAttributeValue("id", pair.Key.ToString("D"));
                accounts.Add(account);
            }
            var doc = new XDocument(new XElement("translationPreferences", new XAttribute("version", "1"),
                Profile("global", preferences.Global), accounts));
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    doc.Save(stream);
                    stream.Flush(true);
                }
                if (File.Exists(path)) File.Replace(temp, path, null);
                else File.Move(temp, path);
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }
    }
}
