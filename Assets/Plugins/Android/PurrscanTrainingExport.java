package com.purrscan.training;

import android.app.Activity;
import android.content.ClipData;
import android.content.Intent;
import android.net.Uri;
import android.widget.Toast;
import java.io.*;

public final class PurrscanTrainingExport {
    public static void share(Activity activity, String path) throws IOException {
        File source=new File(path).getCanonicalFile();
        File external=activity.getExternalFilesDir(null);
        boolean owned=source.getPath().startsWith(activity.getFilesDir().getCanonicalPath()+File.separator)
            || (external!=null && source.getPath().startsWith(external.getCanonicalPath()+File.separator));
        if(!owned || !source.isFile() || !source.getName().endsWith(".zip"))throw new IOException("Invalid training export");
        File directory=new File(activity.getCacheDir(),"training-exports");
        if(!directory.isDirectory() && !directory.mkdirs())throw new IOException("Cannot create export cache");
        File target=new File(directory,source.getName());
        try(InputStream in=new FileInputStream(source);OutputStream out=new FileOutputStream(target)) {
            byte[] buffer=new byte[65536];int count;while((count=in.read(buffer))!=-1)out.write(buffer,0,count);
        }
        final Uri uri=new Uri.Builder().scheme("content").authority(activity.getPackageName()+".trainingexport").appendPath(target.getName()).build();
        activity.runOnUiThread(()->{
            try {
                Intent send=new Intent(Intent.ACTION_SEND).setType("application/zip");
                send.putExtra(Intent.EXTRA_STREAM,uri);send.setClipData(ClipData.newRawUri("Purrscan training examples",uri));
                send.addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION);
                activity.startActivity(Intent.createChooser(send,"Export labelled cat photos"));
            } catch(Exception error) {Toast.makeText(activity,"No app could share the export. Your examples are still saved.",Toast.LENGTH_LONG).show();}
        });
    }
}
