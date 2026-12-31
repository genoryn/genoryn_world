using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Rider {
 // Solve in the unscaled bind frame. World coordinates are not a stable
 // reference for a rider on a banked track, nor is the root scale uniform.
 void Reach(Transform root,Transform hinge,Transform end,Vector3 goal,Vector3 pole,float weight){
  if(weight<=0)return;
  Vector3 first=transform.InverseTransformVector(hinge.position-root.position);
  Vector3 second=transform.InverseTransformVector(end.position-hinge.position);
  Vector3 span=transform.InverseTransformVector(goal-root.position);
  float a=first.magnitude,b=second.magnitude;
  float length=Clamp(span.magnitude,Abs(a-b)+.001f,a+b-.0004f);
  float u=(a*a+length*length-b*b)/(2*length);
  Vector3 line=span.normalized;
  Vector3 bend=Vector3.ProjectOnPlane(transform.InverseTransformVector(pole),line).normalized;
  Vector3 aimed=line*u+bend*Sqrt(Max(0,a*a-u*u));
  Turn(root,first,aimed,weight);
  Turn(hinge,transform.InverseTransformVector(end.position-hinge.position),
    transform.InverseTransformVector(goal-hinge.position),weight);
 }
 void Turn(Transform joint,Vector3 from,Vector3 to,float weight){
  Quaternion basis=transform.rotation;
  Quaternion q=basis*Quaternion.FromToRotation(from,to)*Quaternion.Inverse(basis)*joint.rotation;
  joint.rotation=weight>=1?q:Quaternion.Slerp(joint.rotation,q,weight);
 }
 // Each phrase has a preparation, emphasis and recovery. Envelope changes
 // accent the active hand without re-triggering a gesture on every voice packet.
 int phrase,phrases;
 float beat,interval=.91f,accent,hold,pulse,phraseWeight;
 void Utterance(float voice,float dt,float available){
  float energy=Clamp01(voice*1.65f);
  accent=Lerp(accent,Max(0,energy-speech),1-Exp(-dt*16));
  speech=Lerp(speech,energy,1-Exp(-dt*(energy>speech?14:5)));
  hold=energy>.066f?.24f:Max(0,hold-dt);
  if(beat>0||hold>0)beat+=dt;
  if(beat>=interval)beat=hold>0?dt:0;
  if(beat>0&&beat<=dt){
   ++phrases;
   phrase=(FloorToInt(offset*4)+phrases*5)%7;
   interval=1.10f+.37f*Sin(offset+phrases*2.16f);
  }
  float phase=beat/interval;
  float travel=SmoothStep(0,1,phase/.36f)*(1-SmoothStep(0,1,InverseLerp(.61f,1,phase)));
  pulse=Sin(PI*Clamp01(phase))*(.55f+.45f*Cos((phase-.46f)*PI*4));
  phraseWeight=travel*Clamp01(.16f+speech+.42f*accent)*available;
 }
 void Speak(int side,Vector3 outer,Vector3 up,Vector3 f,ref Vector3 arm,ref Vector3 lower,ref float roll){
  if(phraseWeight<=0)return;
  bool lead=(side==1)==((phrases+FloorToInt(offset))%2==0);
  float both=lead?1:phrase==1?.86f:phrase==4?.62f:.12f;
  float w=phraseWeight*both;
  float beatUp=.24f*pulse+.35f*accent;
  float sweep=SmoothStep(-1,1,beat/interval);
  Vector3 upper=-up+f*.29f+outer*.25f;
  Vector3 hand=f+up*(.36f+beatUp);
  float twist=0;
  switch(phrase){
   case 0: // Palm up, offering the floor.
    hand+=outer*(.4f*sweep)-up*.19f;twist=62;break;
   case 1: // Open hands to show scale.
    upper+=outer*.22f;hand+=outer*(.18f+.63f*sweep);twist=32;break;
   case 2: // Brief hand to chest.
    upper+=f*.19f;hand=up*(.89f+beatUp)+f*.25f-outer*.89f;twist=-24;break;
   case 3: // Forward beat, then release.
    upper+=f*(.36f+.32f*pulse);hand+=up*.11f-outer*.42f;break;
   case 4: // Alternating hands.
    upper+=f*(lead?.2f:0);hand+=up*(lead?-sweep:sweep)*.57f-outer*.35f;twist=24;break;
   case 5: // Enumerating a point.
    upper+=outer*.1f;hand+=up*.71f-outer*.18f;twist=-16;break;
   default: // Side sweep.
    upper+=outer*(.25f+.14f*sweep);hand+=outer*(.84f*sweep)-up*.08f;twist=40;break;
  }
  arm=Vector3.Lerp(arm,upper,w);
  lower=Vector3.Lerp(lower,hand,w);
  roll=side*twist*w;
 }
 float impact,impactSpeed,previousSpeed;
 Vector3 impactAxis;
 public void Contact(Vector3 approach,float strength){
  if(strength<.12f||chairWeight>.04f||impact>.04f)return;
  impactAxis=Vector3.ProjectOnPlane(approach,Vector3.up).normalized;
  impactSpeed=Min(strength,1)*2.85f;
 }
 void Dampen(float speed,float dt,bool free){
  if(!free){previousSpeed=impact=impactSpeed=0;return;}
  if(previousSpeed>1.25f&&speed<previousSpeed*.67f)Contact(direction,previousSpeed/3);
  previousSpeed=speed;
  impact=Clamp(impact+impactSpeed*dt,-.032f,.128f);
  impactSpeed=(impactSpeed-188*impact*dt)/(1+dt*21);
 }
 void Restrain(Limb l,int side,Vector3 up,Vector3 f,Vector3 outer,float weight,float drop,float locked){
  // Rest open hands on the thighs until the restraint slides into reach.
  float holdBar=SmoothStep(0,1,InverseLerp(.66f,1,locked));
  var rest=new Vector3(side*.174f,.859f+.008f*Sin(offset+Time.time*1.3f),.246f);
  var grip=District.Grip(side)+new Vector3(0,drop+.036f,.393f*(1-locked)-.048f);
  Vector3 follow=Vector3.Lerp(rest,grip,holdBar);
  follow.y+=.155f*Sin(PI*SmoothStep(0,1,InverseLerp(.12f,1,locked)));
  Vector3 target=transform.position+transform.rotation*follow;
  Reach(l.arm,l.elbow,l.hand,target,outer*.71f-up-f*.53f,weight);
  Quaternion palm=Quaternion.FromToRotation(-up+f*.28f,f-up*(.28f+.49f*holdBar)-outer*.16f)*transform.rotation*l.wrist;
  l.hand.rotation=Quaternion.Slerp(l.hand.rotation,palm,weight);
 }
}
