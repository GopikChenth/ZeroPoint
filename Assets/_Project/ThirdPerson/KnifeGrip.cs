using System.Collections.Generic;
using UnityEngine;

namespace ZeroPoint.ThirdPerson
{
    internal static class KnifeGrip
    {
        static Mesh mesh;
        // Centres of the curled fingers sampled in wrist space from Knife_StandIdle.
        static readonly Vector3 Index=new Vector3(-.10463f,-.02893f,.01306f);
        static readonly Vector3 Pinky=new Vector3(-.05633f,.04030f,.03564f);
        internal static readonly Quaternion GripRotation=Quaternion.LookRotation(Index-Pinky,(Index+Pinky)*.5f);
        public static GameObject Attach(Transform rig)
        {
            var hand=MannyRig.Find(rig,"hand_r");
            if(!hand)return null;
            var prop=new GameObject("Field Knife",typeof(MeshFilter),typeof(MeshRenderer));
            prop.transform.SetParent(hand,false);
            prop.transform.localPosition=(Index+Pinky)*.5f;
            prop.transform.localRotation=GripRotation;
            prop.layer=hand.gameObject.layer;
            if(!mesh)mesh=Build();
            prop.GetComponent<MeshFilter>().sharedMesh=mesh;
            prop.GetComponent<MeshRenderer>().sharedMaterials=new[]{
                Resources.Load<Material>("HK416/HK416_Metal"),Resources.Load<Material>("HK416/HK416_Polymer")};
            return prop;
        }

        // Grip centre at zero, knuckle guard at +65 mm. Separate bevel faces keep the edge crisp.
        static Mesh Build()
        {
            var vertices=new List<Vector3>();
            var faces=new[]{new List<int>(),new List<int>()};
            void Section(float z,float end,float w,float h,float w2,float h2,int material,int sides=8,float offset=0)
            {
                Vector3 V(int i,bool top){
                    float a=i*2*Mathf.PI/sides;
                    return new Vector3(Mathf.Cos(a)*(top?w2:w),Mathf.Sin(a)*(top?h2:h)+(top?offset:0),top?end:z);
                }
                for(int i=0;i<sides;i++){
                    int n=vertices.Count;
                    vertices.AddRange(new[]{V(i,false),V(i+1,false),V(i+1,true),V(i,true)});
                    faces[material].AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
                }
            }
            Section(-.074f,-.069f,0,0,.017f,.021f,0);
            Section(-.069f,-.06f,.017f,.021f,.015f,.017f,0);
            for(int i=0;i<8;i++){
                float z=-.06f+i*.015f;
                Section(z,z+.012f,.015f,.018f,.016f,.019f,1);
                Section(z+.012f,z+.015f,.016f,.019f,.015f,.018f,0);
            }
            Section(.060f,.063f,.015f,.018f,.014f,.036f,0);
            Section(.063f,.070f,.014f,.036f,.014f,.036f,0);
            Section(.070f,.072f,.014f,.036f,.004f,.02f,0);
            Section(.072f,.186f,.004f,.02f,.003f,.018f,0,4);
            Section(.186f,.247f,.003f,.018f,0,0,0,4,-.008f);
            var result=new Mesh{name="Field Knife",vertices=vertices.ToArray(),subMeshCount=2};
            result.SetTriangles(faces[0],0);
            result.SetTriangles(faces[1],1);
            result.RecalculateNormals();
            return result;
        }
    }
}
