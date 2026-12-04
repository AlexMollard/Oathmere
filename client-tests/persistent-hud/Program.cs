using System.Numerics;

static void Check(bool value,string message){if(!value)throw new Exception(message);}
// The game's body font (HudTheme.BodyFont), and its Bold for the button and tab labels drawn in it
FontMetrics font=new(Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,"../../../../../game/assets/fonts/SourceSans3-Regular.fontcurves")));
FontMetrics bold=new(Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,"../../../../../game/assets/fonts/SourceSans3-Bold.fontcurves")));
string[] labels={"Bag","Skills","Journal","Gear"};
foreach(Vector2 size in new[]{new Vector2(1280,720),new Vector2(1374,773),new Vector2(834,469),new Vector2(574,323),new Vector2(416,234)})foreach(float density in new[]{1f,2f})
{
 var viewport=HudViewport.FromScreen(size*density,density);var hud=HudLayout.Calculate(viewport.Size.X,viewport.Size.Y);float type=hud.Compact ? 12 : 13;
 for(int i=0;i<labels.Length;i++)
 {
  var tab=hud.Tab(i);
  // The desktop ribbon shows the mockup's glyphs in 40 unit cells; worded tabs remain on compact and tiny.
  if(hud.HasRibbon){Check(tab.Z==40&&tab.W==40,"ribbon tab is a 40 unit glyph cell");for(int j=0;j<i;j++){var other=hud.Tab(j);Check(MathF.Abs(tab.Y-other.Y)>=44,"ribbon targets retain independent gaps");}continue;}
  Check(bold.Width(labels[i],type)<=tab.Z-6,$"all shipped glyphs fit label inset: {labels[i]} {size} DPR{density}");if(i>0)Check(tab.X>=hud.Tab(i-1).X+hud.Tab(i-1).Z+4,"tab targets retain independent gaps");
 }
}
var normal=HudLayout.Calculate(1280,720);var chat=ChatUiLogic.Layout(1280,720,false);
// Ember forge (was Region 260, Objective 260x60): the region name keeps 260 units and RsQuest's 330 unit story rail sits below it.
Check(normal.Region.Z==260&&normal.Objective.Z==330&&normal.Objective.W==HudLayout.TrackerMaximum,"normal tracker follows the RsQuest rail");
// Ember forge (was 568x200 at 14/18, then 500x214): RsChat's 500x236 board plus the skin's inward 4 unit outline, 15/20 type, 35 unit well.
Check(chat.Panel.Z==508&&chat.Panel.W==244&&chat.Log.Y-chat.Panel.Y==4+38+2&&chat.Input.W==35,"normal chat follows RsChat's board and type");
// The minimap counts its ring and sockets, not the transparent corners of its 236x204 box.
float area=normal.Sidebar.Z*normal.Sidebar.W+chat.Panel.Z*chat.Panel.W+MinimapLayout.For(normal).OpaqueArea+normal.Vitals.Z*normal.Vitals.W+normal.Ribbon.Z*normal.Ribbon.W+normal.XpPill.Z*normal.XpPill.W;
Check(area/(1280*720)<=.32f,"opaque persistent area remains within the Ember 32 percent budget");
// The chat's text tabs and More/Less fit their labels at every tier, open or collapsed. RsChat's widths come from
// Source Sans 3 with 14 unit padding; checked in Bold, the active tab's weight, at least 8 units a side on desktop.
foreach(Vector2 size in new[]{new Vector2(1280,720),new Vector2(834,469),new Vector2(640,360),new Vector2(574,323),new Vector2(416,234)})foreach(bool collapsed in new[]{false,true})
{
 var tabs=ChatUiLogic.Layout(size.X,size.Y,false,false,collapsed);bool small=!tabs.Desktop;float tabFont=small ? 12 : 14;
 for(int i=0;i<4;i++)Check(bold.Width(ChatUiLogic.TabLabel(i,small),tabFont)+(small ? 8 : 16)<=tabs.Channel(i).Z,$"chat tab label fits {ChatUiLogic.TabLabel(i,small)} {size}");
 if(!collapsed)foreach(string label in new[]{"More","Less"})Check(bold.Width(label,tabFont)+8<=tabs.Expand.Z,$"{label} fits {size}");
}
var metrics=QuestTracker.For(false);float rowWidth=normal.Objective.Z-30-22;
foreach(int stage in Enumerable.Range(0,5))foreach(bool hasBlade in new[]{false,true})foreach(int supply in new[]{0,2})
{
 var goal=AdventureUiLogic.NextStep(stage,0,0,0,hasBlade,hasBlade,supply,0);var rows=QuestTracker.Rows(true,true,stage,goal.Title,goal.Instruction,false);
 Check(QuestTracker.Height(rows,false)<=normal.Objective.W,"actual main journey tracker fits its rail");
 foreach(var row in rows)
 {
  string text=StoryPanelLayout.Heading(row.Text,rowWidth,t=>font.Width(t,metrics.Font)),hint=StoryPanelLayout.Heading(row.Hint,rowWidth,t=>font.Width(t,metrics.HintFont));
  Check(font.Width(text,metrics.Font)<=rowWidth&&font.Width(hint,metrics.HintFont)<=rowWidth&&(text==row.Text||text.EndsWith("...")),"tracker rows are measured single lines with explicit ellipsis");
 }
}
using(var authored=System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,"../../../../../game/assets/world/world.json")))))
foreach(var story in authored.RootElement.GetProperty("localStories").EnumerateArray())
{
 string heading=StoryPanelLayout.Heading(story.GetProperty("title").GetString()!,normal.Objective.Z-30,text=>font.Width(text,metrics.TitleFont));Check(font.Width(heading,metrics.TitleFont)<=normal.Objective.Z-30,"actual authored local story title fits tracker with explicit ellipsis");
}
Console.WriteLine("Actual shipped tab glyphs, two-line tracker, chat framing and persistent-area checks passed.");
static bool Inside(Vector4 a,Vector4 b)=>a.X>=b.X&&a.Y>=b.Y&&a.X+a.Z<=b.X+b.Z+.01f&&a.Y+a.W<=b.Y+b.W+.01f;
static bool Overlap(Vector4 a,Vector4 b)=>a.Z>0&&a.W>0&&b.Z>0&&b.W>0&&a.X<b.X+b.Z&&b.X<a.X+a.Z&&a.Y<b.Y+b.W&&b.Y<a.Y+a.W;
foreach(Vector2 size in new[]{new Vector2(1280,720),new Vector2(834,469),new Vector2(574,323),new Vector2(416,234)})foreach(bool expanded in new[]{false,true})foreach(bool reading in new[]{false,true})
{
 var layout=ChatUiLogic.Layout(size.X,size.Y,expanded,reading);Check(layout.Expanded==expanded&&layout.Reading==reading,"layout declares actual local reading mode");
 Check(layout.Lines>=3&&layout.Font==(HudLayout.Calculate(size.X,size.Y).Compact ? 12 : HudLayout.Calculate(size.X,size.Y).HasRibbon ? 15 : 14),"reader keeps readable body and row capacity");
 foreach(var rect in new[]{layout.Input,layout.Expand,layout.Latest,layout.Older,layout.Newer})if(rect.Z>0)Check(Inside(rect,layout.Panel),"visible reader target stays inside dock");
 Check(layout.Input.Z>=24&&!Overlap(layout.Input,layout.Latest)&&!Overlap(layout.Latest,layout.Expand)&&!Overlap(layout.Input,layout.Expand),"reading footer never collides or hides draft target");
 Check((layout.Latest.Z>0)==reading&&(layout.Older.Z>0)==expanded&&(layout.Newer.Z>0)==expanded,"history targets are absent in unsupported modes");
 if(expanded){Check(!Overlap(layout.Log,layout.Older)&&!Overlap(layout.Log,layout.Newer),"page rail never covers message text");foreach(string label in new[]{"Older","Newer"})Check(bold.Width(label,12)+6<=layout.Older.Z,"labelled page controls fit shipped glyphs");}
 // RsChat pads its lines 12 units inside the outline on desktop (was 8 for every tier); compact keeps 8.
 else Check(layout.Log.Z==layout.Panel.Z-2*ChatLayout.Outline-(layout.Desktop ? 24 : 8),"default history retains full text width");
 if(reading)Check(bold.Width("Latest +64",12)+6<=layout.Latest.Z,"maximum unread Latest label fits without shrinking");
}
var messages=Enumerable.Range(1,20).Select(i=>new SocialMessage((ulong)i,0,"chat","nearby",7,"Mara","A short message "+i,0)).ToList();
List<ChatVisualRow> Visual(float width)=>ChatUiLogic.HistoryRows(messages,"all",_=>false,1,width,text=>font.Width(text,14),1);
var before=Visual(552);var anchor=before[^8];var near=ChatUiLogic.PreserveReader(before,before,7,12,1);Check(near.Offset>0&&near.Rows==7&&before[before.Count-near.Rows-near.Offset]==anchor,"near-latest expansion preserves top row and leaves latest unseen");
messages.Add(new(21,0,"chat","nearby",7,"Mara","Another arrival",0));var current=Visual(552);var arrival=ChatUiLogic.PreserveReader(before,current,7,7,1);Check(current[current.Count-arrival.Rows-arrival.Offset]==anchor,"ordinary arrival preserves exact same visual row");
string repeated=string.Join(" ",Enumerable.Repeat("bridge willow 😀 bridge willow 😀",30));
var longMessages=new[]{new SocialMessage(1,0,"chat","nearby",7,"Mara",repeated,0),new SocialMessage(2,0,"chat","nearby",7,"Mara","End marker",0)};
var wrapped=ChatUiLogic.HistoryRows(longMessages,"all",_=>false,1,140,text=>font.Width(text,14),1);int at=5,offset=wrapped.Count-3-at;var position=wrapped[at];
var previous=wrapped;int previousRows=3,previousOffset=offset;
foreach(float width in new[]{240f,112f,504f})
{
 var reflow=ChatUiLogic.HistoryRows(longMessages,"all",_=>false,1,width,text=>font.Width(text,width==112 ? 12 : 14),1);var reader=ChatUiLogic.PreserveReader(previous,reflow,previousRows,6,previousOffset,position);var top=reflow[reflow.Count-reader.Rows-reader.Offset];
 Check(top.Message==position.Message&&top.Start<=position.Start&&top.Start+top.Text.Length>=position.Start,"resize/expansion retains logical character position within repeated emoji prose");
 Check(top.Start>=0&&!char.IsLowSurrogate(("Mara: "+repeated)[top.Start]),"stable character offsets never split emoji surrogate pairs");
 previous=reflow;previousRows=reader.Rows;previousOffset=reader.Offset;
}
var evicted=wrapped.Where(row=>row.Message!=position.Message).ToList();var fallback=ChatUiLogic.PreserveReader(wrapped,evicted,3,6,offset);Check(fallback.Offset==Math.Max(0,evicted.Count-6),"evicted anchor falls back to oldest retained page");
Console.WriteLine("Reader rail/footer, mode visibility, near-latest pin, exact arrival and logical reflow/eviction checks passed.");
