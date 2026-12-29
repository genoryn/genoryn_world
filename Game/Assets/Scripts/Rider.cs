using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using static UnityEngine.Mathf;
using System.Linq;
public class Rider{
 public readonly Transform transform;
 readonly Animator actor;
 static readonly string[] motionNames={"Idle","Walk","Hello","ThankYou","Yes"};
 static readonly AnimationClip[] library=new AnimationClip[5];
 static readonly bool[] sides={true,false};
 PlayableGraph graph;AnimationMixerPlayable mixer;
 AnimationClipPlayable[] clips=new AnimationClipPlayable[5];
 int lastSign=-1;float until;bool initialized;
 Garment wardrobe;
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
  int i=0;
  foreach(var name in motionNames){
   if(!library[i])library[i]=Resources.LoadAll<AnimationClip>("Licensed/"+name).First(a=>!a.name.StartsWith("__preview__"));
   var clip=library[i];
   clips[i]=AnimationClipPlayable.Create(graph,clip);if(i==1)clips[i].SetSpeed(1.13);
   graph.Connect(clips[i],0,mixer,i);mixer.SetInputWeight(i,i==0?1:0);i++;
  }
  graph.Play();Animate(0,0,0);
  wardrobe=new Garment(actor,transform,owner);
  if(owner)transform.localScale*=1.08f;
  for(int j=0;j<2;j++)clips[j].SetTime(Repeat(.618034f*variation,1)*library[j].length);
 }
 public void Dispose(){if(graph.IsValid())graph.Destroy();}
 public void Animate(float speed,int hall,int gesture){
  if(gesture!=lastSign){
   lastSign=gesture;
   if(initialized&&gesture>0){int a=1+(gesture%4);if(a>=2){clips[a].SetTime(0);until=Time.time+(float)clips[a].GetAnimationClip().length;}}
   initialized=true;
  }
  int active=until>Time.time?1+(gesture%4):hall>0||speed<.26f?0:1;
  float blend=1-Exp(-Time.deltaTime*14);
  for(int j=0;j<clips.Length;j++){
   if(j<2&&clips[j].GetTime()>=clips[j].GetAnimationClip().length)clips[j].SetTime(0);
   mixer.SetInputWeight(j,Lerp(mixer.GetInputWeight(j),j==active?1:0,blend));
  }
  graph.Evaluate(wardrobe==null?.0111f:Time.deltaTime);
  actor.transform.localPosition=Vector3.zero;actor.transform.localRotation=Quaternion.identity;
  if(hall==0&&active==0){
   foreach(bool left in sides){
    var arm=actor.GetBoneTransform(left?HumanBodyBones.LeftUpperArm:HumanBodyBones.RightUpperArm);
    var elbow=actor.GetBoneTransform(left?HumanBodyBones.LeftLowerArm:HumanBodyBones.RightLowerArm);
    var hand=actor.GetBoneTransform(left?HumanBodyBones.LeftHand:HumanBodyBones.RightHand);
    var outward=transform.right*(left?-1:1);
    var bend=Vector3.down+outward*.18f+transform.forward*((wardrobe==null?0:.038f*Sin(Time.time*1.77f))-.1f);
    arm.rotation=Quaternion.FromToRotation(elbow.position-arm.position,bend)*arm.rotation;
    elbow.rotation=Quaternion.FromToRotation(hand.position-elbow.position,Vector3.down+transform.forward*.28f)*elbow.rotation;
   }
  }
  if(hall>0){
   float h=hall==101?.994f:hall>101?.54f:.469f;
   var hips=actor.GetBoneTransform(HumanBodyBones.Hips);
   actor.transform.localPosition+=Vector3.up*((h+.068f-hips.position.y+transform.position.y)/transform.lossyScale.y);
   foreach(bool left in sides){
    if(active<2){
     var arm=actor.GetBoneTransform(left?HumanBodyBones.LeftUpperArm:HumanBodyBones.RightUpperArm);
     var elbow=actor.GetBoneTransform(left?HumanBodyBones.LeftLowerArm:HumanBodyBones.RightLowerArm);
     var hand=actor.GetBoneTransform(left?HumanBodyBones.LeftHand:HumanBodyBones.RightHand);
     var outward=transform.right*(left?-1:1);
     arm.rotation=Quaternion.FromToRotation(elbow.position-arm.position,Vector3.down+outward*.21f+transform.forward*.28f)*arm.rotation;
     elbow.rotation=Quaternion.FromToRotation(hand.position-elbow.position,transform.forward-Vector3.up*.31f-outward*.19f)*elbow.rotation;
    }
    var thigh=actor.GetBoneTransform(left?HumanBodyBones.LeftUpperLeg:HumanBodyBones.RightUpperLeg);
    var knee=actor.GetBoneTransform(left?HumanBodyBones.LeftLowerLeg:HumanBodyBones.RightLowerLeg);
    var ankle=actor.GetBoneTransform(left?HumanBodyBones.LeftFoot:HumanBodyBones.RightFoot);
    thigh.rotation=Quaternion.FromToRotation(knee.position-thigh.position,transform.forward-Vector3.up*.072f)*thigh.rotation;
    knee.rotation=Quaternion.FromToRotation(ankle.position-knee.position,Vector3.down)*knee.rotation;
   }
  }
  wardrobe?.Tick(hall>0);
 }
}
