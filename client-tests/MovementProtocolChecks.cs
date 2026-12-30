using System.Text.Json;

static class MovementProtocolChecks
{
	public static void Run()
	{
		const string state="{\"v\":1,\"type\":\"state\",\"tick\":1,\"you\":1,\"players\":[{\"id\":1,\"name\":\"a\",\"x\":0,\"z\":0,\"hp\":100,\"maxHp\":100,\"action\":\"idle\",\"xp\":0,\"inventory\":[]}],\"resources\":[],\"enemies\":[],\"message\":\"\",\"questComplete\":false}";
		const string movement="\"movement\":{\"runEnabled\":true,\"energy\":42,\"running\":true}";
		const string action="\"action\":{\"target\":1,\"name\":\"Chopping willow\",\"phase\":\"active\",\"progressTicks\":5,\"totalTicks\":20,\"remaining\":3}";
		static void Valid(string value) {using var doc=JsonDocument.Parse(value);VillageProtocol.Validate(doc.RootElement,1);}
		static void Reject(string value) {try {Valid(value);} catch(JsonException) {return;} throw new Exception("Accepted invalid movement/action: "+value);}
		string With(string value)=>state.Replace("\"tick\":1",value+",\"tick\":1");
		Valid(state);Valid(With(movement+","+action));
		foreach(string value in new[]{"-1","101","1.5","null","\"42\""}) Reject(With(movement.Replace("42",value)));
		Reject(With(movement.Replace("true","1")));Reject(With(movement.Replace("\"energy\":42,","")));
		Reject(With(movement.Replace("\"runEnabled\":true","\"runEnabled\":false")));
		Reject(With(action.Replace("\"active\"","\"unknown\"")));Reject(With(action.Replace("\"progressTicks\":5","\"progressTicks\":21")));
		Reject(With(action.Replace("\"totalTicks\":20","\"totalTicks\":0")));Reject(With(action.Replace("\"target\":1","\"target\":-1")));
		Reject(With(action.Replace("\"remaining\":3","\"remaining\":1001")));Reject(With(action.Replace(",\"remaining\":3","")));
		const string fires="\"fires\":[{\"id\":900001,\"tier\":1,\"x\":2.5,\"z\":-3,\"seconds\":40}]";
		Valid(With(fires));Valid(With("\"fires\":[]"));
		Reject(With(fires.Replace("900001","12")));Reject(With(fires.Replace("\"tier\":1","\"tier\":4")));Reject(With(fires.Replace("40","-1")));Reject(With(fires.Replace(",\"seconds\":40","")));
		Reject(state.Replace("\"xp\":0",movement+",\"xp\":0"));
		Console.WriteLine("Private bounded run energy and authoritative action progress protocol checks passed.");
	}
}
