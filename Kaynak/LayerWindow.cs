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
  readonly BomImages thumbnails=new BomImages();
  readonly BomPlanning planning=new BomPlanning();
  readonly Stopwatch watch=new Stopwatch();
  readonly Timer clock=new Timer{Interval=200};
  readonly ToolTip tips=new ToolTip();
  readonly Dictionary<Control,string> captions=new Dictionary<Control,string>();
  readonly Dictionary<Control,bool> enabledBeforeApply=new Dictionary<Control,bool>();
  readonly List<Control> interactive=new List<Control>();
  readonly HashSet<string> checkedFamilies=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  public ScanData Data {get;private set;}
  public LayerPlan Plan=>planning.Rules;
  public BomPlanning Planning=>planning;
  DataGridView grid;
  ListBox groups;
  ComboBox target,colors,lines,scope;
  TextBox search;
  Label status,fileName,summary,selectedName,elapsed,previewPlaceholder;
  Button apply,auto,cancel,settings,finish;
  bool completed,storeLoaded,storeReadFailed;
  DrawingPlanSnapshot savedView;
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
   ClientSize=new Size(1460,820);MinimumSize=new Size(1050,700);
   StartPosition=FormStartPosition.CenterParent;ShowInTaskbar=false;
   var root=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=5,Padding=new Padding(12)};
   root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
   root.RowStyles.Add(new RowStyle(SizeType.AutoSize));root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
   root.RowStyles.Add(new RowStyle(SizeType.Percent,100));root.RowStyles.Add(new RowStyle(SizeType.AutoSize));root.RowStyles.Add(new RowStyle(SizeType.AutoSize));Controls.Add(root);

   var toolbar=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1,AutoSize=true};
   toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
   var buttons=Flow();buttons.WrapContents=false;buttons.Controls.Add(Btn("scan",Scan));
   buttons.Controls.Add(Btn("expandAll",(s,e)=>ExpandAll(true)));buttons.Controls.Add(Btn("collapseAll",(s,e)=>ExpandAll(false)));
   auto=Btn("auto",AutoAssign);auto.Enabled=false;buttons.Controls.Add(auto);buttons.Controls.Add(Btn("reset",ResetPlan));toolbar.Controls.Add(buttons,0,0);
   gear=GearIcon();settings=new Button{Name="settings",Image=gear,Size=new Size(36,36),Anchor=AnchorStyles.Top|AnchorStyles.Right,UseVisualStyleBackColor=true,Margin=new Padding(8,3,3,3)};settings.Click+=Settings;toolbar.Controls.Add(settings,1,0);root.Controls.Add(toolbar,0,0);interactive.Add(toolbar);

   var header=Flow();header.Margin=new Padding(3,5,3,9);header.Padding=Padding.Empty;
   fileName=new Label{Name="fileName",Text=document?.DisplayName??"BOM",BorderStyle=BorderStyle.FixedSingle,AutoSize=true,Padding=new Padding(6,3,6,3),Margin=Padding.Empty,UseMnemonic=false};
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
   grid=new DataGridView{Name="grid",Dock=DockStyle.Fill,ReadOnly=false,ShowCellToolTips=false,AllowUserToAddRows=false,AllowUserToDeleteRows=false,AllowUserToResizeRows=false,AllowUserToOrderColumns=true,RowHeadersVisible=false,SelectionMode=DataGridViewSelectionMode.FullRowSelect,MultiSelect=false,AutoGenerateColumns=false,BackgroundColor=SystemColors.Window,BorderStyle=BorderStyle.FixedSingle,AutoSizeRowsMode=DataGridViewAutoSizeRowsMode.None,ColumnHeadersHeightSizeMode=DataGridViewColumnHeadersHeightSizeMode.AutoSize};grid.RowTemplate.Height=54;
   AddColumn("PartNumber","Part Number",300);
   grid.Columns.Add(new DataGridViewImageColumn{Name="Thumbnail",HeaderText="Thumbnail",Width=76,ImageLayout=DataGridViewImageCellLayout.Zoom,DefaultCellStyle=new DataGridViewCellStyle{NullValue=null}});
   AddColumn("Structure","BOM Structure",105);AddColumn("UnitQuantity","Unit QTY",90);AddColumn("Quantity","QTY",90);AddColumn("StockNumber","Stock Number",125);AddColumn("Description","Description",230);AddColumn("Revision","REV",60);AddColumn("Layer","",150);
   foreach(DataGridViewColumn col in grid.Columns){col.SortMode=DataGridViewColumnSortMode.NotSortable;col.ReadOnly=true;}
   grid.Columns.Insert(0,new DataGridViewCheckBoxColumn{Name="Pick",HeaderText="",Width=34,MinimumWidth=28,Resizable=DataGridViewTriState.False,ReadOnly=false});
   grid.CurrentCellDirtyStateChanged+=(s,e)=>{if(!updating&&!busy&&grid.CurrentCell?.OwningColumn.Name=="Pick"&&grid.IsCurrentCellDirty)grid.CommitEdit(DataGridViewDataErrorContexts.Commit);};
   grid.CellValueChanged+=(s,e)=>{if(updating||busy||e.RowIndex<0||e.ColumnIndex<0||grid.Columns[e.ColumnIndex].Name!="Pick")return;var row=grid.Rows[e.RowIndex];if(!(row.Tag is BomEntry entry)||!entry.Assignable)return;if(row.Cells["Pick"].Value is bool value&&value)checkedFamilies.Add(entry.Id);else checkedFamilies.Remove(entry.Id);SelectionChanged(false);};
   grid.CellMouseClick+=(s,e)=>{if(busy||e.Button!=MouseButtons.Left||e.Clicks!=1||e.RowIndex<0||e.ColumnIndex<0||grid.Columns[e.ColumnIndex].Name!="PartNumber")return;var entry=(BomEntry)grid.Rows[e.RowIndex].Tag;if(e.X>=Depth(entry)*18+3&&e.X<=Depth(entry)*18+22)Toggle(entry);};grid.CellMouseDoubleClick+=(s,e)=>{if(!busy&&e.RowIndex>=0&&e.ColumnIndex>=0&&grid.Columns[e.ColumnIndex].Name=="PartNumber"){var entry=(BomEntry)grid.Rows[e.RowIndex].Tag;if(e.X>Depth(entry)*18+22)Toggle(entry);}};grid.CellClick+=GridClick;grid.CellPainting+=PaintTree;grid.CellFormatting+=(s,e)=>{if(e.RowIndex>=0&&e.ColumnIndex>=0&&grid.Columns[e.ColumnIndex].Name=="Thumbnail"&&grid.Rows[e.RowIndex].Tag is BomEntry entry){e.Value=thumbnails.Get(entry);e.FormattingApplied=true;}};
   grid.KeyDown+=(s,e)=>{if(busy||Selected==null)return;if(e.KeyCode==Keys.Right&&Selected.Children.Count>0){Selected.Expanded=true;RefreshList();e.Handled=true;}if(e.KeyCode==Keys.Left&&Selected.Children.Count>0){Selected.Expanded=false;RefreshList();e.Handled=true;}};
   grid.SelectionChanged+=(s,e)=>SelectionChanged();right.Controls.Add(grid,0,1);body.Controls.Add(right,1,0);root.Controls.Add(body,0,2);interactive.Add(body);

   var editor=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1,AutoSize=true,Padding=new Padding(0,5,0,5)};
   editor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));editor.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
   var fields=new TableLayoutPanel{Dock=DockStyle.Fill,AutoSize=true,ColumnCount=2,RowCount=5,Margin=new Padding(0,0,12,0)};
   fields.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));for(int i=0;i<5;i++)fields.RowStyles.Add(new RowStyle(SizeType.AutoSize));
   selectedName=new Label{Name="selectedName",AutoSize=true,UseMnemonic=false,Margin=new Padding(3,2,3,9)};fields.Controls.Add(selectedName,0,0);fields.SetColumnSpan(selectedName,2);
   fields.Layout+=(s,e)=>selectedName.MaximumSize=new Size(Math.Max(150,fields.ClientSize.Width-6),0);
   fields.Controls.Add(LabelFor("target"),0,1);target=new ComboBox{Name="target",Width=450,Anchor=AnchorStyles.Left,DropDownStyle=ComboBoxStyle.DropDown,AutoCompleteMode=AutoCompleteMode.SuggestAppend,AutoCompleteSource=AutoCompleteSource.ListItems,Margin=new Padding(9,3,3,5)};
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
   clock.Tick+=(s,e)=>UpdateElapsed();FormClosing+=(s,e)=>{if(busy||scanning){e.Cancel=true;DialogResult=DialogResult.None;return;}try{SavePlan();}catch(Exception ex){e.Cancel=true;DialogResult=DialogResult.None;Error(ex);}};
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
    grid.Columns["Layer"].HeaderText=I18n.T("target");foreach(DataGridViewColumn column in grid.Columns)if(column.Name!="Pick"){int minimum=TextRenderer.MeasureText(column.HeaderText,Font).Width+20;column.MinimumWidth=Math.Max(45,minimum);if(column.Width<minimum)column.Width=minimum;}
    colors.Items.Clear();for(int i=0;i<Palette.Colors.Length;i++)colors.Items.Add(I18n.T("color"+i));colors.SelectedIndex=color;
    colors.ItemHeight=Font.Height+10;int max=Enumerable.Range(0,10).Max(i=>TextRenderer.MeasureText(I18n.T("color"+i),Font).Width);colors.Width=Math.Max(165,max+72);colors.DropDownWidth=colors.Width;colors.DropDownHeight=colors.ItemHeight*10+4;
    scope.Items.Clear();scope.Items.AddRange(new object[]{I18n.T("allSheets"),I18n.T("activeSheet")});scope.SelectedIndex=scopeIndex;scope.Width=Math.Max(155,TextRenderer.MeasureText(I18n.T("activeSheet"),Font).Width+38);lines.SelectedIndex=line;
    settings.AccessibleName=I18n.T("settings");tips.SetToolTip(settings,I18n.T("settings"));tips.SetToolTip(auto,I18n.T("autoTip"));tips.SetToolTip(scope,I18n.T("scopeTip"));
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
   try{SavePlan();}catch(Exception ex){Error(ex);return;}ClearProgress();SetBusy(true);watch.Restart();lastPump=-100;clock.Start();SetStatus("working");UpdateElapsed();
   try {
    PumpProgress();var execution=planning.Execution(Data);var result=engine.Apply(execution,planning.ExecutionPlan(execution),ReceiveProgress);completed=true;watch.Stop();clock.Stop();UpdateElapsed();SetStatus("done");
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
  void AddColumn(string name,string title,int width){int i=grid.Columns.Add(name,title);grid.Columns[i].Width=width;grid.Columns[i].MinimumWidth=45;}
  BomEntry Selected=>grid.SelectedRows.Count==0?null:grid.SelectedRows[0].Tag as BomEntry;
  string FilterId=>(groups.SelectedItem as FilterItem)?.Id??"none";
  static int Depth(BomEntry entry){int depth=0;for(var p=entry.Parent;p!=null;p=p.Parent)depth++;return depth;}
  void GridClick(object sender,DataGridViewCellEventArgs e){if(busy||e.RowIndex<0)return;var row=grid.Rows[e.RowIndex];row.Selected=true;if(e.ColumnIndex>=0)grid.CurrentCell=row.Cells[e.ColumnIndex];SelectionChanged(false);}
  void Toggle(BomEntry entry){if(busy||entry.Children.Count==0)return;entry.Expanded=!entry.Expanded;RefreshList();}
  void PaintTree(object sender,DataGridViewCellPaintingEventArgs e){if(e.RowIndex<0||e.ColumnIndex<0||grid.Columns[e.ColumnIndex].Name!="PartNumber"||!(grid.Rows[e.RowIndex].Tag is BomEntry entry)||entry.Children.Count==0)return;
   e.Paint(e.ClipBounds,DataGridViewPaintParts.All);int x=e.CellBounds.X+Depth(entry)*18+6,y=e.CellBounds.Y+(e.CellBounds.Height-10)/2;bool selected=(e.State&DataGridViewElementStates.Selected)!=0;using(var pen=new Pen(selected?SystemColors.HighlightText:SystemColors.ControlText)){e.Graphics.DrawRectangle(pen,x,y,10,10);e.Graphics.DrawLine(pen,x+2,y+5,x+8,y+5);if(!entry.Expanded&&search.Text.Trim()=="")e.Graphics.DrawLine(pen,x+5,y+2,x+5,y+8);}e.Handled=true;
  }
  void ExpandAll(bool expanded){if(busy||scanning||Data?.Bom==null)return;foreach(var e in Data.Bom.All)e.Expanded=e.IsRoot||expanded;RefreshList();}
  void Scan(object sender,EventArgs e){
   if(busy||scanning)return;scanning=true;UseWaitCursor=true;SetStatus("scanning");status.Refresh();
   try{var fresh=engine.Scan(scope.SelectedIndex==0);Data=fresh;ClearProgress();preview.Image=null;thumbnails.Clear();target.Items.Clear();target.Text="";search.Clear();watch.Reset();UpdateElapsed();RestoreTree();UpdateGroups();DefaultFilter();RefreshList();auto.Enabled=apply.Enabled=true;RestoreDraft();SavePlan();SetStatus("bomReady");
    if(Data.Notes.Count>0){string report=LocalStore.Log(string.Join(Environment.NewLine,Data.Notes));Dialogs.Show(this,I18n.T("scanNotes"),string.Join("\n",Data.Notes.Take(8))+"\n\n"+I18n.T("report")+": "+report);}
   }catch(Exception ex){Error(ex);}finally{UseWaitCursor=false;scanning=false;}
  }
  void UpdateGroups(){bool before=updating;updating=true;string previous=FilterId;
   try{groups.Items.Clear();groups.Items.Add(new FilterItem("none",I18n.T("unassigned")));groups.Items.Add(new FilterItem("assigned",I18n.T("assigned")));groups.Items.Add(new FilterItem("all",I18n.T("all")));
    foreach(var name in Plan.Assignments.Values.Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x=>x,StringComparer.CurrentCultureIgnoreCase))groups.Items.Add(new FilterItem("layer:"+name,name));groups.SelectedIndex=0;
    for(int i=0;i<groups.Items.Count;i++)if(((FilterItem)groups.Items[i]).Id.Equals(previous,StringComparison.OrdinalIgnoreCase)){groups.SelectedIndex=i;break;}
    string draft=target.Text;target.Items.Clear();foreach(var name in Plan.Styles.Values.Select(x=>x.Name).OrderBy(x=>x,StringComparer.CurrentCultureIgnoreCase))target.Items.Add(name);target.Text=draft;
   }finally{updating=before;}
  }
  void DefaultFilter(){bool before=updating;updating=true;groups.SelectedIndex=0;updating=before;}
  void RefreshList(){if(updating||busy||grid==null)return;updating=true;string previous=Selected?.Id??"";int scroll=grid.FirstDisplayedScrollingRowIndex;
   try{grid.Rows.Clear();if(Data?.Bom!=null){planning.Recalculate(Data.Bom);string filter=FilterId,query=search.Text.Trim();
     var matches=new Dictionary<string,bool>(StringComparer.OrdinalIgnoreCase);var subMatches=new Dictionary<string,bool>(StringComparer.OrdinalIgnoreCase);
     bool Match(BomEntry entry){var state=planning.State(entry);bool f=filter=="all"||filter=="none"&&state.Unassigned||filter=="assigned"&&state.Assigned||filter.StartsWith("layer:",StringComparison.Ordinal)&&state.Targets.Contains(filter.Substring(6));return f&&(query==""||string.Join(" ",entry.PartNumber,entry.StockNumber,entry.Description,entry.Revision).Contains(query,StringComparison.CurrentCultureIgnoreCase));}
     bool Evaluate(BomEntry entry){bool own=Match(entry),child=false;foreach(var c in entry.Children)child=Evaluate(c)||child;matches[entry.Id]=own;return subMatches[entry.Id]=own||child;}
     void Add(BomEntry entry){if(!subMatches[entry.Id])return;var state=planning.State(entry);int index=grid.Rows.Add(checkedFamilies.Contains(entry.Id),entry.PartNumber,null,entry.Structure,entry.UnitQuantity,entry.Quantity,entry.StockNumber,entry.Description,entry.Revision,state.Text);var row=grid.Rows[index];row.Tag=entry;row.Cells["PartNumber"].Style.Padding=new Padding(Depth(entry)*18+23,0,2,0);row.Cells["Pick"].ReadOnly=!entry.Assignable;if(!entry.Assignable||!matches[entry.Id])row.DefaultCellStyle.ForeColor=SystemColors.GrayText;
      if(entry.Expanded||query!=""||!matches[entry.Id])foreach(var child in entry.Children)Add(child);
     }
     foreach(var r in Data.Bom.Roots)Evaluate(r);foreach(var r in Data.Bom.Roots)Add(r);
     summary.Text="  "+I18n.T("bomSummary",Data.Bom.All.Count(),Data.Model.AllNodes().Count(n=>!n.IsAssembly),planning.AssignedLeafCount);
    }else summary.Text="  "+I18n.T("firstScan");
    grid.ClearSelection();foreach(DataGridViewRow row in grid.Rows)if(((BomEntry)row.Tag).Id==previous){row.Selected=true;grid.CurrentCell=row.Cells["PartNumber"];break;}
    if(scroll>=0&&grid.Rows.Count>0)grid.FirstDisplayedScrollingRowIndex=Math.Min(scroll,grid.Rows.Count-1);
   }finally{updating=false;}SelectionChanged();
  }
  void SelectionChanged(bool loadTarget=true){if(updating||busy)return;var entry=Selected;if(loadTarget){target.Text="";if(entry!=null){var state=planning.State(entry);target.Text=state.Uniform;LoadStyle();}}
   selectedName.Text=entry==null?I18n.T("select"):entry.PartNumber+(entry.Assignable?" · "+I18n.T("selection",entry.IsAssembly?I18n.T("bomAssembly"):I18n.T("part"),entry.Leaves.Count):" · "+I18n.T("bomNoGeometry"));
   var picked=Picked();if(picked.Length>0){int visible=grid.Rows.Cast<DataGridViewRow>().Count(r=>r.Tag is BomEntry e&&checkedFamilies.Contains(e.Id));selectedName.Text+="\n"+I18n.T("bomChecked",picked.Length,picked.Length>visible?I18n.T("bomHidden",picked.Length-visible):"");}
   thumbnails.PinnedId=entry?.Id??"";preview.Image=entry==null?null:thumbnails.Get(entry);preview.Visible=preview.Image!=null;previewPlaceholder.Text=I18n.T(entry==null?"select":"noPreview");previewPlaceholder.Visible=preview.Image==null;if(preview.Image==null)previewPlaceholder.BringToFront();else preview.BringToFront();
  }
  BomEntry[] Picked()=>Data?.Bom==null?Array.Empty<BomEntry>():Data.Bom.All.Where(e=>checkedFamilies.Contains(e.Id)&&e.Assignable).ToArray();
  BomEntry[] Targets(){var picked=Picked();return picked.Length>0?picked:Selected?.Assignable==true?new[]{Selected}:Array.Empty<BomEntry>();}
  void ClearSelections(object sender,EventArgs e){if(busy||scanning)return;checkedFamilies.Clear();updating=true;try{foreach(DataGridViewRow row in grid.Rows)row.Cells["Pick"].Value=false;}finally{updating=false;}SelectionChanged(false);SetStatus("checksCleared");}
  void LoadStyle(){if(Plan.Styles.TryGetValue(target.Text.Trim(),out var s)){colors.SelectedIndex=s.ColorIndex;lines.SelectedItem=s.Line;}}
  void Assign(object sender,EventArgs e){if(busy||scanning||Data?.Bom==null)return;try{grid.EndEdit();int count=planning.Assign(Targets(),target.Text,colors.SelectedIndex,lines.Text);checkedFamilies.Clear();UpdateGroups();RefreshList();SavePlan();SetStatus("batchPlanned",count);}catch(Exception ex){Error(ex);}}
  void Remove(object sender,EventArgs e){if(busy||scanning||Data?.Bom==null)return;try{grid.EndEdit();int count=planning.Remove(Targets());checkedFamilies.Clear();UpdateGroups();RefreshList();SavePlan();SetStatus("batchRemoved",count);}catch(Exception ex){Error(ex);}}
  void AutoAssign(object sender,EventArgs e){if(busy||scanning||Data?.Bom==null)return;int count=planning.AutoAssign(Data,Data.Bom,Picked());checkedFamilies.Clear();UpdateGroups();RefreshList();try{SavePlan();}catch(Exception ex){Error(ex);}SetStatus("autoDone",count);}
  void ResetPlan(object sender,EventArgs e){if(busy||scanning)return;ClearProgress();storeReadFailed=false;savedView=null;Plan.Reset();checkedFamilies.Clear();target.Items.Clear();target.Text="";colors.SelectedIndex=0;lines.SelectedIndex=0;search.Clear();watch.Reset();UpdateElapsed();UpdateGroups();DefaultFilter();RefreshList();try{SavePlan();}catch(Exception ex){Error(ex);}SetStatus("resetDone");}
  void ScopeChanged(object sender,EventArgs e){if(updating||busy||scanning||Data==null)return;savedView=Snapshot();Data=null;ClearProgress();preview.Image=null;thumbnails.Clear();UpdateGroups();RefreshList();auto.Enabled=apply.Enabled=false;try{SavePlan();}catch(Exception ex){Error(ex);}SetStatus("scopeChanged");}
  void Reveal(object sender,EventArgs e){if(busy||scanning)return;var entry=Selected;if(entry==null)return;var occurrence=entry.Members.FirstOrDefault()?.Occurrence;if(occurrence==null){SetStatus("noBrowserNode");return;}foreach(Inv.BrowserPane pane in document.BrowserPanes){try{pane.GetBrowserNodeFromObject(occurrence).EnsureVisible();SetStatus("browserFound");return;}catch{}}SetStatus("browserMissing",entry.PartNumber);}

  DrawingPlanSnapshot Snapshot(){
   return new DrawingPlanSnapshot{Assignments=new Dictionary<string,string>(Plan.Assignments),Styles=Plan.Styles.Values.Select(s=>new SavedLayer{Name=s.Name,Color=s.ColorIndex,Line=s.Line}).ToList(),Checked=checkedFamilies.ToList(),Expanded=Data?.Bom==null?savedView?.Expanded??new List<string>():Data.Bom.All.Where(e=>e.Expanded).Select(e=>e.Id).ToList(),HasTree=Data?.Bom!=null||savedView?.HasTree==true,Scope=Math.Max(0,scope.SelectedIndex),Draft=target.Text,Color=Math.Max(0,colors.SelectedIndex),Line=lines.Text};
  }
  void SavePlan(){if(!storeLoaded||storeReadFailed)return;var snapshot=Snapshot();DrawingPlanStore.Save(app,document,snapshot);savedView=snapshot;}
  void LoadPlan(){if(storeLoaded)return;storeLoaded=true;try{
   savedView=DrawingPlanStore.Load(document);if(savedView==null)return;
   foreach(var s in savedView.Styles)Plan.Styles[s.Name]=new LayerSpec{Name=s.Name,ColorIndex=s.Color,Line=s.Line};
   foreach(var p in savedView.Assignments)Plan.Assignments[p.Key]=p.Value;
   foreach(var id in savedView.Checked)checkedFamilies.Add(id);
   updating=true;try{scope.SelectedIndex=savedView.Scope;}finally{updating=false;}
   UpdateGroups();RestoreDraft();
  }catch(Exception ex){storeReadFailed=true;Error(new InvalidOperationException(I18n.S("Çizimdeki layer planı okunamadı. Kayıt değiştirilmedi. Sıfırla ile temizleyebilirsiniz.\n","Could not read the drawing layer plan. The stored data was not changed. Reset can clear it.\n"),ex));}}
  void RestoreTree(){if(savedView?.HasTree!=true||Data?.Bom==null)return;var expanded=new HashSet<string>(savedView.Expanded,StringComparer.OrdinalIgnoreCase);foreach(var entry in Data.Bom.All)entry.Expanded=entry.IsRoot||expanded.Contains(entry.Id);}
  void RestoreDraft(){if(savedView==null)return;updating=true;try{target.Text=savedView.Draft;colors.SelectedIndex=savedView.Color;lines.SelectedItem=savedView.Line;}finally{updating=false;}}
  void Settings(object sender,EventArgs e){if(busy||scanning)return;using(var dialog=new SettingsWindow()){if(dialog.ShowDialog(this)!=DialogResult.OK)return;try{I18n.SetLanguage(dialog.SelectedLanguage);}catch(Exception ex){Dialogs.Show(this,I18n.T("settings"),I18n.T("settingsSaveFailed",ex.Message),true);}}}
  void Error(Exception ex){string text=ex.Message;try{text+="\n\n"+I18n.T("report")+": "+LocalStore.Log(ex.ToString());}catch{}Dialogs.Show(this,I18n.T("brand"),text,true);}
  static Bitmap GearIcon(){var image=new Bitmap(24,24);using(var g=Graphics.FromImage(image)){g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;var pts=new PointF[32];for(int i=0;i<pts.Length;i++){double a=i*Math.PI/16;float r=(i%4==0||i%4==3)?10:8;pts[i]=new PointF(12+(float)Math.Cos(a)*r,12+(float)Math.Sin(a)*r);}using(var b=new SolidBrush(SystemColors.ControlText))g.FillPolygon(b,pts);using(var b=new SolidBrush(SystemColors.Control))g.FillEllipse(b,8,8,8,8);}return image;}
  protected override void OnFontChanged(EventArgs e){base.OnFontChanged(e);if(colors!=null&&scope!=null&&apply!=null)ApplyLanguage();}
  protected override void OnShown(EventArgs e){base.OnShown(e);LoadPlan();if(savedView?.HasTree==true&&!storeReadFailed)Scan(this,EventArgs.Empty);if(app==null)return;var area=Screen.FromHandle(new IntPtr(app.MainFrameHWND)).WorkingArea;MinimumSize=new Size(Math.Min(MinimumSize.Width,area.Width-12),Math.Min(MinimumSize.Height,area.Height-12));Size=new Size(Math.Min(Width,area.Width-12),Math.Min(Height,area.Height-12));Location=new Point(Math.Max(area.Left,Math.Min(Left,area.Right-Width)),Math.Max(area.Top,Math.Min(Top,area.Bottom-Height)));}
  protected override void Dispose(bool disposing){if(disposing){I18n.LanguageChanged-=ApplyLanguage;clock.Dispose();tips.Dispose();if(preview!=null)preview.Image=null;thumbnails.Dispose();gear?.Dispose();}base.Dispose(disposing);}
  sealed class FilterItem {public string Id,Caption;public FilterItem(string id,string caption){Id=id;Caption=caption;}public override string ToString()=>Caption;}
 }
}
