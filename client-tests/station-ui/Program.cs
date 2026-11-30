using System.Numerics;
using System.Text.Json;

static void Check(bool value,string message){if(!value)throw new Exception(message);}
string json="""
{"recipes":[{"id":"copper_sword","target":602,"name":"Copper sword","requiredSkill":"smithing","requiredLevel":1,"requiredAdventureStage":0,"command":"interact","inputs":{"copper_bar":2},"output":{"item":"copper_sword","count":1},"xp":30,"seconds":2},{"id":"tempered_sword","target":602,"name":"Forge tempered sword","requiredSkill":"smithing","requiredLevel":2,"requiredAdventureStage":0,"command":"work","inputs":{"copper_bar":2,"coin":5},"output":{"item":"tempered_sword","count":1},"xp":45,"seconds":2.5}]}
""";
using var document=JsonDocument.Parse(json);
var recipes=StationRecipeUiLogic.Read(document.RootElement);Check(recipes.Count==2&&recipes[0].Command=="interact"&&recipes[1].Command=="work","catalog command/order preserved");
var bag=new Dictionary<string,int>{{"copper_bar",2},{"coin",5}};
Check(StationRecipeUiLogic.Blocked(recipes[1],bag,1,0).Contains("Smithing 2"),"unlocked materials cannot bypass actual skill gate");
Check(StationRecipeUiLogic.Blocked(recipes[1],bag,2,0)=="","actual level and all materials permit request");bag["coin"]=4;
Check(StationRecipeUiLogic.Blocked(recipes[1],bag,2,0).Contains("coin"),"changed inventory rechecks requirements");
foreach(string broken in new[]{json.Replace("\"seconds\":2.5","\"seconds\":0"),json.Replace("\"command\":\"work\",",""),json.Replace("\"command\":\"work\"","\"command\":\"grant\""),json.Replace("\"copper_bar\":2","\"copper_bar\":-2"),json.Replace("\"id\":\"tempered_sword\"","\"id\":\"copper_sword\"")})
{using var bad=JsonDocument.Parse(broken);bool rejected=false;try{StationRecipeUiLogic.Read(bad.RootElement);}catch(JsonException){rejected=true;}Check(rejected,"malformed recipe catalog rejected");}
FontMetrics font=new(Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,"../../../../../engine/AetherCore/resources/fonts/Roboto-Regular.fontcurves")));
static bool Inside(Vector4 a,Vector4 b)=>a.X>=b.X&&a.Y>=b.Y&&a.X+a.Z<=b.X+b.Z+.01f&&a.Y+a.W<=b.Y+b.W+.01f;
static bool Overlap(Vector4 a,Vector4 b)=>a.Z>0&&a.W>0&&b.Z>0&&b.W>0&&a.X<b.X+b.Z&&b.X<a.X+a.Z&&a.Y<b.Y+b.W&&b.Y<a.Y+a.W;
foreach(Vector2 size in new[]{new Vector2(416,234),new Vector2(574,323),new Vector2(834,469),new Vector2(1280,720)})foreach(bool detail in new[]{false,true})
{
 var layout=StationRecipeLayout.Calculate(size.X,size.Y,detail);Check(layout.Font>=12&&layout.BodyRows>=1,"readable actual supported canvas");
 Check(layout.Panel.W<=MathF.Min(layout.Compact ? 260 : 360,size.Y-24),"V2 content cap removes unused full-height sheet");
 if(size.X==834&&detail)Check(layout.BodyRows>=6,"current six requirement lines fit compact detail");if(size.X==1280)Check(layout.BodyRows>=7,"normal detail fits requirements plus new status");
 foreach(Vector4 rect in new[]{layout.Title,layout.Close,layout.Body,layout.Back,layout.Craft,layout.Previous,layout.Page,layout.Next})if(rect.Z>0&&rect.W>0)Check(Inside(rect,layout.Panel),"visible controls contained");
 Check(!Overlap(layout.Body,layout.Craft)&&!Overlap(layout.Body,layout.Previous)&&!Overlap(layout.Close,layout.Title),"text/actions never overlap");
 if(layout.Compact&&!detail){Check(layout.Craft==Vector4.Zero&&layout.Body==Vector4.Zero,"list has no hidden detail/craft hitbox");for(int i=0;i<layout.RowCount;i++)Check(Inside(layout.Row(i),layout.Panel)&&layout.Row(i).W>=38,"two 16px lines plus label padding fit each visible list row");Check(layout.Row(layout.RowCount)==Vector4.Zero,"unavailable rows have no hidden hitbox");}
 if(layout.Compact&&detail)Check(layout.Row(0)==Vector4.Zero,"detail has no hidden list hitbox");
 var lines=StationRecipeUiLogic.Lines(recipes[1],bag,1,0,item=>item);var pages=StationRecipeUiLogic.Pages(lines,layout.BodyRows,layout.Body.Z,text=>font.Width(text,layout.Font));
 if(layout.Body.Z>0)foreach(string page in pages)foreach(string line in page.Split('\n'))Check(font.Width(line,layout.Font)<=layout.Body.Z+.1f,"actual font-measured requirement lines remain readable on every page");
}
Console.WriteLine("Station catalog requirements, command identity, measured normal/compact/tiny layout and hidden hitboxes passed.");
