using System.Globalization;
using System.Numerics;
using System.Text.Json;

if(args.Length is not (3 or 4)) throw new ArgumentException("Usage: HudLayoutTool <physical-width> <physical-height> <canvas-scale> [request-json]");
using JsonDocument request=JsonDocument.Parse(args.Length==4 ? args[3] : "{}");
float density=request.RootElement.TryGetProperty("displayScale",out JsonElement densityValue) ? densityValue.GetSingle() : 1;
if(!float.IsFinite(density) || density<=0) throw new ArgumentException("Positive finite display scale required.");
float w=float.Parse(args[0],CultureInfo.InvariantCulture),h=float.Parse(args[1],CultureInfo.InvariantCulture),scale;
if(args[2]=="reference")
{
#if REFERENCE_HUD
	scale=HudViewport.FromScreen(new(w,h),density).Scale;
#else
	throw new ArgumentException("The selected package source does not support reference HUD scaling.");
#endif
}
else scale=float.Parse(args[2],CultureInfo.InvariantCulture);
if(!float.IsFinite(w) || !float.IsFinite(h) || !float.IsFinite(scale) || w<=0 || h<=0 || scale<=0) throw new ArgumentException("Positive finite dimensions and scale required.");
HudLayout hud=HudLayout.Calculate(w/scale,h/scale);
SkillPanelLayout skills=SkillPanelLayout.Calculate(hud);
ActivityLayout activity=ActivityUiLogic.Calculate(hud,false);
// Ember chat pass: desktop Stop moved into the activity card's slot; older sources keep the control row.
#if CHAT_COLLAPSE
Vector4 stopRect=ActivityUiLogic.StopButton(hud);
// Under a desktop modal the docked chat bar carries Stop instead.
float[] modalStop=Center(ChatUiLogic.Dock(hud,ChatUiLogic.Layout(w/scale,h/scale,false),true).Stop);
#else
Vector4 stopRect=hud.Control(3);
float[] modalStop=Center(hud.Control(3));
#endif
VillageMapLayout map=VillageMapLayout.Calculate(w/scale,h/scale,true);
float[]? worldPoint=null;
if(request.RootElement.TryGetProperty("point",out _))
{
	Vector2 Pair(string name) {JsonElement value=request.RootElement.GetProperty(name);return new(value[0].GetSingle(),value[1].GetSingle());}
	WorldMapView view=new(Pair("minimum"),Pair("maximum"));
	Vector2 point=view.Pixel(Pair("point"),map.Viewport)*scale;
	worldPoint=new[]{point.X,point.Y};
}
float[] Rect(Vector4 r)=>new[]{r.X*scale,r.Y*scale,r.Z*scale,r.W*scale};
float[] Center(Vector4 r)=>new[]{(r.X+r.Z/2)*scale,(r.Y+r.W/2)*scale};
object? chat=null,context=null,vitals=null,detail=null,detailClose=null,journalClose=null,health=null,gear=null,dialogue=null,partyToggleRect=null,journeyTrack=null,journalPanels=null,party=null;
object? stationRecipe=null;
#if STATION_RECIPES
if(request.RootElement.TryGetProperty("recipe",out JsonElement recipeRequest))
{
	bool recipeDetail=recipeRequest.TryGetProperty("detail",out JsonElement requestedDetail) && requestedDetail.GetBoolean();
	StationRecipeLayout recipeLayout=StationRecipeLayout.Calculate(w/scale,h/scale,recipeDetail);
	stationRecipe=new{panel=Rect(recipeLayout.Panel),close=Center(recipeLayout.Close),back=Center(recipeLayout.Back),craft=Center(recipeLayout.Craft),body=Rect(recipeLayout.Body),previous=Center(recipeLayout.Previous),next=Center(recipeLayout.Next),compact=recipeLayout.Compact,rowCount=recipeLayout.RowCount,bodyRows=recipeLayout.BodyRows,font=recipeLayout.Font*scale,lineHeight=recipeLayout.LineHeight*scale,rowRects=Enumerable.Range(0,3).Select(i=>Rect(recipeLayout.Row(i))).ToArray(),rows=Enumerable.Range(0,recipeLayout.RowCount).Select(i=>Center(recipeLayout.Row(i))).ToArray()};
}
#endif
#if PARTY_LAYOUT
partyToggleRect=Rect(PartyPanelLayout.Calculate(hud,ChatUiLogic.Layout(w/scale,h/scale,false)).Button);
// Board geometry for a described roster, measured in the shipped Bold weight like the runtime.
if(request.RootElement.TryGetProperty("party",out JsonElement partyRequest))
{
	FontMetrics bold=new(partyRequest.GetProperty("font").GetString() ?? "");
	string[] partyNames=partyRequest.GetProperty("names").EnumerateArray().Select(n=>n.GetString() ?? "").ToArray();
	PartyRoster roster=new(partyNames,partyRequest.GetProperty("invites").GetInt32(),partyRequest.GetProperty("inParty").GetBoolean());
	PartyPanelLayout partyLayout=PartyPanelLayout.Calculate(hud,ChatUiLogic.Layout(w/scale,h/scale,false),roster,(text,font)=>bold.Width(text,font));
	PartyBoardLayout b=partyLayout.Board;int invites=b.Invites>1 ? 3 : 2;
	party=new{panel=Rect(partyLayout.Panel),button=hud.HasRibbon ? Center(hud.RibbonSlot(4)) : Center(partyLayout.Button),titled=b.Titled,close=b.Titled ? Center(b.Close) : null,chat=b.InParty ? Center(b.Chat) : null,leave=b.InParty ? Center(b.Leave) : null,
		accept=b.Invites>0 ? Center(b.InviteButton(0,invites)) : null,decline=b.Invites>0 ? Center(b.InviteButton(1,invites)) : null,next=b.Invites>1 ? Center(b.InviteButton(2,invites)) : null,
		cards=Enumerable.Range(0,b.Members).Select(i=>Rect(b.Card(i))).ToArray(),inviteCard=b.Invites>0 ? Rect(b.InviteCard) : null};
}
#endif
#if APPROVED_HUD
object Chat(bool expanded,bool reading=false,bool collapsed=false)
{
#if CHAT_COLLAPSE
	ChatLayout layout=ChatUiLogic.Layout(w/scale,h/scale,expanded,reading,collapsed);
	return new{collapsed=layout.Collapsed,chevron=Rect(layout.Chevron),chevronCenter=Center(layout.Chevron),panel=Rect(layout.Panel),log=Rect(layout.Log),input=Rect(layout.Input),expand=Rect(layout.Expand),older=Rect(layout.Older),newer=Rect(layout.Newer),latest=Rect(layout.Latest),olderCenter=Center(layout.Older),newerCenter=Center(layout.Newer),latestCenter=Center(layout.Latest),inputCenter=Center(layout.Input),expandCenter=Center(layout.Expand),channels=Enumerable.Range(0,4).Select(i=>new{rect=Rect(layout.Channel(i)),center=Center(layout.Channel(i)),name=ChatUiLogic.Channel(i).Label}).ToArray(),rows=layout.Lines,font=layout.Font*scale,lineHeight=layout.LineHeight*scale,rowRects=Enumerable.Range(0,layout.Collapsed ? 0 : layout.Lines).Select(i=>Rect(new(layout.Log.X,layout.Log.Y+i*layout.LineHeight,layout.Log.Z,layout.LineHeight))).ToArray()};
#elif CHAT_READER
	ChatLayout layout=ChatUiLogic.Layout(w/scale,h/scale,expanded,reading);
	return new{panel=Rect(layout.Panel),log=Rect(layout.Log),input=Rect(layout.Input),expand=Rect(layout.Expand),older=Rect(layout.Older),newer=Rect(layout.Newer),latest=Rect(layout.Latest),olderCenter=Center(layout.Older),newerCenter=Center(layout.Newer),latestCenter=Center(layout.Latest),inputCenter=Center(layout.Input),expandCenter=Center(layout.Expand),channels=Enumerable.Range(0,4).Select(i=>new{rect=Rect(layout.Channel(i)),center=Center(layout.Channel(i)),name=ChatUiLogic.Channel(i).Label}).ToArray(),rows=layout.Lines,font=layout.Font*scale,lineHeight=layout.LineHeight*scale,rowRects=Enumerable.Range(0,layout.Lines).Select(i=>Rect(new(layout.Log.X,layout.Log.Y+i*layout.LineHeight,layout.Log.Z,layout.LineHeight))).ToArray()};
#else
	ChatLayout layout=ChatUiLogic.Layout(w/scale,h/scale,expanded);
	return new{panel=Rect(layout.Panel),log=Rect(layout.Log),input=Rect(layout.Input),expand=Rect(layout.Expand),inputCenter=Center(layout.Input),expandCenter=Center(layout.Expand),channels=Enumerable.Range(0,4).Select(i=>new{rect=Rect(layout.Channel(i)),center=Center(layout.Channel(i)),name=ChatUiLogic.Channel(i).Label}).ToArray(),rows=layout.Lines,font=layout.Font*scale,lineHeight=layout.LineHeight*scale,rowRects=Enumerable.Range(0,layout.Lines).Select(i=>Rect(new(layout.Log.X,layout.Log.Y+i*layout.LineHeight,layout.Log.Z,layout.LineHeight))).ToArray()};
#endif
}
chat=new{normal=Chat(false),expanded=Chat(true),normalReading=Chat(false,true),expandedReading=Chat(true,true),collapsed=Chat(false,false,true)};vitals=Rect(hud.Vitals);detail=Rect(hud.Detail);health=Rect(hud.HealthBar);
Vector4 detailPanel=hud.Detail;detailClose=Center(new(detailPanel.X+detailPanel.Z-44,detailPanel.Y+8,28,28));journalClose=detailClose;
#if EMBER_JOURNAL
// Journal is its own Ember detail + list pair; the action sits in the objective card (chips, action and rewards present, two quote rows).
JournalBoardLayout journalBoard=JournalBoardLayout.Calculate(hud);JournalFlow journalFlow=journalBoard.Flow(true,true,true,2,StoryPanelLayout.LineHeight(hud.Compact));
journeyTrack=Center(journalFlow.Action);journalClose=Center(journalBoard.Close);
journalPanels=new{detail=Rect(journalBoard.Detail),list=journalBoard.Inline ? null : Rect(journalBoard.List),inline=journalBoard.Inline,k=journalBoard.K,close=Center(journalBoard.Close),listClose=journalBoard.Inline ? null : Center(journalBoard.ListClose),
	previous=Center(journalBoard.Previous),next=Center(journalBoard.Next),count=Center(journalBoard.Count),rows=journalBoard.Inline ? null : Enumerable.Range(0,4).Select(i=>Center(journalBoard.Row(i))).ToArray(),rowRects=journalBoard.Inline ? null : Enumerable.Range(0,4).Select(i=>Rect(journalBoard.Row(i))).ToArray(),
	action=Center(journalFlow.Action),card=Rect(journalFlow.Card),body=Rect(journalFlow.Body),bodyRows=journalFlow.BodyRows,pagerPrevious=Center(journalFlow.Previous),pagerNext=Center(journalFlow.Next),rewards=Rect(journalFlow.Rewards),track=Rect(journalBoard.Track),stepRects=Enumerable.Range(0,4).Select(i=>Rect(journalBoard.Step(i,4))).ToArray()};
#else
journeyTrack=Center(StoryPanelLayout.Journal(hud.Content,hud.Compact,1,1).Action);
#endif
#if EMBER_SKILLS
// Skills is its own Ember detail + list pair now; detailClose stays the Skills close the qualification routes press.
detailClose=Center(skills.Close);
#endif
WardrobeLayout wardrobe=WardrobeUiLogic.Layout(w/scale,h/scale);
gear=new{panel=Rect(wardrobe.Board),slotRects=Enumerable.Range(0,5).Select(i=>Rect(wardrobe.Doll(i))).ToArray(),slots=Enumerable.Range(0,5).Select(i=>Center(wardrobe.Doll(i))).ToArray(),weapon=Center(wardrobe.Doll(0)),close=Center(wardrobe.BoardClose),tries=Enumerable.Range(0,WardrobeLayout.Tries).Select(i=>Center(wardrobe.Try(i))).ToArray(),tryRects=Enumerable.Range(0,WardrobeLayout.Tries).Select(i=>Rect(wardrobe.Try(i))).ToArray(),statRects=Enumerable.Range(0,4).Select(i=>Rect(wardrobe.Stat(i))).ToArray(),supplies=Center(wardrobe.GearSupplies),shopPanel=Rect(wardrobe.Panel),shopClose=Center(wardrobe.Close),appearance=Center(wardrobe.GearAppearance),choices=Enumerable.Range(0,6).Select(i=>Center(wardrobe.Choice(i))).ToArray(),cancel=Center(wardrobe.Cancel)};
if(request.RootElement.TryGetProperty("dialogue",out JsonElement copy))
{
	string Text(string name)=>copy.GetProperty(name).GetString() ?? "";
#if EMBER_DIALOGUE
	// Measured in the faces and tracking that draw: untracked heading name, tracked Bold role, SemiBold story title, Regular
	// speech, and the footer hints in Regular with Bold keys (StoryPanelLayout.WrapDialogue, as the game).
	FontMetrics heading=new(Text("headingFont")),bold=new(Text("boldFont")),semiBold=new(Text("semiBoldFont")),regular=new(Text("regularFont"));
	DialogueType type=StoryPanelLayout.DialogueText(w/scale,h/scale);
	string title=StoryPanelLayout.DialogueRole(Text("role"));
	var wrapped=StoryPanelLayout.WrapDialogue(w/scale,h/scale,Text("speaker"),title,Text("story"),Text("body"),value=>heading.Width(value,type.NameSize),value=>bold.Width(value,type.RoleSize,type.RoleSize*HudTheme.TownTracking),
		value=>semiBold.Width(value,type.StorySize),value=>regular.Width(value,type.BodySize));
	float Regular(string value)=>regular.Width(value,type.FooterSize);
	float Bold(string value)=>bold.Width(value,type.FooterSize);
	var ember=StoryPanelLayout.Dialogue(w/scale,h/scale,wrapped.Name.Count,wrapped.Role.Count,wrapped.Story.Count,wrapped.Body.Count,StoryPanelLayout.DialogueHintWidth(Regular,Bold),StoryPanelLayout.DialogueLeaveWidth(Regular,Bold));
	dialogue=new{panel=Rect(ember.Panel),body=Rect(ember.Body),action=Center(ember.Action),about=Center(ember.About),close=Center(ember.Close),previous=Center(ember.Previous),next=Center(ember.Next),
		pages=StoryPanelLayout.Pages(wrapped.Body,ember.BodyRows),bodyLines=wrapped.Body.Count,bodyRows=ember.BodyRows,paged=ember.Paged,role=title,nameLines=wrapped.Name.Count,roleLines=wrapped.Role.Count,
		title=Rect(ember.Title),roleRect=Rect(ember.Role),story=Rect(ember.Story),divider=Rect(ember.Divider),footer=Rect(ember.Footer),hint=Rect(ember.Hint),actionRect=Rect(ember.Action),aboutRect=Rect(ember.About),closeRect=Rect(ember.Close),
		frame=Rect(ember.Frame),portrait=Rect(ember.Portrait),chatLine=Rect(ember.ChatLine),coversHud=ember.CoversHud,previousRect=Rect(ember.Previous),nextRect=Rect(ember.Next)};
#else
	FontMetrics titleMetrics=new(Text("titleFont")),bodyMetrics=new(Text("bodyFont"));
	bool compact=hud.Compact;float inner=MathF.Min(520,w/scale-24)-(compact ? 24 : 32),font=StoryPanelLayout.Font(compact),line=StoryPanelLayout.LineHeight(compact);
	List<string> Wrap(string text,bool title=false)=>ChatUiLogic.WrapMeasured(text,inner,value=>(title ? titleMetrics : bodyMetrics).Width(value,title ? (compact ? 16 : 20) : font));
	string speaker=Text("speaker"),role=Text("role"),story=Text("story"),body=Text("body");
	var titles=Wrap(speaker,true);var roles=Wrap(role);var stories=Wrap(story);
	if(titles.Count>2)body=speaker+"\n\n"+body;if(roles.Count>2)body=role+"\n\n"+body;if(stories.Count>2)body=story+"\n\n"+body;
	var lines=Wrap(body);var layout=StoryPanelLayout.Dialogue(w/scale,h/scale,titles.Count,roles.Count,story.Length==0 ? 0 : stories.Count,lines.Count);
	dialogue=new{panel=Rect(layout.Panel),body=Rect(layout.Body),action=Center(layout.Action),about=Center(layout.About),close=Center(layout.Close),previous=Center(layout.Previous),next=Center(layout.Next),pages=StoryPanelLayout.Pages(lines,(int)MathF.Floor(layout.Body.W/line)),bodyLines=lines.Count};
#endif
}
if(request.RootElement.TryGetProperty("context",out JsonElement menu))
{
	JsonElement pointer=menu.GetProperty("pointer");
	int Int(string key,int fallback)=>menu.TryGetProperty(key,out JsonElement value) ? value.GetInt32() : fallback;
	float width=menu.TryGetProperty("width",out JsonElement widthValue) ? widthValue.GetSingle() : InventoryUiLogic.ContextMinWidth;
	ContextMenuLayout layout=InventoryUiLogic.ContextPanel(new(pointer[0].GetSingle()/scale,pointer[1].GetSingle()/scale),menu.GetProperty("rows").GetInt32(),new(w/scale,h/scale),width,Int("titleLines",1),Int("actionLines",1),Int("scroll",0)
#if CONTEXT_HINTS
		,Int("hintRows",0)
#endif
	);
	context=new{panel=Rect(layout.Panel),headerHeight=layout.HeaderHeight*scale,rowHeight=layout.RowHeight*scale,scroll=layout.Scroll,visibleRows=layout.VisibleRows,footerHeight=layout.FooterHeight*scale,rowRects=Enumerable.Range(0,layout.VisibleRows).Select(i=>Rect(layout.Row(i))).ToArray(),rowCenters=Enumerable.Range(0,layout.VisibleRows).Select(i=>Center(layout.Row(i))).ToArray()};
}
#endif
// The Ember ring's title is its region plate; older packages keep the old title strip.
float[] mapTitle=new[]{(hud.Map.X+20)*scale,(hud.Map.Y+10)*scale};
object? minimap=null;
#if EMBER_MINIMAP
MinimapLayout ring=MinimapLayout.For(hud);mapTitle=Center(ring.Plate(0));
minimap=new{box=Rect(ring.Box),center=new[]{ring.Center.X*scale,ring.Center.Y*scale},disc=ring.Disc*scale,ring=ring.Ring*scale,north=Center(ring.NorthStud),atlas=Center(ring.AtlasStud),run=Center(ring.RunButton),healthGem=Center(ring.HealthGem),title=Center(ring.Plate(0))};
#endif
#if EMBER_SKILLS
object skillTileRects=Enumerable.Range(0,SkillUiLogic.Ids.Length).Select(i=>Rect(skills.SkillTile(i))).ToArray(),skillGuideRects=Enumerable.Range(0,SkillPanelLayout.BandLevels).Select(j=>Rect(skills.Tile(j,SkillPanelLayout.BandLevels))).ToArray();
float[] skillGuidePrevious=Center(skills.Band(0)),skillGuideNext=Center(skills.Band(1));
object skillsPanels=new{detail=Rect(skills.Detail),list=skills.Inline ? null : Rect(skills.List),inline=skills.Inline,k=skills.K,spotlight=skills.Spotlight,close=Center(skills.Close),listClose=skills.Inline ? null : Center(skills.ListClose),
	tiles=Enumerable.Range(0,SkillUiLogic.Ids.Length).Select(i=>Center(skills.SkillTile(i))).ToArray(),bands=Enumerable.Range(0,SkillPanelLayout.Bands).Select(b=>Center(skills.Band(b))).ToArray(),unlockTiles=Enumerable.Range(0,SkillPanelLayout.BandLevels).Select(j=>Center(skills.Tile(j,SkillPanelLayout.BandLevels))).ToArray(),
	spot=skills.Spotlight ? Rect(skills.Spot) : null,selected=Rect(skills.Selected),grid=Rect(skills.Grid),ring=Rect(skills.Ring),bandStrip=Rect(skills.BandStrip)};
#else
object skillTileRects=Enumerable.Range(0,4).Select(i=>Rect(skills.Tile(i))).ToArray(),skillGuideRects=Enumerable.Range(0,skills.GuideRows).Select(i=>Rect(skills.Guide(i))).ToArray();
float[] skillGuidePrevious=Center(skills.Previous),skillGuideNext=Center(skills.Next);
object? skillsPanels=null;
#endif
object? cameraOrbit=null;
#if CAMERA_DENSITY
cameraOrbit=new{yawPerPhysicalPixel=PerspectiveCameraMath.OrbitDrag(Vector2.UnitX,density).X,pitchPerPhysicalPixel=PerspectiveCameraMath.OrbitDrag(Vector2.UnitY,density).Y,normalizedToDisplayPoints=true,displayScale=density};
#elif CAMERA_MATH
cameraOrbit=new{yawPerPhysicalPixel=PerspectiveCameraMath.OrbitDrag(Vector2.UnitX).X,pitchPerPhysicalPixel=PerspectiveCameraMath.OrbitDrag(Vector2.UnitY).Y,normalizedToDisplayPoints=false,displayScale=density};
#endif
Console.WriteLine(JsonSerializer.Serialize(new {
	size=new{w,h,displayScale=density},scale,compact=hud.Compact,cameraOrbit,partyToggleRect,party,stationRecipe,cell=hud.SlotSize*scale,pitch=hud.Pitch*scale,width=hud.Sidebar.Z*scale,x=hud.Sidebar.X*scale,y=hud.Sidebar.Y*scale,header=hud.Header*scale,
	sidebar=Rect(hud.Sidebar),slotRects=Enumerable.Range(0,28).Select(i=>Rect(hud.Slot(i))).ToArray(),
	equipmentRect=Rect(hud.Equipment),weapon=Center(hud.Equipment),tabs=new{bag=Center(hud.Tab(0)),skills=Center(hud.Tab(1)),journal=Center(hud.Tab(2)),gear=Center(hud.Tab(3))},tabRects=Enumerable.Range(0,4).Select(i=>Rect(hud.Tab(i))).ToArray(),vitals,detail,detailClose,journeyTrack,health,chat,context,gear,dialogue,session=Rect(hud.Session),sessionToggle=Center(hud.SessionToggle),sessionToggleRect=Rect(hud.SessionToggle),
	map=Rect(hud.Map),mapTitle,minimap,expandedMap=Rect(map.Panel),mapViewport=Rect(map.Viewport),mapControls=Enumerable.Range(0,6).Select(i=>Center(map.Control(i))).ToArray(),worldPoint,mapClose=new[]{(map.Panel.X+map.Panel.Z-37)*scale,(map.Panel.Y+15)*scale},
	region=Rect(hud.Region),objectiveRect=Rect(hud.Objective),ribbon=Rect(hud.Ribbon),xpPill=Rect(hud.XpPill),objective=Center(hud.Objective),bottom=Rect(hud.Bottom),content=Rect(hud.Content),controlRects=Enumerable.Range(0,4).Select(i=>Rect(hud.Control(i))).ToArray(),
	name=Center(hud.Control(0)),reconnect=Center(hud.Control(1)),disconnect=Center(hud.Control(2)),stop=Center(stopRect),modalStop,activity=Rect(activity.Panel),run=Center(activity.Run),
	skillTileRects,skillGuidePrevious,skillGuideNext,skillGuidePages=skills.PageCount,skillGuideRects,skills=skillsPanels,journalClose,journal=journalPanels
}));
