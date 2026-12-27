package io.github.cerealnose.jarvisdex;
import android.accessibilityservice.*;
import android.app.KeyguardManager;
import android.content.*;
import android.graphics.*;
import android.os.*;
import android.view.*;
import android.view.accessibility.AccessibilityEvent;
import java.nio.charset.StandardCharsets;

public class Control extends AccessibilityService {
 static Control service;
 static volatile Link owner;
 static volatile String token;
 final BroadcastReceiver lock=new BroadcastReceiver(){
  public void onReceive(Context c,Intent i){stop();}
 };
 protected void onServiceConnected(){
  service=this;registerReceiver(lock,new IntentFilter(Intent.ACTION_SCREEN_OFF));
 }
 public void onAccessibilityEvent(AccessibilityEvent e){}
 public void onInterrupt(){stop();}
 public void onDestroy(){
  if(service==this){stop();service=null;unregisterReceiver(lock);}
  super.onDestroy();
 }
 static void stop(){
  if(owner!=null){owner=null;token=null;if(service!=null)service.stopService(new Intent(service,Projection.class));}
 }
 static boolean active(Link l){
  return l!=null && l==owner && l==Link.live && l.connected && Link.sharing && service!=null &&
   !service.getSystemService(KeyguardManager.class).isDeviceLocked() && service.getSystemService(PowerManager.class).isInteractive();
 }
 static void report(Link l,int result){
  new Thread(()->{try{if(activeLink(l))l.send(14,new byte[]{(byte)result});}catch(Exception ignored){}}).start();
 }
 static boolean activeLink(Link l){return l!=null && owner==l && l.connected;}
 static void receive(Link l,byte[] data){
  String cmd=new String(data,StandardCharsets.UTF_8);
  long at=SystemClock.elapsedRealtime();
  Link.main.post(()->{
   if(!active(l)||token==null||!cmd.startsWith(token+" ")||SystemClock.elapsedRealtime()-at>1500)return;
   try{service.runCommand(l,cmd.substring(token.length()+1));}catch(RuntimeException ignored){report(l,0);}
  });
 }
 float point(String value,int size){
  int n=Integer.parseInt(value);if(n<0||n>10000)throw new IllegalArgumentException();
  return n*(size-1)/10000f;
 }
 void runCommand(Link l,String cmd){
  if(cmd.equals("stop")){stop();return;}
  if(cmd.equals("back")||cmd.equals("home")||cmd.equals("recent")){
   report(l,performGlobalAction(cmd.equals("back")?GLOBAL_ACTION_BACK:cmd.equals("home")?GLOBAL_ACTION_HOME:GLOBAL_ACTION_RECENTS)?1:0);return;
  }
  if(cmd.startsWith("touch ")){
   String[] a=cmd.split(" ");
   Point size=new Point();getSystemService(WindowManager.class).getDefaultDisplay().getRealSize(size);
   if(size.x>=size.y){report(l,0);return;}
   Path path=new Path();float x=point(a[1],size.x),y=point(a[2],size.y);
   path.moveTo(x,y);float x2=point(a[3],size.x),y2=point(a[4],size.y);
   if(x!=x2||y!=y2)path.lineTo(x2,y2);
   GestureDescription.StrokeDescription s=new GestureDescription.StrokeDescription(path,0,Math.max(50,Math.min(1400,Integer.parseInt(a[5]))));
   if(!dispatchGesture(new GestureDescription.Builder().addStroke(s).build(),new GestureResultCallback(){
    public void onCompleted(GestureDescription g){report(l,1);}
    public void onCancelled(GestureDescription g){report(l,0);}
   },null))report(l,0);
   return;
  }
  if(Build.VERSION.SDK_INT<33||getInputMethod()==null||getInputMethod().getCurrentInputConnection()==null){report(l,0);return;}
  InputMethod.AccessibilityInputConnection c=getInputMethod().getCurrentInputConnection();
  if(cmd.startsWith("text "))c.commitText(cmd.substring(5),1,null);
  else{
   int k;
   switch(cmd){
    case "delete":k=KeyEvent.KEYCODE_DEL;break;
    case "enter":k=KeyEvent.KEYCODE_ENTER;break;
    case "left":k=KeyEvent.KEYCODE_DPAD_LEFT;break;
    case "right":k=KeyEvent.KEYCODE_DPAD_RIGHT;break;
    case "tab":k=KeyEvent.KEYCODE_TAB;break;
    default:return;
   }
   c.sendKeyEvent(new KeyEvent(KeyEvent.ACTION_DOWN,k));c.sendKeyEvent(new KeyEvent(KeyEvent.ACTION_UP,k));
  }
 }
}
