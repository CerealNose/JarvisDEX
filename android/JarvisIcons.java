import android.content.*;
import android.content.pm.*;
import android.graphics.*;
import android.graphics.drawable.*;
import android.os.Looper;
import android.util.Base64;
import java.io.*;
import java.lang.reflect.*;
import java.util.*;
public class JarvisIcons {
 public static void main(String[] args) throws Exception {
  Looper.prepareMainLooper();
  Class<?> cls=Class.forName("android.app.ActivityThread");
  Object at=cls.getMethod("systemMain").invoke(null);
  Context ctx=(Context)cls.getMethod("getSystemContext").invoke(at);
  PackageManager pm=ctx.getPackageManager();
  HashSet<String> seen=new HashSet<>();
  for(String pkg:args){

   if(!seen.add(pkg))continue;
   try{
    Drawable d=pm.getApplicationIcon(pkg);
    Bitmap b=Bitmap.createBitmap(144,144,Bitmap.Config.ARGB_8888);
    Canvas c=new Canvas(b);d.setBounds(0,0,144,144);d.draw(c);
    ByteArrayOutputStream s=new ByteArrayOutputStream();b.compress(Bitmap.CompressFormat.PNG,100,s);
    System.out.println(pkg+" "+Base64.encodeToString(s.toByteArray(),Base64.NO_WRAP));b.recycle();
   }catch(Throwable e){System.err.println(pkg+" "+e);}
  }
  System.exit(0);
 }
}
