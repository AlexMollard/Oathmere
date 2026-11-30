"""Use ordinary native recipe controls and observed public script properties."""


def select_recipe(api,target,recipe_id):
    recipes=[value for value in api['world']['recipes'] if value['target']==target]
    index=next(i for i,value in enumerate(recipes) if value['id']==recipe_id)
    assert index>=0,'Selected recipe must exist in the authored station catalog'
    before=api['state']()
    opened=before
    assert opened['RecipeOpen'] and opened['RecipeStation']==target,'Actual station recipe view must be open'
    rows=opened['RecipeVisibleRows'];assert rows>0,'Visible recipe list required'
    first=index//rows*rows
    for _ in range((len(recipes)+rows-1)//rows+1):
        if opened['RecipeFirstRow']==first:break
        direction='RecipeNext' if opened['RecipeFirstRow']<first else 'RecipePrevious'
        previous=opened['RecipeFirstRow']
        api['pixel']([opened[direction+'X'],opened[direction+'Y']])
        opened=api['wait'](lambda s:s['RecipeFirstRow']!=previous)
        assert opened['CommandSequence']==before['CommandSequence'],'Recipe paging sends no command'
    assert opened['RecipeFirstRow']==first,'Bounded paging must reveal the selected recipe'
    api['pixel']([opened['RecipeRowX'],opened['RecipeRowY']+(index-first)*opened['RecipeRowStep']])
    selected=api['wait'](lambda s:s['RecipeOpen'] and s['RecipeDetail'] and s['SelectedRecipe']==recipe_id)
    assert selected['CommandSequence']==before['CommandSequence'],'Selecting a recipe sends no gameplay command'
    return selected


def start_recipe(api,target,recipe_id):
    station=next(value for value in api['world']['stations'] if value['id']==target)
    before=api['state']()
    api['click']((station['x'],.7,station['z']))
    opened=api['wait'](lambda s:s['RecipeOpen'] and s['RecipeStation']==target)
    assert opened['CommandSequence']==before['CommandSequence'],'Opening a recipe view sends no gameplay command'
    selected=select_recipe(api,target,recipe_id)
    assert selected['RecipeCraftX']>0 and selected['RecipeCraftY']>0,'Visible explicit Craft control required'
    api['pixel']([selected['RecipeCraftX'],selected['RecipeCraftY']])
    sent=api['wait'](lambda s:s['CommandSequence']>before['CommandSequence'])
    assert sent['CommandSequence']==before['CommandSequence']+1,'One Craft activation sends exactly one command'
    return next(value for value in api['world']['recipes'] if value['target']==target and value['id']==recipe_id)
