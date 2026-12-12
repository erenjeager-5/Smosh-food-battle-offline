package com.smosh.foodbattle;

import android.app.Activity;
import android.content.Intent;
import android.net.Uri;
import android.os.Bundle;
import android.widget.Toast;

import java.io.File;
import java.io.FileInputStream;
import java.io.FileOutputStream;
import java.io.InputStream;
import java.io.OutputStream;

// Opens Android's own file picker so a save can be moved in or out of the game without storage permission.
public class FBSaveActivity extends Activity {
    private static final int EXPORT = 1, IMPORT = 2;
    private static final int MAX_BYTES = 8 * 1024 * 1024;

    public static void open(Activity from, boolean export, String path) {
        Intent i = new Intent(from, FBSaveActivity.class);
        i.putExtra("export", export);
        i.putExtra("path", path);
        from.startActivity(i);
    }

    public static void restart(Activity from) {
        Intent launch = from.getPackageManager().getLaunchIntentForPackage(from.getPackageName());
        from.startActivity(Intent.makeRestartActivityTask(launch.getComponent()));
        Runtime.getRuntime().exit(0);
    }

    @Override
    protected void onCreate(Bundle state) {
        super.onCreate(state);
        if (state != null) return;   // the picker is already open
        boolean export = getIntent().getBooleanExtra("export", false);
        Intent i = new Intent(export ? Intent.ACTION_CREATE_DOCUMENT : Intent.ACTION_OPEN_DOCUMENT);
        i.addCategory(Intent.CATEGORY_OPENABLE);
        i.setType(export ? "application/octet-stream" : "*/*");
        if (export) i.putExtra(Intent.EXTRA_TITLE, "PlayerData.dat");
        try {
            startActivityForResult(i, export ? EXPORT : IMPORT);
        } catch (Exception e) {
            say("This device has no file picker.");
            finish();
        }
    }

    @Override
    protected void onActivityResult(int request, int result, Intent data) {
        super.onActivityResult(request, result, data);
        if (result == RESULT_OK && data != null && data.getData() != null) {
            Uri uri = data.getData();
            File file = new File(getIntent().getStringExtra("path"));
            try {
                if (request == EXPORT) {
                    try (InputStream in = new FileInputStream(file); OutputStream out = getContentResolver().openOutputStream(uri, "w")) {
                        copy(in, out);
                    }
                    say("Save exported!");
                } else {
                    File part = new File(file.getPath() + ".part");
                    try (InputStream in = getContentResolver().openInputStream(uri); OutputStream out = new FileOutputStream(part)) {
                        copy(in, out);
                    }
                    if (!part.renameTo(file)) throw new Exception("rename failed");
                }
            } catch (Exception e) {
                say("Couldn't " + (request == EXPORT ? "export" : "read") + " that file.");
            }
        }
        finish();
    }

    private static void copy(InputStream in, OutputStream out) throws Exception {
        byte[] buf = new byte[16384];
        int n, total = 0;
        while ((n = in.read(buf)) > 0) {
            total += n;
            if (total > MAX_BYTES) throw new Exception("too big");
            out.write(buf, 0, n);
        }
    }

    private void say(String s) { Toast.makeText(getApplicationContext(), s, Toast.LENGTH_LONG).show(); }
}
