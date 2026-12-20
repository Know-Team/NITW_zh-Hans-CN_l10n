using System;
using UnityEngine;
// Offline input fixtures. Never linked into the installed game.
namespace UnityEngine {
    public static class Cursor { public static bool visible; }
    public static class Input {
        public static Vector3 mousePosition;
        public static Vector2 mouseScrollDelta;
        public static bool l,r,hold;
        public static bool GetMouseButtonDown(int key){return key==0?l:r;}
        public static bool GetMouseButton(int key){return l||hold;}
    }
    public static class Application {public static bool isFocused=true;}
    public static class Time {public static int frameCount; public static float unscaledTime,deltaTime=1f/60;}
    public static class Screen {public static int width=960,height=540;}
    public static class Mathf {
        public static float Max(float x,float y){return Math.Max(x,y);}
        public static float Min(float x,float y){return Math.Min(x,y);}
        public static float Abs(float x){return Math.Abs(x);}
        public static float Sign(float x){return Math.Sign(x);}
        public static float Clamp01(float x){return Min(1,Max(0,x));}
    }
    public struct Vector2 {
        public float x,y;
        public float sqrMagnitude {get{return x*x+y*y;}}
        public static Vector2 operator -(Vector2 a,Vector2 b){a.x-=b.x;a.y-=b.y;return a;}
        public static implicit operator Vector2(Vector3 a){return new Vector2{x=a.x,y=a.y};}
    }
    public struct Vector3 {
        public float x,y,z;
        public Vector3(float X,float Y,float Z){x=X;y=Y;z=Z;}
        public static Vector3 right {get{return new Vector3(1,0,0);}}
        public static Vector3 operator -(Vector3 a,Vector3 b){return a+b*(-1);}
        public static Vector3 operator +(Vector3 a,Vector3 b){return new Vector3(a.x+b.x,a.y+b.y,a.z+b.z);}
        public static Vector3 operator *(Vector3 a,float b){return new Vector3(a.x*b,a.y*b,a.z*b);}
    }
    public struct Rect {
        public float x,y,width,height;
        public Rect(float a,float b,float w,float h){x=a;y=b;width=w;height=h;}
        public float xMin{get{return x;} set{width+=x-value;x=value;}}
        public float xMax{get{return x+width;} set{width=value-x;}}
        public Vector2 center{get{return new Vector2{x=x+width/2,y=y+height/2};}}
        public static Rect MinMaxRect(float a,float b,float c,float d){return new Rect(a,b,c-a,d-b);}
    }
    public class Camera {
        public bool enabled=true;
        public int cullingMask=-1;
        public static Camera main=new Camera();
        public Rect rect=new Rect(0,0,1,1);
        public Vector3 WorldToViewportPoint(Vector3 x){return new Vector3(x.x/960,x.y/540,1);}
    }
    public struct Bounds{public Vector3 min,max;}
    public class Renderer {public Bounds bounds;public bool enabled=true;public GameObject gameObject;}
    public class GameObject {
        public int layer;public bool activeInHierarchy=true;
        public Renderer ren;
        public GameObject(float x,float y,float w){
            ren=new Renderer{gameObject=this,bounds=new Bounds{min=new Vector3(x-w/2,y-10,0),max=new Vector3(x+w/2,y+10,0)}};
        }
        public T GetComponent<T>() where T:class{return ren as T;}
        public T GetComponentInChildren<T>() where T:class{return ren as T;}
    }
    public class Transform{public GameObject gameObject;public Transform parent;public Vector3 localPosition;
        public Vector3 TransformPoint(Vector3 x){return x;}}
}
public class Global{
    public static CameraControl cameraControl;
    public static bool leftDown,rightDown,upDown,downDown,cancel,confirm;
    public static bool IsCancelInputDown(){return cancel;}
    public static bool IsConfirmOrInteractDown(){return confirm;}
}
public class CameraControl{public Camera mainCamera,hudCamera;}
public class TitleBrain {public bool hasFocus=true;public int selectedMenuItem;public GameObject[] menuItems;}
public class ExtrasMenuItem {public GameObject gameObject;}
public class ExtrasMenu {public int selectedIndex;public ExtrasMenuItem[] extrasMenuItems;}
public class OptionsMenu {
    public enum Mode{Title,Journal}
    public Mode mode;public bool hasFocus=true,locked;public int selectedMenuItem;
    public OptionsMenuItem[] menuItems;
    public void SelectMenuItem(int x){selectedMenuItem=x;}
}
public class OptionsMenuItem {
    public enum State{Selected,Hidden,Confirm}
    public enum Type{SubMenu,Back,VolumeSlider,ResolutionSelector,QualitySelector,ToggleOnOff}
    public enum Target{Default,Fullscreen}
    public OptionsMenu optionsMenu;
    public State state;public Type type;public Target target;public int index,acts;
    public bool holdingButtonDown,holdToConfirm;
    public float percent,holdingButtonTimer,sliderWidth;
    public Transform sliderBody,label,display;
    public GameObject arrowPrev,arrowNext,yesLabel,noLabel,gameObject;
    public void Act(){acts++;}
    public void Adjust(float v){if(type==Type.VolumeSlider)percent+=v*Time.deltaTime/2;else index=Math.Max(0,Math.Min(4,index+(int)v));}
}
public class MouseTests {
    static void Set(float x,float y,bool left=false,bool right=false,bool hold=false,float wheel=0){
        Input.mousePosition=new Vector3(x*Screen.width/960f,y*Screen.height/540f,0);
        Input.mouseScrollDelta=new Vector2{y=wheel};Input.l=left;Input.r=right;Input.hold=hold;Time.frameCount++;
    }
    static void Verify(bool ok,string msg){if(!ok)throw new Exception(msg);Console.WriteLine(msg);}
    static GameObject Box(float x,float y){return new GameObject(x,y,110);}
    public static void Main(){
        var t=new TitleBrain{menuItems=new[]{Box(900,110),Box(900,82),Box(900,54),Box(900,26)}};
        PersonalMenu.Visible(); Verify(Cursor.visible,"visible");
        Set(912,82);Verify(!PersonalMenu.Title(t)&&t.selectedMenuItem==1,"hover Options");
        t.selectedMenuItem=0;Set(912,82);Verify(!PersonalMenu.Title(t)&&t.selectedMenuItem==0,"keyboard wins while stationary");
        Set(920,54,true);Verify(PersonalMenu.Title(t)&&t.selectedMenuItem==2,"click Extras");
        var e=new ExtrasMenu{extrasMenuItems=new[]{new ExtrasMenuItem{gameObject=Box(900,82)},new ExtrasMenuItem{gameObject=Box(900,54)}}};
        Verify(!PersonalMenu.Extra(e),"no click-through");
        Set(923,54,true);Verify(PersonalMenu.Extra(e)&&e.selectedIndex==1,"Extras action");
        Set(320,230,false,true);Verify(PersonalMenu.ExtraBack(),"Extras back");
        Set(250,60,true);Verify(!PersonalMenu.Title(t),"ignore background");
        Screen.width=1920;Screen.height=1080;
        Set(900,82,true);Verify(PersonalMenu.Title(t)&&t.selectedMenuItem==1,"1080p Options");
        var m=new OptionsMenu();
        var a=new OptionsMenuItem{optionsMenu=m,gameObject=Box(360,350),label=new Transform{gameObject=Box(360,350)}};
        var b=new OptionsMenuItem{optionsMenu=m,type=OptionsMenuItem.Type.Back,gameObject=Box(360,300)};
        m.menuItems=new[]{a,b};
        Set(350,350,true);Verify(PersonalMenu.Options(m)&&a.acts==1,"submenu");
        Set(350,350,false,true);Verify(PersonalMenu.Options(m)&&b.acts==1,"options back");
        a.type=OptionsMenuItem.Type.VolumeSlider;
        a.sliderWidth=200;a.sliderBody=new Transform{parent=new Transform(),gameObject=Box(600,350),localPosition=new Vector3(600,350,0)};
        Set(550,350,true);Verify(PersonalMenu.Options(m)&&Math.Abs(a.percent-.25)<.001,"slider click");
        Set(690,350,false,false,true);Verify(PersonalMenu.Options(m)&&Math.Abs(a.percent-.95)<.001,"slider drag");
        Set(690,350,false,false,false,-1);Verify(PersonalMenu.Options(m)&&Math.Abs(a.percent-.9)<.001,"wheel");
        a.type=OptionsMenuItem.Type.ResolutionSelector;a.arrowPrev=Box(500,350);a.arrowNext=Box(700,350);
        a.index=1;
        Set(500,350,true);Verify(PersonalMenu.Options(m)&&a.index==0&&a.acts==2,"resolution applies on arrow");
        Set(500,350,true);Verify(PersonalMenu.Options(m)&&a.index==0&&a.acts==2,"limit does not reapply");
        Set(600,350,wheel:1);Verify(PersonalMenu.Options(m)&&a.index==1&&a.acts==2,"wheel preview");
        Time.unscaledTime=.20f;
        Set(600,350,wheel:1);Verify(PersonalMenu.Options(m)&&a.index==2&&a.acts==2,"continuous wheel");
        Time.unscaledTime=.35f;
        Set(600,350);Verify(!PersonalMenu.Options(m)&&a.acts==2,"timer restarts");
        Time.unscaledTime=.51f;
        Set(600,350);Verify(!PersonalMenu.Options(m)&&a.index==2&&a.acts==3,"one idle apply");
        Set(600,350);Verify(!PersonalMenu.Options(m)&&a.acts==3,"no repeat");
        a.type=OptionsMenuItem.Type.QualitySelector;
        Set(700,350,true);Verify(PersonalMenu.Options(m)&&a.index==3&&a.acts==4,"quality applies on arrow");
        Set(600,350,wheel:1);PersonalMenu.Options(m);
        Set(360,300);Verify(!PersonalMenu.Options(m)&&a.acts==5&&m.selectedMenuItem==1,"apply before hover leaves");
        Set(600,350,wheel:-1);PersonalMenu.Options(m);
        Set(600,350,right:true);Verify(PersonalMenu.Options(m)&&a.acts==6&&b.acts==2,"apply before right back");
        Set(600,350,wheel:-1);PersonalMenu.Options(m);
        Global.cancel=true;Set(600,350);Verify(!PersonalMenu.Options(m)&&a.acts==7,"apply before keyboard back");Global.cancel=false;
        Set(600,350,wheel:-1);PersonalMenu.Options(m);
        Global.rightDown=true;Set(600,350);PersonalMenu.Options(m);Global.rightDown=false;
        Time.unscaledTime=1;Set(600,350);Verify(!PersonalMenu.Options(m)&&a.acts==7,"keyboard takes over");
        Set(600,350,wheel:1);PersonalMenu.Options(m);
        Set(360,350,true);Verify(PersonalMenu.Options(m)&&a.acts==8,"manual confirm still works");
        Time.unscaledTime=2;Set(360,350);Verify(!PersonalMenu.Options(m)&&a.acts==8,"manual confirm clears pending");
        a.acts=2;
        a.state=OptionsMenuItem.State.Confirm;a.yesLabel=Box(420,350);a.noLabel=Box(620,350);a.holdToConfirm=true;
        Set(420,350,true);Verify(PersonalMenu.Options(m)&&a.acts==2&&a.holdingButtonDown,"hold cannot be bypassed");
        Set(420,350,false,false,true);Verify(PersonalMenu.Hold(a),"hold");
        Set(630,350,false,false,true);Verify(!PersonalMenu.Hold(a),"leaving cancels hold");
        a.holdingButtonDown=false;Set(620,350,true);Verify(PersonalMenu.Options(m)&&a.index==0&&a.acts==3,"cancel");
        m.mode=OptionsMenu.Mode.Journal;Set(620,350,true);Verify(!PersonalMenu.Options(m),"no journal change");
        PersonalMenu.Leave(); Verify(!Cursor.visible,"restore pointer");
    }
}
