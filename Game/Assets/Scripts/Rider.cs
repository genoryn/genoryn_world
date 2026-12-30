using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using static UnityEngine.Mathf;
using System.Linq;
using Bone=UnityEngine.HumanBodyBones;

// One gait phase per passenger. Network packet cadence must never select a pose.
public sealed class Rider {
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
 // Geometric two-link solution. The knee follows the forward pole and the
 // ankle stays fixed in the carriage throughout the support half of a step.
 static void Plant(Limb l,Vector3 target,Vector3 pole,Quaternion ankle,float weight){
  Vector3 root=l.thigh.position,span=target-root;
  float a=Vector3.Distance(root,l.knee.position),b=Vector3.Distance(l.knee.position,l.foot.position);
  float length=Clamp(span.magnitude,Abs(a-b)+.001f,a+b-.0004f);
  float u=(a*a+length*length-b*b)/(2*length);
  Vector3 line=span.normalized,perp=Vector3.ProjectOnPlane(pole,line).normalized;
  Aim(l.thigh,l.knee,line*u+perp*Sqrt(Max(0,a*a-u*u)),weight);
  Aim(l.knee,l.foot,target-l.knee.position,weight);
  l.foot.rotation=Quaternion.Slerp(l.foot.rotation,ankle,weight);
 }
 public void Animate(float speed,int hall,int gesture,float voice=0,float lowering=-1){
  float now=Time.time,dt=started?Clamp(now-lastTime,.001f,.12f):.016f;
  Vector3 delta=transform.position-prior;
  delta.y=0;
  if(!started||now-lastTime>.35f||delta.sqrMagnitude>1){delta=Vector3.zero;direction=transform.forward;}
  prior=transform.position;lastTime=now;
  bool seated=hall>0;
  if(seated)seat=hall;
  if(!started)chairWeight=seated?1:0;
  chairWeight=lowering>=0?lowering:MoveTowards(chairWeight,seated?1:0,dt/(seated?.74f:.62f));
  float sit=SmoothStep(0,1,chairWeight);
  if(!seated&&chairWeight==0)seat=0;
  float stride=lowering>=0&&sit<.06f?Clamp01(delta.magnitude/dt)*.55f:seated||sit>.01f?0:Clamp01(speed/1.12f);
  effort=Lerp(effort,stride,1-Exp(-dt*(stride>effort?9:13)));
  speech=Lerp(speech,Clamp01(voice),1-Exp(-dt*(voice>speech?11:5)));
  if(delta.sqrMagnitude>.000001f&&stride>.01f)
   direction=Vector3.Slerp(direction,delta.normalized,1-Exp(-dt*14)).normalized;
  bool stairs=Abs(transform.position.x)<1.85f&&Abs(transform.position.z)<4.8f;
  float stepLength=stairs?.44f:Genoryn.StepLength(speed);
  float brisk=stairs?0:SmoothStep(0,1,InverseLerp(Genoryn.WalkingSpeed,Genoryn.BriskSpeed,speed));
  if(stride>.01f)step=Repeat(step+Min(delta.magnitude,dt*(Genoryn.BriskSpeed+.06f))/(2*stepLength),1);
  if(gesture!=lastSign){
   lastSign=gesture;int token=gesture%4;
   if(started&&token>0){sign=1+token;signTime=0;}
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
  float walk=effort*(1-sit);
  float clipWalk=.32f*walk;
  mixer.SetInputWeight(0,(1-clipWalk)*(1-signWeight));
  mixer.SetInputWeight(1,clipWalk*(1-signWeight));
  for(int j=2;j<5;j++)mixer.SetInputWeight(j,j==sign?signWeight:0);
  graph.Evaluate(0);
  actor.transform.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
  var f=transform.forward;var right=transform.right;var up=Vector3.up;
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
  float sittingHeight=seat==101?.994f:seat>101?.54f:.469f;
  float hover=Sin(PI*sit);
  float rise=stairs?.08f:0;
  float height=Lerp(stature*(hipRest-.017f+walk*(-.026f-.023f*Cos(2*t)))+rise,sittingHeight+.068f,sit);
  hips.position=transform.position+up*height+right*(-.027f*shift)+f*(.103f*hover+.009f*speech);
  hips.rotation=transform.rotation*Quaternion.Euler(0,swing*5*lead,-2.05f*shift)*pelvis;
  chest.rotation=Quaternion.AngleAxis((3.4f+1.93f*brisk)*walk*lead+14f*hover+sit*2.1f+.58f*breathe+incline,right)
      *Quaternion.AngleAxis(-bank,f)
      *Quaternion.AngleAxis(-8.1f*swing*lead+speech*3.4f*Sin(talk*.69f),up)*chest.rotation;
  head.rotation=Quaternion.AngleAxis(-2.2f*walk-.66f*incline-.31f*breathe+speech*(2.84f*Sin(talk*1.76f)+1.47f*Sin(talk*.92f)),right)
      *Quaternion.AngleAxis(2.9f*swing+glance*4.3f+speech*4*Cos(talk*.52f),up)*head.rotation;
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
   Aim(l.arm,l.elbow,arm,1-signWeight);
   Aim(l.elbow,l.hand,forearm,1-signWeight);
   var palm=Quaternion.AngleAxis(5.5f*side*walk*Sin(t-.6f),right)*Quaternion.FromToRotation(-up+f*.28f,forearm)*transform.rotation*l.wrist;
   l.hand.rotation=Quaternion.Slerp(palm,l.hand.rotation,signWeight);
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
   Quaternion sole=Quaternion.AngleAxis(lift*(16f-21f*swingPhase)*walk*lead,right)*transform.rotation*l.sole;
   Plant(l,Vector3.Lerp(foot,chairFoot,sit),f+outer*.12f,sole,1);
  }
  wardrobe.Tick(seated,pace,lean,offset,dt);
 }
 static float Dot(Vector3 a,Vector3 b)=>Vector3.Dot(a,b);
}
