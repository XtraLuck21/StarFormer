using UnityEngine;
using UnityEngine.UI;

/// <summary>Bounded, texture-free decorative bursts. No physics, audio, allocations per frame or gameplay RNG.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class Level03FinaleFireworks : MaskableGraphic
{
    float age = .65f;
    readonly Vector2[] centers = { new Vector2(-560,230),new Vector2(545,210),new Vector2(-380,310),new Vector2(385,320) };
    void Update() { if(Time.deltaTime<=0)return; age+=Time.deltaTime;SetVerticesDirty(); }
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        for(int b=0;b<centers.Length;b++)
        {
            float t=Mathf.Repeat(age-b*.8f+6,6);
            if(t>2.8f)continue;
            float p=t/2.8f;
            float radius=155*(1-Mathf.Exp(-3*p));
            float alpha=Mathf.Sin(Mathf.Min(1,p*5)*Mathf.PI*.5f)*Mathf.Pow(1-p,1.3f);
            var c=b<2 ? new Color(1,.78f,.28f,alpha) : new Color(1,.30f,.29f,alpha*.8f);
            for(int ray=0;ray<28;ray++)
            {
                float a=(ray/28f*Mathf.PI*2)+b*.27f;
                var dir=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                float r=radius*(.78f+.22f*Mathf.Sin(ray*17.3f)*Mathf.Sin(ray*17.3f));
                for(int trail=0;trail<4;trail++)
                {
                    float lag=trail*.045f;
                    var tip=centers[b]+dir*r*(1-lag)+Vector2.down*(p*p*65);
                    var tail=tip-dir*(4+8*p);
                    var tint=c;tint.a*=1-trail*.22f;
                    Segment(vh,tail,tip,trail==0?3.2f:1.8f,tint);
                }
            }
        }
    }
    static void Segment(VertexHelper vh,Vector2 a,Vector2 b,float width,Color c)
    {
        var d=(b-a).normalized;var n=new Vector2(-d.y,d.x)*width*.5f;int i=vh.currentVertCount;
        vh.AddVert(a-n,c,Vector2.zero);vh.AddVert(a+n,c,Vector2.zero);
        vh.AddVert(b+n,c,Vector2.zero);vh.AddVert(b-n,c,Vector2.zero);
        vh.AddTriangle(i,i+2,i+1);vh.AddTriangle(i,i+3,i+2);
    }
}
