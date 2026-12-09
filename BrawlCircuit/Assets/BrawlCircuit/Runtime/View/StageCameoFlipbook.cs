using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace BrawlCircuit.View
{
    // A metadata-driven texture animation (legacy four-pose and eight-frame sheets). It never touches the rollback simulation.
    public sealed class StageCameoFlipbook : MonoBehaviour
    {
        [Serializable] public class Frame { public float footPadding,centerX,centerY; public float duration=.25f; }
        [Serializable] public class Sheet { public int columns=2,rows=2; public float visibleHeight=500; public Frame[] frames; public string anchor,filter,sourceFacing; public bool walkCycle; public float stride=20,referenceHeight=60; public int idleFrame; }
        public string spriteId="oogway";
        public float visibleHeight=65;
        public float SheetVisibleHeight=>sheet!=null?sheet.visibleHeight:0; // (the sheet's own visible pixels: one of them is visibleHeight / this in the stage's units)
        public int FrameCount=>sheet!=null&&sheet.frames!=null?sheet.frames.Length:0;
        public bool HasWalkCycle=>sheet!=null&&sheet.walkCycle;
        public int IdleFrame=>sheet!=null?Mathf.Clamp(sheet.idleFrame,0,Mathf.Max(0,FrameCount-1)):0;
        // Stride is the distance for one COMPLETE loop at referenceHeight world units.
        public int FrameAtDistance(float distance)
        {
            if(!HasWalkCycle||FrameCount==0)return IdleFrame;
            float strideWorld=Mathf.Max(.01f,sheet.stride*visibleHeight/Mathf.Max(.01f,sheet.referenceHeight));
            return Mathf.FloorToInt(Mathf.Repeat(distance/strideWorld,1)*FrameCount);
        }
        public void SetOpacity(float alpha)
        { if(material!=null&&material.HasProperty("_Color")){var c=material.GetColor("_Color");c.a=Mathf.Clamp01(alpha);material.SetColor("_Color",c);} }
        public int drawQueue=2950;
        public float phase;
        public bool autoPlay=true;
        Texture2D texture; Material material; Mesh mesh; Sheet sheet;
        readonly List<UnityEngine.Object> owned=new List<UnityEngine.Object>();
        Transform card; float started,total; int last=-1;

        public static StageCameoFlipbook Spawn(Transform parent,string id,Vector3 feet,float height,float phase=0,int queue=2950)
        {
            var go=new GameObject("Animated cameo - "+id);go.transform.SetParent(parent,false);go.transform.localPosition=feet;
            var result=go.AddComponent<StageCameoFlipbook>();result.spriteId=id;result.visibleHeight=height;result.phase=phase;result.drawQueue=queue;result.Build();return result;
        }
        void Start(){if(mesh==null)Build();}
        public bool Build()
        {
            if(mesh!=null)return true;
            string folder=Path.Combine(Application.streamingAssetsPath,"sprites","cameos");
            string image=Path.Combine(folder,spriteId+".png"),metadata=Path.Combine(folder,spriteId+".json");
            var shader=Shader.Find("BrawlCircuit/StageRevampPainting");
            if(!File.Exists(image)||!File.Exists(metadata)||shader==null){Debug.LogWarning("Missing cameo texture, metadata, or StageRevampPainting shader: "+spriteId,this);return false;}
            sheet=JsonUtility.FromJson<Sheet>(File.ReadAllText(metadata));
            if(sheet==null||sheet.frames==null||sheet.columns<=0||sheet.rows<=0||sheet.frames.Length==0||sheet.frames.Length>sheet.columns*sheet.rows||sheet.visibleHeight<=0)throw new InvalidDataException("Invalid cameo sheet: "+spriteId);
            texture=new Texture2D(2,2,TextureFormat.RGBA32,false);owned.Add(texture);
            if(!texture.LoadImage(File.ReadAllBytes(image)))throw new InvalidDataException(image);
            if(texture.width%sheet.columns!=0||texture.height%sheet.rows!=0)throw new InvalidDataException("Cameo grid does not divide texture: "+spriteId);
            texture.wrapMode=TextureWrapMode.Clamp;texture.filterMode=sheet.filter=="Point"?FilterMode.Point:FilterMode.Bilinear;
            material=new Material(shader){mainTexture=texture,renderQueue=drawQueue};owned.Add(material);material.SetFloat("_Mode",0);
            var go=new GameObject("Animated painted sprite");go.transform.SetParent(transform,false);card=go.transform;owned.Add(go);
            mesh=new Mesh{name="Cameo frame quad"};owned.Add(mesh);mesh.vertices=new Vector3[4];mesh.uv=new Vector2[4];mesh.triangles=new[]{0,2,1,0,3,2};
            go.AddComponent<MeshFilter>().sharedMesh=mesh;var renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;
            total=0;foreach(var frame in sheet.frames)total+=Mathf.Max(.02f,frame.duration);started=Time.time;SetFrame(0);return true;
        }
        public int FrameAt(float elapsed)
        {
            if(sheet==null||total<=0)return 0;float t=Mathf.Repeat(elapsed+phase,total);
            for(int i=0;i<sheet.frames.Length;i++){t-=Mathf.Max(.02f,sheet.frames[i].duration);if(t<0)return i;}return 0;
        }
        public void SetFrame(int frame)
        {
            if(mesh==null)return;frame=Mathf.Clamp(frame,0,FrameCount-1);if(frame==last)return;last=frame;
            float cellW=texture.width/(float)sheet.columns,cellH=texture.height/(float)sheet.rows,scale=visibleHeight/sheet.visibleHeight;
            float w=cellW*scale,h=cellH*scale,y0=-sheet.frames[frame].footPadding*scale,x0=-w/2;
            if(sheet.anchor=="center") {x0=-sheet.frames[frame].centerX*scale;y0=-(cellH-sheet.frames[frame].centerY)*scale;}
            mesh.vertices=new[]{new Vector3(x0,y0,0),new Vector3(x0+w,y0,0),new Vector3(x0+w,y0+h,0),new Vector3(x0,y0+h,0)};
            // Half-texel inset keeps bilinear filtering out of adjacent cells.
            int col=frame%sheet.columns,row=frame/sheet.columns;float u0=col/(float)sheet.columns+.5f/texture.width,u1=(col+1)/(float)sheet.columns-.5f/texture.width;
            float v0=1-(row+1)/(float)sheet.rows+.5f/texture.height,v1=1-row/(float)sheet.rows-.5f/texture.height;
            mesh.uv=new[]{new Vector2(u0,v0),new Vector2(u1,v0),new Vector2(u1,v1),new Vector2(u0,v1)};mesh.RecalculateBounds();
        }
        void Update(){if(autoPlay&&mesh!=null)SetFrame(FrameAt(Time.time-started));}
        void OnDestroy(){for(int i=owned.Count-1;i>=0;i--)if(owned[i]!=null)Destroy(owned[i]);owned.Clear();}
    }
}
