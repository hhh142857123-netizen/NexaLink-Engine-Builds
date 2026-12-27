using System;
using System.Reflection;
using System.Windows.Forms;
using NexaLink.Translation;
class PanelTests {
    static T Field<T>(TranslationSettingsPanel p,string name) { return (T)p.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(p); }
    static void Apply(TranslationSettingsPanel p,bool inherit) { p.GetType().GetMethod("Apply",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(p,new object[]{inherit}); }
    static void Check(bool ok,string name) { if(!ok) throw new Exception(name); Console.WriteLine("PASS: "+name); }
    [STAThread] static int Main() {
        try {
            var original=new TranslationPreferences(TranslationProfile.Disabled());
            var a=Guid.NewGuid(); var b=Guid.NewGuid();
            TranslationPreferences saved=null;
            using(var p=new TranslationSettingsPanel()) {
                Check(!p.Enabled,"unbound disabled");
                p.Bind(original,Guid.Empty,x=>saved=x);
                Check(!Field<Button>(p,"inherit").Enabled,"global cannot inherit");
                Field<CheckBox>(p,"incoming").Checked=true;
                Apply(p,false);
                Check(saved.Global.Incoming.Enabled && !original.Global.Incoming.Enabled,"global save copy");
                p.Bind(saved,a,x=>saved=x);
                Field<TextBox>(p,"intg").Text="fr";
                Apply(p,false);
                Check(saved.Resolve(a).Incoming.Target=="fr" && saved.Resolve(b).Incoming.Target=="zh-hans","account isolation");
                Apply(p,true);
                Check(saved.GetOverrides().Length==0,"inherit global");
                var previous=saved;
                Field<TextBox>(p,"intg").Text="auto";
                Apply(p,false);
                Check(Object.ReferenceEquals(previous,saved),"invalid target rejected");
                p.Bind(saved,a,x=>{throw new System.IO.IOException();});
                Field<TextBox>(p,"intg").Text="de";
                Apply(p,false);
                Check(Object.ReferenceEquals(previous,Field<TranslationPreferences>(p,"preferences")) && previous.GetOverrides().Length==0,"failed persistence retains prior state");
            }
            return 0;
        } catch(Exception e) { Console.Error.WriteLine(e); return 1; }
    }
}
