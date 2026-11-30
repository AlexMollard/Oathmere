import unittest

from tools.station_recipe_native_ui import start_recipe
from tools.station_recipe_native_route import select_walk_here


class StationRecipeInputTests(unittest.TestCase):
    def test_walk_selection_uses_supported_keys_and_actual_action_index(self):
        for actions,index in [("Walk here | Examine | Cancel",0),("Talk-to | Follow | Walk here | Examine | Cancel",2)]:
            current={"ContextOpen":True,"ContextActions":actions,"ContextSelectedIndex":-1,"ContextKeyboard":False}
            keys=[]
            def key(name,duration):
                keys.append(name)
                self.assertIn(name,("home","down"))
                current.update(ContextKeyboard=True,ContextSelectedIndex=0 if name=="home" else current["ContextSelectedIndex"]+1)
            def wait(check):
                self.assertTrue(check(current));return dict(current)
            selected=select_walk_here({"state":lambda:dict(current),"key":key,"wait":wait})
            self.assertEqual(keys,["home"]+["down"]*index)
            self.assertEqual(selected["ContextSelectedIndex"],index)

    def test_selection_is_local_until_explicit_craft(self):
        current={"CommandSequence":3,"RecipeOpen":False,"RecipeStation":0,"SelectedRecipe":"","RecipeVisibleRows":3,"RecipeFirstRow":0,"RecipeRowX":20,"RecipeRowY":30,"RecipeRowStep":22,"RecipeCraftX":100,"RecipeCraftY":140}
        recipes=[{"id":"copper_sword","target":602,"command":"interact"},{"id":"tempered_sword","target":602,"command":"work"}]
        events=[]
        def click(point):
            self.assertEqual(point,(1,.7,2))
            current.update(RecipeOpen=True,RecipeStation=602)
            events.append("open")
        def pixel(point):
            if point==[20,52]:
                current.update(SelectedRecipe="tempered_sword",RecipeDetail=True)
                events.append("select")
            else:
                self.assertEqual(point,[100,140])
                current["CommandSequence"]+=1
                events.append("craft")
        def wait(check):
            self.assertTrue(check(current),current)
            return dict(current)
        api={"world":{"recipes":recipes,"stations":[{"id":602,"x":1,"z":2}]},"state":lambda:dict(current),"click":click,"pixel":pixel,"wait":wait}
        start_recipe(api,602,"tempered_sword")
        self.assertEqual(events,["open","select","craft"])

    def test_missed_open_is_a_failure_not_a_second_world_click(self):
        current={"CommandSequence":0,"RecipeOpen":False,"RecipeStation":0}
        def click(_):
            current["CommandSequence"]+=1
            current.update(RecipeOpen=True,RecipeStation=602)
        api={"world":{"recipes":[{"id":"copper_sword","target":602,"command":"interact"}],"stations":[{"id":602,"x":1,"z":2}]},"state":lambda:dict(current),"click":click,"wait":lambda _:dict(current)}
        with self.assertRaisesRegex(AssertionError,"Opening"):
            start_recipe(api,602,"copper_sword")


if __name__=="__main__":
    unittest.main()
