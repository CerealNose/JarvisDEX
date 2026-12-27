package io.github.cerealnose.jarvisdex;

import android.app.*;
import android.content.*;
import android.content.pm.ServiceInfo;
import android.os.IBinder;

// Keep a user-initiated Wi-Fi desktop session alive when a shortcut opens another app.
public final class Session extends Service {
    public IBinder onBind(Intent intent) { return null; }

    public int onStartCommand(Intent intent, int flags, int startId) {
        Link l = Link.live;
        if (intent != null && "disconnect".equals(intent.getAction())) {
            if (l != null) l.end("Disconnected");
            stopSelf();
            return START_NOT_STICKY;
        }
        NotificationChannel channel = new NotificationChannel("desktop", "Wi-Fi desktop", NotificationManager.IMPORTANCE_LOW);
        getSystemService(NotificationManager.class).createNotificationChannel(channel);
        PendingIntent open = PendingIntent.getActivity(this, 2, new Intent(this,Home.class)
            .addFlags(Intent.FLAG_ACTIVITY_CLEAR_TOP | Intent.FLAG_ACTIVITY_SINGLE_TOP), PendingIntent.FLAG_IMMUTABLE);
        PendingIntent stop = PendingIntent.getService(this, 3, new Intent(this,Session.class)
            .setAction("disconnect"), PendingIntent.FLAG_IMMUTABLE);
        Notification notification = new Notification.Builder(this, "desktop")
            .setSmallIcon(android.R.drawable.ic_menu_share)
            .setContentTitle("JarvisDEX Wi-Fi desktop connected")
            .setContentText("Tap to return to your desktop session")
            .setContentIntent(open).setOngoing(true)
            .addAction(new Notification.Action.Builder(null, "Disconnect", stop).build()).build();
        startForeground(12, notification, ServiceInfo.FOREGROUND_SERVICE_TYPE_CONNECTED_DEVICE);
        if (l == null || !l.connected || !(l.catalog.enabled() || l.catalog.loading())) stopSelf();
        return START_NOT_STICKY;
    }
    public void onTaskRemoved(Intent rootIntent) {
        Link l=Link.live;
        if (l!=null) l.end("Disconnected");
        stopSelf();
    }
}
