using UnityEngine;
namespace BrawlCircuit.View
{
    // View-only drift and flybys. No colliders, hitboxes, damage, or simulation writes.
    public sealed class CameoAmbientMotion : MonoBehaviour
    {
        StageCameoFlipbook book;string kind;Vector3 home,from,to;float duration,gap,phase,sway,bob,born;
        public void Init(StageCameoFlipbook b,string kind,Vector3 from,Vector3 to,float duration,float gap,float phase,float sway,float bob)
        {
            book=b;this.kind=kind;home=transform.localPosition;this.from=from;this.to=to;
            this.duration=Mathf.Max(.1f,duration);this.gap=Mathf.Max(0,gap);this.phase=phase;
            this.sway=sway;this.bob=bob;born=Time.time;Step(0);
        }
        void Update()=>Step(Time.time-born);
        void Step(float elapsed)
        {
            float t=elapsed+phase;
            if(kind=="flyby")
            {
                float c=Mathf.Repeat(t,duration+gap),u=Mathf.Clamp01(c/duration);
                transform.localPosition=Vector3.Lerp(from,to,u)+new Vector3(0,Mathf.Sin(u*Mathf.PI*4)*bob,0);
                book.SetOpacity(c<duration?Mathf.Min(Mathf.Clamp01(u*10),Mathf.Clamp01((1-u)*10)):0);
            }
            else
            {
                transform.localPosition=home+new Vector3(Mathf.Sin(t*.38f)*sway,Mathf.Sin(t*.55f)*bob,0);
                book.SetOpacity(1);
            }
        }
        void OnDisable(){if(book!=null)book.SetOpacity(1);}
    }
}
