package io.github.cerealnose.jarvisdex;
import android.app.*;
import android.os.*;
import android.content.*;
import android.content.pm.*;
import android.graphics.*;
import android.graphics.drawable.*;
import android.hardware.Camera;
import android.media.projection.*;
import android.net.*;
import android.provider.OpenableColumns;
import android.view.*;
import android.widget.*;
import android.database.Cursor;
import java.io.*;
import java.net.InetAddress;
import java.nio.charset.StandardCharsets;
import com.google.zxing.*;
import com.google.zxing.common.HybridBinarizer;
import com.google.zxing.qrcode.QRCodeReader;

public class Home extends Activity {
 LinearLayout box;
 TextView address,state,help;
 Button control;Link asking;EditText pad;
 Button pair,share,send,save,discard,leave,desktop;
 Camera camera;
 TextureView preview;
 boolean scanning;
 static int bg=0xff101323,muted=0xffbdc6df,mint=0xff91f2d1,lilac=0xffbbb4ff;
 int dp(int n){return Math.round(n*getResources().getDisplayMetrics().density);}
 TextView label(String text,int size,int color,int space){
  TextView v=new TextView(this);v.setText(text);v.setTextSize(size);v.setTextColor(color);v.setPadding(0,dp(space),0,dp(6));box.addView(v);return v;
 }
 Button button(String name,int color,View.OnClickListener onClick){
  Button v=new Button(this);v.setText(name);v.setTextSize(16);v.setAllCaps(false);v.setTextColor(color==lilac||color==mint?bg:Color.WHITE);
  GradientDrawable g=new GradientDrawable();g.setCornerRadius(dp(15));g.setColor(color);v.setBackground(g);
  LinearLayout.LayoutParams p=new LinearLayout.LayoutParams(-1,dp(52));p.topMargin=dp(10);box.addView(v,p);v.setOnClickListener(onClick);return v;
 }
 public void onCreate(Bundle s){
  super.onCreate(s);getWindow().setStatusBarColor(bg);getWindow().setNavigationBarColor(bg);
  ScrollView scroll=new ScrollView(this);scroll.setBackgroundColor(bg);
  box=new LinearLayout(this);box.setOrientation(LinearLayout.VERTICAL);box.setPadding(dp(24),dp(22),dp(24),dp(36));scroll.addView(box);setContentView(scroll);
  scroll.setOnApplyWindowInsetsListener((v,i)->{v.setPadding(0,i.getSystemWindowInsetTop(),0,i.getSystemWindowInsetBottom());return i;});
  label("ANDROID   /   WI-FI",12,mint,4).setTypeface(Typeface.DEFAULT_BOLD);
  label("JarvisDEX",34,Color.WHITE,0).setTypeface(Typeface.DEFAULT_BOLD);
  address=label("",19,lilac,10);address.setTypeface(Typeface.MONOSPACE);
  state=label("",16,mint,6);help=label("",15,muted,8);help.setLineSpacing(dp(3),1);
  preview=new TextureView(this);box.addView(preview,new LinearLayout.LayoutParams(-1,dp(245)));preview.setVisibility(View.GONE);
  pair=button("Scan pairing code",lilac,v->{
   if(scanning){stopScan();render();return;}
   if(Link.wifi(this)==null){Link.show("Connect to Wi-Fi first");return;}
   if(checkSelfPermission(android.Manifest.permission.CAMERA)!=PackageManager.PERMISSION_GRANTED)requestPermissions(new String[]{android.Manifest.permission.CAMERA},1);else scan();
  });
  desktop=button("Share app icons",mint,v->{
   Link l=Link.live;if(l==null||!l.connected)return;
   if(l.catalog.enabled()){l.catalog.stop();return;}
   new AlertDialog.Builder(this).setTitle("Share your apps with this PC?")
    .setMessage("JarvisDEX will send launcher names, package IDs and icons to the paired PC for this session. PC shortcuts can open these apps on your phone while JarvisDEX is in front or PC control is active. An active Wi-Fi service keeps the connection open until you stop sharing or disconnect. Screen sharing is separate.")
    .setNegativeButton("Cancel",null).setPositiveButton("Share apps",(dialog,which)->{if(l==Link.live)l.catalog.start();}).show();
  });
  control=button("PC control",mint,v->{
   if(Link.sharing){Control.stop();return;}
   Link target=Link.live;if(target==null||!target.connected)return;
   boolean setup=Control.service==null;
   new AlertDialog.Builder(this).setTitle(setup?"Set up PC control":"Allow this paired PC to control your phone?")
    .setMessage(setup?"Enable JarvisDEX PC control under Accessibility, then return and tap PC control again. This permission allows taps and typing. Control requires separate approval each session.":"This PC can see the entire screen, tap, type and switch apps while sharing. Use only with a trusted PC. Avoid passwords and private apps. Stop sharing or lock the phone to end control. Expires after 30 minutes.")
    .setNegativeButton("Cancel",null).setPositiveButton(setup?"Accessibility":"Allow this session",(d,w)->{
     if(setup){startActivity(new Intent(android.provider.Settings.ACTION_ACCESSIBILITY_SETTINGS));return;}
     if(target!=Link.live||!target.connected)return;
     asking=target;MediaProjectionManager m=getSystemService(MediaProjectionManager.class);
     startActivityForResult(Build.VERSION.SDK_INT>=34?m.createScreenCaptureIntent(MediaProjectionConfig.createConfigForDefaultDisplay()):m.createScreenCaptureIntent(),14);
    }).show();
  });
  pad=new EditText(this);pad.setSingleLine(true);pad.setHint("Test keyboard here");pad.setTextColor(Color.WHITE);box.addView(pad);
  pad.addTextChangedListener(new android.text.TextWatcher(){
   public void beforeTextChanged(CharSequence s,int a,int b,int c){}
   public void afterTextChanged(android.text.Editable e){}
   public void onTextChanged(CharSequence s,int a,int b,int c){if("Jarvis42".contentEquals(s)&&Control.active(Link.live))Control.report(Link.live,2);}
  });
  share=button("Share screen",lilac,v->{
   if(Link.sharing)stopService(new Intent(this,Projection.class));
   else startActivityForResult(getSystemService(MediaProjectionManager.class).createScreenCaptureIntent(),10);
  });
  send=button("Send a file",0xff303957,v->startActivityForResult(new Intent(Intent.ACTION_OPEN_DOCUMENT).addCategory(Intent.CATEGORY_OPENABLE).setType("*/*"),11));
  save=button("Save received file",lilac,v->{
   byte[] data=Link.incoming;if(data==null)return;
   startActivityForResult(new Intent(Intent.ACTION_CREATE_DOCUMENT).addCategory(Intent.CATEGORY_OPENABLE).setType("application/octet-stream").putExtra(Intent.EXTRA_TITLE,filename(data)),12);
  });
  discard=button("Discard file",0xff37334d,v->{Link.incoming=null;Link.show("File discarded");});
  leave=button("Disconnect",0xff493044,v->{Link l=Link.live;if(l!=null)l.end("Disconnected");});
  label("PC control allows taps and typing while sharing. Plain screen sharing stays view-only. No USB debugging needed. Files up to 16 MiB.",13,muted,18);
 }
 protected void onResume(){super.onResume();Link.ui=this;render();}
 protected void onPause(){super.onPause();stopScan();Link.ui=null;}
 public void onRequestPermissionsResult(int r,String[] p,int[] g){if(g.length>0&&g[0]==0)scan();else Link.show("Allow camera access to scan the QR code.");}
 void render(){
  InetAddress ip=Link.wifi(this);address.setText(ip==null?"Wi-Fi disconnected":"Phone  "+ip.getHostAddress());
  Link l=Link.live;boolean ok=l!=null&&l.connected;state.setText(Link.status);
  help.setText(scanning?"Point your camera at the code in JarvisDEX on your PC.":ok?"Share app icons for the desktop. Keep JarvisDEX in front to open shortcuts. Screen sharing is optional.":l!=null?"Enter the phone address above in the Windows Wi-Fi window and press Connect.":"1   Open Wi-Fi on JarvisDEX for Windows.\n2   Scan the QR code with this app.\n3   Enter this phone’s address on the PC.");
  pair.setVisibility(l==null?0:8);pair.setText(scanning?"Cancel scan":"Scan pairing code");
  desktop.setVisibility(ok?0:8);
  if(ok){desktop.setEnabled(!l.catalog.loading());desktop.setText(l.catalog.loading()?"Sending icons…":l.catalog.enabled()?"Stop sharing app icons":"Share app icons");}
  boolean remote=Control.active(l);
  control.setVisibility(ok&&(!Link.sharing||remote)?0:8);control.setText(remote?"Stop PC control":"PC control");
  pad.setVisibility(remote?0:8);if(!remote&&pad.length()>0)pad.setText("");
  if(remote)help.setText("PC control active. Stop here or lock the phone to end control.");
  share.setVisibility(ok?0:8);share.setText(Link.sharing?"Stop sharing":"Share screen");send.setVisibility(ok?0:8);leave.setVisibility(l==null?8:0);
  byte[] data=Link.incoming;save.setVisibility(data==null?8:0);discard.setVisibility(data==null?8:0);
  if(data!=null)save.setText("Save  •  "+filename(data));
 }
 void scan(){
  scanning=true;preview.setVisibility(0);render();
  preview.setSurfaceTextureListener(new TextureView.SurfaceTextureListener(){
   public void onSurfaceTextureAvailable(SurfaceTexture t,int w,int h){open(t);}
   public void onSurfaceTextureSizeChanged(SurfaceTexture t,int w,int h){}
   public boolean onSurfaceTextureDestroyed(SurfaceTexture t){stopScan();return true;}
   public void onSurfaceTextureUpdated(SurfaceTexture t){}
  });
  if(preview.isAvailable())open(preview.getSurfaceTexture());
 }
 void open(SurfaceTexture t){
  if(!scanning||camera!=null)return;
  try{
   camera=Camera.open(); Camera.Parameters p=camera.getParameters();
   for(Camera.Size s:p.getSupportedPreviewSizes())if(s.width==1280&&s.height==720){p.setPreviewSize(1280,720);break;}
   if(p.getSupportedFocusModes().contains("continuous-picture"))p.setFocusMode("continuous-picture");
   camera.setParameters(p);camera.setDisplayOrientation(90);camera.setPreviewTexture(t);camera.startPreview();read();
  }catch(Exception e){stopScan();Link.show("Camera unavailable. Close other camera apps.");}
 }
 void read(){
  if(camera==null)return;
  camera.setOneShotPreviewCallback((bytes,c)->{
   if(!scanning||camera!=c)return;
   Camera.Size s=c.getParameters().getPreviewSize();
   new Thread(()->{
    try{
     String code=new QRCodeReader().decode(new BinaryBitmap(new HybridBinarizer(new PlanarYUVLuminanceSource(bytes,s.width,s.height,0,0,s.width,s.height,false)))).getText();
     if(code.matches("JD2:[a-zA-Z0-9_-]{43}:[a-zA-Z0-9_-]{43}")){
      runOnUiThread(()->{if(camera==c&&scanning){stopScan();Link.pair(this,code);}});return;
     }
    }catch(Exception ignored){}
    Link.main.postDelayed(()->{if(camera==c&&scanning)read();},130);
   }).start();
  });
 }
 void stopScan(){
  scanning=false;if(camera!=null){camera.setPreviewCallback(null);camera.stopPreview();camera.release();camera=null;}
  preview.setVisibility(8);
 }
 static int offset(byte[] b){return 2+((b[0]&255)<<8)+(b[1]&255);}
 static String filename(byte[] b){int n=offset(b);if(n>Math.min(b.length,514)||n<=2)return "transfer.bin";return new String(b,2,n-2,StandardCharsets.UTF_8).replaceAll("[/\\\\\\p{Cntrl}]","_");}
 protected void onActivityResult(int request,int result,Intent data){
  super.onActivityResult(request,result,data);if(result!=RESULT_OK||data==null)return;
  Link l=Link.live;
  if(request==14){if(l!=null&&l==asking&&l.connected&&Control.service!=null){Projection.pending=l;startForegroundService(new Intent(this,Projection.class).putExtra("remote",true).putExtra("capture",data));}asking=null;return;}
  if(request==10&&l!=null&&l.connected){startForegroundService(new Intent(this,Projection.class).putExtra("capture",data));return;}
  Uri u=data.getData();if(u==null)return;
  new Thread(()->{
   try{
    if(request==11&&l!=null){
     String name="transfer.bin";try(Cursor c=getContentResolver().query(u,new String[]{OpenableColumns.DISPLAY_NAME},null,null,null)){if(c!=null&&c.moveToFirst())name=c.getString(0);}
     byte[] title=name.getBytes(StandardCharsets.UTF_8);if(title.length>510)throw new IOException();
     ByteArrayOutputStream out=new ByteArrayOutputStream();out.write(title.length>>8);out.write(title.length);out.write(title);
     try(InputStream in=getContentResolver().openInputStream(u)){byte[] buf=new byte[65536];int n;while((n=in.read(buf))!=-1){if(out.size()+n>Link.LIMIT+2+title.length)throw new IOException();out.write(buf,0,n);}}
     l.send(2,out.toByteArray());Link.show("Sent to PC  •  Choose Save on Windows");
    }else if(request==12){
     byte[] b=Link.incoming;int start=offset(b);
     try(OutputStream out=getContentResolver().openOutputStream(u,"wt")){out.write(b,start,b.length-start);}
     Link.incoming=null;Link.show("File saved");
    }
   }catch(Exception e){Link.show("Transfer failed. Check connection and file size.");}
  }).start();
 }
}

