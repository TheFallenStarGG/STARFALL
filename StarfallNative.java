package com.thefallenstar.starfall;

import android.app.Activity;
import android.app.PendingIntent;
import android.content.BroadcastReceiver;
import android.content.Context;
import android.content.Intent;
import android.content.IntentFilter;
import android.content.pm.PackageInfo;
import android.content.pm.PackageInstaller;
import android.net.Uri;
import android.os.Build;
import android.provider.Settings;

import com.unity3d.player.UnityPlayer;

import java.io.File;
import java.io.FileInputStream;
import java.io.InputStream;
import java.io.OutputStream;

public class StarfallNative {
    private static final String ACTION = "com.thefallenstar.starfall.INSTALL_RESULT";
    private static volatile String lastResult = "";
    private static BroadcastReceiver receiver;

    private static Context ctx() {
        Activity a = UnityPlayer.currentActivity;
        return a != null ? a.getApplicationContext() : null;
    }

    // "versionName|lastUpdateTime" or "" when the package is not installed
    public static String getInstalled(String pkg) {
        try {
            PackageInfo pi = ctx().getPackageManager().getPackageInfo(pkg, 0);
            String vn = pi.versionName == null ? "" : pi.versionName;
            return vn + "|" + pi.lastUpdateTime;
        } catch (Throwable t) {
            return "";
        }
    }

    public static boolean canInstall() {
        try {
            if (Build.VERSION.SDK_INT < 26) return true;
            return ctx().getPackageManager().canRequestPackageInstalls();
        } catch (Throwable t) {
            return false;
        }
    }

    public static void openInstallSettings() {
        try {
            Activity a = UnityPlayer.currentActivity;
            Intent i = new Intent(Settings.ACTION_MANAGE_UNKNOWN_APP_SOURCES, Uri.parse("package:" + a.getPackageName()));
            i.addFlags(Intent.FLAG_ACTIVITY_NEW_TASK);
            a.startActivity(i);
        } catch (Throwable t) {
        }
    }

    private static synchronized void ensureReceiver(Context c) {
        if (receiver != null) return;
        receiver = new BroadcastReceiver() {
            @Override
            public void onReceive(Context context, Intent intent) {
                int status = intent.getIntExtra(PackageInstaller.EXTRA_STATUS, -999);
                String msg = intent.getStringExtra(PackageInstaller.EXTRA_STATUS_MESSAGE);
                if (status == PackageInstaller.STATUS_PENDING_USER_ACTION) {
                    Intent confirm = (Intent) intent.getParcelableExtra(Intent.EXTRA_INTENT);
                    if (confirm != null) {
                        confirm.addFlags(Intent.FLAG_ACTIVITY_NEW_TASK);
                        context.startActivity(confirm);
                    }
                    lastResult = "pending";
                } else if (status == PackageInstaller.STATUS_SUCCESS) {
                    lastResult = "success";
                } else {
                    lastResult = "fail:" + status + ":" + (msg == null ? "" : msg);
                }
            }
        };
        IntentFilter filter = new IntentFilter(ACTION);
        if (Build.VERSION.SDK_INT >= 33) {
            c.registerReceiver(receiver, filter, 4); // RECEIVER_NOT_EXPORTED
        } else {
            c.registerReceiver(receiver, filter);
        }
    }

    // Returns "" when the system installer was started, otherwise an error text.
    public static String installApk(String path) {
        try {
            Context c = ctx();
            ensureReceiver(c);
            PackageInstaller installer = c.getPackageManager().getPackageInstaller();
            PackageInstaller.SessionParams params =
                    new PackageInstaller.SessionParams(PackageInstaller.SessionParams.MODE_FULL_INSTALL);
            int id = installer.createSession(params);
            PackageInstaller.Session session = installer.openSession(id);
            File f = new File(path);
            InputStream in = new FileInputStream(f);
            OutputStream out = session.openWrite("app.apk", 0, f.length());
            byte[] buf = new byte[65536];
            int n;
            while ((n = in.read(buf)) > 0) out.write(buf, 0, n);
            session.fsync(out);
            in.close();
            out.close();

            Intent intent = new Intent(ACTION);
            intent.setPackage(c.getPackageName());
            int flags = PendingIntent.FLAG_UPDATE_CURRENT;
            if (Build.VERSION.SDK_INT >= 31) flags |= PendingIntent.FLAG_MUTABLE;
            PendingIntent pending = PendingIntent.getBroadcast(c, id, intent, flags);
            lastResult = "";
            session.commit(pending.getIntentSender());
            session.close();
            return "";
        } catch (Throwable t) {
            return t.toString();
        }
    }

    public static boolean launch(String pkg) {
        try {
            Activity a = UnityPlayer.currentActivity;
            Intent i = a.getPackageManager().getLaunchIntentForPackage(pkg);
            if (i == null) return false;
            i.addFlags(Intent.FLAG_ACTIVITY_NEW_TASK);
            a.startActivity(i);
            return true;
        } catch (Throwable t) {
            return false;
        }
    }

    public static void uninstall(String pkg) {
        try {
            Activity a = UnityPlayer.currentActivity;
            Intent i = new Intent(Intent.ACTION_DELETE, Uri.parse("package:" + pkg));
            i.addFlags(Intent.FLAG_ACTIVITY_NEW_TASK);
            a.startActivity(i);
        } catch (Throwable t) {
        }
    }

    public static String pollResult() {
        String r = lastResult;
        if (r.startsWith("fail") || r.equals("success")) lastResult = "";
        return r;
    }
}
