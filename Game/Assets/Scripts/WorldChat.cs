using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

public partial class Genoryn{
 sealed class Message{
  public int who;
  public bool host;
  public string author,line;
  public float time;
 }
 readonly List<Message> chat=new();
 bool writing,rosterReady;
 int activated;
 string draft="";
 GUIStyle typeStyle,messageStyle,nameStyle;
 Font conversation;
 void ForgetMessages(int id)=>chat.RemoveAll(m=>m.who==id);
 void ClearChat(){pendingLine=null;retryLine="";chatNotice="";CloseChat();agenda=System.Array.Empty<string>();agendaOpen=false;chat.Clear();rosterReady=false;}
 void ReadChat(Envelope e){
  if(self==0||string.IsNullOrWhiteSpace(e.detail)||e.detail.Length>140)return;
  if(guests.TryGetValue(e.id,out var sender)&&sender.muted)return;
  if(e.id==self&&pendingLine==e.detail){pendingLine=null;retryLine="";chatNotice="";}
  string from=e.keeper?"ZARAZI SOKANI":e.alias+"  #"+e.id;
  chat.Add(new Message{who=e.id,host=e.keeper,author=from,line=e.detail,time=Time.unscaledTime});
  if(chat.Count>32)chat.RemoveAt(0);
 }
 void OpenChat(){
  if(self==0||room==null||!room.connected){Tell("Connect to a room to chat");return;}
  activated=Time.frameCount;writing=true;draft=retryLine;retryLine="";PauseMic();Lock(false);walking=Vector3.zero;
 }
 void CloseChat(){
  if(!writing)return;
  writing=false;draft="";submitChat=false;releaseField=true;if(!menu&&Application.isFocused)Lock(true);
 }
 string pendingLine,retryLine="",chatNotice="";
 float sentAt,noticeUntil;
 bool submitChat,releaseField;
 int submitFrame;
 void RequestChat(){
  if(submitChat||!writing||!string.IsNullOrEmpty(Input.compositionString))return;
  submitChat=true;submitFrame=Time.frameCount;
 }
 void ChatRejected(string reason){
  if(pendingLine!=null){retryLine=pendingLine;pendingLine=null;}
  chatNotice=reason??"Message not confirmed";noticeUntil=Time.unscaledTime+5;
 }
 void ChatUpdate(){
  // Allow the focused field to process the final character before submitting.
  // Input and IMGUI can both see Return. Neither path depends on a Repaint.
  if(submitChat&&writing&&Time.frameCount!=submitFrame)SendChat();
  if(pendingLine!=null&&Time.unscaledTime-sentAt>4)ChatRejected("No confirmation. Press Y to retry.");
 }
 void SendChat(){
  if(!writing)return;
  submitChat=false;
  string text;
  try{text=draft.Trim().Normalize();}
  catch(System.ArgumentException){ChatRejected("Invalid text. Remove the last character.");return;}
  if(text.Length==0){CloseChat();return;}
  if(pendingLine!=null){chatNotice="Waiting for the previous message";noticeUntil=Time.unscaledTime+2;return;}
  foreach(char c in text){
   var cat=char.GetUnicodeCategory(c);
   if(char.IsControl(c)||cat==System.Globalization.UnicodeCategory.Format||cat==System.Globalization.UnicodeCategory.LineSeparator||cat==System.Globalization.UnicodeCategory.ParagraphSeparator){
    ChatRejected("Remove hidden formatting and try again.");return;
   }
  }
  if(room==null||self==0||!room.Send(new Envelope("chat"){detail=text})){
   ChatRejected("Not sent. Check the connection and press Enter.");return;
  }
  pendingLine=text;sentAt=Time.unscaledTime;chatNotice="";CloseChat();
 }
 bool ChatKeys(){
  if(!Application.isFocused||menu)return false;
  if(writing){
   if(Input.GetKeyDown(KeyCode.Escape))CloseChat();
   else if(Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter))RequestChat();
   return true;
  }
  if(!Input.GetKeyDown(KeyCode.Y))return false;
  OpenChat();return true;
 }
 void ChatEvent(Event ev){
    if(ev.type==EventType.KeyDown&&(ev.keyCode==KeyCode.Return||ev.keyCode==KeyCode.KeypadEnter||ev.character=='\r'||ev.character=='\n')){
     RequestChat();
     ev.Use();
    }
 }
 void ChatHUD(float w,float h){
  if(releaseField){GUI.FocusControl(null);releaseField=false;}
  if(menu||self==0)return;
  if(!writing&&pendingLine==null&&(chatNotice==""||Time.unscaledTime>=noticeUntil)&&(chat.Count==0||Time.unscaledTime-chat[chat.Count-1].time>10))return;
  if(typeStyle==null){
   conversation=Font.CreateDynamicFontFromOSFont(new string[]{"Segoe UI","Noto Sans Georgian","Sylfaen","Arial"},16);
   typeStyle=new GUIStyle(GUI.skin.textField){font=conversation,fontSize=16,richText=false,alignment=TextAnchor.MiddleLeft,padding=new RectOffset(4,4,0,0)};
   foreach(var s in new[]{typeStyle.normal,typeStyle.focused,typeStyle.hover,typeStyle.active}){
    s.background=null;s.textColor=Color.white;
   }
   nameStyle=new GUIStyle(GUI.skin.label){font=title,fontSize=14,richText=false,alignment=TextAnchor.MiddleLeft};
   messageStyle=new GUIStyle(GUI.skin.label){font=conversation,fontSize=16,wordWrap=true,richText=false,alignment=TextAnchor.MiddleLeft,clipping=TextClipping.Clip};
  }
  const float x=23;
  float width=Min(532,w*.36f),bottom=h-28;
  string notice=Time.unscaledTime<noticeUntil?chatNotice:"";
  if(notice==""&&pendingLine!=null)notice="Sending…";
  if(writing&&notice=="")notice="ENTER   Send     ESC   Cancel     "+draft.Length+" / 140";
  if(notice!=""){
   Plate(new Rect(x,bottom-26,width,26),dark);
   Label(notice,new(x+11,bottom-24,width-15,21),13,false,false,silver);
   bottom-=26;
  }
  if(writing){
   Plate(new(x,bottom-43,width,43),dark);Plate(new(x,bottom-2,width,2),keeper?green:silver);
   Label("ALL",new(x+11,bottom-35,38,25),13,true,false,green);
   if(DeckButton(new(x+width-73,bottom-38,66,32),"Send",true))RequestChat();
   if(Time.frameCount>activated){
    var ev=Event.current;
    ChatEvent(ev);
    GUI.SetNextControlName("world-line");
    string edited=GUI.TextField(new Rect(x+54,bottom-38,width-130,33),draft,140,typeStyle);
    if(edited!=draft){
     draft=edited.Replace("\n"," ").Replace("\r"," ").Replace("\t"," ");
     if(draft.Length>0&&char.IsHighSurrogate(draft[draft.Length-1]))draft=draft.Substring(0,draft.Length-1);
    }
    GUI.FocusControl("world-line");
   }
   bottom-=51;
  }
  if(Event.current.type!=EventType.Repaint)return;
  float floor=bottom-(writing?255:128);
  for(int i=chat.Count-1;i>=0;i--){
   var m=chat[i];float age=Time.unscaledTime-m.time;
   float a=writing?1:Clamp01(10-age);if(a==0)break;
   float who=Min(width*.43f,nameStyle.CalcSize(new GUIContent(m.author)).x+9);
   float lineWidth=width-28-who;
   float dy=Max(29,Ceil(messageStyle.CalcHeight(new GUIContent(m.line),lineWidth))+5);
   if(bottom-dy<floor&&i<chat.Count-1)break;
   bottom-=dy;
   Plate(new Rect(x,bottom,width,dy),new Color(.013f,.018f,.019f,.81f*a));
   if(m.host)Plate(new Rect(x,bottom,3,dy),new Color(green.r,green.g,green.b,a));
   GUI.color=new Color(1,1,1,a);
   nameStyle.normal.textColor=m.host?green:silver;
   GUI.Label(new Rect(x+12,bottom,who,29),m.author,nameStyle);
   messageStyle.normal.textColor=Color.white;
   GUI.Label(new Rect(x+12+who,bottom,lineWidth,dy),m.line,messageStyle);
   GUI.color=Color.white;bottom-=2;
  }
 }
}
