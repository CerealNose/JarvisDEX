package io.github.cerealnose.jarvisdex;

import android.content.*;
import android.content.pm.*;
import android.graphics.*;
import android.graphics.drawable.Drawable;
import android.os.*;
import java.io.*;
import java.util.*;
import java.nio.charset.StandardCharsets;

final class Catalog {
    private final Link link;
    private final Map<String, ComponentName> allowed = new HashMap<>();
    private volatile boolean active, loading;

    Catalog(Link l){link=l;}
    boolean enabled(){return active;}
    boolean loading(){return loading;}
    private void update(String message){
        if(Link.live==link) Link.show(message);
    }
    void start(){
        if(active||loading||!link.connected)return;
        loading=true;
        try{
            link.context.startForegroundService(new Intent(link.context,Session.class));
        }catch(RuntimeException unavailable){
            loading=false;
            update("Open JarvisDEX and allow the active Wi-Fi session to continue.");
            return;
        }
        update("Reading launcher icons…");
        new Thread(()->{
            try{
                PackageManager pm=link.context.getPackageManager();
                Intent query=new Intent(Intent.ACTION_MAIN).addCategory(Intent.CATEGORY_LAUNCHER);
                List<ResolveInfo> rows=pm.queryIntentActivities(query,0);
                link.send(6,new byte[0]);
                for(ResolveInfo row:rows){
                    if(Link.live!=link||!link.connected)return;
                    ActivityInfo a=row.activityInfo;
                    if(a==null||!a.exported||!a.enabled||!a.applicationInfo.enabled)continue;
                    String pkg=a.packageName;
                    if(allowed.containsKey(pkg)||pkg.equals(link.context.getPackageName()))continue;
                    byte[] record;
                    try{
                        String name=row.loadLabel(pm).toString().trim();
                        if(name.isEmpty())name=pkg;
                        byte[] id=pkg.getBytes(StandardCharsets.UTF_8);
                        byte[] label=name.getBytes(StandardCharsets.UTF_8);
                        if(id.length>255||label.length>1024)continue;
                        Drawable icon=row.loadIcon(pm);
                        Bitmap bitmap=Bitmap.createBitmap(144,144,Bitmap.Config.ARGB_8888);
                        try{
                            icon.setBounds(0,0,144,144);
                            icon.draw(new Canvas(bitmap));
                            ByteArrayOutputStream bytes=new ByteArrayOutputStream();
                            DataOutputStream out=new DataOutputStream(bytes);
                            out.writeShort(id.length);out.writeShort(label.length);out.write(id);out.write(label);
                            if(!bitmap.compress(Bitmap.CompressFormat.PNG,100,bytes))continue;
                            record=bytes.toByteArray();
                        }finally{bitmap.recycle();}
                    }catch(RuntimeException ignored){continue;}
                    link.send(7,record);
                    allowed.put(pkg,new ComponentName(pkg,a.name));
                    if(allowed.size()>=1500)break;
                }
                active=true;
                link.send(8,new byte[0]);
                update("Desktop shared  •  "+allowed.size()+" apps");
            }catch(Exception ex){
                link.end("App transfer interrupted. Pair again.");
            }finally{
                loading=false;
                Link.main.post(()->{ if(Link.ui!=null)Link.ui.render(); });
            }
        },"Launcher icons").start();
    }
    void stop(){
        active=false;allowed.clear();
        link.context.stopService(new Intent(link.context,Session.class));
        new Thread(()->{try{link.send(11,new byte[0]);}catch(IOException ignored){}}).start();
        update("Desktop sharing stopped");
    }
    void request(String pkg){
        Link.main.post(()->{
            if(Link.live!=link||!active)return;
            Home home=Link.ui;
            ComponentName component=allowed.get(pkg);
            boolean opened=false;
            if(component!=null && Control.active(link)){
                try{Control.service.startActivity(Intent.makeMainActivity(component).addFlags(Intent.FLAG_ACTIVITY_NEW_TASK|Intent.FLAG_ACTIVITY_RESET_TASK_IF_NEEDED));opened=true;}catch(RuntimeException ignored){}
            }else if(component!=null && home!=null && home.hasWindowFocus()){
                try{
                    home.startActivity(Intent.makeMainActivity(component));
                    opened=true;
                }catch(RuntimeException ignored){}
            }
            final boolean success=opened;
            new Thread(()->{
                try{link.send(10,new byte[]{(byte)(success?1:0)});}catch(IOException ignored){}
            }).start();
        });
    }
}
