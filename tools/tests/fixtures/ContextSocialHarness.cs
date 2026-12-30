using System.Numerics;
using System.Runtime.CompilerServices;
using AetherCore;

static class ContextSocialChecks
{
 [ModuleInitializer]public static void Run(){new OathmereClient().CheckIntegratedContextSocial();}
}
public sealed partial class OathmereClient
{
 // socialReady and socialDock come from the inventory-dispatch doubles this harness links.
 private bool ChatAway=>false;private Entity chatOpen=new(9001);private void SetChatCollapsed(bool collapsed)=>ChatCollapsed=collapsed; private bool socialCaptureFrame,socialHeaderPassFrame,ChatEditing,ChatExpanded,ChatCollapsed,keyboardUiMode;
 private string partyLayoutKey="";private string PartyLayoutKey()=>social.Members.Count+"#"+social.Invites.Count;
 private Entity partyClose=new(70016),partyChat=new(70017);
 private bool SocialKeyboardCaptured=>ChatUiLogic.KeyboardCaptured(socialHeaderPassFrame,socialCaptureFrame,chatInput.IsValid&&Ui.IsEditing(chatInput));
 private bool SocialModalOpen=>RecipeOpen||SkillsOpen||JournalOpen||DialogueOpen||SessionOpen||MapExpanded||AppearanceOpen||SuppliesOpen||GearOpen||CompactHud&&BackpackOpen;
 private Entity chatInput=new(70001),chatExpand=new(70002),partyToggle=new(70003),partyLeave=new(70004),partyAccept=new(70005),partyDecline=new(70006),partyNext=new(70007);
 private Entity chatOlder=new(70012),chatNewer=new(70013),chatLatest=new(70014),chatCollapse=new(70015);
 private int chatPinnedRows;private ChatVisualRow? chatReadingAnchor;
 private bool ChatReaderActive=>chatScroll>0||chatReadingAnchor.HasValue;
 private int ChatReaderRows=>ChatReaderActive&&chatPinnedRows>0?chatPinnedRows:chatLayout.Lines;
 private readonly Entity[] chatChannels={new(70008),new(70009),new(70010),new(70011)};
 private ChatLayout chatLayout;private int chatUnread,chatScroll,chatFilter,partyInviteIndex,ServerTick;
 private string ChatChannel="nearby";private Vector4 partyRect;
 private readonly List<string> socialVisualLines=new();private readonly List<(string Type,string Extra)> socialCommands=new();
 private readonly List<ChatVisualRow> socialVisualRows=new();
 private void LayoutSocialHud(){chatLayout=ChatUiLogic.Layout(HudWidth,HudHeight,false);socialDock=ChatUiLogic.Dock(HudLayout.Calculate(HudWidth,HudHeight),chatLayout,SocialModalOpen,MapExpanded||AppearanceOpen);partyLayoutKey=PartyLayoutKey();}
 private bool SocialContainsPointer()=>false;
 private void ReleaseSocialFocus(){Ui.ClearFocus();keyboardUiMode=false;}
 private void SendSocial(string type,string extra="")=>socialCommands.Add((type,extra));
 private void ClearAllMuted()=>social.ClearMuted();
 /* ACTUAL_SOCIAL_INPUT */
 /* ACTUAL_CLOSE_ALL_PANELS */
 /* ACTUAL_RESUME_CHAT */
 /* ACTUAL_SCROLL_CHAT */
 public void CheckIntegratedContextSocial()
 {
  static void Check(bool value,string message){if(!value)throw new Exception(message);}
  socialReady=true;canvas=Ui.CreateCanvas();Connected=itemHudReady=recordContextCommands=true;connection=new();BuildItemHud();HudWidth=574;HudHeight=323;
  Input.Left=Input.Right=Input.Held=Input.Released=Input.Escape=Input.K=Input.J=false;Ui.Editing=false;Input.PressedKeys.Clear();Input.ScrollDelta=default;
  foreach(bool gear in new[]{false,true})
  {
   BackpackOpen=!gear;GearOpen=gear;LayoutSocialHud();OpenContext("Equipment actions",new(){new("Examine","cancel",Hint:"Inspect"),new("Walk here","move",Ground:new(7,9),Hint:"Walk deliberately"),new("Cancel","cancel")});int before=connection.Sent.Count;
   foreach(Key key in new[]{Key.Home,Key.Down,Key.Enter})
   {
    Input.PressedKeys.Add(key);bool consumed=HandleSocialInput();if(!consumed&&!SocialKeyboardCaptured)HandleItemInput();Input.PressedKeys.Clear();
   }
   Check(connection.Sent.Count==before+1&&!ContextOpen&&!Ui.Editing&&socialCommands.Count==0,"compact Bag/Gear context Enter reaches exactly selected world action, not chat");
   using var packet=System.Text.Json.JsonDocument.Parse(connection.Sent[^1]);Check(packet.RootElement.GetProperty("type").GetString()=="move","context selected Move has no unrelated action");
  }
  // Normal modal chat input remains visible and deliberately clickable.
  HudWidth=1280;HudHeight=720;GearOpen=true;BackpackOpen=false;LayoutSocialHud();OpenContext("Equipment",new(){new("Cancel","cancel")});
  Input.MousePosition=new(socialDock.Input.X+5,socialDock.Input.Y+5);Input.Left=true;Check(HandleSocialInput()&&Ui.Editing&&!ContextOpen&&!GearOpen,"explicit visible chat-input click still closes modal/context and starts chat");Input.Left=false;
  GearOpen=true;LayoutSocialHud();OpenContext("Equipment",new(){new("Cancel","cancel")});Ui.BeginEdit(chatInput);Ui.TextValues[chatInput.Id]="Hello travellers";Ui.Submitted=chatInput.Id;Input.PressedKeys.Add(Key.Enter);
  int commands=connection.Sent.Count;Check(HandleSocialInput()&&socialCommands.Count==1&&socialCommands[0].Type=="chat"&&connection.Sent.Count==commands,"active chat submission remains owned by actual social handler");
  Ui.Submitted=null;Input.PressedKeys.Clear();Ui.ClearFocus();CloseContext();recordContextCommands=false;
  Console.WriteLine("Actual integrated compact Bag/Gear social-to-context keys, explicit chat click and active chat submit passed.");
 }
}
namespace AetherCore
{
 public static partial class Ui
 {
  public static uint? Submitted;
  public static bool HasFocus=>Editing;
  public static bool WasSubmitted(Entity entity)=>Submitted==entity.Id;
  public static bool WasCancelled(Entity entity)=>false;
  public static void BeginEdit(Entity entity)=>Editing=true;
  public static void SetTextBoxText(Entity entity,string text)=>TextValues[entity.Id]=text;
  public static string GetTextBoxText(Entity entity)=>TextValues.GetValueOrDefault(entity.Id,"");
  public static void SetPlaceholder(Entity entity,string text){}
  public static bool Contains(Entity entity,Vector2 pointer)=>false;
 }
}
