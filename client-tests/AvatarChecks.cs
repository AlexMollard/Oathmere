using System.Text.Json;

public static class AvatarChecks
{
	public static void Run()
	{
		static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
		static AvatarStyle Style(string json){using var d=JsonDocument.Parse(json);return AvatarRules.ReadStyle(d.RootElement);}
		static bool Reject(string json){try{Style(json);return false;}catch(JsonException){return true;}}
		var style=Style("{\"bodyType\":1,\"hair\":5,\"skin\":3,\"hairColor\":3,\"clothing\":1,\"beard\":true}");
		Check(style==new AvatarStyle(1,5,3,3,1,true),"Appearance preserves all six bounded fields");
		Check(Reject("{\"bodyType\":2,\"hair\":0,\"skin\":0,\"hairColor\":0,\"clothing\":0,\"beard\":false}"),"Unknown body rejected");
		Check(Reject("{\"bodyType\":0,\"hair\":6,\"skin\":0,\"hairColor\":0,\"clothing\":0,\"beard\":false}"),"Unknown hair rejected");
		Check(Reject("{\"bodyType\":0,\"hair\":0,\"skin\":0,\"hairColor\":0,\"clothing\":0,\"beard\":1}"),"Boolean appearance is not an integer");
		Check(Reject("{\"bodyType\":0,\"bodyType\":1,\"hair\":0,\"skin\":0,\"hairColor\":0,\"clothing\":0,\"beard\":false}"),"Duplicate appearance rejected");
		Check(Reject("{\"bodyType\":0}"),"Partial appearance rejected");
		Check(AvatarRules.EquipmentSlot("ranger_body")=="body"&&AvatarRules.EquipmentSlot("ranger_boots")=="feet"&&AvatarRules.EquipmentSlot("copper_sword")=="weapon","Actual equipment slot follows item catalog");
		var gear=new Dictionary<string,string>();
		var basePart=new AvatarPart("MalePeasantBody",0,"base","body");
		var armor=new AvatarPart("MaleRangerBody",0,"armor","body",Set:"leather");
		var male=new AvatarStyle(0,2,0,0,0,true);
		Check(AvatarRules.PartVisible(basePart,male,gear)&&!AvatarRules.PartVisible(armor,male,gear),"Empty slot shows clothing instead of fused armor");
		gear["body"]="ranger_body";
		Check(!AvatarRules.PartVisible(basePart,male,gear)&&AvatarRules.PartVisible(armor,male,gear),"Armor replaces matching base clothing only");
		Check(!AvatarRules.PartVisible(basePart,style,gear),"Other body type hidden");
		Check(AvatarRules.PartVisible(new("MaleHair2",0,"hair",Hair:2),male,gear),"Chosen hair visible");
		gear["head"]="ranger_hood";
		Check(!AvatarRules.PartVisible(new("MaleHair2",0,"hair",Hair:2),male,gear)&&!AvatarRules.PartVisible(new("MaleBeard",0,"beard"),male,gear),"Hood hides hair and beard clipping");
		Check(AvatarRules.PartVisible(new("Model",0,"head"),male,gear),"Hood retains actual face");
		const string packet="""
		{"v":1,"type":"state","tick":1,"you":1,"players":[{"id":1,"name":"Local","x":0,"z":0,"hp":100,"maxHp":100,"action":"idle","xp":0,"inventory":[],"equipment":[{"slot":"body","item":"ranger_body"}],"appearance":{"bodyType":0,"hair":2,"skin":1,"hairColor":0,"clothing":0,"beard":false}},{"id":2,"name":"Remote","x":1,"z":0,"hp":100,"maxHp":100,"action":"idle","equipment":[{"slot":"head","item":"ranger_hood"}],"appearance":{"bodyType":1,"hair":4,"skin":3,"hairColor":2,"clothing":1,"beard":false}}],"resources":[],"enemies":[],"message":"ok","questComplete":false}
		""";
		using(var document=JsonDocument.Parse(packet))Check(VillageProtocol.Validate(document.RootElement,1)=="state","Public cosmetics and armor are allowed without exposing remote inventory");
		static bool RejectPacket(string json){try{using var d=JsonDocument.Parse(json);VillageProtocol.Validate(d.RootElement,1);return false;}catch(JsonException){return true;}}
		Check(RejectPacket(packet.Replace("\"slot\":\"head\",\"item\":\"ranger_hood\"","\"slot\":\"weapon\",\"item\":\"ranger_hood\"")),"Remote slot/item mismatch rejected");
		Check(RejectPacket(packet.Replace("\"name\":\"Remote\"","\"name\":\"Remote\",\"inventory\":[]")),"Public appearance does not permit remote private inventory");
		Check(RejectPacket(packet.Replace("\"hair\":4","\"hair\":99")),"Remote appearance bounded too");
		Console.WriteLine("Modular avatar bounded appearance, slot ownership and clothing/armor visibility checks passed.");
	}
}
