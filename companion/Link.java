package io.github.cerealnose.jarvisdex;
import android.content.*;
import android.net.*;
import android.os.*;
import java.io.*;
import java.net.*;
import java.security.*;
import java.security.cert.X509Certificate;
import java.util.*;
import java.util.concurrent.*;
import javax.net.ssl.*;

final class Link {
 static final int LIMIT=16*1024*1024;
 static final Handler main=new Handler(Looper.getMainLooper());
 static volatile Home ui;
 static volatile Link live;
 static volatile String status="Ready to pair";
 static volatile byte[] incoming;
 static volatile boolean sharing;
 volatile Socket socket;
 volatile ServerSocket listener;
 volatile DataOutputStream output;
 volatile boolean connected;
 final Context context;
 final Catalog catalog=new Catalog(this);
 static void show(String text){
  status=text;main.post(()->{if(ui!=null)ui.render();});
 }
 static InetAddress wifi(Context ctx){
  ConnectivityManager cm=ctx.getSystemService(ConnectivityManager.class);
  for(Network n:cm.getAllNetworks()){
   NetworkCapabilities c=cm.getNetworkCapabilities(n);
   if(c==null||!c.hasTransport(NetworkCapabilities.TRANSPORT_WIFI))continue;
   LinkProperties p=cm.getLinkProperties(n);
   if(p!=null)for(LinkAddress l:p.getLinkAddresses())if(l.getAddress() instanceof Inet4Address)return l.getAddress();
  }
  return null;
 }
 static synchronized void pair(Context ctx,String qr){
  if(live!=null)live.end("Disconnected");
  Link l=new Link(ctx.getApplicationContext());live=l;
  show("Waiting for your PC…");new Thread(()->l.run(qr),"pair").start();
 }
 Link(Context c){context=c;}
 void run(String qr){
  try{
   String[] parts=qr.split(":");
   if(parts.length!=3||!parts[0].equals("JD2"))throw new IOException();
   byte[] pin=Base64.getUrlDecoder().decode(parts[1]),token=Base64.getUrlDecoder().decode(parts[2]);
   if(pin.length!=32||token.length!=32)throw new IOException();
   InetAddress ip=wifi(context);if(ip==null)throw new IOException("Wi-Fi unavailable");
   SSLContext tls=SSLContext.getInstance("TLS");
   tls.init(null,new TrustManager[]{new X509TrustManager(){
    public X509Certificate[] getAcceptedIssuers(){return new X509Certificate[0];}
    public void checkClientTrusted(X509Certificate[] chain,String a)throws java.security.cert.CertificateException{throw new java.security.cert.CertificateException();}
    public void checkServerTrusted(X509Certificate[] chain,String a)throws java.security.cert.CertificateException{
     try{if(chain.length>0&&MessageDigest.isEqual(pin,MessageDigest.getInstance("SHA-256").digest(chain[0].getEncoded())))return;}catch(Exception ignored){}
     throw new java.security.cert.CertificateException("Wrong pairing code");
    }
   }},null);
   listener=new ServerSocket();listener.setReuseAddress(true);listener.bind(new InetSocketAddress(ip,39827),2);
   long deadline=SystemClock.elapsedRealtime()+120000;
   while(live==this&&SystemClock.elapsedRealtime()<deadline){
    listener.setSoTimeout((int)Math.max(1,deadline-SystemClock.elapsedRealtime()));
    Socket raw=listener.accept(); socket=raw;
    try{
     raw.setSoTimeout(6000);raw.setTcpNoDelay(true);
     SSLSocket s=(SSLSocket)tls.getSocketFactory().createSocket(raw,raw.getInetAddress().getHostAddress(),39827,true);
     s.setUseClientMode(true);s.startHandshake();socket=s;
     DataOutputStream out=new DataOutputStream(s.getOutputStream());out.write(token);out.flush();
     if(s.getInputStream().read()!=1)throw new IOException();
     output=out;s.setSoTimeout(35000);connected=true;break;
    }catch(IOException ex){raw.close();}
   }
   listener.close();if(!connected||live!=this)throw new IOException();
   show("Paired  •  Encrypted Wi-Fi");
   DataInputStream in=new DataInputStream(socket.getInputStream());
   while(live==this){
    int type=in.readUnsignedByte(),n=in.readInt();
    if(n<0||n>LIMIT+512)throw new IOException();
    if(type==0&&n==0){send(0,new byte[0]);continue;}
    if(type==13&&n>0&&n<=512){byte[] cmd=new byte[n];in.readFully(cmd);Control.receive(this,cmd);continue;}
    if(type==9&&n>0&&n<=255){
     byte[] id=new byte[n];in.readFully(id);
     catalog.request(new String(id,"UTF-8"));continue;
    }
    if(type==5 && n==65536){byte[] test=new byte[n];in.readFully(test);File file=File.createTempFile("sample",".bin",context.getCacheDir());try{try(FileOutputStream f=new FileOutputStream(file)){f.write(test);}try(DataInputStream f=new DataInputStream(new FileInputStream(file))){f.readFully(test);}send(5,test);}finally{file.delete();}continue;} if(type==3&&n<1024){byte[] msg=new byte[n];in.readFully(msg);show(new String(msg,"UTF-8"));continue;} if(type==2&&n>2){
     byte[] b=new byte[n];in.readFully(b);
     if(incoming!=null){send(3,"Finish saving the previous file first".getBytes("UTF-8"));continue;}
     incoming=b;show("Incoming file  •  Choose Save or Discard");
     send(3,"Delivered to phone. Tap Save on Android.".getBytes("UTF-8"));
    }else throw new IOException();
   }
  }catch(Exception ignored){}finally{end(connected?"Disconnected":"Pairing ended. Scan a fresh code.");}
 }
 synchronized void send(int type,byte[] data)throws IOException{
  if(!connected)throw new IOException();
  output.writeByte(type);output.writeInt(data.length);output.write(data);output.flush();
 }
 void end(String reason){
  try{if(listener!=null)listener.close();}catch(Exception ignored){}
  try{if(socket!=null)socket.close();}catch(Exception ignored){}
  connected=false;if(Control.owner==this){Control.owner=null;Control.token=null;}
  synchronized(Link.class){
   if(live!=this)return;live=null;
   context.stopService(new Intent(context,Session.class));
   context.stopService(new Intent(context,Projection.class));show(reason);
  }
 }
}
