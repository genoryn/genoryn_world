using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class Weather {
 // Resolve once per eye, after opaque surfaces and sky. Mirrors and the normal
 // pass never execute this camera's buffers or read from their own target.
 CommandBuffer capturePlate,releasePlate;
 static readonly int plate=Shader.PropertyToID("_CabinPlate");
 static readonly int lensActive=Shader.PropertyToID("_PlateReady");
 void ConfigurePlate(bool active){
  if(capturePlate!=null){
   if(eye){
    eye.RemoveCommandBuffer(CameraEvent.BeforeForwardAlpha,capturePlate);
    eye.RemoveCommandBuffer(CameraEvent.AfterForwardAlpha,releasePlate);
   }
   capturePlate.Release();releasePlate.Release();
   capturePlate=releasePlate=null;
   Shader.SetGlobalFloat(lensActive,0);
  }
  if(!active||!eye)return;
  capturePlate=new CommandBuffer{name="Refracted night • opaque light"};
  capturePlate.GetTemporaryRT(plate,-1,-1,0,FilterMode.Bilinear,RenderTextureFormat.ARGBHalf);
  capturePlate.Blit(BuiltinRenderTextureType.CameraTarget,plate);
  capturePlate.SetRenderTarget(BuiltinRenderTextureType.CameraTarget);
  capturePlate.SetGlobalFloat(lensActive,1);
  releasePlate=new CommandBuffer{name="Refracted night • release"};
  releasePlate.SetGlobalFloat(lensActive,0);
  releasePlate.ReleaseTemporaryRT(plate);
  eye.AddCommandBuffer(CameraEvent.BeforeForwardAlpha,capturePlate);
  eye.AddCommandBuffer(CameraEvent.AfterForwardAlpha,releasePlate);
 }
}
