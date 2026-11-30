"""Exercise the actual Vulkan chat reader with public state and ordinary input."""
import time


def require_owned_reader(current,player=None):
    assert current['Connected'] and current['SocialOnlineCount']==1 and current['SocialNearbyCount']==0,'Refuse sample chat when another profile is online'
    assert isinstance(current['PlayerId'],int) and current['PlayerId']>0,'Positive owned profile identity required'
    assert player is None or current['PlayerId']==player,'Owned reader profile changed'
    return current['PlayerId']


def qualify(api):
    state,wait,pixel,key,call=(api[name] for name in ('state','wait','pixel','key','call'))
    resize=api['resize_game'];result={'status':'failed','scope':'Single owned native reader and authoritative self-echo; two-player delivery is qualified separately in the browser route','captures':[],'resizes':[]}
    api['report']['chatReader']=result
    player=require_owned_reader(state());baseline=state()
    preserved=('PlayerId','PlayerX','PlayerZ','Health','Experience','Logs','Ore','Coins','BackpackItems','EquippedWeapon')
    nonce='NativeQA'+str(int(time.time()))
    def guard():return require_owned_reader(state(),player)
    def click(name):
        current=state();pixel([current[name+'X'],current[name+'Y']]);time.sleep(.2)
        assert state()['CommandSequence']==current['CommandSequence'],('Local reader control sent a command',name)
    def local_key(name):
        before=state();key(name,.1)
        assert state()['CommandSequence']==before['CommandSequence'],('Local UI key sent a command',name)
    def sized(width,height):
        before=state();result['resizes'].append(resize(width,height))
        assert state()['CommandSequence']==before['CommandSequence'],'Resize sent a gameplay/social command'
    def photo(label):
        guard();before=state();filename=(api['args'].report_dir/('native-chat-reader-'+label+'.png')).resolve()
        call('render.capture_texture',{'name':'PostProcess.FinalColor','path':str(filename)})
        result['captures'].append({'label':label,'path':str(filename),'state':before,'captureSource':'PostProcess.FinalColor','visualReview':'pending'})
    def send(text):
        guard();before=state();time.sleep(1.1)
        key('enter',.1);wait(lambda s:s['ChatEditing'])
        call('engine.send_input',{'text':text});time.sleep(.15);guard();key('enter',.1)
        arrived=wait(lambda s:s['ChatMessageCount']==before['ChatMessageCount']+1 and not s['ChatEditing'])
        assert arrived['CommandSequence']==before['CommandSequence']+1,'Deliberate submission sends exactly one command'
        if before['ChatHistoryOffset']==0:assert text in arrived['ChatPreview'],'Submitted text appears in the authoritative self-echo'
        result.setdefault('sent',[]).append({'text':text,'sequence':arrived['CommandSequence'],'messageCount':arrived['ChatMessageCount']})
        return arrived
    try:
        sized(1280,720);local_key('escape');local_key('escape')
        current=state();assert not current['ChatExpanded'] and current['ChatHistoryOffset']==0,'Fresh native reader starts at latest'
        assert sum('Welcome to Willowmere.' in line for line in current['ChatPreview'].splitlines())==1,'Joined chat has one authoritative welcome'
        for index in range(1,8):send(f'{nonce} {index} hello')
        current=state();assert current['ChatVisibleRows']>=7 and current['ChatDisplayedRows']>=7;photo('default-seven')
        for index in range(8,25):send(f'{nonce} {index} hello')
        click('ChatExpand');wait(lambda s:s['ChatExpanded'] and s['ChatVisibleRows']>=12);photo('expanded-twelve')
        click('ChatOlder');older=wait(lambda s:s['ChatHistoryOffset']>0)
        click('ChatOlder');first=wait(lambda s:not s['ChatCanOlder'])
        click('ChatOlder');assert state()['ChatPreview']==first['ChatPreview'],'Older stops at the retained history boundary'
        click('ChatNewer');reading=wait(lambda s:s['ChatHistoryOffset']<first['ChatHistoryOffset'] and s['ChatHistoryOffset']>0)
        anchored=reading['ChatPreview'];sent=send(f'{nonce} unread arrival')
        assert sent['ChatPreview']==anchored and sent['ChatUnreadCount']>0,'Authoritative arrival preserves exact native history text'
        photo('history-unread')
        unread=sent['ChatUnreadCount'];top=sent['ChatPreview'].splitlines()[0]
        click('SkillsToggle');wait(lambda s:s['SkillsOpen']);photo('skills-unread')
        local_key('escape');restored=wait(lambda s:not s['SkillsOpen'])
        assert restored['ChatUnreadCount']==unread and restored['ChatReading'] and restored['ChatPreview'].splitlines()[0]==top,'Modal close restores the unread reading position'
        sized(834,469);reflowed=state()
        assert reflowed['ChatUnreadCount']==unread and reflowed['ChatReading'] and reflowed['ChatPreview'].splitlines()[0]==top,'Actual compact resize retains the identified short message and unread'
        photo('resize-unread');sized(1280,720)
        click('ChatExpand');collapsed=wait(lambda s:not s['ChatExpanded'])
        assert collapsed['ChatHistoryOffset']>0 and collapsed['ChatUnreadCount']>0 and collapsed['ChatPreview'].splitlines()[0]==anchored.splitlines()[0],'Less remains a size action while unread'
        photo('collapsed-unread');click('ChatExpand');expanded=wait(lambda s:s['ChatExpanded'])
        assert expanded['ChatHistoryOffset']>0 and expanded['ChatUnreadCount']>0 and expanded['ChatPreview'].splitlines()[0]==anchored.splitlines()[0],'More preserves the reading anchor'
        click('ChatLatest');latest=wait(lambda s:s['ChatHistoryOffset']==0 and s['ChatUnreadCount']==0)
        assert latest['ChatExpanded'] and f'{nonce} unread arrival' in latest['ChatPreview'];photo('latest-expanded')
        click('ChatExpand');wait(lambda s:not s['ChatExpanded'])
        draft=f'{nonce} draft kept';before=state()['ChatMessageCount'];key('enter',.1);wait(lambda s:s['ChatEditing']);call('engine.send_input',{'text':draft})
        click('SkillsToggle');wait(lambda s:s['SkillsOpen']);photo('skills-draft')
        local_key('enter');wait(lambda s:s['ChatEditing'] and not s['SkillsOpen']);camera=state()
        for arrow in ('right','left'):
            local_key(arrow);after_key=state()
            assert after_key['ChatEditing'] and (after_key['CameraYaw'],after_key['CameraPitch'])==(camera['CameraYaw'],camera['CameraPitch']),'Chat owns each camera key separately'
        guard();key('enter',.1);echo=wait(lambda s:s['ChatMessageCount']==before+1 and draft in s['ChatPreview'])
        assert not echo['ChatEditing'] and echo['CommandSequence']==camera['CommandSequence']+1;photo('draft-restored')
        for width,height in ((834,469),(640,360)):
            sized(width,height);photo(str(width)+'-default')
            click('ChatExpand');wait(lambda s:s['ChatExpanded']);click('ChatOlder');reading=wait(lambda s:s['ChatHistoryOffset']>0)
            arrived=send(f'{nonce} compact {width} arrival')
            assert arrived['ChatPreview']==reading['ChatPreview'] and arrived['ChatUnreadCount']>0,'Compact reader retains anchored history'
            photo(str(width)+'-unread');click('ChatLatest');wait(lambda s:s['ChatHistoryOffset']==0 and s['ChatUnreadCount']==0)
            click('ChatExpand');wait(lambda s:not s['ChatExpanded'])
        sized(1280,720)
        for name,field in (('journal','JournalToggle'),('skills','SkillsToggle'),('gear','GearToggle')):
            local_key('escape');local_key('escape');click(field);wait(lambda s:s[name.capitalize()+'Open']);photo('tab-'+name)
        local_key('escape');local_key('escape');final=state();guard()
        for field in preserved:assert final[field]==baseline[field],('Reader changed gameplay state',field,baseline[field],final[field])
        result.update(status='passed',before=baseline,after=final,visualReview='pending');return result
    except Exception as error:
        result['error']=str(error);raise
