using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using static UnityEngine.Mathf;
using System.Linq;
using Bone=UnityEngine.HumanBodyBones;

// One gait phase per passenger. Network packet cadence must never select a pose.
public sealed partial class Rider {
 public readonly Transform transform;
 readonly Animator actor;
 static readonly string[] motionNames={"Idle","Walk","Hello","ThankYou","Yes"};
 static readonly AnimationClip[] library=new AnimationClip[5];
 PlayableGraph graph;
 readonly AnimationMixerPlayable mixer;
 readonly AnimationClipPlayable[] clips=new AnimationClipPlayable[5];
 readonly Garment wardrobe;
 readonly Transform hips,chest,head;
 readonly Limb[] limbs=new Limb[2];
 readonly float stature,offset;
 float step,effort,chairWeight,speech,lastTime,idleTime,signTime,signWeight;
 int lastSign=-1,sign,seat;
 Vector3 prior,direction,pace,lean,jerk;
 public void Sight(bool blocked)=>wardrobe.Hidden(blocked);
 bool started;
 float hipRest;
 Quaternion pelvis;
 public float Sitting=>chairWeight;
 public Vector3 Wrist(int side)=>limbs[side].hand.position;
 public Vector3 Boot(int side)=>limbs[side].foot.position;
 sealed class Limb {
  public Transform arm,elbow,hand,thigh,knee,foot;
  public Quaternion sole,wrist;
  public float ankleY,ankleZ;
 }
 public Rider(bool owner,int variation=0){
  transform=Workshop.Node(owner?"Zarazi Sokani":"Visitor").transform;
  var child=Object.Instantiate(Resources.Load<GameObject>("Licensed/Survivor"),transform,false);
  child.transform.localScale*=.94f;
  actor=child.GetComponent<Animator>();actor.applyRootMotion=false;
  actor.cullingMode=AnimatorCullingMode.AlwaysAnimate;
  foreach(var r in child.GetComponentsInChildren<Renderer>(true))r.enabled=false;
  graph=PlayableGraph.Create("Rider");
  graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);mixer=AnimationMixerPlayable.Create(graph,5);
  var output=AnimationPlayableOutput.Create(graph,"Driver",actor);output.SetSourcePlayable(mixer);
  for(int i=0;i<5;i++){
   if(!library[i])library[i]=Resources.LoadAll<AnimationClip>("Licensed/"+motionNames[i]).First(a=>!a.name.StartsWith("__preview__"));
   clips[i]=AnimationClipPlayable.Create(graph,library[i]);clips[i].SetSpeed(0);
   clips[i].SetApplyFootIK(false);
   graph.Connect(clips[i],0,mixer,i);mixer.SetInputWeight(i,i==0?1:0);
  }
  graph.Play();clips[0].SetTime(.0111);graph.Evaluate(0);
  actor.transform.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
  Transform Get(Bone b)=>actor.GetBoneTransform(b);
  hips=Get(Bone.Hips);chest=Get(Bone.Chest);head=Get(Bone.Head);
  hipRest=hips.position.y;pelvis=hips.rotation;
  for(int i=0;i<2;i++){
   bool left=i==0;
   var l=limbs[i]=new Limb{
    arm=Get(left?Bone.LeftUpperArm:Bone.RightUpperArm),elbow=Get(left?Bone.LeftLowerArm:Bone.RightLowerArm),
    hand=Get(left?Bone.LeftHand:Bone.RightHand),thigh=Get(left?Bone.LeftUpperLeg:Bone.RightUpperLeg),
    knee=Get(left?Bone.LeftLowerLeg:Bone.RightLowerLeg),foot=Get(left?Bone.LeftFoot:Bone.RightFoot)
   };
   l.ankleY=l.foot.position.y;l.ankleZ=l.foot.position.z;l.sole=l.foot.rotation;
   var outward=Vector3.right*(left?-1:1);
   Aim(l.arm,l.elbow,Vector3.down+outward*.18f-Vector3.forward*.1f,1);
   Aim(l.elbow,l.hand,Vector3.down+Vector3.forward*.28f,1);
   l.wrist=l.hand.rotation;
  }
  wardrobe=new Garment(actor,transform,owner);
  stature=owner?1.08f:1;
  transform.localScale=new Vector3(owner?.91f:.865f,1,.926f)*stature;
  offset=Repeat(.618034f*variation,1)*2*PI;
  idleTime=offset*library[0].length/(2*PI);
 }
 public void Dispose(){if(graph.IsValid())graph.Destroy();}
 static void Aim(Transform joint,Transform child,Vector3 direction,float weight){
  var dest=Quaternion.FromToRotation(child.position-joint.position,direction)*joint.rotation;
  joint.rotation=weight>=1?dest:Quaternion.Slerp(joint.rotation,dest,weight);
 }
 public void Animate(float speed,int hall,int gesture,float voice=0,float lowering=-1,District coach=null,int leaving=0,float approach=1){
  float now=Time.time,dt=started?Clamp(now-lastTime,.001f,.12f):.016f;
  Vector3 delta=transform.position-prior;
  delta.y=0;
  if(!started||now-lastTime>.35f||delta.sqrMagnitude>1){delta=Vector3.zero;direction=transform.forward;}
  prior=transform.position;lastTime=now;
  bool seated=hall>0;
  if(seated)seat=hall;
  else if(leaving>0)seat=leaving;
  bool ride=District.IsRide(seat)&&(seated||chairWeight>0||lowering>0||leaving>0);
  bool lockedRide=ride&&coach!=null&&coach.InRun&&seated;
  if(lockedRide)lowering=1;
  if(!started)chairWeight=seated?1:0;
  chairWeight=lowering>=0?lowering:MoveTowards(chairWeight,seated?1:0,dt/(seated?.74f:.62f));
  float sit=SmoothStep(0,1,chairWeight);
  if(!seated&&chairWeight==0&&leaving==0){seat=0;ride=false;}
  float belt=ride&&coach!=null?coach.Locked:0;
  float pad=ride&&coach!=null?coach.CushionDrop(seat):0;
  Vector3 load=ride&&coach!=null?coach.Acceleration(seat):Vector3.zero;
  if(sit>.25f){delta=Vector3.zero;direction=transform.forward;pace=Vector3.zero;}
  Dampen(speed,dt,lowering<0&&!seated&&chairWeight<=0);
  float stride=lowering>=0&&sit<.06f?Clamp01(delta.magnitude/dt)*.55f:seated||sit>.01f?0:Clamp01(speed/1.12f);
  effort=Lerp(effort,stride,1-Exp(-dt*(stride>effort?9:13)));
  Utterance(voice,dt,ride?0:(1-effort)*(1-signWeight));
  if(delta.sqrMagnitude>.000001f&&stride>.01f)
   direction=Vector3.Slerp(direction,delta.normalized,1-Exp(-dt*14)).normalized;
  bool stairs=!ride&&Abs(transform.position.x)<1.85f&&Abs(transform.position.z)<4.8f;
  float stepLength=stairs?.44f:Genoryn.StepLength(speed);
  float brisk=stairs?0:SmoothStep(0,1,InverseLerp(Genoryn.WalkingSpeed,Genoryn.BriskSpeed,speed));
  if(stride>.01f)step=Repeat(step+Min(delta.magnitude,dt*(Genoryn.BriskSpeed+.06f))/(2*stepLength),1);
  if(gesture!=lastSign){
   lastSign=gesture;int token=gesture%4;
   if(started&&!ride&&token>0){sign=1+token;signTime=0;}
  }
  started=true;
  idleTime=Repeat(idleTime+dt,library[0].length);
  clips[0].SetTime(idleTime);
  clips[1].SetTime(step*library[1].length);
  signTime+=dt;
  if(sign>1){
   float duration=library[sign].length;
   clips[sign].SetTime(Min(duration,signTime));
   signWeight=SmoothStep(0,1,Min(signTime/.22f,(duration-signTime)/.28f))*(1-effort);
  }
  if(ride)signWeight=0;
  float walk=effort*(1-sit);
  float clipWalk=.32f*walk;
  mixer.SetInputWeight(0,(1-clipWalk)*(1-signWeight));
  mixer.SetInputWeight(1,clipWalk*(1-signWeight));
  for(int j=2;j<5;j++)mixer.SetInputWeight(j,j==sign?signWeight:0);
  graph.Evaluate(0);
  actor.transform.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
  var f=transform.forward;var right=transform.right;var up=transform.up;
  // Damped postural response to changes of velocity, independent of packet cadence.
  var velocity=Vector3.ClampMagnitude(delta/dt,2.95f)*(1-sit);
  var force=Vector3.ClampMagnitude((velocity-pace)/dt,8);
  pace=Vector3.Lerp(pace,velocity,1-Exp(-dt*17));
  lean=Vector3.SmoothDamp(lean,force*.31f,ref jerk,.142f,36,dt);
  float incline=Dot(lean,f),bank=Dot(lean,right);
  float glance=(1-walk)*(.57f*Sin(now*.83f+offset)+.43f*Sin(now*1.37f+3*offset));
  float t=step*2*PI,talk=now*3.78f+offset,breathe=Sin(now*1.73f+offset);
  float swing=Cos(t)*walk,shift=Sin(t)*walk;
  float lead=Dot(direction,f),strafe=Dot(direction,right);
  float sittingHeight=ride?District.PanHeight:seat==101?.994f:seat>101?.54f:.469f;
  float pause=(1-walk)*(1-sit);
  float relax=pause*(Sin(.78f*now+offset)*.68f+.32f*Sin(now*.43f-offset));
  float pressure=ride?sit:0;
  float brace=pressure*(3.1f*load.y-6.4f*load.z);
  float resistance=pressure*5.3f*load.x+Dot(impactAxis,right)*impact*59;
  float recoil=Dot(impactAxis,f)*impact*62;
  float look=phraseWeight*(phrase%2==0?1:-1);
  float arriving=SmoothStep(0,1,InverseLerp(.68f,1,chairWeight));
  float settle=.012f*Sin(arriving*PI)*sit;
  float hover=Sin(PI*sit);
  float rise=stairs?.08f:0;
  float height=Lerp(stature*(hipRest-.017f+walk*(-.026f-.023f*Cos(2*t)))+rise,sittingHeight+(ride?.117f:.095f)+(stature-1)*.15f,sit)-settle;
  hips.position=transform.position+up*height+right*(-.027f*shift+.017f*relax)+f*((.103f-.077f*(ride?1:0))*hover+.006f*speech*(1-pressure)-.041f*pressure)-impactAxis*(impact*.14f);
  hips.rotation=transform.rotation*Quaternion.Euler(0,swing*5*lead,-2.05f*shift)*pelvis;
  chest.rotation=Quaternion.AngleAxis((3.4f+1.93f*brisk)*walk*lead+18f*hover+sit*2.1f+.58f*breathe+incline+brace-pressure*7.9f-recoil+phraseWeight*2.7f*pulse,right)
      *Quaternion.AngleAxis(-bank+resistance+1.2f*relax,f)
      *Quaternion.AngleAxis(-8.1f*swing*lead+speech*2.1f*Sin(talk*.69f)+4.7f*look+1.9f*relax,up)*chest.rotation;
  head.rotation=Quaternion.AngleAxis(-2.2f*walk-.66f*incline-.31f*breathe+speech*(1.62f*Sin(talk*1.76f)+1.27f*Sin(talk*.92f))+pressure*(4.1f+load.y*3)-brace*.42f+recoil*.55f+phraseWeight*(4*pulse-1.44f)+1.3f*relax,right)
      *Quaternion.AngleAxis(2.9f*swing+glance*6.3f+speech*4*Cos(talk*.52f)-look*2.5f-7*pressure*load.x,up)*head.rotation;
  for(int i=0;i<2;i++){
   var l=limbs[i];int side=i==0?-1:1;
   var outer=right*side;
   float drive=walk*lead;
   float armSwing=side*Cos(t-.16f)*drive*(.87f+.19f*brisk);
   float follow=side*Cos(t-.43f)*drive;
   float elbowLift=Max(0,follow)*(.16f+.13f*brisk);
   float emphasize=speech*(.5f+.5f*Sin(talk+side*1.61f));
   Vector3 arm=-up+outer*(.165f+.046f*emphasize+.043f*walk)+right*strafe*side*shift*.14f+f*(-.109f+.51f*armSwing+.018f*breathe+.17f*emphasize);
   Vector3 forearm=-up+f*(.262f+.51f*follow+elbowLift+.42f*emphasize)-outer*.022f;
   arm=Vector3.Lerp(arm,-up+outer*.215f+f*(.286f+.217f*emphasize),sit);
   forearm=Vector3.Lerp(forearm,f-up*(.35f-.69f*emphasize)-outer*(.17f+.24f*emphasize),sit);
   float roll=0;
   Speak(side,outer,up,f,ref arm,ref forearm,ref roll);
   arm+=outer*(impact*1.85f+.026f*side*relax)+f*(impact*2.41f);
   forearm+=f*(impact*5.8f)+up*(impact*2.1f);
   Aim(l.arm,l.elbow,arm,1-signWeight);
   Aim(l.elbow,l.hand,forearm,1-signWeight);
   var palm=Quaternion.AngleAxis(5.5f*side*walk*Sin(t-.6f),right)*Quaternion.FromToRotation(-up+f*.28f,forearm)*transform.rotation*l.wrist;
   l.hand.rotation=Quaternion.Slerp(Quaternion.AngleAxis(roll,forearm)*palm,l.hand.rotation,signWeight);
   if(ride)Restrain(l,side,up,f,outer,SmoothStep(0,1,InverseLerp(.09f,.96f,sit)),pad,belt);
   float u=Repeat(step+.5f*i,1);
   float swingPhase=Clamp01(2*u-1);
   float reach=(u<.5f?.5f-2*u:SmoothStep(-.5f,.5f,swingPhase))*stepLength;
   float lift=Sin(PI*swingPhase);
   var foot=transform.position+up*(l.ankleY*stature+.003f)+outer*.115f*stature+f*l.ankleZ;
   foot+=direction*(reach*walk)+outer*(Abs(strafe)*.08f*walk);
   foot+=up*(lift*walk*(stairs?.165f:.095f+.012f*brisk));
   if(stairs){
    float tread=(foot.z+4.8f)/.4f;
    float top=Floor(tread)+1-SmoothStep(0,1,InverseLerp(.13f,0,Repeat(tread,1)));
    float floor=Clamp(top,0,24)*District.Deck/24;
    foot.y+=Lerp(floor-transform.position.y,rise,lift);
   }
   var chairFoot=transform.position+f*(.398f+.027f*side)+outer*.156f+up*(l.ankleY*stature+(seat==101?.456f:.012f));
   float contact=sit;
   if(ride){
    // Feet plant before weight transfers to the seat. Cushion travel must
    // never move a boot through the solid deck, even on an inverted roll.
    chairFoot=transform.position+outer*.148f+f*(.422f+.013f*side)+up*(l.ankleY*stature+District.Footwell*sit+pad);
    if(approach<1){
     // Swing the inner foot across the sill first, then bring the other
     // alongside. The inverse sequence clears the pan before dismounting.
     float across=seat%2==0?1:-1;
     float shoePhase=InverseLerp(side==across?.16f:.31f,side==across?.47f:.618f,approach);
     float over=Sin(PI*shoePhase);
     float enter=SmoothStep(0,1,InverseLerp(.12f,.29f,approach));
     float planted=SmoothStep(0,1,InverseLerp(.51f,.65f,approach));
     Vector3 stepTarget=transform.position+outer*.123f+up*(l.ankleY*stature+.009f)+f*l.ankleZ;
     stepTarget+=up*(over*(.128f+District.LiftOf(seat)*.19f))+right*(side*.125f*over);
     foot=Vector3.Lerp(foot,stepTarget,enter);
     chairFoot-=f*District.StepIn*(1-sit);
     contact=planted;
    }else contact=SmoothStep(0,1,InverseLerp(.01f,.74f,chairWeight));
   }
   Quaternion sole=Quaternion.AngleAxis(lift*(16f-21f*swingPhase)*walk*lead*(ride?0:1),right)*transform.rotation*l.sole;
   Reach(l.thigh,l.knee,l.foot,Vector3.Lerp(foot,chairFoot,contact),f+outer*.12f,1);
   l.foot.rotation=sole;
  }
  wardrobe.Tick(seated,pace,lean,offset,dt,pressure,pad);
 }
 static float Dot(Vector3 a,Vector3 b)=>Vector3.Dot(a,b);
}
