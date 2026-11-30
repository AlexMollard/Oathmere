using System;
using System.Collections.Generic;
using System.Numerics;
class Entity {public bool IsValid=true;public string Text="";public float Width;public int Color;}
static class Ui {
 public static void SetText(Entity e,string s)=>e.Text=s;
 public static void SetTextWrap(Entity e,bool v){}
 public static void SetTextColor(Entity e,int c)=>e.Color=c;
 public static void SetImageColor(Entity e,int c)=>e.Color=c;
 public static void SetFontSize(Entity e,int n){}
}
class HudLayout {
 public Vector4 Sidebar=new(0,0,200,500),HealthBar=new(0,0,100,5),Equipment=new(0,0,20,20),Vitals=new(0,0,200,80);
 public bool Compact=false;
 public static HudLayout Calculate(float w,float h)=>new();
 public static float HealthFill(int hp,int max)=>max>0?Math.Clamp((float)hp/max,0,1):0;
}
static class HudTheme {public const int Error=1,Text=2,Health=3;}
static class ChatUiLogic {public static string Clip(string s,int n)=>s;}
static class InventoryUiLogic {public static string EquipmentFeedback(string s,Func<string,string> f)=>s;}
class Notice {public string TextFor(string s)=>s;}
class Frame {public int Hp,MaxHp;public bool Alive=true;}
class Actor {public int Hp,MaxHp;public string Name="Player";public bool CombatObserved;public Frame CombatFrame=new();}
class Harness {
 Dictionary<int,Actor> actors=new();int PlayerId=1,Health=92,MaxHealth=100,SocialOnlineCount,SocialNearbyCount,InventorySlotsUsed,TotalLevel,CombatLevel,PendingCoins,Coins;
 float HudWidth=1280,HudHeight=720;bool Connected=true,AutoReconnectPending;
 string saveWarning="",LastMessage="",Feedback="",hoverName="";
 Entity playerNameText=new(),statusText=new(),healthText=new(),inventoryText=new(),questText=new(),hoverText=new(),vitalsPanel=new(),healthTrack=new(),healthFill=new(),weaponSocket=new(),coinsText=new();
 Notice commandNotice=new();
 static string ItemName(string s)=>s;
 static string CompactCount(int n)=>n.ToString();
 void UpdateSessionHud(){}
 static void Place(Entity e,Vector2 a,float x,float y,float w,float h)=>e.Width=w;
 /* HUD */
 /* HEADER */
 /* LABEL */
 /* HELPERS */
 static void Check(bool condition,string reason){if(!condition)throw new Exception(reason);}
 public static void Main(){
  var entry=new Harness{Health=0,MaxHealth=0};entry.UpdateHud();entry.LayoutPlayerHeader();
  Check(entry.healthText.Text=="Loading health..." && entry.healthFill.Width==0,"welcome entry shows invented 0/0 health");
  entry.MaxHealth=100;entry.UpdateHud();Check(entry.healthText.Text=="0 / 100 HP","valid zero HP hidden as loading");
  var h=new Harness();var actor=new Actor{Hp=92,MaxHp=100,CombatObserved=true,CombatFrame=new Frame{Hp=100,MaxHp=100}};h.actors[1]=actor;
  h.UpdateHud();h.LayoutPlayerHeader();
  Check(h.healthText.Text=="100 / 100 HP","HP text leads delayed impact");
  Check(h.healthFill.Width==100,"HP fill leads delayed impact");
  Check(h.PlayerLabelText(actor)=="Player","overhead label leads delayed impact");
  Check(h.Health==92 && actor.Hp==92,"rendering changed authoritative HP");
  actor.CombatFrame.Hp=92;h.UpdateHud();h.LayoutPlayerHeader();
  Check(h.healthText.Text=="92 / 100 HP" && h.healthFill.Width==92,"delayed impact was not displayed");
  Check(h.PlayerLabelText(actor)=="Player  92/100","overhead impact was not displayed");
  Check(EnemyHealthLabel(actor,true,"Slime")=="Slime  92/100","enemy label uses latest HP");
  actor.CombatFrame.Alive=false;Check(EnemyHealthLabel(actor,true,"Slime")=="","delayed dead enemy label remains");
  actor.CombatFrame.Alive=true;Check(EnemyHealthLabel(actor,false,"Slime")=="Slime  92/100","latest death hides delayed alive label");
  h.Health=20;actor.Hp=20;actor.CombatFrame.Hp=100;h.UpdateHud();h.LayoutPlayerHeader();
  Check(h.healthText.Text=="100 / 100 HP" && h.healthFill.Width==100,"danger bypassed presentation clock");
  Check(h.healthText.Color==HudTheme.Error && h.healthFill.Color==HudTheme.Error,"urgent authoritative danger changed");
  h.Health=100;actor.Hp=100;actor.CombatFrame.Hp=92;h.UpdateHud();h.LayoutPlayerHeader();
  Check(h.healthText.Text=="92 / 100 HP" && h.Health==100,"healing changed authority or bypassed presentation");
  actor.CombatObserved=false;actor.Hp=75;h.Health=75;h.UpdateHud();h.LayoutPlayerHeader();
  Check(h.healthText.Text=="75 / 100 HP" && h.healthFill.Width==75 && h.PlayerLabelText(actor)=="Player  75/100","noncombat fallback incorrect");
  Check(EnemyHealthLabel(actor,false,"Slime")=="" && EnemyHealthLabel(actor,true,"Slime")=="Slime  75/100","enemy fallback incorrect");
  h.actors.Clear();h.UpdateHud();Check(h.healthText.Text=="75 / 100 HP","missing actor fallback incorrect");
  Console.WriteLine("Actual health presentation dispatch passed");
 }
}
