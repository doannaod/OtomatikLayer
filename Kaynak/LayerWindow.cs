using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Inv=Inventor;

namespace OtomatikLayer {
 public sealed class LayerWindow : Form {
  readonly Inv.Application app;
  readonly Inv.DrawingDocument document;
  readonly InventorEngine engine;
  public ScanData Data {get;private set;}
  public LayerPlan Plan {get;}=new LayerPlan();
  DataGridView grid;
  ListBox groups;
  ComboBox target,colors,lines,scope;
  TextBox search;
  Label status,summary,selectedName;
  Button apply,assemblies,auto;
  bool updating;
  public LayerWindow(Inv.Application application,Inv.DrawingDocument drawing) {
   app=application;document=drawing;engine=new InventorEngine(app,document);
   Text="Otomatik Layer v"+typeof(LayerWindow).Assembly.GetName().Version.ToString(3)+" · Inventor 2027";
   Font=SystemFonts.MessageBoxFont;AutoScaleMode=AutoScaleMode.Font;
   ClientSize=new Size(1050,690);MinimumSize=new Size(980,680);
   StartPosition=FormStartPosition.CenterParent;ShowInTaskbar=false;
   var root=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=5,Padding=new Padding(12)};
   root.RowStyles.Add(new RowStyle(SizeType.Absolute,44));
   root.RowStyles.Add(new RowStyle(SizeType.Absolute,30));
   root.RowStyles.Add(new RowStyle(SizeType.Percent,100));
   root.RowStyles.Add(new RowStyle(SizeType.Absolute,123));
   root.RowStyles.Add(new RowStyle(SizeType.Absolute,65));
   Controls.Add(root);
   var top=new FlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=false};
   top.Controls.Add(Btn("Parçaları Tara",125,Scan));
   assemblies=Btn("Tek Kalem Montajlar",165,ChooseAssemblies);assemblies.Enabled=false;top.Controls.Add(assemblies);
   auto=Btn("Otomatik Layer Ata",160,AutoAssign);auto.Enabled=false;top.Controls.Add(auto);
   top.Controls.Add(Btn("Sıfırla",80,ResetPlan));root.Controls.Add(top,0,0);
   summary=new Label{Dock=DockStyle.Fill,Text=document.DisplayName+" · Önce Parçaları Tara düğmesine basın.",AutoEllipsis=true,TextAlign=ContentAlignment.MiddleLeft};root.Controls.Add(summary,0,1);
   var center=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1};
   center.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,175));center.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));root.Controls.Add(center,0,2);
   var left=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=2,Padding=new Padding(0,0,10,0)};
   left.RowStyles.Add(new RowStyle(SizeType.Absolute,26));left.RowStyles.Add(new RowStyle(SizeType.Percent,100));
   left.Controls.Add(new Label{Text="Layer grupları",Dock=DockStyle.Fill},0,0);
   groups=new ListBox{Dock=DockStyle.Fill,IntegralHeight=false,BorderStyle=BorderStyle.FixedSingle};
   groups.Items.AddRange(new object[]{"Atanmayanlar","Tümü"});groups.SelectedIndex=0;groups.SelectedIndexChanged+=(s,e)=>RefreshList();left.Controls.Add(groups,0,1);center.Controls.Add(left,0,0);
   var right=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=2};right.RowStyles.Add(new RowStyle(SizeType.Absolute,34));right.RowStyles.Add(new RowStyle(SizeType.Percent,100));
   var find=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1};find.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,65));find.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
   find.Controls.Add(new Label{Text="Aile ara",Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft},0,0);search=new TextBox{Dock=DockStyle.Fill};search.TextChanged+=(s,e)=>RefreshList();find.Controls.Add(search,1,0);right.Controls.Add(find,0,0);
   grid=new DataGridView{Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,AllowUserToResizeRows=false,RowHeadersVisible=false,SelectionMode=DataGridViewSelectionMode.FullRowSelect,MultiSelect=false,AutoGenerateColumns=false,BackgroundColor=SystemColors.Window,BorderStyle=BorderStyle.FixedSingle,AutoSizeRowsMode=DataGridViewAutoSizeRowsMode.AllCells};
   grid.Columns.Add("Family","Parça / ekipman ailesi");grid.Columns[0].AutoSizeMode=DataGridViewAutoSizeColumnMode.Fill;
   grid.Columns.Add("Kind","Kapsam");grid.Columns[1].Width=105;
   grid.Columns.Add("Count","Adet");grid.Columns[2].Width=65;
   grid.Columns.Add("Layer","Hedef layer");grid.Columns[3].Width=160;
   foreach(DataGridViewColumn column in grid.Columns)column.SortMode=DataGridViewColumnSortMode.NotSortable;
   grid.SelectionChanged+=(s,e)=>SelectionChanged();right.Controls.Add(grid,0,1);center.Controls.Add(right,1,0);
   var editor=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=3,Padding=new Padding(0,10,0,0)};
   editor.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,90));editor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
   editor.RowStyles.Add(new RowStyle(SizeType.Absolute,25));editor.RowStyles.Add(new RowStyle(SizeType.Absolute,39));editor.RowStyles.Add(new RowStyle(SizeType.Absolute,39));
   selectedName=new Label{Dock=DockStyle.Fill,AutoEllipsis=true,Text="Bir aile seçin."};editor.Controls.Add(selectedName,0,0);editor.SetColumnSpan(selectedName,2);
   editor.Controls.Add(new Label{Text="Hedef layer",Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft},0,1);
   var targetRow=new FlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=false};
   target=new ComboBox{Width=300,DropDownStyle=ComboBoxStyle.DropDown,AutoCompleteMode=AutoCompleteMode.SuggestAppend,AutoCompleteSource=AutoCompleteSource.ListItems};target.SelectionChangeCommitted+=(s,e)=>LoadStyle();target.TextChanged+=(s,e)=>{if(!updating)LoadStyle();};
   targetRow.Controls.Add(target);targetRow.Controls.Add(Btn("Layer'a Ekle",115,Assign));targetRow.Controls.Add(Btn("Atamayı Kaldır",125,Remove));targetRow.Controls.Add(Btn("Ağaçta Bul",100,Reveal));editor.Controls.Add(targetRow,1,1);
   editor.Controls.Add(new Label{Text="Özellikler",Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft},0,2);
   var styleRow=new FlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=false};
   colors=new ComboBox{Width=145,DropDownStyle=ComboBoxStyle.DropDownList,DrawMode=DrawMode.OwnerDrawFixed,ItemHeight=22};colors.Items.AddRange(Palette.Names);colors.SelectedIndex=0;colors.DrawItem+=DrawColor;
   lines=new ComboBox{Width=130,DropDownStyle=ComboBoxStyle.DropDownList};lines.Items.AddRange(Palette.Lines);lines.SelectedIndex=0;
   styleRow.Controls.Add(colors);styleRow.Controls.Add(lines);styleRow.Controls.Add(new Label{Text="Aynı layer'ın rengi ve çizgi tipi ortaktır.",AutoSize=true,Padding=new Padding(8,5,0,0)});editor.Controls.Add(styleRow,1,2);root.Controls.Add(editor,0,3);
   var foot=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=3,RowCount=2};foot.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));foot.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,155));foot.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,105));
   status=new Label{Dock=DockStyle.Fill,Text="Başlangıçta layer atanmaz. Makine ve vanaları Tek Kalem Montajlar bölümünden işaretleyebilirsiniz.",AutoEllipsis=true};foot.Controls.Add(status,0,0);foot.SetRowSpan(status,2);
   scope=new ComboBox{Width=150,DropDownStyle=ComboBoxStyle.DropDownList};scope.Items.AddRange(new object[]{"Tüm sayfalar","Aktif sayfa"});scope.SelectedIndex=0;
   scope.SelectedIndexChanged+=(s,e)=>{if(Data!=null){Data=null;Plan.Reset();UpdateGroups();RefreshList();assemblies.Enabled=auto.Enabled=apply.Enabled=false;status.Text="Sayfa kapsamı değişti. Yeniden tarayın.";}};
   foot.Controls.Add(scope,1,0);
   apply=Btn("Uygula",100,(s,e)=>{if(Plan.Assignments.Count==0){status.Text="Önce elle atayın veya Otomatik Layer Ata düğmesini kullanın.";return;}DialogResult=DialogResult.OK;Close();});apply.Enabled=false;foot.Controls.Add(apply,2,0);root.Controls.Add(foot,0,4);
   var tip=new ToolTip();tip.SetToolTip(auto,"Listedeki arama veya filtreye bakmadan, taranan bütün atanmamış ailelere Layer1, Layer2… verir.");tip.SetToolTip(assemblies,"Makine ve vanaları bir kere işaretleyin. İçindeki bütün parçalar tek layer'a gider.");tip.SetToolTip(scope,"Kapsamı değiştirmek tarama ve planı temizler; çizime uygulanmış layer'ları silmez.");
  }
  static Button Btn(string text,int width,EventHandler handler){var b=new Button{Text=text,Width=width,Height=31,UseVisualStyleBackColor=true,AutoEllipsis=false};b.Click+=handler;return b;}
  void DrawColor(object sender,DrawItemEventArgs e){e.DrawBackground();if(e.Index<0)return;using(var b=new SolidBrush(Palette.Colors[e.Index]))e.Graphics.FillRectangle(b,e.Bounds.X+4,e.Bounds.Y+4,22,e.Bounds.Height-8);e.Graphics.DrawRectangle(SystemPens.ControlDark,e.Bounds.X+4,e.Bounds.Y+4,22,e.Bounds.Height-8);using(var text=new SolidBrush(e.ForeColor))e.Graphics.DrawString(Palette.Names[e.Index],e.Font,text,e.Bounds.X+34,e.Bounds.Y+3);e.DrawFocusRectangle();}
  FamilyGroup Selected {get {return grid.SelectedRows.Count==0?null:grid.SelectedRows[0].Tag as FamilyGroup;}}
  void Scan(object sender,EventArgs e) {
   UseWaitCursor=true;
   try {
    var fresh=engine.Scan(scope.SelectedIndex==0);Data=fresh;Plan.Reset();target.Items.Clear();target.Text="";search.Clear();UpdateGroups();RefreshList();
    assemblies.Enabled=auto.Enabled=apply.Enabled=true;
    string note=Data.Notes.Count==0?"": " · "+Data.Notes.Count+" not var; Ayrıntılar dosyasına yazılır.";
    status.Text="Tarama tamamlandı. Makine/vanaları Tek Kalem Montajlar'dan işaretleyin; sonra ailelere layer verin."+note;
    if(Data.Notes.Count>0){string report=LocalStore.Log(string.Join(Environment.NewLine,Data.Notes));MessageBox.Show(this,"Tarama notları:\n"+string.Join("\n",Data.Notes.Take(8))+"\n\nRapor: "+report,"Tarama bilgisi",MessageBoxButtons.OK,MessageBoxIcon.Information);}
    if(!Data.BoundariesReviewed){UseWaitCursor=false;ChooseAssemblies(this,EventArgs.Empty);}
   }catch(Exception ex){Error(ex);}finally{UseWaitCursor=false;}
  }
  void ChooseAssemblies(object sender,EventArgs e) {
   if(Data==null)return;
   using(var dialog=new AssemblyWindow(Data.Model)) {
    if(dialog.ShowDialog(this)!=DialogResult.OK)return;
    Data.Model.Atomic.Clear();Data.Model.Atomic.UnionWith(dialog.Chosen);Data.Model.Rebuild();Data.BoundariesReviewed=true;Plan.Prune(Data.Model.Groups.Values);
    try{LocalStore.SaveAtomic(document,Data.Model.Atomic);}catch(Exception ex){MessageBox.Show(this,"Tercihler bu oturumda kullanılacak; diske kaydedilemedi: "+ex.Message);}
    UpdateGroups();RefreshList();status.Text="Tek kalem sınırları güncellendi. Makinenin iç parçaları genel aile listesine girmez.";
   }
  }
  void UpdateGroups() {
   updating=true;string previous=Convert.ToString(groups.SelectedItem);groups.Items.Clear();groups.Items.AddRange(new object[]{"Atanmayanlar","Tümü"});
   foreach(var name in Plan.Assignments.Values.Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x=>x,StringComparer.CurrentCultureIgnoreCase))groups.Items.Add(name);
   groups.SelectedItem=previous;if(groups.SelectedIndex<0)groups.SelectedIndex=0;
   target.Items.Clear();foreach(var name in Plan.Styles.Values.Select(x=>x.Name).OrderBy(x=>x,StringComparer.CurrentCultureIgnoreCase))target.Items.Add(name);
   updating=false;
  }
  void RefreshList() {
   if(updating||grid==null)return;updating=true;
   string previous=Selected?.Key??"";grid.Rows.Clear();
   if(Data!=null) {
    string filter=Convert.ToString(groups.SelectedItem),query=search.Text.Trim();
    foreach(var g in Data.Model.Groups.Values.OrderBy(x=>Plan.Target(x.Key)==""?"\uffff":Plan.Target(x.Key),StringComparer.CurrentCultureIgnoreCase).ThenBy(x=>x.Name,StringComparer.CurrentCultureIgnoreCase)) {
     string name=Plan.Target(g.Key);
     if(filter=="Atanmayanlar"&&name!="")continue;
     if(filter!="Atanmayanlar"&&filter!="Tümü"&&!string.Equals(filter,name,StringComparison.OrdinalIgnoreCase))continue;
     if(query!=""&&!g.Name.Contains(query,StringComparison.CurrentCultureIgnoreCase)&&!g.Members.Any(n=>n.Name.Contains(query,StringComparison.CurrentCultureIgnoreCase)||n.Description.Contains(query,StringComparison.CurrentCultureIgnoreCase)))continue;
     int i=grid.Rows.Add(g.Name,g.WholeAssembly?"Tek kalem":"Parça",g.Count,name==""?"Atanmadı":name);grid.Rows[i].Tag=g;
     grid.Rows[i].Cells[0].ToolTipText=string.Join("\n",g.Members.Select(n=>n.Name+(n.Description==""?"":" · "+n.Description)).Distinct().Take(8));
    }
    summary.Text=document.DisplayName+" · "+Data.Model.Groups.Count+" aile · "+Data.Model.Groups.Values.Sum(x=>x.Count)+" yerleşim · "+Plan.Assignments.Count+" aile planlandı";
   }else summary.Text=document.DisplayName+" · Yeniden tarama bekleniyor.";
   grid.ClearSelection();foreach(DataGridViewRow row in grid.Rows)if(((FamilyGroup)row.Tag).Key==previous){row.Selected=true;grid.CurrentCell=row.Cells[0];break;}
   updating=false;SelectionChanged();
  }
  void SelectionChanged() {
   if(updating)return;var g=Selected;target.Text="";
   selectedName.Text=g==null?"Bir aile seçin.":g.Name+" · "+g.Count+" yerleşim"+(g.WholeAssembly?" · Bütün alt parçaları dahildir.":"");
   if(g!=null){target.Text=Plan.Target(g.Key);LoadStyle();}
  }
  void LoadStyle(){if(Plan.Styles.TryGetValue(target.Text.Trim(),out var s)){colors.SelectedIndex=s.ColorIndex;lines.SelectedItem=s.Line;}}
  void Assign(object sender,EventArgs e) {
   try{if(Data==null)return;if(!Data.BoundariesReviewed){ChooseAssemblies(this,EventArgs.Empty);status.Text=Data.BoundariesReviewed?"Montaj sınırları güncellendi; listeden aileyi yeniden seçin.":"Atamadan önce Tek Kalem Montajlar seçimini Tamam ile onaylayın.";return;}var g=Selected;if(g==null)throw new InvalidOperationException("Önce listeden bir aile seçin.");Plan.Assign(g.Key,target.Text,colors.SelectedIndex,lines.Text);UpdateGroups();RefreshList();status.Text=g.Name+" ailesi plana eklendi. Çizime yazmak için Uygula.";}catch(Exception ex){Error(ex);}
  }
  void Remove(object sender,EventArgs e){var g=Selected;if(g==null)return;Plan.Assignments.Remove(g.Key);UpdateGroups();RefreshList();status.Text="Ailenin planı kaldırıldı. Çizimde daha önce uygulanmış layer değiştirilmedi.";}
  void AutoAssign(object sender,EventArgs e){if(Data==null)return;if(!Data.BoundariesReviewed){ChooseAssemblies(this,EventArgs.Empty);if(!Data.BoundariesReviewed)return;}int count=Plan.AutoAssign(Data.Model.Groups.Values);UpdateGroups();RefreshList();status.Text=count+" atanmamış aileye otomatik layer adı verildi. Elle atamalar ve tek kalem montajlar korundu. Uygula ile çizime yazılır.";}
  void ResetPlan(object sender,EventArgs e){Plan.Reset();target.Items.Clear();target.Text="";colors.SelectedIndex=0;lines.SelectedIndex=0;search.Clear();UpdateGroups();RefreshList();status.Text="Layer planı ve isim geçmişi tamamen temizlendi. Tek kalem tercihleri ve çizimde uygulanmış layer'lar korundu.";}
  void Reveal(object sender,EventArgs e) {
   var g=Selected;if(g==null)return;var occurrence=g.Members[0].Occurrence;
   if(occurrence==null){status.Text="Bu aile doğrudan IPT görünüşünden geliyor; alt montaj düğümü yok.";return;}
   foreach(Inv.BrowserPane pane in document.BrowserPanes) {
    try{var node=pane.GetBrowserNodeFromObject(occurrence);node.EnsureVisible();status.Text="Ailenin ilk yerleşimi Inventor ağacında görünür hâle getirildi.";return;}catch{}
   }
   status.Text="Bu görünüşte Inventor ağaç düğümü bulunamadı. Kaynak: "+g.Members[0].Name;
  }
  void Error(Exception ex){string message=ex.Message;try{message+="\n\nRapor: "+LocalStore.Log(ex.ToString());}catch{}MessageBox.Show(this,message,"Otomatik Layer",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
 }
 public sealed class AssemblyWindow : Form {
  public HashSet<string> Chosen {get;}
  readonly TreeView tree;
  bool syncing;
  public AssemblyWindow(ProjectModel model) {
   Chosen=new HashSet<string>(model.Atomic,StringComparer.OrdinalIgnoreCase);
   Text="Tek Kalem Montajlar";Font=SystemFonts.MessageBoxFont;AutoScaleMode=AutoScaleMode.Font;ClientSize=new Size(780,550);MinimumSize=new Size(650,470);StartPosition=FormStartPosition.CenterParent;ShowInTaskbar=false;
   var layout=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=3,Padding=new Padding(12)};layout.RowStyles.Add(new RowStyle(SizeType.Absolute,66));layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,43));Controls.Add(layout);
   layout.Controls.Add(new Label{Dock=DockStyle.Fill,Text="Makine veya vana gibi bütün kalacak montajları işaretleyin.\nİçindeki bütün parçalar onun layer'ına gider. Aynı ailedeki montajlar birlikte işaretlenir.\nBorulama gibi açılacak grupları işaretlemeyin; içindeki aileler birlikte listelenir."},0,0);
   tree=new TreeView{Dock=DockStyle.Fill,CheckBoxes=true,HideSelection=false,ShowNodeToolTips=true};layout.Controls.Add(tree,0,1);
   foreach(var source in model.Roots.GroupBy(n=>n.SourceId)) {
    string label=System.IO.Path.GetFileName(source.Key.Split('\u001f')[0]);var root=tree.Nodes.Add(label);
    foreach(var n in source) AddAssembly(n,root);
    root.Expand();
   }
   tree.BeforeCheck+=(s,e)=>{if(e.Node.Tag==null)e.Cancel=true;};
   tree.AfterCheck+=(s,e)=>{if(syncing)return;var part=e.Node.Tag as PartNode;if(part==null)return;syncing=true;if(e.Node.Checked)Chosen.Add(part.FamilyKey);else Chosen.Remove(part.FamilyKey);foreach(TreeNode root in tree.Nodes)Sync(root,part.FamilyKey,e.Node.Checked);syncing=false;};
   var foot=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.RightToLeft};
   var ok=new Button{Text="Tamam",Width=100,Height=30,DialogResult=DialogResult.OK,UseVisualStyleBackColor=true};var cancel=new Button{Text="Vazgeç",Width=100,Height=30,DialogResult=DialogResult.Cancel,UseVisualStyleBackColor=true};
   var clear=new Button{Text="İşaretleri Temizle",Width=145,Height=30,UseVisualStyleBackColor=true};clear.Click+=(s,e)=>{Chosen.Clear();syncing=true;foreach(TreeNode root in tree.Nodes)Clear(root);syncing=false;};
   foot.Controls.Add(ok);foot.Controls.Add(cancel);foot.Controls.Add(clear);layout.Controls.Add(foot,0,2);AcceptButton=ok;CancelButton=cancel;
  }
  void AddAssembly(PartNode n,TreeNode parent) {
   if(!n.IsAssembly)return;
   var node=parent.Nodes.Add(n.Name);node.Tag=n;node.Checked=Chosen.Contains(n.FamilyKey);node.ToolTipText="Aile: "+n.FamilyName+"\nAlt IPT: "+n.Leaves().Count()+"\n"+n.Description;
   foreach(var c in n.Children)AddAssembly(c,node);
  }
  static void Sync(TreeNode node,string family,bool value){if(node.Tag is PartNode n&&n.FamilyKey==family)node.Checked=value;foreach(TreeNode c in node.Nodes)Sync(c,family,value);}
  static void Clear(TreeNode n){n.Checked=false;foreach(TreeNode c in n.Nodes)Clear(c);}
 }
}
