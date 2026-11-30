using System.Numerics;
using System.Text.Json;
using AetherCore;

public sealed partial class OathmereClient
{
	private bool recordContextCommands;
	public void CheckContextKeyboardDispatch()
	{
		static void Check(bool condition,string message){if(!condition)throw new Exception("Context keyboard: "+message);}
		Connected=itemHudReady=recordContextCommands=true;connection=new();canvas=Ui.CreateCanvas();BuildItemHud();
		Input.Left=Input.Right=Input.Held=Input.Released=Input.Escape=Input.K=Input.J=false;Input.ScrollDelta=Vector2.Zero;Input.PressedKeys.Clear();Ui.Editing=false;
		void Press(Key key){Input.PressedKeys.Add(key);HandleItemInput();Input.PressedKeys.Clear();}
		foreach(Vector2 size in new[]{new Vector2(1280,720),new Vector2(574,323),new Vector2(416,234)})
		{
			HudWidth=size.X;HudHeight=size.Y;Input.MousePosition=new(100,100);
			var actions=new List<MenuAction>();for(int i=0;i<22;i++)actions.Add(new("Attack "+i,"attack",Target:201,Hint:"Dangerous action "+i));
			actions.Add(new("Walk here","move",Ground:new(13,7),Hint:"Walk to this patch of ground"));actions.Add(new("Examine","world-examine","A village fixture."));actions.Add(new("Cancel","cancel"));
			OpenContext("Anvil edge",actions);int before=connection.Sent.Count;Vector4 original=contextRect;
			Press(Key.End);Check(ContextKeyboard&&ContextSelectedIndex==24&&ContextScroll+ContextVisibleRows==25,"End selects final action and scrolls it into view");
			Press(Key.Up);Press(Key.Up);Check(ContextSelectedIndex==22&&ContextPreview==actions[22].Hint,"Up reaches exact Walk action and its authored hint");
			Check(Ui.TextValues[contextHint.Id].Contains("Walk to this patch")&&contextHint.ActiveInHierarchy,"keyboard Hint is actually rendered");
			HandleItemInput();UpdateContextHover();Check(ContextSelectedIndex==22&&ContextKeyboard,"stationary pointer cannot steal keyboard selection");
			Check(contextHover.ActiveInHierarchy&&contextRect==original,"visible highlight and anchored panel survive keyboard scroll");
			Input.PressedKeys.Add(Key.Enter);HandleItemInput();HandleItemInput();Input.PressedKeys.Clear();
			Check(!ContextOpen&&connection.Sent.Count==before+1,"Enter closes before invoking one action, including repeated handler call");
			using(var sent=JsonDocument.Parse(connection.Sent[^1]))Check(sent.RootElement.GetProperty("type").GetString()=="move"&&sent.RootElement.GetProperty("x").GetSingle()==13&&sent.RootElement.GetProperty("z").GetSingle()==7,"End Up Up Enter is exact ordinary Move without Attack/Interact");
			OpenContext("Anvil edge",actions);Press(Key.End);Input.MousePosition=new(contextRect.X+12,contextRect.Y+contextHeaderHeight+contextRowHeight/2);UpdateContextHover();
			Check(!ContextKeyboard&&ContextSelectedIndex==ContextScroll,"real mouse movement hands selection back to hovered row");
			Press(Key.Home);Check(ContextSelectedIndex==0&&ContextScroll==0,"Home scrolls back to first action");Press(Key.Down);Check(ContextSelectedIndex==1,"Down selects next action");
			before=connection.Sent.Count;Press(Key.Escape);Check(!ContextOpen&&connection.Sent.Count==before,"Escape never invokes a selection");
			OpenContext("Anvil edge",actions);Ui.Editing=true;Press(Key.End);Check(!ContextKeyboard,"editing text does not navigate context menu");Ui.Editing=false;CloseContext();
			actions[22]=actions[22] with {Hint=string.Join(" ",Enumerable.Repeat("Long measured requirements for this action",30))};OpenContext("Anvil edge",actions);Press(Key.End);Press(Key.Up);Press(Key.Up);
			string preview=Ui.TextValues[contextHint.Id];Check(contextHintRows>0&&preview.Split('\n').Length<=contextHintRows&&preview.EndsWith("...",StringComparison.Ordinal),"long selected hint has explicit bounded ellipsis rather than overflowing");
			Check(Ui.FontSizes[contextHint.Id]==12&&Ui.LineHeights[contextHint.Id]==16&&contextRect.Y>=0&&contextRect.Y+contextRect.W<=HudHeight,"hint keeps readable metrics and reserves space within actual viewport");CloseContext();
		}
		HudWidth=1280;HudHeight=720;stations.Add(new(){Id=602,Name="Village anvil",Description="Forge swords at this anvil."});hoverTarget=602;groundAvailable=true;minBounds=new(-40,-40);maxBounds=new(40,40);int worldBefore=connection.Sent.Count;
		OpenWorldMenu();Press(Key.End);Press(Key.Up);Press(Key.Up);Press(Key.Enter);Check(connection.Sent.Count==worldBefore+1,"actual station world menu can deliberately select Walk here");
		using(var sent=JsonDocument.Parse(connection.Sent[^1]))Check(sent.RootElement.GetProperty("type").GetString()=="move","visible anvil menu keyboard navigation never accidentally forges");
		recordContextCommands=false;Input.PressedKeys.Clear();
		Console.WriteLine("Actual context keyboard selection, hint, scroll, mouse handoff, exact Walk dispatch and Escape passed.");
	}
}
