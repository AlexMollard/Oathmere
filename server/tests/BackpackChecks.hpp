#pragma once

namespace
{
	const auto kBackpackPath = std::filesystem::temp_directory_path() / "oathmere-backpack-tests";
	Json BackpackSave(World& world)
	{
		world.Save(kBackpackPath); std::ifstream stream(kBackpackPath / "world.json"); return Json::parse(stream);
	}
	World BackpackLoad(const Json& saved)
	{
		{ std::ofstream stream(kBackpackPath / "world.json"); stream << saved.dump(); }
		World world(SkillDefinition(), [id = 0]() mutable { return "backpack-new-token-" + std::to_string(++id); });
		world.Load(kBackpackPath); Hello(world,1,saved["profiles"][0]["token"]); return world;
	}
	Json EmptyBag() { auto slots=Json::array(); for (int i=0;i<28;++i) { slots.push_back(""); } return slots; }
	void BackpackTransactions(Json fixture)
	{
		auto& profile=fixture["profiles"][0];
		profile["inventory"]={{"bronze_axe",1},{"bronze_pickaxe",1},{"log",3},{"coin",12}};profile["nextAction"]=0;profile["hp"]=50;
		profile["bagSlots"]=EmptyBag();auto& slots=profile["bagSlots"];
		slots[0]="bronze_axe";slots[1]="bronze_pickaxe";slots[4]="log";slots[8]="log";slots[12]="log";slots[20]="coin";
		auto world=BackpackLoad(fixture);int seq=0;
		auto send=[&](Json packet){packet["seq"]=++seq;return Command(world,packet);};
		Check(send({{"type","reorder"},{"from",0},{"to",27}}),"prepare receipt hole");
		Check(send({{"type","gather"},{"target",1}}),"start gather around rearranged bag");Advance(world,1);
		Check(world.Snapshot(1)["bagSlots"][0]=="", "initial gather windup does not fill a backpack hole early");Advance(world,20);
		Check(world.Snapshot(1)["bagSlots"][0]=="log" && world.Snapshot(1)["bagSlots"][4]=="log" && world.Snapshot(1)["bagSlots"][27]=="bronze_axe","gather fills first hole without sorting existing copies");
		const auto xp=Self(world)["xp"], skill=world.Snapshot(1)["skills"];
		Check(send({{"type","reorder"},{"from",1},{"to",26}}) && Self(world)["action"]=="gather","reorder preserves ongoing gathering");
		Check(Self(world)["xp"]==xp && world.Snapshot(1)["skills"]==skill,"reorder grants no aggregate or skill XP");Advance(world,20);
		Check(Items(world,"log")==5 && world.Snapshot(1)["bagSlots"][1]=="log","gather continues on its original cooldown");
		Check(send({{"type","stop"}}),"stop gather for hinted log use");
		Check(send({{"type","use"},{"item","log"},{"target",101},{"slot",12}}),"hinted quest log use");Advance(world,25);
		Check(Items(world,"log")==0 && Items(world,"coin")==17 && world.Snapshot(1)["bagSlots"][20]=="coin","quest consumption reconciles every log and preserves coin position");
		// A delayed recipe must retain its original completion time across reorder.
		profile["inventory"]={{"copper_bar",2},{"coin",5},{"bronze_axe",1}};profile["bagSlots"]=EmptyBag();
		slots[4]="copper_bar";slots[12]="copper_bar";slots[20]="coin";slots[27]="bronze_axe";profile["skillXp"]["smithing"]=50;
		world=BackpackLoad(fixture);seq=0;
		Check(send({{"type","work"},{"target",602},{"recipe","tempered_sword"}}),"start specialty work with placement");Advance(world,20);
		Check(send({{"type","reorder"},{"from",4},{"to",0}}) && Self(world)["action"]=="work","reorder preserves work action");Advance(world,21);
		Check(Items(world,"tempered_sword")==1 && world.Snapshot(1)["bagSlots"][0]=="tempered_sword" && world.Snapshot(1)["bagSlots"][12]=="" && world.Snapshot(1)["bagSlots"][20]=="","recipe removes inputs then fills a hole with output at original deadline");
		// Queue one bread during combat, move it onto another occupied slot, and
		// prove only the moved bread is consumed while the swapped item survives.
		profile["inventory"]={{"bread",2},{"log",1}};profile["bagSlots"]=EmptyBag();
		slots[3]="bread";slots[18]="bread";slots[10]="log";
		profile["adventureStage"]=2;profile["questComplete"]=true;profile["equipment"]={{"weapon","copper_sword"}};
		world=BackpackLoad(fixture);seq=0;
		Check(send({{"type","attack"},{"target",202}}),"combat before queued food");Advance(world,1);
		Check(send({{"type","eat"},{"item","bread"},{"slot",18}}),"queue hinted food");
		Check(send({{"type","reorder"},{"from",18},{"to",10}}),"reorder queued food across another item");Advance(world,32);
		Check(Items(world,"bread")==1 && world.Snapshot(1)["bagSlots"][3]=="bread" && world.Snapshot(1)["bagSlots"][10]=="" && world.Snapshot(1)["bagSlots"][18]=="log","queued food tracks reorder and never consumes swapped non-food");
		Check(Self(world)["action"]=="attack","queued food and reorder retain combat");
		// Duplicate equipment source hints select that physical copy, and gates
		// must reject even when the new hint correctly addresses a locked item.
		profile["inventory"]={{"bronze_sword",2},{"tempered_sword",1}};profile["bagSlots"]=EmptyBag();slots[2]="bronze_sword";slots[19]="bronze_sword";slots[24]="tempered_sword";
		profile["equipment"]=Json::object();world=BackpackLoad(fixture);seq=0;
		Check(send({{"type","equip"},{"item","bronze_sword"},{"slot",19}}) && world.Snapshot(1)["bagSlots"][2]=="bronze_sword" && world.Snapshot(1)["bagSlots"][19]=="","equip removes addressed duplicate rather than first copy");
		const auto stable=BackpackSave(world);
		auto denied=world.Handle(1,Json{{"v",1},{"type","equip"},{"seq",++seq},{"item","tempered_sword"},{"slot",24}}.dump());
		Check(!denied.accepted && !denied.violation && BackpackSave(world)==stable,"valid hint cannot bypass level gate or mutate state");
		denied=world.Handle(1,Json{{"v",1},{"type","drop"},{"seq",++seq},{"item","bronze_sword"},{"count",1},{"slot",24}}.dump());
		Check(!denied.accepted && !denied.violation && BackpackSave(world)==stable,"raced mismatched hint is ordinary atomic rejection");
		for(const auto& bad:{Json(-1),Json(28),Json(true),Json(1.5),Json("2")})
		{
			for(const auto* type:{"equip","eat","drop","use"})
			{
				Json command{{"type",type},{"item",std::string(type)=="eat" ? "bread" : "bronze_sword"},{"slot",bad}};
				if(std::string(type)=="drop") {command["count"]=1;}if(std::string(type)=="use") {command["target"]=101;}
				Check(!send(command),"all hinted item commands reject malformed slot indices");
			}
		}
		Check(BackpackSave(world)==stable,"invalid hints change no economic state or placement");
		// Pending rewards are claimed into the newly freed hole before snapshots.
		profile["inventory"]={{"log",28}};profile["bagSlots"]=EmptyBag();for(int i=0;i<28;++i){slots[i]="log";}profile["pendingCoins"]=7;
		world=BackpackLoad(fixture);seq=0;Check(send({{"type","drop"},{"item","log"},{"count",1},{"slot",17}}),"free a pending reward slot");Advance(world,1);
		Check(world.Snapshot(1)["bagSlots"][17]=="coin" && Items(world,"coin")==7 && Self(world)["pendingCoins"]==0,"pending coin receipt fills the addressed hole");
		// Saves normalize every offline profile too, without requiring a tick.
		world.Disconnect(1);auto offline=BackpackSave(world);auto restored=BackpackLoad(offline);
		Check(restored.Snapshot(1)["bagSlots"]==offline["profiles"][0]["bagSlots"],"offline save/restart preserves normalized slots");
	}
	void BackpackChecks()
	{
		World initial(SkillDefinition(),[] {return "backpack-initial-token";}); Hello(initial);
		Check(initial.Snapshot(1).contains("bagSlots") && initial.Snapshot(1)["bagSlots"].is_array() && initial.Snapshot(1)["bagSlots"].size()==28,"new snapshots contain twenty-eight authoritative slots");
		auto save=BackpackSave(initial); auto& profile=save["profiles"][0];
		profile["inventory"]={{"bronze_axe",1},{"bronze_pickaxe",1},{"bronze_sword",1},{"bread",2},{"coin",12},{"log",5},{"tempered_sword",1}};
		profile["hp"]=50; profile["nextAction"]=0; profile.erase("bagSlots");
		auto world=BackpackLoad(save); auto migrated=BackpackSave(world);
		Check(migrated["profiles"][0]["inventory"]==profile["inventory"],"slot migration preserves aggregate inventory");
		auto slots=world.Snapshot(1)["bagSlots"];
		int axe=-1,bread=-1,coin=-1,log=-1,sword=-1,pick=-1;
		for(int i=0;i<28;++i) {const auto item=slots[i];if(item=="bronze_axe") axe=i;if(item=="bread") bread=i;if(item=="coin") coin=i;if(item=="log") log=i;if(item=="bronze_sword") sword=i;if(item=="bronze_pickaxe") pick=i;}
		Check(axe>=0 && bread>=0 && coin>=0 && log>=0 && sword>=0 && pick>=0,"migration represents all known physical items");
		int seq=0; auto send=[&](Json packet) {packet["seq"]=++seq;return Command(world,packet);};
		const auto before=Self(world); const auto skills=world.Snapshot(1)["skills"];
		Check(send({{"type","reorder"},{"from",axe},{"to",27}}),"move into empty slot");
		Check(world.Snapshot(1)["bagSlots"][axe]=="" && world.Snapshot(1)["bagSlots"][27]=="bronze_axe","empty move leaves source hole");
		Check(send({{"type","reorder"},{"from",27},{"to",pick}}),"occupied destination swaps");
		Check(world.Snapshot(1)["bagSlots"][27]=="bronze_pickaxe" && world.Snapshot(1)["bagSlots"][pick]=="bronze_axe","occupied swap preserves both items");
		Check(Self(world)==before && world.Snapshot(1)["skills"]==skills,"reorder changes no economic or action state");
		Check(!Command(world,{{"type","reorder"},{"seq",seq},{"from",pick},{"to",27}}),"stale reorder rejected");
		for(const auto& bad : {Json(-1),Json(28),Json(true),Json(1.5),Json("0"),Json(18446744073709551615ull)}) {Check(!send({{"type","reorder"},{"from",bad},{"to",27}}),"malformed source rejected");Check(!send({{"type","reorder"},{"from",pick},{"to",bad}}),"malformed target rejected");}
		Check(!send({{"type","reorder"},{"from",pick},{"to",pick}}),"identical endpoints rejected");
		Check(!send({{"type","reorder"},{"from",axe},{"to",27}}),"empty source rejected");
		Check(!send({{"type","reorder"},{"from",pick},{"to",27},{"extra",1}}),"extra reorder field rejected");
		Check(send({{"type","equip"},{"item","bronze_sword"},{"slot",sword}}),"hinted equip succeeds");
		Check(world.Snapshot(1)["bagSlots"][sword]=="","equipping leaves a hole");
		Check(send({{"type","equip"},{"item","bronze_axe"},{"slot",pick}}),"hinted equip swaps weapon");
		Check(world.Snapshot(1)["bagSlots"][pick]=="bronze_sword","equipped previous weapon returns to source slot");
		Check(!send({{"type","unequip"},{"slot",pick}}),"unequip rejects occupied destination");
		Check(send({{"type","unequip"},{"slot",axe}}) && world.Snapshot(1)["bagSlots"][axe]=="bronze_axe","hinted unequip places weapon in empty destination");
		Check(!send({{"type","equip"},{"item","tempered_sword"},{"slot",pick}}),"mismatched hint cannot bypass equip gate");
		Check(send({{"type","drop"},{"item","log"},{"count",1},{"slot",log}}),"hinted duplicate drop succeeds");
		Check(world.Snapshot(1)["bagSlots"][log]=="" && Items(world,"log")==4,"drop removes indicated duplicate");
		Check(send({{"type","drop"},{"item","coin"},{"count",1},{"slot",coin}}) && world.Snapshot(1)["bagSlots"][coin]=="coin","partial coin drop preserves position");
		Check(send({{"type","drop"},{"item","coin"},{"count",11},{"slot",coin}}) && world.Snapshot(1)["bagSlots"][coin]=="","whole coin drop clears position");
		Check(send({{"type","eat"},{"item","bread"},{"slot",bread}}),"hinted bread consumption");
		Check(world.Snapshot(1)["bagSlots"][bread]=="" && Items(world,"bread")==1,"food removes indicated duplicate");
		auto placed=BackpackSave(world); world=BackpackLoad(placed); seq=0;
		Check(world.Snapshot(1)["bagSlots"]==placed["profiles"][0]["bagSlots"],"holes and placement survive restart");
		Hello(world,2);
		for(const auto& actor:world.Snapshot(2)["players"]) {Check(!actor.contains("bagSlots"),"bag slots private top-level only");}
		// Save layouts must be exact representations, and corrupt loads are atomic.
		std::vector<Json> invalid;
		for(const auto& value:{Json::object(),Json::array(),Json(1),Json("x")}) {auto corrupt=placed;corrupt["profiles"][0]["bagSlots"]=value;invalid.push_back(corrupt);}
		auto corrupt=placed;corrupt["profiles"][0]["bagSlots"].push_back("");invalid.push_back(corrupt);
		for(const auto& value:{Json("unknown"),Json(1),Json(true),Json(nullptr)}) {corrupt=placed;corrupt["profiles"][0]["bagSlots"][0]=value;invalid.push_back(corrupt);}
		corrupt=placed;corrupt["profiles"][0]["bagSlots"]=EmptyBag();invalid.push_back(corrupt);
		corrupt=placed;corrupt["profiles"][0]["bagSlots"][0]="coin";invalid.push_back(corrupt);
		world.Disconnect(1);world.Disconnect(2);
		for(const auto& rejected:invalid)
		{
			const auto stable=BackpackSave(world);{std::ofstream stream(kBackpackPath/"world.json");stream<<rejected.dump();}
			bool failed=false;try{world.Load(kBackpackPath);}catch(...){failed=true;}
			Check(failed && BackpackSave(world)==stable,"malformed placement rejects entire load atomically");
		}
		auto overflow=save;overflow["profiles"][0]["inventory"]={{"log",std::numeric_limits<int>::max()-100},{"coin",100}};
		world=BackpackLoad(overflow);Check(world.Snapshot(1)["bagSlots"].size()==28 && Items(world,"log")==std::numeric_limits<int>::max()-100,"bounded migration retains legacy overflow inventory");
		placed=BackpackSave(world);world=BackpackLoad(placed);Check(Items(world,"coin")==100 && world.Snapshot(1)["bagSlots"]==placed["profiles"][0]["bagSlots"],"overfull represented subset survives restart");
		BackpackTransactions(save);
		std::filesystem::remove_all(kBackpackPath);
	}
}
