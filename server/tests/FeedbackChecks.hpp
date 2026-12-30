#pragma once

namespace
{
	void FeedbackChecks()
	{
		World initial(SkillDefinition(), [] { return "feedback-initial-token"; }); Hello(initial);
		Check(initial.Snapshot(1).contains("movement") && initial.Snapshot(1).contains("action"), "private movement and action feedback published");
		Check(initial.Snapshot(1)["movement"] == Json{{"runEnabled",false},{"energy",100},{"running",false}}, "fresh movement defaults");
		Check(initial.Snapshot(1)["action"]["phase"] == "idle", "fresh action idle");
		auto fixture=BackpackSave(initial);
		fixture["profiles"][0]["inventory"]={{"bronze_axe",1},{"bronze_pickaxe",1},{"ore",2},{"log",1}};fixture["profiles"][0].erase("bagSlots");
		auto world=BackpackLoad(fixture);
		int seq=0; auto send=[&](Json command){command["seq"]=++seq;return Command(world,command);};
		for (const auto& value : {Json(1),Json("true"),Json(nullptr)}) {Check(!send({{"type","run"},{"enabled",value}}),"run setting strictly boolean");}
		Check(!send({{"type","run"},{"enabled",true},{"energy",100}}),"run packet rejects extra authority fields");
		Check(send({{"type","run"},{"enabled",true}}),"run mode accepted");
		Check(!Command(world,{{"type","run"},{"seq",seq},{"enabled",false}}),"run sequence replay rejected");
		Advance(world,20);Check(world.Snapshot(1)["movement"]["energy"]==100 && !world.Snapshot(1)["movement"]["running"].get<bool>(),"idle run preference drains nothing");
		Check(send({{"type","move"},{"x",-8.5},{"z",.5}}),"run destination accepted");
		const double previous=Self(world)["x"];Advance(world,1);
		Check(std::abs(Self(world)["x"].get<double>()-previous+2.6/20*1.6)<.00001 && world.Snapshot(1)["movement"]["running"]==true,"actual running uses bounded authoritative speed");
		Advance(world,19);Check(world.Snapshot(1)["movement"]["energy"]==95,"running drains five energy per second");
		Check(send({{"type","run"},{"enabled",false}}) && Self(world)["action"]=="walking","toggling mode retains path");
		const double walking=Self(world)["x"];Advance(world,20);
		Check(std::abs(Self(world)["x"].get<double>()-walking+2.6)<.00001 && world.Snapshot(1)["movement"]["energy"]==98,"walking uses original speed and regenerates three energy per second");
		Check(send({{"type","stop"}}),"stop run test");Advance(world,20);Check(world.Snapshot(1)["movement"]["energy"]==100,"idle regeneration caps at one hundred");
		auto depleted=fixture;depleted["profiles"][0]["runEnabled"]=true;depleted["profiles"][0]["runEnergy"]=0;
		world=BackpackLoad(depleted);seq=0;Check(send({{"type","move"},{"x",-8.5},{"z",.5}}),"exhausted movement accepted");Advance(world,20);
		Check(std::abs(Self(world)["x"].get<double>()+2.1)<.00001 && world.Snapshot(1)["movement"]["energy"]==3 && !world.Snapshot(1)["movement"]["running"].get<bool>(),"exhausted runner walks and regenerates without flicker");
		Advance(world,15);Check(world.Snapshot(1)["movement"]["running"]==true,"run resumes after recovery threshold");
		auto almostEmpty=depleted;almostEmpty["profiles"][0]["runEnergy"]=5;
		auto exhausted=BackpackLoad(almostEmpty);
		Check(Command(exhausted,{{"type","move"},{"seq",1},{"x",-8.5},{"z",.5}}),"near-empty path accepted");Advance(exhausted,17);
		Check(exhausted.Snapshot(1)["movement"]["energy"]==0 && exhausted.Snapshot(1)["movement"]["running"]==false,"zero displayed energy always reports walking");
		auto persisted=BackpackSave(world);world.Disconnect(1);world=BackpackLoad(persisted);
		Check(world.Snapshot(1)["movement"]["runEnabled"]==true && world.Snapshot(1)["movement"]["energy"]==persisted["profiles"][0]["runEnergy"],"run preference and energy survive restart");
		auto legacy=fixture;legacy["profiles"][0].erase("runEnabled");legacy["profiles"][0].erase("runEnergy");world=BackpackLoad(legacy);
		Check(world.Snapshot(1)["movement"]["energy"]==100 && world.Snapshot(1)["movement"]["runEnabled"]==false,"legacy movement migrates additively");
		std::vector<Json> invalid;
		for(const auto* field:{"runEnabled","runEnergy"}) {auto bad=persisted;bad["profiles"][0].erase(field);invalid.push_back(bad);}
		for(const auto& value:{Json(-1),Json(101),Json(true),Json(1.5)}) {auto bad=persisted;bad["profiles"][0]["runEnergy"]=value;invalid.push_back(bad);}
		auto bad=persisted;bad["profiles"][0]["runEnabled"]=1;invalid.push_back(bad);
		world.Disconnect(1);
		for(const auto& rejected:invalid)
		{
			const auto before=BackpackSave(world);{std::ofstream stream(kBackpackPath/"world.json");stream<<rejected.dump();}
			bool failed=false;try{world.Load(kBackpackPath);}catch(...){failed=true;}
			Check(failed && BackpackSave(world)==before,"invalid movement save fails atomically");
		}
		world=BackpackLoad(fixture);seq=0;
		Check(send({{"type","gather"},{"target",1}}),"gather feedback starts");Advance(world,1);
		auto feedback=world.Snapshot(1)["action"];
		Check(feedback["phase"]=="active" && feedback["target"]==1 && feedback["totalTicks"]==20 && feedback["progressTicks"]==0 && feedback["name"]=="Willow tree","gather progress starts on existing yield cycle");
		Advance(world,10);Check(world.Snapshot(1)["action"]["progressTicks"]==10,"gather progress advances by authoritative ticks");
		Check(send({{"type","run"},{"enabled",true}}) && Self(world)["action"]=="gather","run toggle never cancels gathering");
		Check(send({{"type","interact"},{"target",601}}),"work feedback starts");Advance(world,10);
		feedback=world.Snapshot(1)["action"];Check(feedback["phase"]=="active" && feedback["totalTicks"]==40 && feedback["progressTicks"]==0,"work waits for shared cooldown before timing");
		Advance(world,10);Check(world.Snapshot(1)["action"]["progressTicks"]==10,"work progress follows actual completion timer");
		Check(send({{"type","stop"}}) && world.Snapshot(1)["action"]["phase"]=="idle","cancel clears action feedback");
		for (int xp : {50,2250})
		{
			auto skilled=fixture;skilled["profiles"][0]["skillXp"]["woodcutting"]=xp;
			world=BackpackLoad(skilled);seq=0;Check(send({{"type","gather"},{"target",1}}),"skilled gather metadata begins");Advance(world,1);
			Check(world.Snapshot(1)["action"]["totalTicks"]==GatherTicks(20,SkillLevel(xp)-1,0),"gather progress interval agrees with earned level");
		}
		auto specialty=fixture;specialty["profiles"][0]["inventory"]={{"copper_bar",2},{"coin",5}};specialty["profiles"][0]["skillXp"]["smithing"]=50;
		world=BackpackLoad(specialty);seq=0;Check(send({{"type","work"},{"target",602},{"recipe","tempered_sword"}}),"specialty progress begins");Advance(world,11);
		Check(world.Snapshot(1)["action"]["totalTicks"]==40 && world.Snapshot(1)["action"]["progressTicks"]==10 && world.Snapshot(1)["action"]["name"]=="Tempered sword","specialty feedback names actual recipe and completion timer");
		fixture["profiles"][0]["x"]=8.5;world=BackpackLoad(fixture);seq=0;
		Check(send({{"type","interact"},{"target",601}}),"queued approach starts");
		Check(world.Snapshot(1)["action"]["phase"]=="approaching" && world.Snapshot(1)["action"]["progressTicks"]==0,"queued approach is explicit without fake fill");
		Hello(world,2);for(const auto& player:world.Snapshot(2)["players"]){Check(!player.contains("movement") && !player.contains("runEnabled") && !player.contains("runEnergy") && player["action"].is_string(),"movement/action metadata remains recipient private");}
		std::filesystem::remove_all(kBackpackPath);
	}
}
