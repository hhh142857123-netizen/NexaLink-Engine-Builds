using System;
using System.Windows.Forms;
using System.Drawing;
namespace NexaLink.Translation {
    // Host-owned persistence and account selection. No provider calls.
    public sealed class TranslationSettingsPanel : UserControl {
        private readonly CheckBox incoming = new CheckBox(), outgoing = new CheckBox();
        private readonly TextBox ins = new TextBox(), intg = new TextBox(), outs = new TextBox(), outtg = new TextBox();
        private readonly Label status = new Label();
        private readonly Button save = new Button(), inherit = new Button();
        private Guid account;
        private TranslationPreferences preferences;
        private Action<TranslationPreferences> persist;
        public TranslationSettingsPanel() {
            Dock = DockStyle.Fill; AutoScroll = true;
            var table = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2, Padding = new Padding(12) };
            table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            incoming.Text = "Enable incoming"; outgoing.Text = "Enable outgoing";
            incoming.AutoSize = outgoing.AutoSize = true;
            Add(table,"Incoming",incoming); Add(table,"Source",ins); Add(table,"Target",intg);
            Add(table,"Outgoing",outgoing); Add(table,"Source",outs); Add(table,"Target",outtg);
            save.Text="Save"; inherit.Text="Use global"; inherit.AutoSize=true;
            Add(table,"",save); Add(table,"",inherit);
            status.AutoSize=true; Add(table,"Status",status);
            Controls.Add(table);
            save.Click += delegate { Apply(false); };
            inherit.Click += delegate { Apply(true); };
            Enabled=false;
        }
        private static void Add(TableLayoutPanel table,string label,Control control) {
            int row=table.RowCount++; table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            table.Controls.Add(new Label { Text=label, AutoSize=true, Anchor=AnchorStyles.Left },0,row);
            control.Anchor=AnchorStyles.Left | AnchorStyles.Right; table.Controls.Add(control,1,row);
        }
        public void Bind(TranslationPreferences value,Guid accountId,Action<TranslationPreferences> savePreferences) {
            if(value==null || savePreferences==null) throw new ArgumentNullException();
            preferences=value; account=accountId; persist=savePreferences; Enabled=true; RefreshFields();
        }
        private void RefreshFields() {
            var p=preferences.Resolve(account);
            incoming.Checked=p.Incoming.Enabled; ins.Text=p.Incoming.Source; intg.Text=p.Incoming.Target;
            outgoing.Checked=p.Outgoing.Enabled; outs.Text=p.Outgoing.Source; outtg.Text=p.Outgoing.Target;
            inherit.Enabled=account!=Guid.Empty; status.Text=account==Guid.Empty?"Global settings":"Account settings";
        }
        private void Apply(bool useGlobal) {
            try {
                if(useGlobal && account==Guid.Empty) return;
                var next=new TranslationPreferences(preferences.Global);
                foreach(var pair in preferences.GetOverrides()) next.SetOverride(pair.Key,pair.Value);
                if(useGlobal) next.RemoveOverride(account);
                else {
                    var p=new TranslationProfile(new DirectionPreferences(incoming.Checked,ins.Text,intg.Text),
                        new DirectionPreferences(outgoing.Checked,outs.Text,outtg.Text));
                    if(account==Guid.Empty) next.SetGlobal(p); else next.SetOverride(account,p);
                }
                persist(next); preferences=next; RefreshFields(); status.Text="Saved";
            } catch(ArgumentException) { status.Text="Invalid language settings"; }
              catch(Exception) { status.Text="Save failed; previous settings retained"; }
        }
    }
}
