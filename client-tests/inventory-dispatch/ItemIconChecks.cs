using System.Numerics;
using AetherCore;

public sealed partial class OathmereClient
{
	public void CheckItemIconText()
	{
		static void Check(bool value,string message){if(!value)throw new Exception(message);}
		itemCatalog.Clear();
		itemCatalog["copper_bar"]=new ItemInfo{Id="copper_bar",Name="Copper bar",Icon="project://assets/ui/items/copper_bar.png"};
		itemCatalog["log"]=new ItemInfo{Id="log",Name="Logs",Icon="project://assets/ui/items/log.png"};
		Entity label=ItemTextLabel(new Entity(Ui.NextId++));ApplyItemIcons();
		string bar=ItemIconText.Token("copper_bar");
		Check(Ui.InlineImages[label.Id].Length==2 && Ui.InlineImages[label.Id].Any(image=>image.Codepoint==bar[0] && image.Texture==itemCatalog["copper_bar"].Icon),"a reloaded catalog re-tables every HUD label with its icons");
		Check(ItemIcon("copper_bar")==bar && ItemIcon("unknown_item")=="unknown_item","structured copy names known items by icon and keeps the name otherwise");
		Check(ItemText("Smelt a Copper bar. Logs burn.")=="Smelt a "+bar+". Logs burn.","free text swaps whole names and keeps logs as a word");
		iconTipText=new(Ui.NextId++);Input.MousePosition=new(40,40);
		Check(ItemNameTip()=="","no icon under the pointer shows no name");
		Ui.InlineImageHits[label.Id]=bar[0];
		Check(ItemNameTip()=="Copper bar" && Ui.TextValues[iconTipText.Id]=="Copper bar","hovering an icon names its item in the tip");
		label.SetActive(false);Check(ItemNameTip()=="","a hidden label's icon names nothing");label.SetActive(true);
		Entity context=ItemTextLabel(new Entity(Ui.NextId++),true);Ui.InlineImageHits[context.Id]=ItemIconText.Token("log")[0];
		Check(ItemNameTip()=="Logs","the open context menu is hit first");
		CloseContext();Check(ItemNameTip()=="Copper bar","closing the menu forgets its labels");
		Ui.InlineImageHits.Clear();
		OpenContext("Village anvil",new List<MenuAction>{new("Forge","work",Hint:"First costs"),new("Forge tempered","work",Hint:"Locked costs"),new("Cancel","cancel")});
		Input.MousePosition=new(contextRect.X+12,contextRect.Y+contextHeaderHeight+contextRowHeight*1.5f);UpdateContextHover();
		Check(ContextPreview=="Locked costs","hovering a row previews its costs in the header");
		Input.MousePosition=new(contextRect.X+12,contextRect.Y+contextHeaderHeight/2);UpdateContextHover();
		Check(ContextSelectedIndex==1 && ContextPreview=="Locked costs","moving up into the header keeps the costs so their icons can be hovered");
		Input.MousePosition=new(contextRect.X-40,contextRect.Y-40);UpdateContextHover();
		Check(ContextSelectedIndex==-1 && ContextPreview=="","leaving the menu clears the preview");
		CloseContext();
	}
}
