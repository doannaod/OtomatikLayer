using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace OtomatikLayer {
 public static class Dialogs {
  public static void Show(IWin32Window owner,string title,string message,bool error=false) {
   using(var dialog=new Form{Name="notice",Text=title,Font=SystemFonts.MessageBoxFont,AutoScaleMode=AutoScaleMode.Font,StartPosition=FormStartPosition.CenterParent,ShowInTaskbar=false,MinimizeBox=false,MaximizeBox=false,FormBorderStyle=FormBorderStyle.FixedDialog,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,Padding=new Padding(14)}) {
    var root=new TableLayoutPanel{AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,ColumnCount=2,RowCount=2,Dock=DockStyle.Fill};root.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));root.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
    using(var icon=(error?SystemIcons.Error:SystemIcons.Information).ToBitmap()) {
     root.Controls.Add(new PictureBox{Image=icon,Size=new Size(36,36),SizeMode=PictureBoxSizeMode.CenterImage,Margin=new Padding(0,6,16,0)},0,0);
     var label=new Label{Text=message,UseMnemonic=false,AutoSize=true,MaximumSize=new Size(580,0),Margin=new Padding(0,5,0,15)};root.Controls.Add(label,1,0);
     var ok=new Button{Text=I18n.T("ok"),AutoSize=true,Padding=new Padding(25,5,25,5),Anchor=AnchorStyles.Right,UseVisualStyleBackColor=true,DialogResult=DialogResult.OK};root.Controls.Add(ok,1,1);dialog.Controls.Add(root);dialog.AcceptButton=ok;dialog.CancelButton=ok;
     dialog.ShowDialog(owner);
    }
   }
  }
 }
 public sealed class SettingsWindow : Form {
  readonly ComboBox language;
  public string SelectedLanguage=>language.SelectedIndex==1?"en":"tr";
  public SettingsWindow() {
   Text=I18n.T("settings");Font=SystemFonts.MessageBoxFont;AutoScaleMode=AutoScaleMode.Font;StartPosition=FormStartPosition.CenterParent;ShowInTaskbar=false;FormBorderStyle=FormBorderStyle.FixedDialog;MinimizeBox=MaximizeBox=false;AutoSize=true;AutoSizeMode=AutoSizeMode.GrowAndShrink;Padding=new Padding(14);
   var root=new TableLayoutPanel{AutoSize=true,ColumnCount=2,RowCount=3,Dock=DockStyle.Fill};root.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));root.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
   root.Controls.Add(new Label{Text=I18n.T("language"),AutoSize=true,Margin=new Padding(3,7,20,10)},0,0);language=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=180};language.Items.AddRange(new object[]{"Türkçe","English"});language.SelectedIndex=I18n.English?1:0;root.Controls.Add(language,1,0);
   var note=new Label{Text=I18n.T("languageNote"),AutoSize=true,MaximumSize=new Size(430,0),Margin=new Padding(3,12,3,15)};root.Controls.Add(note,0,1);root.SetColumnSpan(note,2);
   var footer=new FlowLayoutPanel{AutoSize=true,FlowDirection=FlowDirection.RightToLeft,Dock=DockStyle.Fill};var ok=new Button{Text=I18n.T("ok"),AutoSize=true,Padding=new Padding(16,5,16,5),UseVisualStyleBackColor=true,DialogResult=DialogResult.OK};var cancel=new Button{Text=I18n.T("cancel"),AutoSize=true,Padding=new Padding(16,5,16,5),UseVisualStyleBackColor=true,DialogResult=DialogResult.Cancel};footer.Controls.Add(ok);footer.Controls.Add(cancel);root.Controls.Add(footer,0,2);root.SetColumnSpan(footer,2);Controls.Add(root);AcceptButton=ok;CancelButton=cancel;
  }
 }
 public sealed class AssemblyWindow : Form {
  public HashSet<string> Chosen {get;}
  readonly TreeView tree;
  bool syncing;
  public AssemblyWindow(ProjectModel model) {
   Chosen=new HashSet<string>(model.Atomic,StringComparer.OrdinalIgnoreCase);Text=I18n.T("assemblies");Font=SystemFonts.MessageBoxFont;AutoScaleDimensions=new SizeF(7,15);AutoScaleMode=AutoScaleMode.Font;ClientSize=new Size(810,570);MinimumSize=new Size(660,470);StartPosition=FormStartPosition.CenterParent;ShowInTaskbar=false;
   var root=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=3,Padding=new Padding(12)};root.RowStyles.Add(new RowStyle(SizeType.AutoSize));root.RowStyles.Add(new RowStyle(SizeType.Percent,100));root.RowStyles.Add(new RowStyle(SizeType.AutoSize));Controls.Add(root);
   var note=new Label{Text=I18n.T("assemblyHelp"),AutoSize=true,Margin=new Padding(3,3,3,12)};root.Controls.Add(note,0,0);root.Layout+=(s,e)=>note.MaximumSize=new Size(Math.Max(200,root.ClientSize.Width-30),0);
   tree=new TreeView{Dock=DockStyle.Fill,CheckBoxes=true,HideSelection=false,ShowNodeToolTips=true};root.Controls.Add(tree,0,1);
   foreach(var source in model.Roots.GroupBy(n=>n.SourceId)){string file=System.IO.Path.GetFileName(source.Key.Split('\u001f')[0]);var node=tree.Nodes.Add(file);foreach(var n in source)AddAssembly(n,node);node.Expand();}
   tree.BeforeCheck+=(s,e)=>{if(e.Node.Tag==null)e.Cancel=true;};
   tree.AfterCheck+=(s,e)=>{if(syncing)return;var part=e.Node.Tag as PartNode;if(part==null)return;syncing=true;try{if(e.Node.Checked)Chosen.Add(part.FamilyKey);else Chosen.Remove(part.FamilyKey);foreach(TreeNode node in tree.Nodes)Sync(node,part.FamilyKey,e.Node.Checked);}finally{syncing=false;}};
   var footer=new FlowLayoutPanel{AutoSize=true,Dock=DockStyle.Fill,FlowDirection=FlowDirection.RightToLeft,WrapContents=true,Padding=new Padding(0,8,0,0)};
   var ok=Btn("ok",DialogResult.OK);var cancel=Btn("cancel",DialogResult.Cancel);var clear=Btn("clearChecks",DialogResult.None);clear.Click+=(s,e)=>{Chosen.Clear();syncing=true;try{foreach(TreeNode n in tree.Nodes)Clear(n);}finally{syncing=false;}};footer.Controls.Add(ok);footer.Controls.Add(cancel);footer.Controls.Add(clear);root.Controls.Add(footer,0,2);AcceptButton=ok;CancelButton=cancel;
  }
  static Button Btn(string key,DialogResult result)=>new Button{Text=I18n.T(key),DialogResult=result,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,Padding=new Padding(18,6,18,6),UseVisualStyleBackColor=true,Margin=new Padding(3)};
  void AddAssembly(PartNode n,TreeNode parent){if(!n.IsAssembly)return;var node=parent.Nodes.Add(n.Name);node.Tag=n;node.Checked=Chosen.Contains(n.FamilyKey);node.ToolTipText=I18n.T("assemblyTooltip",n.FamilyName,n.Leaves().Count(),n.Description);foreach(var c in n.Children)AddAssembly(c,node);}
  static void Sync(TreeNode node,string family,bool value){if(node.Tag is PartNode n&&n.FamilyKey==family)node.Checked=value;foreach(TreeNode c in node.Nodes)Sync(c,family,value);}
  static void Clear(TreeNode n){n.Checked=false;foreach(TreeNode c in n.Nodes)Clear(c);}
 }
}
