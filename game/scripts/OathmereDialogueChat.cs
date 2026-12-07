using System;
using System.Collections.Generic;
using System.Numerics;
using AetherCore;

public sealed partial class OathmereClient
{
	// RsDialogue: while a conversation is open the chat shows only its newest message's first row, coloured as the log, under the tracker
	private string dialogueChatKey="";
	partial void UpdateDialogueChatLine()
	{
		if(!dialogueChatText.IsValid)return;
		Vector4 line=dialogueLayout.ChatLine;int last=socialVisualRows.FindLastIndex(row=>row.Part==0);bool shown=DialogueOpen && line.Z>0 && last>=0;
		dialogueChatBack.SetActive(shown);dialogueChatBar.SetActive(shown);dialogueChatText.SetActive(shown);if(!shown)return;
		ChatVisualRow row=socialVisualRows[last];string key=row.Message+"|"+line.Z+"|"+Ui.GetFontSize(dialogueChatText)+"|"+row.Text;if(key==dialogueChatKey)return;dialogueChatKey=key;
		row=row with {Text=StoryPanelLayout.Heading(row.Text,MathF.Max(1,line.Z-20),text=>Ui.MeasureTextWidth(dialogueChatText,text))};
		Ui.SetText(dialogueChatText,row.Text);List<ChatRun> runs=ChatUiLogic.Runs(new[]{row},1,0);
		Ui.SetTextRunColors(dialogueChatText,runs.ConvertAll(run=>new TextColorRun(run.Start,run.Length,ChatToneColor(run.Tone))).ToArray());
		Ui.SetTextRunFonts(dialogueChatText,runs.FindAll(run=>run.Bold).ConvertAll(run=>new TextFontRun(run.Start,run.Length,HudTheme.BoldFont)).ToArray());
	}
}
