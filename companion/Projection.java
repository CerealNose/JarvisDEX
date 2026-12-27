package io.github.cerealnose.jarvisdex;
import android.app.*;
import android.content.*;
import android.content.pm.ServiceInfo;
import android.graphics.*;
import android.hardware.display.*;
import android.media.*;
import android.media.projection.*;
import android.os.*;
import android.util.DisplayMetrics;
import android.view.*;
import java.io.*;

public class Projection extends Service {
 static volatile Link pending;
 MediaProjection projection;
 VirtualDisplay display;
 ImageReader reader;
 HandlerThread thread;
 long last;
 volatile boolean active;
 Link peer;
 public IBinder onBind(Intent i){return null;}
 public int onStartCommand(Intent i,int flags,int id){
  if(i==null||Link.live==null||projection!=null){stopSelf();return START_NOT_STICKY;}
  peer=Link.live;boolean remote=i.getBooleanExtra("remote",false);
  if(remote&&(pending!=peer||Control.service==null)){stopSelf();return START_NOT_STICKY;}pending=null;
  try{
   NotificationManager nm=getSystemService(NotificationManager.class);
   nm.createNotificationChannel(new NotificationChannel("share","Screen sharing",NotificationManager.IMPORTANCE_LOW));
   PendingIntent open=PendingIntent.getActivity(this,0,new Intent(this,Home.class).addFlags(Intent.FLAG_ACTIVITY_SINGLE_TOP),PendingIntent.FLAG_IMMUTABLE);
   Notification n=new Notification.Builder(this,"share").setSmallIcon(android.R.drawable.ic_menu_view).setContentTitle(remote?"JarvisDEX PC control active":"JarvisDEX is sharing your screen").setContentText("Tap to return and stop sharing").setContentIntent(open).setOngoing(true).build();
   startForeground(11,n,ServiceInfo.FOREGROUND_SERVICE_TYPE_MEDIA_PROJECTION);
   Intent consent=i.getParcelableExtra("capture");
   projection=getSystemService(MediaProjectionManager.class).getMediaProjection(Activity.RESULT_OK,consent);
   projection.registerCallback(new MediaProjection.Callback(){public void onStop(){if(active && Control.owner==peer)Control.stop();stopSelf();}},Link.main);
   DisplayMetrics m=new DisplayMetrics();getSystemService(WindowManager.class).getDefaultDisplay().getRealMetrics(m);
   float scale=Math.min(1f,1280f/Math.max(m.widthPixels,m.heightPixels));
   int w=Math.max(2,(int)(m.widthPixels*scale)/2*2),h=Math.max(2,(int)(m.heightPixels*scale)/2*2);
   thread=new HandlerThread("JarvisFrames");thread.start();reader=ImageReader.newInstance(w,h,PixelFormat.RGBA_8888,3);
   active=true;reader.setOnImageAvailableListener(this::frame,new Handler(thread.getLooper()));
   display=projection.createVirtualDisplay("JarvisDEX",w,h,(int)(m.densityDpi*scale),DisplayManager.VIRTUAL_DISPLAY_FLAG_AUTO_MIRROR,reader.getSurface(),null,null);
   Link.sharing=true;
   if(remote){
    Control.token=java.util.UUID.randomUUID().toString();Control.owner=peer;
    String grant=Control.token;
    Link.main.postDelayed(()->{if(grant.equals(Control.token))Control.stop();},30*60*1000L);
    byte[] token=Control.token.getBytes("UTF-8");
    new Thread(()->{try{peer.send(12,token);}catch(Exception e){stopSelf();}}).start();
    Link.show("Sharing screen  •  PC control active");
   }else Link.show("Sharing screen  •  View only");
  }catch(Exception e){Link.show("Sharing failed. Try again.");stopSelf();}
  return START_NOT_STICKY;
 }
 void frame(ImageReader r){
  if(!active)return;
  try(Image img=r.acquireLatestImage()){
   long now=SystemClock.elapsedRealtime();if(img==null||now-last<83)return;last=now;
   Image.Plane p=img.getPlanes()[0];int w=img.getWidth(),h=img.getHeight(),stride=p.getRowStride()/p.getPixelStride();
   Bitmap raw=Bitmap.createBitmap(stride,h,Bitmap.Config.ARGB_8888);raw.copyPixelsFromBuffer(p.getBuffer());
   Bitmap crop=stride==w?raw:Bitmap.createBitmap(raw,0,0,w,h);
   ByteArrayOutputStream b=new ByteArrayOutputStream();crop.compress(Bitmap.CompressFormat.JPEG,68,b);
   if(crop!=raw)crop.recycle();raw.recycle();
   if(active)peer.send(1,b.toByteArray());
  }catch(Exception e){if(active)stopSelf();}
 }
 public void onDestroy(){
  if(Control.owner==peer){Control.owner=null;Control.token=null;}
  active=false;if(display!=null)display.release();if(reader!=null)reader.close();if(thread!=null)thread.quitSafely();if(projection!=null)projection.stop();
  Link.sharing=false;
  if(peer!=null&&peer.connected){Link.show("Screen sharing stopped");new Thread(()->{try{peer.send(4,new byte[0]);}catch(Exception ignored){}}).start();}
  super.onDestroy();
 }
}

