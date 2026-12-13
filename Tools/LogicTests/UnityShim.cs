// Minimal managed stand-in for the parts of UnityEngine used by the pure-logic code, so the EditMode
// logic tests can run under mono in CI-less environments. Semantics mirror UnityEngine's managed math.
using System;
namespace UnityEngine {
  public struct Vector2 { public float x, y; public Vector2(float x,float y){this.x=x;this.y=y;}
    public static Vector2 zero => new Vector2(0,0); public static Vector2 up => new Vector2(0,1);
    public float sqrMagnitude => x*x+y*y; public float magnitude => (float)Math.Sqrt(sqrMagnitude);
    public static Vector2 operator*(Vector2 a,float d)=>new Vector2(a.x*d,a.y*d);
    public static Vector2 ClampMagnitude(Vector2 v,float m){ float s=v.sqrMagnitude; if(s>m*m){float k=(float)Math.Sqrt(s); return new Vector2(v.x/k*m,v.y/k*m);} return v; } }
  public struct Vector3 : IEquatable<Vector3> { public float x,y,z; public Vector3(float x,float y,float z){this.x=x;this.y=y;this.z=z;}
    public static Vector3 zero=>new Vector3(0,0,0); public static Vector3 one=>new Vector3(1,1,1); public static Vector3 up=>new Vector3(0,1,0);
    public static Vector3 forward=>new Vector3(0,0,1); public static Vector3 right=>new Vector3(1,0,0);
    public float sqrMagnitude=>x*x+y*y+z*z; public float magnitude=>(float)Math.Sqrt(sqrMagnitude);
    public Vector3 normalized { get { float m=magnitude; return m>1e-5f? this/m : zero; } }
    public static Vector3 operator+(Vector3 a,Vector3 b)=>new Vector3(a.x+b.x,a.y+b.y,a.z+b.z);
    public static Vector3 operator-(Vector3 a,Vector3 b)=>new Vector3(a.x-b.x,a.y-b.y,a.z-b.z);
    public static Vector3 operator-(Vector3 a)=>new Vector3(-a.x,-a.y,-a.z);
    public static Vector3 operator*(Vector3 a,float d)=>new Vector3(a.x*d,a.y*d,a.z*d);
    public static Vector3 operator*(float d,Vector3 a)=>new Vector3(a.x*d,a.y*d,a.z*d);
    public static Vector3 operator/(Vector3 a,float d)=>new Vector3(a.x/d,a.y/d,a.z/d);
    public static bool operator==(Vector3 a,Vector3 b)=>(a-b).sqrMagnitude<9.99999944E-11f;
    public static bool operator!=(Vector3 a,Vector3 b)=>!(a==b);
    public bool Equals(Vector3 o)=>x==o.x&&y==o.y&&z==o.z; public override bool Equals(object o)=>o is Vector3 v&&Equals(v);
    public override int GetHashCode()=>x.GetHashCode()^(y.GetHashCode()<<2)^(z.GetHashCode()>>2);
    public override string ToString()=>$"({x:F2}, {y:F2}, {z:F2})";
    public static float Dot(Vector3 a,Vector3 b)=>a.x*b.x+a.y*b.y+a.z*b.z;
    public static Vector3 Cross(Vector3 a,Vector3 b)=>new Vector3(a.y*b.z-a.z*b.y,a.z*b.x-a.x*b.z,a.x*b.y-a.y*b.x);
    public static float Distance(Vector3 a,Vector3 b)=>(a-b).magnitude;
    public static float Angle(Vector3 from,Vector3 to){ float d=(float)Math.Sqrt(from.sqrMagnitude*to.sqrMagnitude); if(d<1e-15f) return 0f; float dot=Mathf.Clamp(Dot(from,to)/d,-1f,1f); return (float)Math.Acos(dot)*Mathf.Rad2Deg; }
    public static Vector3 ClampMagnitude(Vector3 v,float m){ float s=v.sqrMagnitude; if(s>m*m){float k=(float)Math.Sqrt(s); return v/k*m;} return v; } }
  public static class Mathf { public const float PI=(float)Math.PI; public const float Deg2Rad=PI/180f; public const float Rad2Deg=180f/PI;
    public static float Min(float a,float b)=>a<b?a:b; public static float Max(float a,float b)=>a>b?a:b; public static int Max(int a,int b)=>a>b?a:b; public static int Min(int a,int b)=>a<b?a:b;
    public static float Abs(float v)=>Math.Abs(v); public static float Clamp(float v,float a,float b)=>v<a?a:(v>b?b:v); public static float Clamp01(float v)=>Clamp(v,0,1);
    public static float Sqrt(float v)=>(float)Math.Sqrt(v); public static float Asin(float v)=>(float)Math.Asin(v); public static float Cos(float v)=>(float)Math.Cos(v); public static float Sin(float v)=>(float)Math.Sin(v);
    public static int RoundToInt(float v)=>(int)Math.Round(v); public static int CeilToInt(float v)=>(int)Math.Ceiling(v); }
  public class Object { public static void DestroyImmediate(Object o){} public static void Destroy(Object o){} }
  public class ScriptableObject : Object { public static T CreateInstance<T>() where T: ScriptableObject, new() => new T(); }
  public class GameObject : Object {}
  public struct LayerMask { public int value; public static implicit operator LayerMask(int v)=>new LayerMask{value=v}; public static implicit operator int(LayerMask m)=>m.value; }
  [AttributeUsage(AttributeTargets.All)] public class CreateAssetMenuAttribute : Attribute { public string menuName; public string fileName; }
  [AttributeUsage(AttributeTargets.All)] public class HeaderAttribute : Attribute { public HeaderAttribute(string s){} }
  [AttributeUsage(AttributeTargets.All)] public class TooltipAttribute : Attribute { public TooltipAttribute(string s){} }
  [AttributeUsage(AttributeTargets.All)] public class MinAttribute : Attribute { public MinAttribute(float f){} }
  [AttributeUsage(AttributeTargets.All)] public class RangeAttribute : Attribute { public RangeAttribute(float a,float b){} }
  public struct Color { public float r,g,b,a; public Color(float r,float g,float b,float a=1f){this.r=r;this.g=g;this.b=b;this.a=a;}
    public static Color white=>new Color(1,1,1,1); public static Color gray=>new Color(0.5f,0.5f,0.5f,1); }
}
