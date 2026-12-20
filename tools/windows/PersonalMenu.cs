using UnityEngine;
using Kind = OptionsMenuItem.Type;
using State = OptionsMenuItem.State;
using Pointer = UnityEngine.Cursor;

// Title menu controls for the Windows v1.1 build. No global input remapping.
public static class PersonalMenu {
    static int lastFrame = -1, consumed = -1;
    static Vector2 previous, mouse;
    static bool moved, entered, oldVisible;
    static OptionsMenuItem drag, holding;
    static OptionsMenuItem pending;
    static int pendingIndex;
    static float due;
    static int heldFrame;
    static bool Left { get { return Input.GetMouseButtonDown(0); } }
    static bool Right { get { return Input.GetMouseButtonDown(1); } }
    static float Wheel { get { return Input.mouseScrollDelta.y; } }
    public static void Visible() {
        if (!entered) { oldVisible = Pointer.visible; entered = true; }
        if (!Pointer.visible) Pointer.visible = true;
    }
    public static void Leave() {
        if (entered) Pointer.visible = oldVisible;
        entered = false;
        drag = holding = pending = null;
    }
    static bool Read() {
        if (!Application.isFocused || consumed == Time.frameCount) return false;
        if (lastFrame != Time.frameCount) {
            lastFrame = Time.frameCount;
            mouse = Input.mousePosition;
            moved = (mouse-previous).sqrMagnitude > 0.01f;
            previous = mouse;
            if (!Input.GetMouseButton(0)) drag = null;
        }
        return mouse.x>=0 && mouse.y>=0 && mouse.x<Screen.width && mouse.y<Screen.height &&
               (moved || Left || Right || Wheel!=0 || drag!=null);
    }
    static bool Take() { consumed=Time.frameCount; return true; }
    static Camera View(GameObject obj) {
        int bit = 1 << obj.layer;
        CameraControl cc=Global.cameraControl;
        if (cc!=null) {
            Camera c=cc.mainCamera;
            if(c!=null && c.enabled && (c.cullingMask & bit)!=0) return c;
            c=cc.hudCamera;
            if(c!=null && c.enabled && (c.cullingMask & bit)!=0) return c;
        }
        return Camera.main;
    }
    static Vector3 Project(Camera c, Vector3 v) {
        Vector3 q=c.WorldToViewportPoint(v);
        Rect r=c.rect;
        return new Vector3((r.x+q.x*r.width)*Screen.width,(r.y+q.y*r.height)*Screen.height,q.z);
    }
    static bool Box(GameObject obj, out Rect rect) {
        rect=new Rect();
        if (obj==null || !obj.activeInHierarchy) return false;
        Renderer ren=obj.GetComponent<Renderer>();
        if(ren==null) ren=obj.GetComponentInChildren<Renderer>();
        if(ren==null || !ren.enabled) return false;
        Camera c=View(ren.gameObject);
        if(c==null) return false;
        Bounds b=ren.bounds;
        Vector3 a=Project(c,b.min), z=Project(c,b.max);
        if(a.z<=0 && z.z<=0) return false;
        rect=Rect.MinMaxRect(Mathf.Min(a.x,z.x),Mathf.Min(a.y,z.y),Mathf.Max(a.x,z.x),Mathf.Max(a.y,z.y));
        return rect.width>0 && rect.height>0;
    }
    static bool Hit(Rect r) {
        float k=Mathf.Max(1, Screen.height/540f);
        return mouse.x>=r.xMin-6*k && mouse.x<=r.xMax+6*k &&
               Mathf.Abs(mouse.y-r.center.y)<=Mathf.Max(10*k, r.height/2+3*k);
    }
    static bool Over(GameObject o) { Rect r; return Box(o,out r) && Hit(r); }
    static float Score(Rect r) {
        return Hit(r) ? Mathf.Abs(mouse.y-r.center.y)+0.001f*Mathf.Abs(mouse.x-r.center.x) : float.PositiveInfinity;
    }
    public static bool Title(TitleBrain t) {
        if(!t.hasFocus || t.selectedMenuItem<0 || !Read()) return false;
        float best=float.PositiveInfinity;
        int hit=-1;
        for(int i=0;i<t.menuItems.Length;i++){
            Rect r;
            if(!Box(t.menuItems[i],out r)) continue;
            float score=Score(r);
            if(score<best){best=score;hit=i;}
        }
        if(hit<0) return false;
        t.selectedMenuItem=hit;
        return Left && Take();
    }
    public static bool Extra(ExtrasMenu menu) {
        if(!Read()) return false;
        int hit=-1;
        float best=float.PositiveInfinity;
        for(int i=0;i<menu.extrasMenuItems.Length;i++) {
            ExtrasMenuItem item=menu.extrasMenuItems[i];
            Rect r;
            if(item==null || !Box(item.gameObject,out r)) continue;
            float score=Score(r);
            if(score<best){best=score;hit=i;}
        }
        if(hit<0) return false;
        menu.selectedIndex=hit;
        return Left && Take();
    }
    public static bool ExtraBack() { return Read() && Right && Take(); }
    static void Include(ref Rect row, GameObject part) {
        Rect a;
        if(!Box(part,out a)) return;
        if(row.width<=0){row=a;return;}
        row.xMin=Mathf.Min(row.xMin,a.xMin);
        row.xMax=Mathf.Max(row.xMax,a.xMax);
    }
    static bool Slider(OptionsMenuItem i,out Rect r) {
        r=new Rect();
        if(i.sliderBody==null || i.sliderWidth<=0) return false;
        Camera c=View(i.sliderBody.gameObject);
        if(c==null)return false;
        Vector3 v=i.sliderBody.localPosition,dx=Vector3.right*(i.sliderWidth*0.5f);
        Transform p=i.sliderBody.parent;
        if(p==null)return false;
        Vector3 lo=Project(c,p.TransformPoint(v-dx)), hi=Project(c,p.TransformPoint(v+dx));
        r=new Rect(Mathf.Min(lo.x,hi.x),lo.y-6,Mathf.Abs(hi.x-lo.x),12);
        return r.width>1;
    }
    static void Volume(OptionsMenuItem i,Rect bar) {
        float target=Wheel!=0 ? i.percent+Mathf.Sign(Wheel)*0.05f : (mouse.x-bar.xMin)/bar.width;
        if(Time.deltaTime>0) i.Adjust((Mathf.Clamp01(target)-i.percent)*2/Time.deltaTime);
    }
    public static bool Hold(OptionsMenuItem i) {
        if(holding!=i || i.optionsMenu.mode!=OptionsMenu.Mode.Title || !Application.isFocused || !Input.GetMouseButton(0)) { holding=null; return false; }
        mouse=Input.mousePosition;
        if(!Over(i.yesLabel) || Time.frameCount-heldFrame>1){holding=null;return false;}
        heldFrame=Time.frameCount;
        return true;
    }
    static void ApplyPending() {
        OptionsMenuItem item=pending;
        pending=null;
        if(item!=null && item.index==pendingIndex && item.gameObject.activeInHierarchy)
            item.Act();
    }
    public static bool Options(OptionsMenu menu) {
        if(menu.mode!=OptionsMenu.Mode.Title) return false;
        // Deselect calls Init and resets the preview. Commit before navigation,
        // even on frames with no mouse movement. Keyboard edits retain native confirmation.
        if(pending!=null && pending.optionsMenu==menu) {
            if(!menu.hasFocus || menu.locked || pending.index!=pendingIndex ||
               Global.leftDown || Global.rightDown || Global.IsConfirmOrInteractDown())
                pending=null;
            else if(Application.isFocused && (Right || Global.upDown || Global.downDown ||
                    Global.IsCancelInputDown() || (Time.unscaledTime>=due && Wheel==0 && !Left)))
                ApplyPending();
        }
        if(!menu.hasFocus || menu.locked || !Read()) return false;
        OptionsMenuItem[] items=menu.menuItems;
        if(menu.selectedMenuItem<0 || menu.selectedMenuItem>=items.Length) return false;
        OptionsMenuItem current=items[menu.selectedMenuItem];
        if(current.state==State.Confirm) {
            if(current.holdingButtonDown) return false;
            bool yes=Over(current.yesLabel), no=Over(current.noLabel);
            if(Right || no) current.index=0;
            else if(yes) current.index=1;
            if(Right || (Left && (no || (yes && !current.holdToConfirm)))) {
                Take(); current.Act(); return true;
            }
            if(Left && yes && current.holdToConfirm) {
                // OptionsMenuItem.Update may already have run on this frame.
                holding=current; heldFrame=Time.frameCount;
                current.holdingButtonDown=true;
                current.holdingButtonTimer=0;
                return Take();
            }
            return false;
        }
        if(Right) {
            foreach(OptionsMenuItem back in items) if(back!=null && back.type==Kind.Back && back.gameObject.activeInHierarchy){
                Take();back.Act();return true;
            }
            return false;
        }
        Rect bar;
        if(drag!=null && current==drag && Input.GetMouseButton(0) && Slider(current,out bar)) {
            Volume(current,bar);return Take();
        }
        int hit=-1;
        float best=float.PositiveInfinity;
        for(int j=0;j<items.Length;j++) {
            OptionsMenuItem it=items[j];
            if(it==null || !it.gameObject.activeInHierarchy || it.state==State.Hidden)continue;
            Rect r=new Rect();
            if(it.label!=null) Include(ref r,it.label.gameObject);
            if(it.display!=null) Include(ref r,it.display.gameObject);
            Include(ref r,it.arrowPrev);Include(ref r,it.arrowNext);
            if(it.type==Kind.VolumeSlider && Slider(it,out bar)){
                if(r.width==0) r=bar;
                else {r.xMin=Mathf.Min(r.xMin,bar.xMin);r.xMax=Mathf.Max(r.xMax,bar.xMax);}
            }
            if(r.width==0)Include(ref r,it.gameObject);
            float score=r.width==0 ? float.PositiveInfinity : Score(r);
            if(score<best){best=score;hit=j;}
        }
        if(hit<0) return false;
        if(menu.selectedMenuItem!=hit){
            if(pending==current)ApplyPending();
            menu.selectedMenuItem=hit;menu.SelectMenuItem(hit);
        }
        OptionsMenuItem choice=items[hit];
        if(!Left && Wheel==0)return false;
        if(choice.type==Kind.VolumeSlider){
            if(!Slider(choice,out bar))return false;
            if(Left && !Hit(bar))return false;
            if(Left)drag=choice;
            Volume(choice,bar);return Take();
        }
        if(choice.type==Kind.ResolutionSelector || choice.type==Kind.QualitySelector){
            float d=Wheel!=0 ? Mathf.Sign(Wheel) : Over(choice.arrowPrev) ? -1 : Over(choice.arrowNext) ? 1 : 0;
            int before=choice.index;
            if(d!=0)choice.Adjust(d);
            if(Wheel!=0){
                if(choice.index!=before || pending==choice) {
                    pending=choice;
                    pendingIndex=choice.index;
                    due=Time.unscaledTime+0.30f;
                }
            } else {
                bool apply=d==0 || choice.index!=before || pending==choice;
                pending=null;
                if(apply)choice.Act();
            }
            return Take();
        }
        if(!Left) return false;
        Take();
        if(choice.type==Kind.ToggleOnOff){
            choice.Adjust(1);
            if(choice.target==OptionsMenuItem.Target.Fullscreen)choice.Act();
        } else choice.Act();
        return true;
    }
}
