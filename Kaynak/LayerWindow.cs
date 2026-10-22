using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Inv=Inventor;

namespace OtomatikLayer {
 public sealed class LayerWindow : Form {
  readonly Inv.Application app;
  readonly Inv.DrawingDocument document;
  readonly InventorEngine engine;
  readonly ThumbnailCache thumbnails=new ThumbnailCache();
  readonly Stopwatch watch=new Stopwatch();
  readonly Timer clock=new Timer{Interval=200};
  readonly ToolTip tips=new ToolTip();
  readonly Dictionary<Control,string> captions=new Dictionary<Control,string>();
  readonly Dictionary<Control,bool> enabledBeforeApply=new Dictionary<Control,bool>();
  readonly List<Control> interactive=new List<Control>();
  readonly HashSet<string> checkedFamilies=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  public ScanData Data {get;private set;}
  public LayerPlan Plan {get;}=new LayerPlan();
  DataGridView grid;
  ListBox groups;
  ComboBox target,colors,lines,scope;
  TextBox search;
  Label status,fileName,summary,selectedName,elapsed,previewPlaceholder;
  Button apply,assemblies,auto,cancel,settings,finish;
  bool completed;
  PictureBox preview;
  TableLayoutPanel progressPanel;
  Label progressDetails,progressAge,progressLog;
  ProgressBar progressBar;
  ApplyProgress lastProgress;
  long lastProgressAt;
  long lastProgressPaint=-1000;
  Bitmap gear;
  bool updating,busy,pumping,scanning;
  long lastPump;
  string statusKey="ready";
  object[] statusArgs=Array.Empty<object>();

  public LayerWindow(Inv.Application application,Inv.DrawingDocument drawing) {
   app=application;document=drawing;engine=new InventorEngine(app,document);
   Font=SystemFonts.MessageBoxFont;AutoScaleDimensions=new SizeF(7,15);AutoScaleMode=AutoScaleMode.Font;
   ClientSize=new Size(1080,740);MinimumSize=new Size(930,670);
   StartPosition=FormStartPosition.CenterParent;ShowInTaskbar=false;
   var root=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=5,Padding=new Padding(12)};
   root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
   root.RowStyles.Add(new RowStyle(SizeType.AutoSize));root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
   root.RowStyles.Add(new RowStyle(SizeType.Percent,100));root.RowStyles.Add(new RowStyle(SizeType.AutoSize));root.RowStyles.Add(new RowStyle(SizeType.AutoSize));Controls.Add(root);

   var toolbar=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1,AutoSize=true};
   toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
   var buttons=Flow();buttons.WrapContents=false;buttons.Controls.Add(Btn("scan",Scan));
   assemblies=Btn("assemblies",ChooseAssemblies);assemblies.Enabled=false;buttons.Controls.Add(assemblies);
   auto=Btn("auto",AutoAssign);auto.Enabled=false;buttons.Controls.Add(auto);buttons.Controls.Add(Btn("reset",ResetPlan));toolbar.Controls.Add(buttons,0,0);
   gear=GearIcon();settings=new Button{Name="settings",Image=gear,Size=new Size(36,36),Anchor=AnchorStyles.Top|AnchorStyles.Right,UseVisualStyleBackColor=true,Margin=new Padding(8,3,3,3)};settings.Click+=Settings;toolbar.Controls.Add(settings,1,0);root.Controls.Add(toolbar,0,0);interactive.Add(toolbar);

   var header=Flow();header.Margin=new Padding(3,5,3,9);header.Padding=Padding.Empty;
   fileName=new Label{Name="fileName",Text=document.DisplayName,BorderStyle=BorderStyle.FixedSingle,AutoSize=true,Padding=new Padding(6,3,6,3),Margin=Padding.Empty,UseMnemonic=false};
   summary=new Label{Name="summary",AutoSize=true,Margin=new Padding(0,4,0,0),UseMnemonic=false};header.Controls.Add(fileName);header.Controls.Add(summary);
   header.Layout+=(s,e)=>fileName.MaximumSize=new Size(Math.Max(200,header.ClientSize.Width-12),0);root.Controls.Add(header,0,1);

   var body=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1,Margin=new Padding(3,0,3,6)};
   body.RowStyles.Add(new RowStyle(SizeType.Percent,100));body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,175));body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
   var left=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=2,Padding=new Padding(0,0,10,0)};
   left.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
   left.RowStyles.Add(new RowStyle(SizeType.AutoSize));left.RowStyles.Add(new RowStyle(SizeType.Percent,100));left.Controls.Add(LabelFor("groupTitle"),0,0);
   groups=new ListBox{Name="groups",Dock=DockStyle.Fill,IntegralHeight=false,BorderStyle=BorderStyle.FixedSingle};groups.SelectedIndexChanged+=(s,e)=>{if(!updating&&!busy)RefreshList();};left.Controls.Add(groups,0,1);body.Controls.Add(left,0,0);
   var right=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=2};right.RowStyles.Add(new RowStyle(SizeType.AutoSize));right.RowStyles.Add(new RowStyle(SizeType.Percent,100));
   right.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
   var find=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=3,RowCount=1,AutoSize=true,Margin=new Padding(0,0,0,6)};find.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));find.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));find.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
   find.Controls.Add(LabelFor("search"),0,0);search=new TextBox{Name="search",Dock=DockStyle.Fill,Margin=new Padding(8,3,0,3)};search.TextChanged+=(s,e)=>{if(!updating&&!busy)RefreshList();};find.Controls.Add(search,1,0);right.Controls.Add(find,0,0);
   find.Controls.Add(Btn("clearChecks",ClearSelections),2,0);
   grid=new DataGridView{Name="grid",Dock=DockStyle.Fill,ReadOnly=false,ShowCellToolTips=false,AllowUserToAddRows=false,AllowUserToDeleteRows=false,AllowUserToResizeRows=false,RowHeadersVisible=false,SelectionMode=DataGridViewSelectionMode.FullRowSelect,MultiSelect=false,AutoGenerateColumns=false,BackgroundColor=SystemColors.Window,BorderStyle=BorderStyle.FixedSingle,AutoSizeRowsMode=DataGridViewAutoSizeRowsMode.AllCells,ColumnHeadersHeightSizeMode=DataGridViewColumnHeadersHeightSizeMode.AutoSize};
   grid.Columns.Add("Family","");grid.Columns[0].AutoSizeMode=DataGridViewAutoSizeColumnMode.Fill;grid.Columns[0].MinimumWidth=170;
   grid.Columns.Add("Kind","");grid.Columns[1].AutoSizeMode=DataGridViewAutoSizeColumnMode.AllCells;
   grid.Columns.Add("Count","");grid.Columns[2].AutoSizeMode=DataGridViewAutoSizeColumnMode.AllCells;
   grid.Columns.Add("Layer","");grid.Columns[3].Width=155;
   foreach(DataGridViewColumn col in grid.Columns){col.SortMode=DataGridViewColumnSortMode.NotSortable;col.ReadOnly=true;}
   grid.Columns.Insert(0,new DataGridViewCheckBoxColumn{Name="Pick",HeaderText="",Width=34,MinimumWidth=28,Resizable=DataGridViewTriState.False,ReadOnly=false});
   grid.CurrentCellDirtyStateChanged+=(s,e)=>{if(!updating&&!busy&&grid.CurrentCell?.OwningColumn.Name=="Pick"&&grid.IsCurrentCellDirty)grid.CommitEdit(DataGridViewDataErrorContexts.Commit);};
   grid.CellValueChanged+=(s,e)=>{if(updating||busy||e.RowIndex<0||grid.Columns[e.ColumnIndex].Name!="Pick")return;var row=grid.Rows[e.RowIndex];if(!(row.Tag is FamilyGroup g))return;if(row.Cells["Pick"].Value is bool value&&value)checkedFamilies.Add(g.Key);else checkedFamilies.Remove(g.Key);SelectionChanged(false);};
   grid.CellClick+=(s,e)=>{if(!busy&&e.RowIndex>=0){grid.CurrentCell=grid.Rows[e.RowIndex].Cells[e.ColumnIndex<0?1:e.ColumnIndex];grid.Rows[e.RowIndex].Selected=true;SelectionChanged(false);}};
   grid.SelectionChanged+=(s,e)=>SelectionChanged();right.Controls.Add(grid,0,1);body.Controls.Add(right,1,0);root.Controls.Add(body,0,2);interactive.Add(body);

   var editor=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1,AutoSize=true,Padding=new Padding(0,5,0,5)};
   editor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));editor.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
   var fields=new TableLayoutPanel{Dock=DockStyle.Fill,AutoSize=true,ColumnCount=2,RowCount=5,Margin=new Padding(0,0,12,0)};
   fields.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));for(int i=0;i<5;i++)fields.RowStyles.Add(new RowStyle(SizeType.AutoSize));
   selectedName=new Label{Name="selectedName",AutoSize=true,UseMnemonic=false,Margin=new Padding(3,2,3,9)};fields.Controls.Add(selectedName,0,0);fields.SetColumnSpan(selectedName,2);
   fields.Layout+=(s,e)=>selectedName.MaximumSize=new Size(Math.Max(150,fields.ClientSize.Width-6),0);
   fields.Controls.Add(LabelFor("target"),0,1);target=new ComboBox{Name="target",Dock=DockStyle.Fill,DropDownStyle=ComboBoxStyle.DropDown,AutoCompleteMode=AutoCompleteMode.SuggestAppend,AutoCompleteSource=AutoCompleteSource.ListItems,Margin=new Padding(9,3,3,5)};
   target.SelectionChangeCommitted+=(s,e)=>LoadStyle();target.TextChanged+=(s,e)=>{if(!updating&&!busy)LoadStyle();};fields.Controls.Add(target,1,1);
   fields.Controls.Add(LabelFor("properties"),0,2);var style=Flow();style.WrapContents=false;style.Margin=new Padding(6,0,0,0);
   colors=new ComboBox{Name="colors",Width=170,DropDownStyle=ComboBoxStyle.DropDownList,DrawMode=DrawMode.OwnerDrawFixed,IntegralHeight=false,MaxDropDownItems=10};colors.DrawItem+=DrawColor;
   lines=new ComboBox{Name="lines",Width=145,DropDownStyle=ComboBoxStyle.DropDownList};lines.Items.AddRange(Palette.Lines);lines.SelectedIndex=0;style.Controls.Add(colors);style.Controls.Add(lines);fields.Controls.Add(style,1,2);
   var editButtons=Flow();editButtons.WrapContents=false;editButtons.Margin=new Padding(6,1,0,0);editButtons.Controls.Add(Btn("add",Assign));editButtons.Controls.Add(Btn("remove",Remove));editButtons.Controls.Add(Btn("reveal",Reveal));fields.Controls.Add(editButtons,1,3);
   var shared=LabelFor("shared");shared.Margin=new Padding(9,4,3,4);fields.Controls.Add(shared,1,4);editor.Controls.Add(fields,0,0);
   var previewColumn=new FlowLayoutPanel{AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,FlowDirection=FlowDirection.TopDown,WrapContents=false,Margin=new Padding(7,0,0,0),Anchor=AnchorStyles.Top};
   var previewTitle=LabelFor("preview");previewTitle.Margin=new Padding(0,0,0,5);previewColumn.Controls.Add(previewTitle);
   var previewFrame=new Panel{Name="previewFrame",Size=new Size(128,128),BorderStyle=BorderStyle.FixedSingle,BackColor=SystemColors.Window,Margin=Padding.Empty};
   previewFrame.SizeChanged+=(s,e)=>{if(previewFrame.Height!=previewFrame.Width)previewFrame.Height=previewFrame.Width;};
   preview=new PictureBox{Name="preview",Dock=DockStyle.Fill,SizeMode=PictureBoxSizeMode.Zoom,BackColor=SystemColors.Window};previewPlaceholder=new Label{Name="previewPlaceholder",Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleCenter,UseMnemonic=false,Padding=new Padding(5),BackColor=SystemColors.Window};previewFrame.Controls.Add(preview);previewFrame.Controls.Add(previewPlaceholder);previewColumn.Controls.Add(previewFrame);
   editor.Controls.Add(previewColumn,1,0);root.Controls.Add(editor,0,3);interactive.Add(editor);

   var footer=new TableLayoutPanel{Dock=DockStyle.Fill,AutoSize=true,ColumnCount=5,RowCount=3};footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));for(int i=0;i<4;i++)footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));footer.RowStyles.Add(new RowStyle(SizeType.AutoSize));footer.RowStyles.Add(new RowStyle(SizeType.AutoSize));footer.RowStyles.Add(new RowStyle(SizeType.AutoSize));
   status=new Label{Name="status",AutoSize=true,UseMnemonic=false,Margin=new Padding(3,3,3,10)};footer.Controls.Add(status,0,0);footer.SetColumnSpan(status,5);footer.Layout+=(s,e)=>status.MaximumSize=new Size(Math.Max(200,footer.ClientSize.Width-8),0);
   progressPanel=new TableLayoutPanel{Name="progressPanel",Dock=DockStyle.Fill,AutoSize=true,ColumnCount=1,RowCount=4,Visible=false,Margin=new Padding(3,0,3,4)};progressPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));for(int i=0;i<4;i++)progressPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
   progressDetails=new Label{Name="progressDetails",AutoSize=true,UseMnemonic=false,Margin=new Padding(0,0,0,3)};progressPanel.Controls.Add(progressDetails,0,0);
   progressBar=new ProgressBar{Name="progressBar",Dock=DockStyle.Fill,Height=12,Minimum=0,Maximum=1000,Margin=new Padding(0,1,0,3)};progressPanel.Controls.Add(progressBar,0,1);
   progressAge=new Label{Name="progressAge",AutoSize=true,UseMnemonic=false,Margin=new Padding(0,0,0,2)};progressPanel.Controls.Add(progressAge,0,2);
   progressLog=new Label{Name="progressLog",AutoSize=true,UseMnemonic=false,Margin=new Padding(0,0,0,3)};progressPanel.Controls.Add(progressLog,0,3);
   progressPanel.Layout+=(s,e)=>{int width=Math.Max(200,progressPanel.ClientSize.Width-6);progressDetails.MaximumSize=new Size(width,0);progressAge.MaximumSize=new Size(width,0);progressLog.MaximumSize=new Size(width,0);};footer.Controls.Add(progressPanel,0,1);footer.SetColumnSpan(progressPanel,5);
   elapsed=new Label{Name="elapsed",AutoSize=true,Margin=new Padding(3,9,3,6),UseMnemonic=false};footer.Controls.Add(elapsed,0,2);
   scope=new ComboBox{Name="scope",Width=155,DropDownStyle=ComboBoxStyle.DropDownList,Margin=new Padding(4,5,8,3)};scope.SelectedIndexChanged+=ScopeChanged;footer.Controls.Add(scope,1,2);
   apply=Btn("apply",ApplyPlan);apply.Enabled=false;footer.Controls.Add(apply,2,2);finish=Btn("finish",(s,e)=>{if(!busy&&completed){DialogResult=DialogResult.OK;Close();}});finish.Enabled=false;footer.Controls.Add(finish,3,2);cancel=Btn("cancel",(s,e)=>{if(!busy){DialogResult=DialogResult.Cancel;Close();}});footer.Controls.Add(cancel,4,2);CancelButton=cancel;root.Controls.Add(footer,0,4);
   interactive.Add(scope);interactive.Add(apply);interactive.Add(finish);interactive.Add(cancel);
   clock.Tick+=(s,e)=>UpdateElapsed();FormClosing+=(s,e)=>{if(busy||scanning){e.Cancel=true;DialogResult=DialogResult.None;}};
   I18n.LanguageChanged+=ApplyLanguage;ApplyLanguage();
  }
  static FlowLayoutPanel Flow()=>new FlowLayoutPanel{Dock=DockStyle.Fill,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,WrapContents=true,Margin=Padding.Empty};
  Label LabelFor(string key){var label=new Label{AutoSize=true,UseMnemonic=false,Margin=new Padding(3,6,6,5)};captions[label]=key;return label;}
  Button Btn(string key,EventHandler handler){var b=new Button{Name=key,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,Padding=new Padding(13,6,13,6),Margin=new Padding(3),UseVisualStyleBackColor=true,TextAlign=ContentAlignment.MiddleCenter};captions[b]=key;b.Click+=handler;return b;}
  void ApplyLanguage() {
   if(busy)return;string draft=target.Text;int color=Math.Max(0,colors.SelectedIndex),line=Math.Max(0,lines.SelectedIndex),scopeIndex=Math.Max(0,scope.SelectedIndex);updating=true;SuspendLayout();
   try {
    Text=I18n.T("brand")+" v"+typeof(LayerWindow).Assembly.GetName().Version.ToString(3)+" · Inventor 2027";
    foreach(var pair in captions)pair.Key.Text=I18n.T(pair.Value);
    grid.Columns["Family"].HeaderText=I18n.T("family");grid.Columns["Kind"].HeaderText=I18n.T("scope");grid.Columns["Count"].HeaderText=I18n.T("count");grid.Columns["Layer"].HeaderText=I18n.T("target");
    colors.Items.Clear();for(int i=0;i<Palette.Colors.Length;i++)colors.Items.Add(I18n.T("color"+i));colors.SelectedIndex=color;
    colors.ItemHeight=Font.Height+10;int max=Enumerable.Range(0,10).Max(i=>TextRenderer.MeasureText(I18n.T("color"+i),Font).Width);colors.Width=Math.Max(165,max+72);colors.DropDownWidth=colors.Width;colors.DropDownHeight=colors.ItemHeight*10+4;
    scope.Items.Clear();scope.Items.AddRange(new object[]{I18n.T("allSheets"),I18n.T("activeSheet")});scope.SelectedIndex=scopeIndex;scope.Width=Math.Max(155,TextRenderer.MeasureText(I18n.T("activeSheet"),Font).Width+38);lines.SelectedIndex=line;
    settings.AccessibleName=I18n.T("settings");tips.SetToolTip(settings,I18n.T("settings"));tips.SetToolTip(auto,I18n.T("autoTip"));tips.SetToolTip(assemblies,I18n.T("assemblyTip"));tips.SetToolTip(scope,I18n.T("scopeTip"));
   }finally{updating=false;ResumeLayout(true);}
   UpdateGroups();RefreshList();updating=true;target.Text=draft;colors.SelectedIndex=color;lines.SelectedIndex=line;updating=false;SetStatus(statusKey,statusArgs);if(lastProgress!=null)RenderProgress();UpdateElapsed();
  }
  void SetStatus(string key,params object[] args){statusKey=key;statusArgs=args;status.Text=I18n.T(key,args);}
  void UpdateElapsed(){elapsed.Text=I18n.T("elapsed",(long)watch.Elapsed.TotalMinutes,watch.Elapsed.Seconds);if(lastProgress!=null){long age=Math.Max(0,(watch.ElapsedMilliseconds-lastProgressAt)/1000);progressAge.Text=I18n.T("progressAge",age)+(busy&&age>=20?" "+I18n.T("progressWaiting"):"");}}
  public void ReceiveProgress(ApplyProgress value){bool changed=lastProgress==null||lastProgress.Stage!=value.Stage||lastProgress.Part!=value.Part||lastProgress.ViewIndex!=value.ViewIndex||value.Terminal;lastProgress=value.Copy();lastProgressAt=watch.ElapsedMilliseconds;if(changed||watch.ElapsedMilliseconds-lastProgressPaint>=100){lastProgressPaint=watch.ElapsedMilliseconds;RenderProgress();}if(changed&&(value.Stage==ApplyStage.Committing||value.Stage==ApplyStage.Redrawing||value.Stage==ApplyStage.RollingBack||value.Terminal))lastPump=watch.ElapsedMilliseconds-60;PumpProgress();}
  void RenderProgress(){var p=lastProgress;progressPanel.Visible=true;progressDetails.Text=p.Describe();status.Text=p.StageText;progressLog.Text=p.JournalError!=""?I18n.T("progressLogError",p.JournalError):p.JournalPath==""?"":I18n.T("progressLog",p.JournalPath);
   bool assigning=p.Stage==ApplyStage.Assigning||p.Stage==ApplyStage.Reading;long done=p.WorkDone,total=p.WorkTotal;
   if(p.Terminal){progressBar.Style=ProgressBarStyle.Continuous;progressBar.Value=p.Stage==ApplyStage.Completed?1000:(int)Math.Clamp(total==0?0:done*1000/total,0,1000);}
   else if(assigning&&total>0){progressBar.Style=ProgressBarStyle.Continuous;progressBar.Value=(int)Math.Clamp(done*1000/total,0,999);}
   else{progressBar.Style=ProgressBarStyle.Marquee;progressBar.MarqueeAnimationSpeed=30;}
  }
  void ClearProgress(){lastProgress=null;lastProgressPaint=-1000;progressPanel.Visible=false;completed=false;finish.Enabled=false;}
  public bool IsApplying=>busy;
  public void PumpProgress() {
   if(!busy||pumping)return;UpdateElapsed();long now=watch.ElapsedMilliseconds;if(now-lastPump<60)return;lastPump=now;
   pumping=true;try{Application.DoEvents();}finally{pumping=false;}
  }
  void SetBusy(bool value) {
   if(value){busy=true;enabledBeforeApply.Clear();foreach(var c in interactive){enabledBeforeApply[c]=c.Enabled;c.Enabled=false;}UseWaitCursor=true;}
   else{foreach(var pair in enabledBeforeApply)pair.Key.Enabled=pair.Value;enabledBeforeApply.Clear();UseWaitCursor=false;busy=false;}
  }
  void ApplyPlan(object sender,EventArgs e) {
   if(busy||scanning)return;if(Data==null||Plan.Assignments.Count==0){SetStatus("noAssignments");return;}
   ClearProgress();SetBusy(true);watch.Restart();lastPump=-100;clock.Start();SetStatus("working");UpdateElapsed();
   try {
    PumpProgress();var result=engine.Apply(Data,Plan,ReceiveProgress);completed=true;watch.Stop();clock.Stop();UpdateElapsed();SetStatus("done");
    string message=I18n.T("result",result.Members,result.Segments)+(result.Unseen>0?"\n"+I18n.T("unseen",result.Unseen):"")+"\n\n"+I18n.T("saveDrawing")+"\n\n"+elapsed.Text+"\n\n"+I18n.T("report")+": "+result.Report;
    Dialogs.Show(this,I18n.T("brand"),message);
   }catch(Exception ex){completed=false;watch.Stop();clock.Stop();UpdateElapsed();SetStatus("failed");Dialogs.Show(this,I18n.T("brand"),ex.Message+"\n\n"+I18n.T("planKept"),true);}
   finally{watch.Stop();clock.Stop();UpdateElapsed();SetBusy(false);finish.Enabled=completed;}
  }
  void DrawColor(object sender,DrawItemEventArgs e) {
   e.DrawBackground();if(e.Index<0)return;int h=Math.Max(8,Math.Min(20,e.Bounds.Height-8)),y=e.Bounds.Top+(e.Bounds.Height-h)/2;
   using(var b=new SolidBrush(Palette.Colors[e.Index]))e.Graphics.FillRectangle(b,e.Bounds.X+6,y,24,h);e.Graphics.DrawRectangle(SystemPens.ControlDark,e.Bounds.X+6,y,24,h);
   using(var brush=new SolidBrush(e.ForeColor))using(var format=new StringFormat{LineAlignment=StringAlignment.Center})e.Graphics.DrawString(I18n.T("color"+e.Index),e.Font,brush,new RectangleF(e.Bounds.X+39,e.Bounds.Y,e.Bounds.Width-43,e.Bounds.Height),format);e.DrawFocusRectangle();
  }
  FamilyGroup Selected=>grid.SelectedRows.Count==0?null:grid.SelectedRows[0].Tag as FamilyGroup;
  string FilterId=>(groups.SelectedItem as FilterItem)?.Id??"none";
  void Scan(object sender,EventArgs e) {
   if(busy||scanning)return;scanning=true;UseWaitCursor=true;SetStatus("scanning");status.Refresh();
   try {
    var fresh=engine.Scan(scope.SelectedIndex==0);Data=fresh;ClearProgress();Plan.Reset();checkedFamilies.Clear();preview.Image=null;thumbnails.Clear();target.Items.Clear();target.Text="";search.Clear();watch.Reset();UpdateElapsed();UpdateGroups();RefreshList();assemblies.Enabled=auto.Enabled=apply.Enabled=true;SetStatus("scanned");
    if(Data.Notes.Count>0){string report=LocalStore.Log(string.Join(Environment.NewLine,Data.Notes));Dialogs.Show(this,I18n.T("scanNotes"),string.Join("\n",Data.Notes.Take(8))+"\n\n"+I18n.T("report")+": "+report);}
    if(!Data.BoundariesReviewed){UseWaitCursor=false;ChooseAssemblies(this,EventArgs.Empty);}
   }catch(Exception ex){Error(ex);}finally{UseWaitCursor=false;scanning=false;}
  }
  void ChooseAssemblies(object sender,EventArgs e) {
   if(busy||Data==null)return;using(var dialog=new AssemblyWindow(Data.Model)) {
    if(dialog.ShowDialog(this)!=DialogResult.OK)return;Data.Model.Atomic.Clear();Data.Model.Atomic.UnionWith(dialog.Chosen);Data.Model.Rebuild();Data.BoundariesReviewed=true;Plan.Prune(Data.Model.Groups.Values);
    try{LocalStore.SaveAtomic(document,Data.Model.Atomic);}catch(Exception ex){Dialogs.Show(this,I18n.T("brand"),I18n.T("savePreferencesFailed",ex.Message),true);}
    checkedFamilies.RemoveWhere(k=>!Data.Model.Groups.ContainsKey(k));UpdateGroups();RefreshList();SetStatus("boundariesUpdated");
   }
  }
  void UpdateGroups() {
   bool before=updating;updating=true;string previous=FilterId;
   try{groups.Items.Clear();groups.Items.Add(new FilterItem("none",I18n.T("unassigned")));groups.Items.Add(new FilterItem("all",I18n.T("all")));
    foreach(var name in Plan.Assignments.Values.Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x=>x,StringComparer.CurrentCultureIgnoreCase))groups.Items.Add(new FilterItem("layer:"+name,name));
    groups.SelectedIndex=0;for(int i=0;i<groups.Items.Count;i++)if(((FilterItem)groups.Items[i]).Id.Equals(previous,StringComparison.OrdinalIgnoreCase)){groups.SelectedIndex=i;break;}
    string draft=target.Text;target.Items.Clear();foreach(var name in Plan.Styles.Values.Select(x=>x.Name).OrderBy(x=>x,StringComparer.CurrentCultureIgnoreCase))target.Items.Add(name);target.Text=draft;
   }finally{updating=before;}
  }
  void RefreshList() {
   if(updating||busy||grid==null)return;updating=true;string previous=Selected?.Key??"";
   try{grid.Rows.Clear();
    if(Data!=null){string filter=FilterId,query=search.Text.Trim();
     foreach(var g in Data.Model.Groups.Values.OrderBy(x=>Plan.Target(x.Key)==""?"\uffff":Plan.Target(x.Key),StringComparer.CurrentCultureIgnoreCase).ThenBy(x=>x.Name,StringComparer.CurrentCultureIgnoreCase)) {
      string name=Plan.Target(g.Key);if(filter=="none"&&name!="")continue;if(filter.StartsWith("layer:",StringComparison.Ordinal)&&!filter.Substring(6).Equals(name,StringComparison.OrdinalIgnoreCase))continue;
      if(query!=""&&!g.Name.Contains(query,StringComparison.CurrentCultureIgnoreCase)&&!g.Members.Any(n=>n.Name.Contains(query,StringComparison.CurrentCultureIgnoreCase)||n.Description.Contains(query,StringComparison.CurrentCultureIgnoreCase)))continue;
      int i=grid.Rows.Add(checkedFamilies.Contains(g.Key),g.Name,I18n.T(g.WholeAssembly?"whole":"part"),g.Count,name==""?I18n.T("notAssigned"):name);grid.Rows[i].Tag=g;
     }
     summary.Text="  "+I18n.T("summary",Data.Model.Groups.Count,Data.Model.Groups.Values.Sum(x=>x.Count),Plan.Assignments.Count);
    }else summary.Text="  "+I18n.T("firstScan");
    grid.ClearSelection();foreach(DataGridViewRow row in grid.Rows)if(((FamilyGroup)row.Tag).Key==previous){row.Selected=true;grid.CurrentCell=row.Cells["Family"];break;}
   }finally{updating=false;}SelectionChanged();
  }
  void SelectionChanged(bool loadTarget=true) {
   if(updating||busy)return;var g=Selected;if(loadTarget){target.Text="";if(g!=null){target.Text=Plan.Target(g.Key);LoadStyle();}}
   selectedName.Text=g==null?I18n.T("select"):I18n.T("selection",g.Name,g.Count)+(g.WholeAssembly?" · "+I18n.T("includesChildren"):"");
   var picked=Picked();if(picked.Length>0){int visible=grid.Rows.Cast<DataGridViewRow>().Count(r=>r.Tag is FamilyGroup family&&checkedFamilies.Contains(family.Key));selectedName.Text+="\n"+I18n.T("checkedSummary",picked.Length,picked.Sum(f=>f.Count))+(picked.Length>visible?I18n.T("hiddenChecks",picked.Length-visible):"");}
   preview.Image=g==null?null:thumbnails.Get(g.Members[0]);preview.Visible=preview.Image!=null;previewPlaceholder.Text=I18n.T(g==null?"select":"noPreview");previewPlaceholder.Visible=preview.Image==null;
   if(preview.Image==null)previewPlaceholder.BringToFront();else preview.BringToFront();
  }
  FamilyGroup[] Picked()=>Data==null?Array.Empty<FamilyGroup>():Data.Model.Groups.Values.Where(g=>checkedFamilies.Contains(g.Key)).ToArray();
  FamilyGroup[] Targets(){var picked=Picked();return picked.Length>0?picked:Selected==null?Array.Empty<FamilyGroup>():new[]{Selected};}
  void ClearSelections(object sender,EventArgs e){if(busy||scanning)return;checkedFamilies.Clear();updating=true;try{foreach(DataGridViewRow row in grid.Rows)row.Cells["Pick"].Value=false;}finally{updating=false;}SelectionChanged(false);SetStatus("checksCleared");}
  void LoadStyle(){if(Plan.Styles.TryGetValue(target.Text.Trim(),out var s)){colors.SelectedIndex=s.ColorIndex;lines.SelectedItem=s.Line;}}
  void Assign(object sender,EventArgs e) {
   if(busy||scanning)return;try{if(Data==null)return;if(!Data.BoundariesReviewed){ChooseAssemblies(this,EventArgs.Empty);SetStatus(Data.BoundariesReviewed?"reselect":"reviewFirst");return;}grid.EndEdit();var selected=Targets();if(selected.Length==0)throw new InvalidOperationException(I18n.T("chooseFirst"));string name=target.Text;int color=colors.SelectedIndex;string line=lines.Text;Names.CheckLayer(name.Trim());foreach(var g in selected)Plan.Assign(g.Key,name,color,line);checkedFamilies.Clear();UpdateGroups();RefreshList();SetStatus("batchPlanned",selected.Length);}catch(Exception ex){Error(ex);}
  }
  void Remove(object sender,EventArgs e){if(busy||scanning)return;grid.EndEdit();var selected=Targets();if(selected.Length==0)return;foreach(var g in selected)Plan.Assignments.Remove(g.Key);checkedFamilies.Clear();UpdateGroups();RefreshList();SetStatus("batchRemoved",selected.Length);}
  void AutoAssign(object sender,EventArgs e){if(busy||scanning||Data==null)return;if(!Data.BoundariesReviewed){ChooseAssemblies(this,EventArgs.Empty);if(!Data.BoundariesReviewed)return;}int count=Plan.AutoAssign(Data.Model.Groups.Values);checkedFamilies.Clear();UpdateGroups();RefreshList();SetStatus("autoDone",count);}
  void ResetPlan(object sender,EventArgs e){if(busy||scanning)return;ClearProgress();Plan.Reset();checkedFamilies.Clear();target.Items.Clear();target.Text="";colors.SelectedIndex=0;lines.SelectedIndex=0;search.Clear();watch.Reset();UpdateElapsed();UpdateGroups();RefreshList();SetStatus("resetDone");}
  void ScopeChanged(object sender,EventArgs e){if(updating||busy||scanning||Data==null)return;Data=null;ClearProgress();Plan.Reset();checkedFamilies.Clear();preview.Image=null;thumbnails.Clear();UpdateGroups();RefreshList();assemblies.Enabled=auto.Enabled=apply.Enabled=false;SetStatus("scopeChanged");}
  void Reveal(object sender,EventArgs e) {
   if(busy||scanning)return;var g=Selected;if(g==null)return;var occurrence=g.Members[0].Occurrence;if(occurrence==null){SetStatus("noBrowserNode");return;}
   foreach(Inv.BrowserPane pane in document.BrowserPanes){try{pane.GetBrowserNodeFromObject(occurrence).EnsureVisible();SetStatus("browserFound");return;}catch{}}
   SetStatus("browserMissing",g.Members[0].Name);
  }
  void Settings(object sender,EventArgs e){if(busy||scanning)return;using(var dialog=new SettingsWindow()){if(dialog.ShowDialog(this)!=DialogResult.OK)return;try{I18n.SetLanguage(dialog.SelectedLanguage);}catch(Exception ex){Dialogs.Show(this,I18n.T("settings"),I18n.T("settingsSaveFailed",ex.Message),true);}}}
  void Error(Exception ex){string text=ex.Message;try{text+="\n\n"+I18n.T("report")+": "+LocalStore.Log(ex.ToString());}catch{}Dialogs.Show(this,I18n.T("brand"),text,true);}
  static Bitmap GearIcon(){var image=new Bitmap(24,24);using(var g=Graphics.FromImage(image)){g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;var pts=new PointF[32];for(int i=0;i<pts.Length;i++){double a=i*Math.PI/16;float r=(i%4==0||i%4==3)?10:8;pts[i]=new PointF(12+(float)Math.Cos(a)*r,12+(float)Math.Sin(a)*r);}using(var b=new SolidBrush(SystemColors.ControlText))g.FillPolygon(b,pts);using(var b=new SolidBrush(SystemColors.Control))g.FillEllipse(b,8,8,8,8);}return image;}
  protected override void OnFontChanged(EventArgs e){base.OnFontChanged(e);if(colors!=null&&scope!=null&&apply!=null)ApplyLanguage();}
  protected override void Dispose(bool disposing){if(disposing){I18n.LanguageChanged-=ApplyLanguage;clock.Dispose();tips.Dispose();if(preview!=null)preview.Image=null;thumbnails.Dispose();gear?.Dispose();}base.Dispose(disposing);}
  sealed class FilterItem {public string Id,Caption;public FilterItem(string id,string caption){Id=id;Caption=caption;}public override string ToString()=>Caption;}
 }
}
